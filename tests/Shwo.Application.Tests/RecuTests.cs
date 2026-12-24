using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Common;
using Shwo.Application.Inscriptions;
using Shwo.Application.Recus;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Centres;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

public class RecuTests
{
    private readonly FauxInscriptionDepot _inscriptions = new();
    private readonly FauxApprenantDepot _apprenants = new();
    private readonly FauxSiteDepot _sites = new();
    private readonly FauxLangueDepot _langues = new();
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 3, 20, 9, 0, 0, TimeSpan.Zero));

    private readonly Inscription _inscription;
    private readonly Paiement _paiement;

    public RecuTests()
    {
        Site akwa = Site.Creer("Akwa", "Douala");
        Langue anglais = Langue.Creer("Anglais", "en");
        Apprenant aicha = Apprenant.Creer(
            "Mbarga", "Aïcha", Telephone.Creer("677123456"), null, LangueInterface.Francais, akwa.Id);
        Tarif tarif = Tarif.Creer(anglais.Id, Guid.NewGuid(), Niveau.B1, Montant.Creer(25_000m));

        _sites.Sites.Add(akwa);
        _langues.Langues.Add(anglais);
        _apprenants.Ajouter(aicha);

        _inscription = Inscription.Creer(aicha.Id, akwa.Id, tarif, Montant.Creer(10_000m), new DateOnly(2027, 3, 20), 4);
        _paiement = _inscription.EnregistrerPaiement(
            Montant.Creer(20_000m), ModePaiement.OrangeMoney, "OM-4521", new DateOnly(2027, 3, 20));
        _inscriptions.Ajouter(_inscription);
    }

    private readonly FauxCentreDepot _centres = new();
    private readonly Shwo.Domain.Centres.Centre _centre = Shwo.Domain.Centres.Centre.Creer("BingDeutsch", DateTimeOffset.UnixEpoch);

    private ObtenirRecu Obtenir()
    {
        if (!_centres.Centres.Contains(_centre))
        {
            _centres.Centres.Add(_centre);
        }

        return new(_inscriptions, _apprenants, _sites, _langues, FauxPerimetre.Tous, _centres, new FauxCentreCourant(_centre.Id));
    }

    private readonly FauxGenerateurRecu _generateur = new();

    private ImprimerRecu Imprimer() => new(Obtenir(), _centres, new FauxCentreCourant(_centre.Id), _generateur);

    [Fact]
    public async Task Le_recu_s_imprime_dans_le_style_du_centre_avec_ses_numeros_officiels()
    {
        _centre.ModifierInformations("BingDeutsch", "Rue Joss, Akwa", Telephone.Creer("699887766"), "contact@bingdeutsch.cm", "Frais non remboursables.");
        _centre.ModifierMentionsLegales("123/MINEFOP", "M0123");
        _centre.ChoisirStyleRecu(StyleRecu.Moderne);

        Resultat<FichierRecu> resultat = await Imprimer().ExecuterAsync(_inscription.Id, _paiement.Id, FormatRecu.Pdf);

        Assert.Equal(("REC-000000.pdf", "application/pdf"), (resultat.Valeur!.Nom, resultat.Valeur.TypeMime));
        Assert.Equal(StyleRecu.Moderne, _generateur.Style);
        RecuImprimable recu = _generateur.Recu!;
        Assert.Equal("6 99 88 77 66 · contact@bingdeutsch.cm", recu.EnTete.Contacts);
        Assert.Equal("Agrément n° 123/MINEFOP · Contribuable n° M0123", recu.EnTete.NumerosOfficiels);
        Assert.Equal("Frais non remboursables.", recu.EnTete.Mentions);
        Assert.Equal(
            ["Reçu de : Aïcha Mbarga, 6 77 12 34 56", "Pour : Cours d'anglais, niveau B1", "Règlement : Orange Money, référence OM-4521"],
            recu.Lignes.Select(l => $"{l.Libelle} : {l.Valeur}"));
        Assert.Equal("Reste à payer à ce jour : 15 000 FCFA", recu.Solde!.Replace('\u00a0', ' '));
        Assert.Null(recu.Annulation);
    }

    private VenteDocument VendreUnManuel(ModePaiement mode = ModePaiement.OrangeMoney, string? reference = "OM-4521") =>
        _inscription.VendreDocument(
            Guid.NewGuid(), "Headway B1", Montant.Creer(12_500m), 1, mode, reference, new DateOnly(2027, 3, 20), _paiement.Id);

    [Fact]
    public async Task Un_cours_et_un_livre_regles_ensemble_tiennent_sur_une_facture()
    {
        VenteDocument vente = VendreUnManuel();

        await Imprimer().ExecuterAsync(_inscription.Id, _paiement.Id, FormatRecu.Pdf);

        RecuImprimable facture = _generateur.Recu!;
        Assert.Equal(
            [new ArticleRecu("Frais de cours", "Cours d'anglais, niveau B1", 20_000m), new ArticleRecu("Livre", "Headway B1, 1 exemplaire", 12_500m)],
            facture.Articles);
        Assert.Equal(32_500m, facture.Montant);
        Assert.Equal(2, facture.Numeros.Count);
        Assert.Equal(("Aïcha Mbarga", "Orange Money", "OM-4521"), (facture.Apprenant, facture.Mode, facture.Reference));
        Assert.Equal("Reste à payer à ce jour : 15 000 FCFA", facture.Solde!.Replace('\u00a0', ' '));

        // Depuis la vente, on retrouve la même facture : l'argent n'est jamais justifié deux fois.
        FauxGenerateurRecu generateur = new();
        ObtenirRecuVente obtenir = new(_inscriptions, _apprenants, _sites, FauxPerimetre.Tous, _centres, new FauxCentreCourant(_centre.Id));
        await new ImprimerRecuVente(obtenir, new ImprimerRecu(Obtenir(), _centres, new FauxCentreCourant(_centre.Id), generateur),
            _centres, new FauxCentreCourant(_centre.Id), generateur).ExecuterAsync(_inscription.Id, vente.Id, FormatRecu.Pdf);

        Assert.Equal(facture.Articles, generateur.Recu!.Articles);
        Assert.Equal(_paiement.Id, (await obtenir.ExecuterAsync(_inscription.Id, vente.Id)).Valeur!.PaiementId);
    }

    [Fact]
    public async Task Un_livre_compris_figure_sur_la_premiere_facture_sans_changer_le_total()
    {
        _inscription.ComprendreLivre(Guid.NewGuid(), "Headway B1");
        Paiement second = _inscription.EnregistrerPaiement(Montant.Creer(5_000m), ModePaiement.Especes, null, new DateOnly(2027, 4, 2));

        await Imprimer().ExecuterAsync(_inscription.Id, _paiement.Id, FormatRecu.Pdf);

        RecuImprimable facture = _generateur.Recu!;
        ArticleRecu livre = facture.Articles[1];
        Assert.Equal(("Livre", "Headway B1, 1 exemplaire", "Compris"), (livre.Description, livre.Motif, livre.MontantAffiche));
        Assert.Equal(20_000m, facture.Montant);
        Assert.Contains("Headway B1, compris dans les frais", facture.Lignes[1].Valeur);

        await Imprimer().ExecuterAsync(_inscription.Id, second.Id, FormatRecu.Pdf);
        Assert.Single(_generateur.Recu!.Articles); // il n'est pas donné à chaque versement

        // Le premier paiement annulé, sa facture ne vaut plus : le livre passe sur la suivante.
        _inscription.AnnulerPaiement(_paiement.Id, "Erreur");
        Assert.Equal(["Headway B1"], (await Obtenir().ExecuterAsync(_inscription.Id, second.Id)).Valeur!.LivresCompris!);
    }

    [Fact]
    public async Task Un_livre_annule_quitte_la_facture_du_cours()
    {
        _inscription.AnnulerVente(VendreUnManuel().Id, "Manuel rendu");

        RecuDto recu = (await Obtenir().ExecuterAsync(_inscription.Id, _paiement.Id)).Valeur!;

        Assert.Empty(recu.Ventes!);
        Assert.Equal(20_000m, recu.Total);
    }

    [Fact]
    public async Task Un_recu_annule_le_dit_et_son_image_est_un_png()
    {
        _inscription.AnnulerPaiement(_paiement.Id, "Montant mal saisi");

        Resultat<FichierRecu> resultat = await Imprimer().ExecuterAsync(_inscription.Id, _paiement.Id, FormatRecu.Image);

        Assert.Equal("image/png", resultat.Valeur!.TypeMime);
        Assert.Equal("Paiement annulé : Montant mal saisi", _generateur.Recu!.Annulation);
    }

    [Fact]
    public async Task Un_recu_introuvable_ne_s_imprime_pas()
    {
        Resultat<FichierRecu> resultat = await Imprimer().ExecuterAsync(_inscription.Id, Guid.NewGuid(), FormatRecu.Pdf);

        Assert.Equal("introuvable", resultat.Erreur!.Code);
        Assert.Null(_generateur.Recu);
    }

    [Fact]
    public async Task L_apercu_montre_le_centre_avec_le_style_et_les_mentions_pas_encore_enregistres()
    {
        Obtenir();
        Resultat<FichierRecu> resultat = await new ApercuRecu(_centres, new FauxCentreCourant(_centre.Id), _generateur, _horloge)
            .ExecuterAsync(new ApercuRecuCommande(StyleRecu.Compact, " Nouvelle mention "));

        Assert.True(resultat.EstSucces);
        Assert.Equal((StyleRecu.Compact, "Nouvelle mention"), (_generateur.Style!.Value, _generateur.Recu!.EnTete.Mentions));
        Assert.Equal("BingDeutsch", _generateur.Recu.EnTete.Nom);
        Assert.Equal(StyleRecu.FactureA5, _centre.StyleRecu);
    }

    [Fact]
    public async Task Le_recu_porte_en_tete_le_nom_et_les_mentions_du_centre()
    {
        _centre.ModifierInformations("BingDeutsch", "Rue Joss, Akwa", null, "contact@bingdeutsch.cm", "Frais non remboursables.");

        RecuDto recu = (await Obtenir().ExecuterAsync(_inscription.Id, _paiement.Id)).Valeur!;

        Assert.Equal("BingDeutsch", recu.Centre!.Nom);
        Assert.Equal("Rue Joss, Akwa", recu.Centre.Adresse);
        Assert.Equal("Frais non remboursables.", recu.Centre.MentionsRecu);
        Assert.False(recu.Centre.ALogo);
    }

    [Fact]
    public async Task Le_recu_reprend_l_apprenant_le_site_la_formation_et_le_paiement()
    {
        Resultat<RecuDto> resultat = await Obtenir().ExecuterAsync(_inscription.Id, _paiement.Id);

        RecuDto recu = resultat.Valeur!;
        Assert.Equal("Aïcha Mbarga", recu.Apprenant);
        Assert.Equal("+237677123456", recu.Telephone);
        Assert.Equal("Akwa", recu.Site);
        Assert.Equal("Anglais", recu.Langue);
        Assert.Equal(Niveau.B1, recu.Niveau);
        Assert.Equal(20_000m, recu.Montant);
        Assert.Equal("OM-4521", recu.Reference);
        Assert.Equal(15_000m, recu.ResteAPayer);
    }

    [Fact]
    public async Task Le_numero_affiche_est_complete_par_des_zeros()
    {
        RecuDto recu = (await Obtenir().ExecuterAsync(_inscription.Id, _paiement.Id)).Valeur!;

        Assert.Equal("REC-000000", recu.Numero); // 0 : le faux dépôt ne passe pas par PostgreSQL
    }

    [Fact]
    public async Task Le_recu_d_un_paiement_annule_le_signale()
    {
        _inscription.AnnulerPaiement(_paiement.Id, "Transaction refusée");

        RecuDto recu = (await Obtenir().ExecuterAsync(_inscription.Id, _paiement.Id)).Valeur!;

        Assert.True(recu.EstAnnule);
        Assert.Equal("Transaction refusée", recu.MotifAnnulation);
    }

    [Fact]
    public async Task Un_recu_d_inscription_ou_de_paiement_inconnu_est_refuse()
    {
        Resultat<RecuDto> sansInscription = await Obtenir().ExecuterAsync(Guid.NewGuid(), _paiement.Id);
        Resultat<RecuDto> sansPaiement = await Obtenir().ExecuterAsync(_inscription.Id, Guid.NewGuid());

        Assert.Equal("introuvable", sansInscription.Erreur!.Code);
        Assert.Equal("introuvable", sansPaiement.Erreur!.Code);
    }
}
