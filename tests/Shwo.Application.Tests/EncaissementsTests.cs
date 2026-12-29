using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Common;
using Shwo.Application.Encaissements;
using Shwo.Application.Inscriptions;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>
/// L'onglet Encaissements : chaque paiement valide devient une ligne (apprenant, cours, montant, solde après paiement),
/// et l'assistant « Faire un encaissement » liste, pour une langue et un niveau, les apprenants qui doivent encore payer.
/// </summary>
public class EncaissementsTests
{
    private static readonly Guid Akwa = Guid.NewGuid();
    private static readonly Guid Bastos = Guid.NewGuid();
    private static readonly Guid Anglais = Guid.NewGuid();
    private static readonly Guid Allemand = Guid.NewGuid();

    private readonly FauxApprenantDepot _apprenants = new();
    private readonly FauxInscriptionDepot _inscriptions = new();

    // Le 20 mai 2027 à 10 h, heure de Douala.
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 5, 20, 9, 0, 0, TimeSpan.Zero));

    private ListerEncaissements Lister(Guid? siteImpose = null) => new(_apprenants, _inscriptions, new FauxVenteComptoirDepot(), new FauxClientDepot(), new FauxPerimetre(siteImpose));

    private ListerAEncaisser AEncaisser(Guid? siteImpose = null) =>
        new(_apprenants, _inscriptions, _horloge, new FauxPerimetre(siteImpose));

    private Apprenant Apprenant(string nom, string prenom, Guid siteId, string telephone = "677 11 22 33")
    {
        Apprenant apprenant = Domain.Apprenants.Apprenant.Creer(
            nom, prenom, Telephone.Creer(telephone), null, LangueInterface.Francais, siteId);
        _apprenants.Ajouter(apprenant);
        return apprenant;
    }

    // Niveau à 125 000 en 4 semaines, frais d'inscription 10 000 : 135 000 dus en tout.
    private Inscription Inscrire(Apprenant apprenant, DateOnly debut, Guid? langueId = null, Niveau niveau = Niveau.B1)
    {
        Tarif tarif = Tarif.Creer(langueId ?? Anglais, apprenant.SiteId, niveau, Montant.Creer(125_000m));
        Inscription inscription = Inscription.Creer(apprenant.Id, apprenant.SiteId, tarif, Montant.Creer(10_000m), debut, 4);
        _inscriptions.Ajouter(inscription);
        return inscription;
    }

    private static Paiement Payer(Inscription inscription, decimal montant, DateOnly date, ModePaiement mode = ModePaiement.Especes) =>
        inscription.EnregistrerPaiement(
            Montant.Creer(montant), mode, mode == ModePaiement.Especes ? null : $"REF-{Guid.NewGuid():N}"[..12], date);

    // ---------- La liste ----------

    [Fact]
    public async Task Chaque_paiement_est_une_ligne_avec_le_solde_qui_restait_apres_lui()
    {
        Apprenant aicha = Apprenant("Mbarga", "Aïcha", Akwa);
        Inscription inscription = Inscrire(aicha, new DateOnly(2027, 5, 3));
        Payer(inscription, 50_000m, new DateOnly(2027, 5, 3));
        Paiement second = Payer(inscription, 30_000m, new DateOnly(2027, 5, 10), ModePaiement.OrangeMoney);

        PageEncaissementsDto page = (await Lister().ExecuterAsync(new ListerEncaissementsRequete(Akwa))).Valeur!;

        // Le plus récent d'abord.
        Assert.Equal([30_000m, 50_000m], page.Lignes.Select(l => l.Montant));
        Assert.Equal([55_000m, 85_000m], page.Lignes.Select(l => l.SoldeApres));
        LigneEncaissementDto ligne = page.Lignes[0];
        Assert.Equal(second.Id, ligne.PaiementId);
        Assert.Equal(inscription.Id, ligne.InscriptionId);
        Assert.Equal(aicha.Id, ligne.ApprenantId);
        Assert.Equal(("Mbarga", "Aïcha"), (ligne.Nom, ligne.Prenom));
        Assert.Equal((Anglais, Niveau.B1), (ligne.LangueId, ligne.Niveau));
        Assert.Equal(ModePaiement.OrangeMoney, ligne.Mode);
        Assert.Equal(ObtenirRecu.FormaterNumero(second.NumeroRecu), ligne.NumeroRecu);
        Assert.Equal(80_000m, page.MontantTotal);
    }

    [Fact]
    public async Task Une_vente_de_document_est_un_encaissement_sans_solde_et_une_vente_annulee_disparait()
    {
        Apprenant aicha = Apprenant("Mbarga", "Aïcha", Akwa);
        Inscription inscription = Inscrire(aicha, new DateOnly(2027, 5, 3));
        Payer(inscription, 50_000m, new DateOnly(2027, 5, 3));
        VenteDocument manuel = inscription.VendreDocument(
            Guid.NewGuid(), "Headway B1", Montant.Creer(12_000m), 2, ModePaiement.Especes, null, new DateOnly(2027, 5, 4));
        VenteDocument annulee = inscription.VendreDocument(
            Guid.NewGuid(), "Cahier", Montant.Creer(2_000m), 1, ModePaiement.Especes, null, new DateOnly(2027, 5, 4));
        inscription.AnnulerVente(annulee.Id, "Erreur");

        PageEncaissementsDto page = (await Lister().ExecuterAsync(new ListerEncaissementsRequete(Akwa))).Valeur!;

        Assert.Equal(2, page.TotalFiltre);
        LigneEncaissementDto vente = page.Lignes[0];
        Assert.Equal((manuel.Id, 24_000m, "Headway B1", (int?)2, (decimal?)null),
            (vente.PaiementId, vente.Montant, vente.Document, vente.Quantite, vente.SoldeApres));
        Assert.Null(page.Lignes[1].Document);
        Assert.Equal(85_000m, page.Lignes[1].SoldeApres); // la vente ne touche pas au solde des cours
        Assert.Equal(74_000m, page.MontantTotal);
    }

    [Fact]
    public async Task Un_paiement_annule_n_apparait_pas_et_ne_compte_pas_dans_le_solde()
    {
        Apprenant aicha = Apprenant("Mbarga", "Aïcha", Akwa);
        Inscription inscription = Inscrire(aicha, new DateOnly(2027, 5, 3));
        Paiement errone = Payer(inscription, 100_000m, new DateOnly(2027, 5, 3));
        inscription.AnnulerPaiement(errone.Id, "Montant mal saisi");
        Payer(inscription, 10_000m, new DateOnly(2027, 5, 4));

        PageEncaissementsDto page = (await Lister().ExecuterAsync(new ListerEncaissementsRequete(Akwa))).Valeur!;

        LigneEncaissementDto ligne = Assert.Single(page.Lignes);
        Assert.Equal(125_000m, ligne.SoldeApres);
    }

    [Fact]
    public async Task On_filtre_par_periode_par_langue_et_par_niveau()
    {
        Apprenant aicha = Apprenant("Mbarga", "Aïcha", Akwa);
        Inscription anglaisB1 = Inscrire(aicha, new DateOnly(2027, 4, 1));
        Payer(anglaisB1, 10_000m, new DateOnly(2027, 4, 30));
        Payer(anglaisB1, 20_000m, new DateOnly(2027, 5, 1));
        Inscription allemandA1 = Inscrire(aicha, new DateOnly(2027, 5, 2), Allemand, Niveau.A1);
        Payer(allemandA1, 40_000m, new DateOnly(2027, 5, 2));

        ListerEncaissements lister = Lister();
        PageEncaissementsDto mai = (await lister.ExecuterAsync(
            new ListerEncaissementsRequete(Akwa, Du: new DateOnly(2027, 5, 1), Au: new DateOnly(2027, 5, 31)))).Valeur!;
        PageEncaissementsDto allemand = (await lister.ExecuterAsync(new ListerEncaissementsRequete(Akwa, LangueId: Allemand))).Valeur!;
        PageEncaissementsDto anglaisA1 = (await lister.ExecuterAsync(
            new ListerEncaissementsRequete(Akwa, LangueId: Anglais, Niveau: Niveau.A1))).Valeur!;

        Assert.Equal([40_000m, 20_000m], mai.Lignes.Select(l => l.Montant));
        Assert.Equal(60_000m, mai.MontantTotal);
        Assert.Equal([40_000m], allemand.Lignes.Select(l => l.Montant));
        Assert.Empty(anglaisA1.Lignes);
    }

    [Fact]
    public async Task Une_periode_a_l_envers_est_refusee()
    {
        Resultat<PageEncaissementsDto> resultat = await Lister().ExecuterAsync(
            new ListerEncaissementsRequete(Akwa, Du: new DateOnly(2027, 5, 31), Au: new DateOnly(2027, 5, 1)));

        Assert.Equal("saisie-invalide", resultat.Erreur!.Code);
    }

    [Theory]
    [InlineData("aicha")]
    [InlineData("MBARGA aï")]
    [InlineData("677 98")]
    public async Task On_retrouve_un_encaissement_par_le_nom_sans_accent_ou_par_le_telephone(string texte)
    {
        Inscription aicha = Inscrire(Apprenant("Mbarga", "Aïcha", Akwa, "677 98 76 54"), new DateOnly(2027, 5, 3));
        Payer(aicha, 10_000m, new DateOnly(2027, 5, 3));
        Inscription paul = Inscrire(Apprenant("Eto", "Paul", Akwa, "699 00 11 22"), new DateOnly(2027, 5, 3));
        Payer(paul, 10_000m, new DateOnly(2027, 5, 3));

        PageEncaissementsDto page = (await Lister().ExecuterAsync(new ListerEncaissementsRequete(Akwa, Texte: texte))).Valeur!;

        Assert.Equal(["Mbarga"], page.Lignes.Select(l => l.Nom));
    }

    [Fact]
    public async Task La_liste_se_lit_page_par_page_par_15_25_ou_50()
    {
        Inscription inscription = Inscrire(Apprenant("Mbarga", "Aïcha", Akwa), new DateOnly(2027, 5, 1));
        for (int jour = 1; jour <= 20; jour++)
        {
            Payer(inscription, 1_000m, new DateOnly(2027, 5, jour));
        }

        ListerEncaissements lister = Lister();
        PageEncaissementsDto deuxieme = (await lister.ExecuterAsync(new ListerEncaissementsRequete(Akwa, Page: 2))).Valeur!;
        PageEncaissementsDto tailleInconnue = (await lister.ExecuterAsync(new ListerEncaissementsRequete(Akwa, Taille: 40))).Valeur!;

        Assert.Equal((2, 15, 20, 2), (deuxieme.Page, deuxieme.Taille, deuxieme.TotalFiltre, deuxieme.NombreDePages));
        Assert.Equal(5, deuxieme.Lignes.Count);
        Assert.Equal(15, tailleInconnue.Taille);
        Assert.Equal(20_000m, deuxieme.MontantTotal);
    }

    [Fact]
    public async Task Les_paiements_d_un_apprenant_se_listent_pour_sa_fiche()
    {
        Apprenant aicha = Apprenant("Mbarga", "Aïcha", Akwa);
        Payer(Inscrire(aicha, new DateOnly(2027, 5, 3)), 10_000m, new DateOnly(2027, 5, 3));
        Payer(Inscrire(aicha, new DateOnly(2027, 5, 4), Allemand), 20_000m, new DateOnly(2027, 5, 4));
        Payer(Inscrire(Apprenant("Eto", "Paul", Akwa), new DateOnly(2027, 5, 3)), 99_000m, new DateOnly(2027, 5, 3));

        PageEncaissementsDto page = (await Lister().ExecuterAsync(new ListerEncaissementsRequete(null, ApprenantId: aicha.Id))).Valeur!;

        Assert.Equal([20_000m, 10_000m], page.Lignes.Select(l => l.Montant));
    }

    [Fact]
    public async Task Une_secretaire_ne_voit_que_les_encaissements_de_son_site()
    {
        Payer(Inscrire(Apprenant("Mbarga", "Aïcha", Akwa), new DateOnly(2027, 5, 3)), 10_000m, new DateOnly(2027, 5, 3));
        Payer(Inscrire(Apprenant("Eto", "Paul", Bastos), new DateOnly(2027, 5, 3)), 20_000m, new DateOnly(2027, 5, 3));

        PageEncaissementsDto page = (await Lister(siteImpose: Akwa).ExecuterAsync(new ListerEncaissementsRequete(Bastos))).Valeur!;

        Assert.Equal(["Mbarga"], page.Lignes.Select(l => l.Nom));
    }

    // ---------- L'assistant « Faire un encaissement » ----------

    [Fact]
    public async Task L_assistant_liste_les_apprenants_de_la_langue_et_du_niveau_qui_doivent_encore_payer()
    {
        Apprenant aicha = Apprenant("Mbarga", "Aïcha", Akwa);
        Inscription aichaB1 = Inscrire(aicha, new DateOnly(2027, 5, 3));
        Payer(aichaB1, 50_000m, new DateOnly(2027, 5, 3));
        Apprenant boris = Apprenant("Abena", "Boris", Akwa);
        Inscrire(boris, new DateOnly(2027, 3, 1));                                   // niveau fini le 29 mars : en retard
        Inscription soldee = Inscrire(Apprenant("Ngo", "Lydie", Akwa), new DateOnly(2027, 5, 3));
        Payer(soldee, 135_000m, new DateOnly(2027, 5, 3));                         // soldée : absente
        Inscrire(Apprenant("Eto", "Paul", Akwa), new DateOnly(2027, 5, 3), Allemand); // autre langue : absente
        Inscrire(Apprenant("Fon", "Marc", Akwa), new DateOnly(2027, 5, 3), niveau: Niveau.A2); // autre niveau : absent
        Inscrire(Apprenant("Kom", "Rita", Bastos), new DateOnly(2027, 5, 3));         // autre site : absente

        IReadOnlyList<ApprenantAEncaisserDto> liste = (await AEncaisser().ExecuterAsync(
            new ListerAEncaisserRequete(Akwa, Anglais, Niveau.B1))).Valeur!;

        // Par ordre alphabétique : on cherche un nom.
        Assert.Equal(["Abena", "Mbarga"], liste.Select(a => a.Nom));
        ApprenantAEncaisserDto ligneAicha = liste[1];
        Assert.Equal((aichaB1.Id, aicha.Id), (ligneAicha.InscriptionId, ligneAicha.ApprenantId));
        Assert.Equal((135_000m, 50_000m, 85_000m), (ligneAicha.TotalDu, ligneAicha.TotalPaye, ligneAicha.ResteAPayer));
        Assert.Equal(new DateOnly(2027, 5, 31), ligneAicha.DateFinNiveau);
        Assert.False(ligneAicha.EnRetard);
        Assert.True(liste[0].EnRetard);
    }

    [Fact]
    public async Task L_assistant_d_une_secretaire_reste_sur_son_site()
    {
        Inscrire(Apprenant("Mbarga", "Aïcha", Akwa), new DateOnly(2027, 5, 3));
        Inscrire(Apprenant("Kom", "Rita", Bastos), new DateOnly(2027, 5, 3));

        IReadOnlyList<ApprenantAEncaisserDto> liste = (await AEncaisser(siteImpose: Bastos).ExecuterAsync(
            new ListerAEncaisserRequete(Akwa, Anglais, Niveau.B1))).Valeur!;

        Assert.Equal(["Kom"], liste.Select(a => a.Nom));
    }
}
