using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Personnel;
using Shwo.Application.Securite;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Centres;
using Shwo.Domain.Personnel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>
/// L'onglet Compte de la fiche d'un membre : le directeur envoie une invitation, le membre choisit son mot de passe.
/// </summary>
public class InvitationPersonnelTests
{
    private static readonly DateTimeOffset Lundi = new(2027, 5, 17, 9, 0, 0, TimeSpan.Zero);

    private readonly FauxMembrePersonnelDepot _membres = new();
    private readonly FauxServiceIdentite _identite = new() { Maintenant = Lundi };
    private readonly FausseUniteDeTravail _uniteDeTravail = new();
    private readonly FauxCentreDepot _centres = new();
    private readonly FauxEnvoyeurEmail _envoyeur = new();
    private readonly FakeTimeProvider _horloge = new(Lundi);
    private readonly FausseUniciteEmail _unicite;
    private readonly Centre _centre = Centre.Creer("BingDeutsch", Lundi);
    private readonly Guid _akwa = Guid.NewGuid();

    public InvitationPersonnelTests()
    {
        _centres.Centres.Add(_centre);
        _identite.CentreCourant = _centre.Id;
        _unicite = new FausseUniciteEmail(_identite);
    }

    private InviterMembrePersonnel Inviter() => new(
        _membres, _identite, _uniteDeTravail, _unicite, new FauxCentreCourant(_centre.Id), _centres, _envoyeur,
        new FauxLiensFront(), FauxForfait.SansLimite(), _horloge);

    private ObtenirCompteMembre Obtenir() => new(_membres, _identite, _horloge);

    private VerifierInvitation Verifier() => new(_identite, _membres);

    private AccepterInvitation Accepter() => new(_identite, _membres, _uniteDeTravail);

    private MembrePersonnel Awa(string? email = "awa@shwo.cm", RolePersonnel role = RolePersonnel.Secretaire)
    {
        MembrePersonnel membre = MembrePersonnel.Creer(
            "Ndongo", "Awa", Telephone.Creer("677123456"), email, role,
            role == RolePersonnel.Directeur ? null : _akwa, role == RolePersonnel.Enseignant ? [Guid.NewGuid()] : [], Lundi);
        _membres.Ajouter(membre);
        return membre;
    }

    private string JetonEnvoye() => _envoyeur.Envoyes.Last().Texte.Split("jeton=")[1].Split('\n')[0].Trim();

    [Fact]
    public async Task Sans_compte_l_onglet_propose_l_adresse_de_la_fiche()
    {
        MembrePersonnel awa = Awa();

        CompteMembreDto compte = (await Obtenir().ExecuterAsync(awa.Id)).Valeur!;

        Assert.Equal(StatutCompteMembre.Aucun, compte.Statut);
        Assert.Equal("awa@shwo.cm", compte.Email);
    }

    [Fact]
    public async Task L_invitation_cree_un_compte_sans_mot_de_passe_lie_au_membre_avec_le_role_de_son_poste()
    {
        MembrePersonnel awa = Awa();

        Resultat<CompteMembreDto> resultat = await Inviter().ExecuterAsync(new(awa.Id, "awa@shwo.cm"));

        Assert.True(resultat.EstSucces);
        FauxServiceIdentite.Compte compte = Assert.Single(_identite.Comptes);
        Assert.Equal("awa@shwo.cm", compte.Email);
        Assert.Equal(Roles.Secretaire, compte.Role);
        Assert.Equal(_akwa, compte.SiteId);
        Assert.Equal(awa.Id, compte.MembrePersonnelId);
        Assert.Equal(string.Empty, compte.MotDePasse);
    }

    [Theory]
    [InlineData(RolePersonnel.Directeur, Roles.Directeur)]
    [InlineData(RolePersonnel.Enseignant, Roles.Enseignant)]
    public async Task Le_role_du_compte_suit_le_poste(RolePersonnel poste, string role)
    {
        MembrePersonnel membre = Awa(role: poste);

        await Inviter().ExecuterAsync(new(membre.Id, "awa@shwo.cm"));

        Assert.Equal(role, Assert.Single(_identite.Comptes).Role);
    }

