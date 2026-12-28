using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Plateforme;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Centres;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Plateforme;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>Les factures d'abonnement : émises sept jours avant l'échéance, réglées par l'administrateur, lues par le directeur.</summary>
public class FacturesTests
{
    private static readonly DateOnly Aujourdhui = new(2027, 1, 24);

    private readonly FauxPlateformeDepot _plateforme = new();
    private readonly FauxForfaitDepot _forfaits = new();
    private readonly FauxFactureDepot _factures;
    private readonly FausseUniteDeTravail _uniteDeTravail = new();
    private readonly FauxEnvoyeurEmail _emails = new();
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 1, 24, 9, 0, 0, TimeSpan.Zero));
    private readonly Forfait _croissance = Forfait("Croissance", 35_000, 1);
    private readonly Forfait _reseau = Forfait("Réseau", 75_000, 2);
    private readonly Centre _goethe = Centre.Creer("Goethe Douala", DateTimeOffset.UnixEpoch);

    public FacturesTests()
    {
        _forfaits.Ajouter(_croissance);
        _forfaits.Ajouter(_reseau);
        _plateforme.Forfaits = _forfaits;
        _plateforme.Centres.Add(_goethe);
        _plateforme.EmailsDirecteurs[_goethe.Id] = ["awa@goethe.cm"];
        _factures = new FauxFactureDepot(_plateforme);
    }

    private static Forfait Forfait(string nom, decimal? prix, int ordre) => Domain.Plateforme.Forfait.Creer(
        new ReglagesForfait(
            nom, "Pour grandir", prix is null ? null : Montant.Creer(prix.Value), null, new LimitesForfait(300, 15, 2, null, 0), "Support"),
        ordre);

    private void Abonner(DateOnly fin, Forfait? forfait = null) =>
        _goethe.Abonner(Abonnement.Creer((forfait ?? _croissance).Id, new DateOnly(2027, 1, 1), fin));

    private EmettreFactures Emettre() => new(_plateforme, _forfaits, _factures, _uniteDeTravail, _horloge);

    private ReglerFacture Regler() => new(_factures, _plateforme, _uniteDeTravail, new SignalAcces(_horloge), _horloge);

    // ---------- Émission ----------

    [Fact]
    public async Task La_facture_nait_sept_jours_avant_l_echeance_et_une_seule_fois()
    {
        Abonner(Aujourdhui.AddDays(8));
        Assert.Equal(0, await Emettre().ExecuterAsync());

        _horloge.Advance(TimeSpan.FromDays(1));
        Assert.Equal(1, await Emettre().ExecuterAsync());
        Assert.Equal(0, await Emettre().ExecuterAsync());

        Facture facture = Assert.Single(_factures.Factures);
        Assert.Equal((1L, "Croissance", 35_000m, Aujourdhui.AddDays(8)), (facture.Numero, facture.Forfait, facture.Montant.Valeur, facture.Echeance));
    }

    [Fact]
    public async Task Une_facture_manquee_pendant_le_sommeil_de_l_api_nait_meme_apres_l_echeance()
    {
        Abonner(Aujourdhui.AddDays(-20));

        Assert.Equal(1, await Emettre().ExecuterAsync());
    }

    [Fact]
    public async Task Rien_n_est_facture_sans_abonnement_sans_prix_ou_a_un_centre_bloque_a_la_main()
    {
        Assert.Equal(0, await Emettre().ExecuterAsync());

        Forfait surDemande = Forfait("Sur demande", null, 3);
        _forfaits.Ajouter(surDemande);
        Abonner(Aujourdhui.AddDays(3), surDemande);
        Assert.Equal(0, await Emettre().ExecuterAsync());

        Abonner(Aujourdhui.AddDays(3));
        _goethe.Suspendre();
        Assert.Equal(0, await Emettre().ExecuterAsync());
    }

    [Fact]
    public async Task Changer_de_forfait_remplace_la_facture_a_payer_et_garde_son_numero()
    {
        Abonner(Aujourdhui.AddDays(5));
        await Emettre().ExecuterAsync();

        DefinirAbonnement definir = new(_plateforme, _forfaits, _factures, _uniteDeTravail, new SignalAcces(_horloge), _horloge);
        await definir.ExecuterAsync(_goethe.Id, new SaisieAbonnement(_reseau.Id, new DateOnly(2027, 1, 1), Aujourdhui.AddDays(5)));

        Assert.Equal([StatutFacture.Annulee, StatutFacture.APayer], _factures.Factures.Select(f => f.Statut));
        Assert.Equal((2L, 75_000m), (_factures.Factures[1].Numero, _factures.Factures[1].Montant.Valeur));

        // Prolonger soi-même le centre annule aussi la facture : plus rien n'est dû à cette échéance.
        await definir.ExecuterAsync(_goethe.Id, new SaisieAbonnement(_reseau.Id, new DateOnly(2027, 1, 1), Aujourdhui.AddDays(60)));
        Assert.All(_factures.Factures, f => Assert.Equal(StatutFacture.Annulee, f.Statut));
    }

    // ---------- Paiement ----------

    [Fact]
    public async Task Noter_le_paiement_debloque_le_centre_et_ouvre_le_mois_suivant()
    {
        Abonner(Aujourdhui);
        await Emettre().ExecuterAsync();
        Assert.Equal(EtatAbonnement.Termine, _goethe.Abonnement!.EtatLe(Aujourdhui));

        Resultat<IReadOnlyList<FactureDto>> resultat = await Regler().ExecuterAsync(
            _factures.Factures[0].Id, new ReglerFactureCommande(ModePaiement.OrangeMoney, "MP25"));

        FactureDto facture = Assert.Single(resultat.Valeur!);
        Assert.Equal((StatutFacture.Reglee, Aujourdhui, "Goethe Douala"), (facture.Statut, facture.RegleeLe, facture.Centre));
        Assert.Equal(EtatAbonnement.EnCours, _goethe.Abonnement!.EtatLe(Aujourdhui));
        Assert.Equal(Aujourdhui.AddMonths(1), _goethe.Abonnement.Fin);
    }

    [Fact]
    public async Task Une_facture_inconnue_est_introuvable() =>
        Assert.Equal(
            "introuvable",
            (await Regler().ExecuterAsync(Guid.NewGuid(), new ReglerFactureCommande(ModePaiement.Especes, null))).Erreur!.Code);

    // ---------- Lecture ----------

    [Fact]
    public async Task Un_directeur_ne_lit_que_les_factures_de_son_centre()
    {
        Abonner(Aujourdhui);
        await Emettre().ExecuterAsync();
        Guid id = _factures.Factures[0].Id;
        FauxGenerateurFacture generateur = new();

        ListerFactures Lister(Guid centre) => new(_factures, new FauxCentreCourant(centre));
        ImprimerFacture Imprimer(Guid centre) => new(_factures, _plateforme, new FauxCentreCourant(centre), generateur);

        Assert.Single(await Lister(_goethe.Id).DeMonCentreAsync());
        Assert.Empty(await Lister(Guid.NewGuid()).DeMonCentreAsync());
        Assert.Equal("introuvable", (await Imprimer(Guid.NewGuid()).DeMonCentreAsync(id)).Erreur!.Code);
        Assert.Equal("FAC-000001.pdf", (await Imprimer(_goethe.Id).DeMonCentreAsync(id)).Valeur!.Nom);
        Assert.Equal(("Shwo", "Goethe Douala"), (generateur.Derniere!.Emetteur.Nom, generateur.Derniere.Client.Nom));
    }

    [Fact]
    public async Task Le_rappel_donne_la_facture_et_la_facon_de_la_payer()
    {
        await new ReglerEmetteur(_factures, _uniteDeTravail).ExecuterAsync(
            new CoordonneesEmetteur("Shwo", null, null, null, null, null, "Orange Money au 6 99 00 00 00"));
        Abonner(Aujourdhui.AddDays(7));
        await Emettre().ExecuterAsync();

        await new RappelerAbonnements(_plateforme, _forfaits, _factures, _emails, _uniteDeTravail, _horloge).ExecuterAsync();

        string texte = Assert.Single(_emails.Envoyes).Texte;
        Assert.Contains("FAC-000001", texte);
        Assert.Contains("35\u00a0000\u00a0FCFA", texte);
        Assert.Contains("Orange Money au 6 99 00 00 00", texte);
    }
}
