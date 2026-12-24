using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Plateforme;
using Shwo.Application.Securite;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Centres;
using Shwo.Domain.Plateforme;

namespace Shwo.Application.Tests;

/// <summary>
/// L'administrateur de la plateforme : il voit la liste des centres, en ouvre un avec son premier directeur,
/// les suspend et les réactive. Il ne voit pas leurs données.
/// </summary>
public class PlateformeTests
{
    private static readonly DateTimeOffset Maintenant = new(2026, 12, 16, 9, 0, 0, TimeSpan.Zero);

    private readonly FauxPlateformeDepot _plateforme = new();
    private readonly FauxServiceIdentite _identite = new();
    private readonly FausseUniciteEmail _unicite = new();
    private readonly FausseUniteDeTravail _uniteDeTravail = new();
    private readonly FakeTimeProvider _horloge = new(Maintenant);

    private readonly Centre _bingDeutsch = Centre.Creer("BingDeutsch", Maintenant.AddYears(-1));

    private readonly FauxForfaitDepot _forfaits = new();
    private readonly Forfait _essentiel = Forfait.Creer(
        new ReglagesForfait("Essentiel", "Pour démarrer", null, null, new LimitesForfait(100, 5, 1, null, 0), "Support"), 1);

    public PlateformeTests()
    {
        _plateforme.Centres.Add(_bingDeutsch);
        _forfaits.Ajouter(_essentiel);
    }

    private CreerCentre Creer() => new(_plateforme, _forfaits, _identite, _unicite, _uniteDeTravail, _horloge);

    private CreerCentreCommande Commande(
        string nom = "Goethe Douala", string email = "directrice@goethe.cm", string motDePasse = "Directrice2026") =>
        new(nom, email, motDePasse, new SaisieAbonnement(_essentiel.Id, new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 31)));

    /// <summary>L'administrateur est directeur de BingDeutsch : c'est son centre courant.</summary>
    private ChangerEtatCentre Etat() => new(_plateforme, _uniteDeTravail, new FauxCentreCourant(_bingDeutsch.Id), _horloge);

    // ---------- Liste ----------

    [Fact]
    public async Task La_liste_donne_chaque_centre_avec_son_etat_sa_date_et_ses_comptages()
    {
        Centre autre = Centre.Creer("Goethe Douala", Maintenant);
        autre.Suspendre();
        _plateforme.Centres.Add(autre);
        _plateforme.Comptages[_bingDeutsch.Id] = (3, 120);

        IReadOnlyList<CentrePlateformeDto> centres = await new ListerCentres(_plateforme, _horloge).ExecuterAsync();

        Assert.Equal(["BingDeutsch", "Goethe Douala"], centres.Select(c => c.Nom));
        Assert.Equal((true, 3, 120), (centres[0].Actif, centres[0].NombreSites, centres[0].NombreApprenants));
        Assert.Equal((false, Maintenant), (centres[1].Actif, centres[1].CreeLe));
    }

    // ---------- Création ----------

    [Fact]
    public async Task Creer_un_centre_cree_aussi_son_premier_directeur_dans_ce_centre_en_une_transaction()
    {
        Resultat<CentreCree> resultat = await Creer().ExecuterAsync(
            Commande("  Goethe Douala ", " directrice@goethe.cm "));

        CentreCree cree = resultat.Valeur!;
        Centre centre = Assert.Single(_plateforme.Centres, c => c.Id == cree.CentreId);
        Assert.Equal(("Goethe Douala", true, Maintenant), (centre.Nom, centre.Actif, centre.CreeLe));
        Assert.Equal(Abonnement.Creer(_essentiel.Id, new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 31)), centre.Abonnement);
        FauxServiceIdentite.Compte directeur = Assert.Single(_identite.Comptes);
        Assert.Equal((cree.DirecteurId, "directrice@goethe.cm", Roles.Directeur), (directeur.Id, directeur.Email, directeur.Role));
        Assert.Equal(cree.CentreId, directeur.CentreId);
        Assert.Equal((1, 0), (_uniteDeTravail.Transactions, _uniteDeTravail.TransactionsAnnulees));
    }

    [Fact]
    public async Task Une_adresse_deja_utilisee_sur_la_plateforme_empeche_la_creation()
    {
        _unicite.Ajouter("directrice@goethe.cm", new UsageEmail(NatureUsageEmail.Apprenant, Guid.NewGuid(), _bingDeutsch.Id));

        Resultat<CentreCree> resultat = await Creer().ExecuterAsync(
            Commande());

        Assert.Equal(("conflit", "Cette adresse e-mail est déjà utilisée."), (resultat.Erreur!.Code, resultat.Erreur.Message));
        Assert.Single(_plateforme.Centres);
        Assert.Empty(_identite.Comptes);
    }

    [Fact]
    public async Task Un_mot_de_passe_refuse_annule_toute_la_creation()
    {
        Resultat<CentreCree> resultat = await Creer().ExecuterAsync(Commande(motDePasse: "court"));

        Assert.Equal("saisie-invalide", resultat.Erreur!.Code);
        Assert.Equal(1, _uniteDeTravail.TransactionsAnnulees);
    }

    [Theory]
    [InlineData("", "directrice@goethe.cm")]
    [InlineData("Goethe Douala", "")]
    [InlineData("Goethe Douala", "pas-une-adresse")]
    public async Task Un_nom_ou_une_adresse_manquante_est_refuse_sans_rien_creer(string nom, string email)
    {
        Resultat<CentreCree> resultat = await Creer().ExecuterAsync(Commande(nom, email));

        Assert.Equal("saisie-invalide", resultat.Erreur!.Code);
        Assert.Single(_plateforme.Centres);
        Assert.Empty(_identite.Comptes);
    }

    [Fact]
    public async Task Un_centre_ne_s_ouvre_pas_sans_forfait()
    {
        CreerCentreCommande sansForfait = Commande() with { Abonnement = null };
        CreerCentreCommande inconnu = Commande() with
        {
            Abonnement = new SaisieAbonnement(Guid.NewGuid(), new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 31)),
        };

        Assert.Equal("saisie-invalide", (await Creer().ExecuterAsync(sansForfait)).Erreur!.Code);
        Assert.Equal("saisie-invalide", (await Creer().ExecuterAsync(inconnu)).Erreur!.Code);
        Assert.Single(_plateforme.Centres);
    }

    // ---------- Suspension ----------

    [Fact]
    public async Task Suspendre_puis_reactiver_un_centre()
    {
        Centre goethe = Centre.Creer("Goethe Douala", Maintenant);
        _plateforme.Centres.Add(goethe);

        CentrePlateformeDto suspendu = (await Etat().SuspendreAsync(goethe.Id)).Valeur!;
        Assert.False(suspendu.Actif);
        Assert.False(goethe.Actif);

        CentrePlateformeDto reactive = (await Etat().ReactiverAsync(goethe.Id)).Valeur!;
        Assert.True(reactive.Actif);
        Assert.Equal(2, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task L_administrateur_ne_peut_pas_suspendre_son_propre_centre()
    {
        Resultat<CentrePlateformeDto> resultat = await Etat().SuspendreAsync(_bingDeutsch.Id);

        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.Contains("votre propre centre", resultat.Erreur.Message);
        Assert.True(_bingDeutsch.Actif);
        Assert.Equal(0, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Un_centre_inconnu_est_introuvable()
    {
        Assert.Equal("introuvable", (await Etat().SuspendreAsync(Guid.NewGuid())).Erreur!.Code);
        Assert.Equal("introuvable", (await Etat().ReactiverAsync(Guid.NewGuid())).Erreur!.Code);
    }
}