    [Fact]
    public async Task L_invitation_envoie_un_lien_valable_72_heures_au_nom_du_centre()
    {
        MembrePersonnel awa = Awa();

        CompteMembreDto compte = (await Inviter().ExecuterAsync(new(awa.Id, "awa@shwo.cm"))).Valeur!;

        MessageEmail message = Assert.Single(_envoyeur.Envoyes);
        Assert.Equal("awa@shwo.cm", message.Destinataire);
        Assert.Contains("Bonjour Awa", message.Texte);
        Assert.Contains("BingDeutsch", message.Texte);
        Assert.Contains("https://shwo.test/creer-mot-de-passe?jeton=", message.Texte);
        Assert.Contains("https://shwo.test/creer-mot-de-passe?jeton=", message.Html);
        Assert.Equal(StatutCompteMembre.InvitationEnvoyee, compte.Statut);
        Assert.Equal(Lundi, compte.InvitationEnvoyeeLe);
        Assert.Equal(Lundi.AddHours(72), compte.InvitationExpireLe);
        Assert.True(compte.EmailEnvoye);
    }

    [Fact]
    public async Task L_adresse_corrigee_par_le_directeur_remplace_celle_de_la_fiche()
    {
        MembrePersonnel awa = Awa();

        await Inviter().ExecuterAsync(new(awa.Id, " Awa.Ndongo@Gmail.com "));

        Assert.Equal("awa.ndongo@gmail.com", awa.Email);
        Assert.Equal("awa.ndongo@gmail.com", Assert.Single(_identite.Comptes).Email);
        Assert.Equal("awa.ndongo@gmail.com", _envoyeur.Envoyes.Single().Destinataire);
        Assert.True(_uniteDeTravail.NombreDeSauvegardes > 0);
    }

