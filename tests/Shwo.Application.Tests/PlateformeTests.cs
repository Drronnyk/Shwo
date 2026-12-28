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
    private readonly FauxMembrePersonnelDepot _membres = new();
    private readonly FauxServiceIdentite _identite = new();
    private readonly FausseUniciteEmail _unicite = new();
    private readonly FausseUniteDeTravail _uniteDeTravail = new();
    private readonly FakeTimeProvider _horloge = new(Maintenant);

    private readonly Centre _bingDeutsch = Centre.Creer("BingDeutsch", Maintenant.AddYears(-1));

    private readonly FauxForfaitDepot _forfaits = new();
    private readonly Forfait _essentiel = Forfait.Creer(
        new ReglagesForfait("Essentiel", "Pour démarrer", null, null, new LimitesForfait(100, 5, 1, null, 0), "Support"), 1);

    private readonly FauxEnvoyeurEmail _envoyeur = new();

    public PlateformeTests()
    {
        _plateforme.Centres.Add(_bingDeutsch);
        _forfaits.Ajouter(_essentiel);
        _plateforme.Forfaits = _forfaits;
        _identite.Maintenant = Maintenant;
    }

    private InviterDirecteur Inviter() => new(_plateforme, _identite, _unicite, _envoyeur, new FauxLiensFront(), _horloge);

    private CreerCentre Creer() => new(_plateforme, _forfaits, _identite, _unicite, _uniteDeTravail, Inviter(), _horloge);

    private string JetonEnvoye() => _envoyeur.Envoyes[^1].Texte.Split("jeton=")[1].Split('\n')[0].Trim();

    private CreerCentreCommande Commande(
        string nom = "Goethe Douala", string email = "directrice@goethe.cm") =>
        new(nom, email, new SaisieAbonnement(_essentiel.Id, new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 31)));

    /// <summary>L'administrateur est directeur de BingDeutsch : c'est son centre courant.</summary>
    private ChangerEtatCentre Etat() => new(_plateforme, _uniteDeTravail, new FauxCentreCourant(_bingDeutsch.Id), new SignalAcces(_horloge), _horloge);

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
        Assert.Equal((cree.CentreId, string.Empty), (directeur.CentreId, directeur.MotDePasse));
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
    public async Task Un_compte_refuse_annule_toute_la_creation_et_aucun_email_ne_part()
    {
        _identite.RefuserLaCreation = true;

        Resultat<CentreCree> resultat = await Creer().ExecuterAsync(Commande());

        Assert.Equal("saisie-invalide", resultat.Erreur!.Code);
        Assert.Equal(1, _uniteDeTravail.TransactionsAnnulees);
        Assert.Empty(_envoyeur.Envoyes);
    }

    // ---------- L'invitation du directeur ----------

    [Fact]
    public async Task Le_directeur_recoit_un_lien_donne_son_nom_et_choisit_son_mot_de_passe()
    {
        CentreCree cree = (await Creer().ExecuterAsync(Commande())).Valeur!;

        Assert.True(cree.EmailEnvoye);
        MessageEmail message = Assert.Single(_envoyeur.Envoyes);
        Assert.Equal("directrice@goethe.cm", message.Destinataire);
        Assert.Contains("Goethe Douala", message.Objet);
        Assert.True((await new VerifierInvitation(_identite, _membres).ExecuterAsync(JetonEnvoye())).Valeur!.PremierDirecteur);

        Resultat<bool> resultat = await new AccepterInvitation(_identite, _membres, _uniteDeTravail).ExecuterAsync(
            new(JetonEnvoye(), "Bienvenue2027!", "Bienvenue2027!", " Awa  Marie ", "Ndongo "));

        Assert.True(resultat.EstSucces, resultat.Erreur?.Message);
        UtilisateurConnecte directrice = (await _identite.VerifierAsync("directrice@goethe.cm", "Bienvenue2027!", default))!.Utilisateur;
        Assert.Equal(("Awa Marie", "Awa Marie Ndongo"), (directrice.Prenom, directrice.Nom));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData("Un nom beaucoup trop long pour être celui de quelqu'un, qui dépasse les quatre-vingts caractères permis")]
    public async Task Sans_nom_valable_le_compte_ne_s_active_pas(string? nom)
    {
        await Creer().ExecuterAsync(Commande());

        Resultat<bool> resultat = await new AccepterInvitation(_identite, _membres, _uniteDeTravail).ExecuterAsync(
            new(JetonEnvoye(), "Bienvenue2027!", "Bienvenue2027!", "Awa", nom));

        Assert.Equal("saisie-invalide", resultat.Erreur!.Code);
        Assert.Equal(string.Empty, Assert.Single(_identite.Comptes).MotDePasse);
    }

    [Fact]
    public async Task Si_l_email_ne_part_pas_le_centre_existe_et_l_invitation_se_renvoie()
    {
        _envoyeur.EnPanne = true;
        CentreCree cree = (await Creer().ExecuterAsync(Commande())).Valeur!;
        Assert.False(cree.EmailEnvoye);

        _envoyeur.EnPanne = false;
        Resultat<InvitationRenvoyee> renvoi = await Inviter().RenvoyerAsync(cree.CentreId, "directrice@goethe.cm");

        Assert.True(renvoi.Valeur!.EmailEnvoye);
        Assert.Single(_envoyeur.Envoyes);
    }

    [Fact]
    public async Task Renvoyer_corrige_l_adresse_et_eteint_l_ancien_lien()
    {
        CentreCree cree = (await Creer().ExecuterAsync(Commande(email: "directrise@goethe.cm"))).Valeur!;
        string ancien = JetonEnvoye();

        await Inviter().RenvoyerAsync(cree.CentreId, " Directrice@goethe.cm ");

        Assert.Equal("directrice@goethe.cm", _envoyeur.Envoyes[^1].Destinataire);
        Assert.Equal("directrice@goethe.cm", Assert.Single(_identite.Comptes).Email);
        Assert.False((await new VerifierInvitation(_identite, _membres).ExecuterAsync(ancien)).EstSucces);
        Assert.True((await new VerifierInvitation(_identite, _membres).ExecuterAsync(JetonEnvoye())).EstSucces);
    }

    [Fact]
    public async Task On_ne_renvoie_rien_a_un_compte_active_a_une_adresse_prise_ou_dans_un_centre_bloque()
    {
        CentreCree cree = (await Creer().ExecuterAsync(Commande())).Valeur!;
        _unicite.Ajouter("prise@goethe.cm", new UsageEmail(NatureUsageEmail.Compte, Guid.NewGuid(), _bingDeutsch.Id));

        Assert.Equal("introuvable", await RenvoyerAsync(Guid.NewGuid(), "directrice@goethe.cm"));
        Assert.Equal("saisie-invalide", await RenvoyerAsync(cree.CentreId, "pas-une-adresse"));
        Assert.Equal("conflit", await RenvoyerAsync(cree.CentreId, "prise@goethe.cm"));
        await Etat().SuspendreAsync(cree.CentreId);
        Assert.Equal("conflit", await RenvoyerAsync(cree.CentreId, "directrice@goethe.cm"));
        await Etat().ReactiverAsync(cree.CentreId);
        _identite.Comptes[0].MotDePasse = "Bienvenue2027!";
        Assert.Equal("conflit", await RenvoyerAsync(cree.CentreId, "directrice@goethe.cm"));
        Assert.Single(_envoyeur.Envoyes);

        async Task<string> RenvoyerAsync(Guid centre, string email) => (await Inviter().RenvoyerAsync(centre, email)).Erreur!.Code;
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
