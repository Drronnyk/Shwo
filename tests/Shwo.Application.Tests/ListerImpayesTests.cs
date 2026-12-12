using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Impayes;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>
/// La liste des impayés d'un site, pour relancer les apprenants : des frais non soldés 7 jours après le début,
/// ou un solde du niveau encore dû le lendemain de la fin du niveau.
/// </summary>
public class ListerImpayesTests
{
    private static readonly Guid Akwa = Guid.NewGuid();
    private static readonly Guid Bonamoussadi = Guid.NewGuid();

    private readonly FauxApprenantDepot _apprenants = new();
    private readonly FauxInscriptionDepot _inscriptions = new();

    // Le 20 mai 2027 à 10 h, heure de Douala.
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 5, 20, 9, 0, 0, TimeSpan.Zero));

    // Niveau à 25 000 en 4 semaines, frais d'inscription 10 000.
    private readonly Tarif _anglaisB1 = Tarif.Creer(Guid.NewGuid(), Guid.NewGuid(), Niveau.B1, Montant.Creer(25_000m));

    private ListerImpayes Lister(Guid? siteImpose = null) => new(_apprenants, _inscriptions, _horloge, new FauxPerimetre(siteImpose));

    private Inscription Inscrire(string nom, Guid siteId, DateOnly debut, decimal paye = 0m)
    {
        Apprenant apprenant = Apprenant.Creer(
            nom, "Aïcha", Telephone.Creer($"677 {Random.Shared.Next(100_000, 999_999)}"), null, LangueInterface.Francais, siteId);
        _apprenants.Ajouter(apprenant);

        Inscription inscription = Inscription.Creer(apprenant.Id, siteId, _anglaisB1, Montant.Creer(10_000m), debut, 4);
        if (paye > 0)
        {
            inscription.EnregistrerPaiement(Montant.Creer(paye), ModePaiement.Especes, null, debut);
        }

        _inscriptions.Ajouter(inscription);
        return inscription;
    }

    [Fact]
    public async Task Un_dossier_en_retard_apparait_avec_le_montant_et_l_anciennete_du_retard()
    {
        // Début le 20 mars, niveau fini le 17 avril, 5 000 payés : il reste 5 000 de frais (dus le 20 mars)
        // et le niveau entier (25 000), tous deux en retard le 20 mai.
        Inscription inscription = Inscrire("Mbarga", Akwa, new DateOnly(2027, 3, 20), paye: 5_000m);

        ListeImpayesDto liste = await Lister().ExecuterAsync(new ListerImpayesRequete(Akwa));

        ImpayeDto ligne = Assert.Single(liste.Dossiers);
        Assert.Equal(inscription.Id, ligne.InscriptionId);
        Assert.Equal("Mbarga", ligne.Nom);
        Assert.Equal("Aïcha", ligne.Prenom);
        Assert.StartsWith("+237677", ligne.Telephone);
        Assert.Equal(2, ligne.EcheancesEnRetard);
        Assert.Equal(30_000m, ligne.MontantEnRetard);
        Assert.Equal(new DateOnly(2027, 3, 20), ligne.PlusAncienneEcheance);
        Assert.Equal(61, ligne.JoursDeRetard);
        Assert.Equal([TypeEcheance.FraisInscription, TypeEcheance.PrixNiveau], ligne.TypesEnRetard);
        Assert.Equal(new DateOnly(2027, 4, 17), ligne.DateFinNiveau);
        Assert.Equal(30_000m, ligne.ResteAPayer);
        Assert.Equal(30_000m, liste.MontantTotal);
        Assert.Equal(new DateOnly(2027, 5, 20), liste.Date);
    }

    [Fact]
    public async Task Le_solde_du_niveau_est_en_retard_des_le_lendemain_de_la_fin_du_niveau()
    {
        // Début le 22 avril, frais payés, niveau fini le 20 mai : rien à réclamer le 20 mai, le solde le 21.
        Inscription inscription = Inscrire("Ngo", Akwa, new DateOnly(2027, 4, 22), paye: 15_000m);
        Assert.Empty((await Lister().ExecuterAsync(new ListerImpayesRequete(Akwa))).Dossiers);

        _horloge.Advance(TimeSpan.FromDays(1));
        ImpayeDto ligne = Assert.Single((await Lister().ExecuterAsync(new ListerImpayesRequete(Akwa))).Dossiers);

        Assert.Equal(inscription.Id, ligne.InscriptionId);
        Assert.Equal([TypeEcheance.PrixNiveau], ligne.TypesEnRetard);
        Assert.Equal(20_000m, ligne.MontantEnRetard);
        Assert.Equal(new DateOnly(2027, 5, 20), ligne.PlusAncienneEcheance);
        Assert.Equal(1, ligne.JoursDeRetard);
    }

    [Fact]
    public async Task Un_dossier_a_jour_ou_dans_son_delai_de_grace_n_apparait_pas()
    {
        Inscrire("AJour", Akwa, new DateOnly(2027, 4, 20), paye: 60_000m);
        Inscrire("Nouveau", Akwa, new DateOnly(2027, 5, 15));

        ListeImpayesDto liste = await Lister().ExecuterAsync(new ListerImpayesRequete(Akwa));

        Assert.Empty(liste.Dossiers);
        Assert.Equal(0m, liste.MontantTotal);
    }

    [Fact]
    public async Task Une_inscription_terminee_avec_des_dettes_reste_dans_la_liste()
    {
        Inscription terminee = Inscrire("Eto", Akwa, new DateOnly(2027, 3, 20));
        terminee.Terminer(new DateOnly(2027, 3, 31));

        ListeImpayesDto liste = await Lister().ExecuterAsync(new ListerImpayesRequete(Akwa));

        ImpayeDto ligne = Assert.Single(liste.Dossiers);
        Assert.Equal(StatutInscription.Terminee, ligne.Statut);
        Assert.Equal(35_000m, ligne.MontantEnRetard);
    }

    [Fact]
    public async Task Les_dossiers_sont_tries_du_plus_ancien_retard_au_plus_recent()
    {
        Inscrire("Recent", Akwa, new DateOnly(2027, 4, 1));
        Inscrire("Ancien", Akwa, new DateOnly(2027, 2, 1));

        ListeImpayesDto liste = await Lister().ExecuterAsync(new ListerImpayesRequete(Akwa));

        Assert.Equal(["Ancien", "Recent"], liste.Dossiers.Select(d => d.Nom));
    }

    [Fact]
    public async Task Le_directeur_voit_un_site_choisi_ou_tous_les_sites()
    {
        Inscrire("Akwa", Akwa, new DateOnly(2027, 3, 20));
        Inscrire("Bonamoussadi", Bonamoussadi, new DateOnly(2027, 3, 20));

        ListeImpayesDto unSite = await Lister().ExecuterAsync(new ListerImpayesRequete(Bonamoussadi));
        ListeImpayesDto tous = await Lister().ExecuterAsync(new ListerImpayesRequete(null));

        Assert.Equal("Bonamoussadi", Assert.Single(unSite.Dossiers).Nom);
        Assert.Equal(2, tous.Dossiers.Count);
    }

    [Fact]
    public async Task Une_secretaire_ne_voit_que_son_site_meme_si_elle_en_demande_un_autre()
    {
        Inscrire("Akwa", Akwa, new DateOnly(2027, 3, 20));
        Inscrire("Bonamoussadi", Bonamoussadi, new DateOnly(2027, 3, 20));

        ListeImpayesDto liste = await Lister(siteImpose: Akwa).ExecuterAsync(new ListerImpayesRequete(Bonamoussadi));

        ImpayeDto ligne = Assert.Single(liste.Dossiers);
        Assert.Equal("Akwa", ligne.Nom);
        Assert.Equal(Akwa, ligne.SiteId);
    }
}