    [Fact]
    public async Task Un_membre_sans_adresse_peut_etre_invite_avec_celle_que_saisit_le_directeur()
    {
        MembrePersonnel paul = Awa(email: null);

        Resultat<CompteMembreDto> resultat = await Inviter().ExecuterAsync(new(paul.Id, "paul@shwo.cm"));

        Assert.True(resultat.EstSucces);
        Assert.Equal("paul@shwo.cm", paul.Email);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public async Task Une_invitation_sans_adresse_est_refusee(string? email)
    {
        MembrePersonnel awa = Awa();

        Resultat<CompteMembreDto> resultat = await Inviter().ExecuterAsync(new(awa.Id, email));

        Assert.Equal("saisie-invalide", resultat.Erreur!.Code);
        Assert.Empty(_identite.Comptes);
        Assert.Empty(_envoyeur.Envoyes);
    }

    [Fact]
    public async Task Une_adresse_deja_utilisee_ailleurs_est_refusee()
    {
        MembrePersonnel awa = Awa();
        _unicite.Ajouter("pris@shwo.cm", new UsageEmail(NatureUsageEmail.Apprenant, Guid.NewGuid(), _centre.Id));

        Resultat<CompteMembreDto> resultat = await Inviter().ExecuterAsync(new(awa.Id, "pris@shwo.cm"));

        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.Equal("awa@shwo.cm", awa.Email);
    }

    [Fact]
    public async Task Renvoyer_l_invitation_remplace_le_lien_sans_creer_un_second_compte()
    {
        MembrePersonnel awa = Awa();
        await Inviter().ExecuterAsync(new(awa.Id, "awa@shwo.cm"));
        string premierJeton = JetonEnvoye();
        _horloge.Advance(TimeSpan.FromDays(4));

        CompteMembreDto compte = (await Inviter().ExecuterAsync(new(awa.Id, "awa@shwo.cm"))).Valeur!;

        Assert.Single(_identite.Comptes);
        Assert.Equal(2, _envoyeur.Envoyes.Count);
        Assert.NotEqual(premierJeton, JetonEnvoye());
        Assert.Equal(_horloge.GetUtcNow().AddHours(72), compte.InvitationExpireLe);
    }

    [Fact]
    public async Task Renvoyer_a_une_autre_adresse_change_aussi_celle_du_compte()
    {
        MembrePersonnel awa = Awa();
        await Inviter().ExecuterAsync(new(awa.Id, "awa@shwo.cm"));

        await Inviter().ExecuterAsync(new(awa.Id, "awa@gmail.com"));

        Assert.Equal("awa@gmail.com", Assert.Single(_identite.Comptes).Email);
        Assert.Equal("awa@gmail.com", _envoyeur.Envoyes.Last().Destinataire);
    }

    [Fact]
    public async Task Un_membre_qui_a_deja_son_mot_de_passe_n_est_plus_invite()
    {
        MembrePersonnel awa = Awa();
        // Un compte créé avant le lien fiche-compte, retrouvé par l'adresse de la fiche.
        _identite.Comptes.Add(new FauxServiceIdentite.Compte(Guid.NewGuid(), "awa@shwo.cm", "MotDePasse1!", Roles.Secretaire, _akwa));

        Resultat<CompteMembreDto> resultat = await Inviter().ExecuterAsync(new(awa.Id, "awa@shwo.cm"));

        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.Empty(_envoyeur.Envoyes);
        Assert.Equal(StatutCompteMembre.Actif, (await Obtenir().ExecuterAsync(awa.Id)).Valeur!.Statut);
    }

    [Fact]
    public async Task Un_membre_desactive_n_est_pas_invite()
    {
        MembrePersonnel awa = Awa();
        awa.Desactiver();

        Resultat<CompteMembreDto> resultat = await Inviter().ExecuterAsync(new(awa.Id, "awa@shwo.cm"));

        Assert.Equal("conflit", resultat.Erreur!.Code);
    }

    [Fact]
    public async Task Un_membre_inconnu_est_introuvable()
    {
        Resultat<CompteMembreDto> resultat = await Inviter().ExecuterAsync(new(Guid.NewGuid(), "awa@shwo.cm"));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
    }

    [Fact]
    public async Task Si_l_email_ne_part_pas_le_compte_reste_et_l_onglet_le_signale()
    {
        MembrePersonnel awa = Awa();
        _envoyeur.EnPanne = true;

        CompteMembreDto compte = (await Inviter().ExecuterAsync(new(awa.Id, "awa@shwo.cm"))).Valeur!;

        Assert.False(compte.EmailEnvoye);
        Assert.Single(_identite.Comptes);
    }

    [Fact]
    public async Task Apres_72_heures_l_invitation_est_affichee_comme_expiree()
    {
        MembrePersonnel awa = Awa();
        await Inviter().ExecuterAsync(new(awa.Id, "awa@shwo.cm"));

        _horloge.Advance(TimeSpan.FromHours(72));

        Assert.Equal(StatutCompteMembre.InvitationExpiree, (await Obtenir().ExecuterAsync(awa.Id)).Valeur!.Statut);
    }

    [Fact]
    public async Task Le_membre_choisit_son_mot_de_passe_puis_peut_se_connecter()
    {
        MembrePersonnel awa = Awa();
        await Inviter().ExecuterAsync(new(awa.Id, "awa@shwo.cm"));
        string jeton = JetonEnvoye();

        Assert.Equal("awa@shwo.cm", (await Verifier().ExecuterAsync(jeton)).Valeur!.Email);
        Resultat<bool> resultat = await Accepter().ExecuterAsync(new(jeton, "Bienvenue2027!", "Bienvenue2027!", "Awa", "Ndongo"));

        Assert.True(resultat.EstSucces);
        Assert.NotNull(await _identite.VerifierAsync("awa@shwo.cm", "Bienvenue2027!", CancellationToken.None));
        Assert.Equal(StatutCompteMembre.Actif, (await Obtenir().ExecuterAsync(awa.Id)).Valeur!.Statut);
    }

    [Fact]
    public async Task Le_lien_ne_sert_qu_une_fois()
    {
        MembrePersonnel awa = Awa();
        await Inviter().ExecuterAsync(new(awa.Id, "awa@shwo.cm"));
        string jeton = JetonEnvoye();
        await Accepter().ExecuterAsync(new(jeton, "Bienvenue2027!", "Bienvenue2027!", "Awa", "Ndongo"));

        Resultat<bool> deuxieme = await Accepter().ExecuterAsync(new(jeton, "Autre2027!!", "Autre2027!!", "Awa", "Ndongo"));

        Assert.Equal("saisie-invalide", deuxieme.Erreur!.Code);
        Assert.False((await Verifier().ExecuterAsync(jeton)).EstSucces);
    }

    [Fact]
    public async Task Les_deux_mots_de_passe_doivent_etre_identiques()
    {
        MembrePersonnel awa = Awa();
        await Inviter().ExecuterAsync(new(awa.Id, "awa@shwo.cm"));

        Resultat<bool> resultat = await Accepter().ExecuterAsync(new(JetonEnvoye(), "Bienvenue2027!", "Bienvenue2028!", "Awa", "Ndongo"));

        Assert.Equal("Les deux mots de passe ne sont pas identiques.", resultat.Erreur!.Message);
        Assert.Equal(string.Empty, Assert.Single(_identite.Comptes).MotDePasse);
    }

    [Fact]
    public async Task La_page_propose_le_nom_de_la_fiche_et_ce_que_saisit_le_membre_la_corrige()
    {
        MembrePersonnel awa = Awa();
        await Inviter().ExecuterAsync(new(awa.Id, "awa@shwo.cm"));
        string jeton = JetonEnvoye();

        Assert.Equal(new InvitationDto("awa@shwo.cm", PremierDirecteur: false, "Awa", "Ndongo"), (await Verifier().ExecuterAsync(jeton)).Valeur);
        Resultat<bool> resultat = await Accepter().ExecuterAsync(
            new(jeton, "Bienvenue2027!", "Bienvenue2027!", " Awa   Marie ", "Ndongo Essomba"));

        Assert.True(resultat.EstSucces, resultat.Erreur?.Message);
        Assert.Equal(("Awa Marie", "Ndongo Essomba"), (awa.Prenom, awa.Nom));
    }

    [Theory]
    [InlineData(null, "Ndongo", "Bienvenue2027!", "Saisissez votre prénom.")]
    [InlineData("Marie", "  ", "Bienvenue2027!", "Saisissez votre nom.")]
    [InlineData("Marie", "Essomba", "court", "au moins 10 caractères")]
    public async Task Une_saisie_refusee_ne_change_ni_la_fiche_ni_le_compte(string? prenom, string nom, string motDePasse, string message)
    {
        MembrePersonnel awa = Awa();
        await Inviter().ExecuterAsync(new(awa.Id, "awa@shwo.cm"));

        Resultat<bool> resultat = await Accepter().ExecuterAsync(new(JetonEnvoye(), motDePasse, motDePasse, prenom, nom));

        Assert.Contains(message, resultat.Erreur!.Message);
        Assert.Equal(("Awa", "Ndongo"), (awa.Prenom, awa.Nom));
        Assert.Equal(string.Empty, Assert.Single(_identite.Comptes).MotDePasse);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("jeton-invente")]
    public async Task Un_lien_inconnu_est_refuse_avec_un_message_qui_dit_quoi_faire(string? jeton)
    {
        Resultat<InvitationDto> resultat = await Verifier().ExecuterAsync(jeton);

        Assert.Contains("Une nouvelle invitation est nécessaire", resultat.Erreur!.Message);
    }
}
