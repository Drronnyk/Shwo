using Shwo.Application.Personnel;
using Shwo.Application.Securite;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Personnel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>Paramètres › Utilisateurs et accès : les comptes, avec le nom de la personne et où en est son accès.</summary>
public class ListerUtilisateursTests
{
    private static readonly DateTimeOffset Lundi = new(2027, 5, 17, 9, 0, 0, TimeSpan.Zero);

    private readonly FauxServiceIdentite _identite = new();
    private readonly FauxMembrePersonnelDepot _membres = new();
    private readonly FauxApprenantDepot _apprenants = new();
    private readonly Guid _akwa = Guid.NewGuid();

    private sealed class HorlogeFixe : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Lundi;
    }

    private MembrePersonnel Fiche(string prenom, string email)
    {
        MembrePersonnel membre = MembrePersonnel.Creer(
            "Ndongo", prenom, Telephone.Creer("677123456"), email, RolePersonnel.Secretaire, _akwa, [], Lundi);
        _membres.Ajouter(membre);
        return membre;
    }

    private FauxServiceIdentite.Compte Compte(
        string email, string role = Roles.Secretaire, string motDePasse = "MotDePasse1", Guid? membreId = null, Guid? apprenantId = null)
    {
        FauxServiceIdentite.Compte compte = new(Guid.NewGuid(), email, motDePasse, role, _akwa)
        {
            MembrePersonnelId = membreId, ApprenantId = apprenantId,
        };
        _identite.Comptes.Add(compte);
        return compte;
    }

    private Task<IReadOnlyList<UtilisateurDto>> ListerAsync() =>
        new ListerUtilisateurs(_identite, _membres, _apprenants, new HorlogeFixe()).ExecuterAsync();

    [Fact]
    public async Task Les_comptes_sont_tries_par_email_avec_le_nom_de_leur_fiche()
    {
        MembrePersonnel awa = Fiche("Awa", "awa@shwo.cm");
        Compte("dir@shwo.cm", Roles.Directeur);
        Compte("awa@shwo.cm", membreId: awa.Id);

        IReadOnlyList<UtilisateurDto> utilisateurs = await ListerAsync();

        Assert.Equal(["awa@shwo.cm", "dir@shwo.cm"], utilisateurs.Select(u => u.Email));
        Assert.Equal(("Awa", "Ndongo", awa.Id), (utilisateurs[0].Prenom, utilisateurs[0].Nom, utilisateurs[0].MembreId!.Value));
        Assert.Null(utilisateurs[1].Nom);
        Assert.Null(utilisateurs[1].MembreId);
    }

    [Fact]
    public async Task Un_ancien_compte_sans_lien_retrouve_la_fiche_a_la_meme_adresse()
    {
        MembrePersonnel awa = Fiche("Awa", "awa@shwo.cm");
        Compte("AWA@shwo.cm");

        Assert.Equal(awa.Id, Assert.Single(await ListerAsync()).MembreId);
    }

    [Fact]
    public async Task Une_fiche_deja_liee_n_est_pas_donnee_a_un_second_compte()
    {
        MembrePersonnel awa = Fiche("Awa", "awa@shwo.cm");
        Compte("awa@shwo.cm");
        Compte("awa.ndongo@shwo.cm", membreId: awa.Id);

        IReadOnlyList<UtilisateurDto> utilisateurs = await ListerAsync();

        Assert.Equal(awa.Id, Assert.Single(utilisateurs, u => u.MembreId is not null).MembreId);
        Assert.Equal("awa.ndongo@shwo.cm", Assert.Single(utilisateurs, u => u.MembreId is not null).Email);
    }

    [Fact]
    public async Task Un_compte_apprenant_porte_le_nom_de_l_apprenant()
    {
        Apprenant aicha = Apprenant.Creer("Mbarga", "Aïcha", Telephone.Creer("699001122"), null, LangueInterface.Francais, _akwa);
        _apprenants.Ajouter(aicha);
        Compte("aicha@mail.cm", Roles.Apprenant, apprenantId: aicha.Id);

        UtilisateurDto utilisateur = Assert.Single(await ListerAsync());

        Assert.Equal(("Aïcha", "Mbarga", aicha.Id), (utilisateur.Prenom, utilisateur.Nom, utilisateur.ApprenantId!.Value));
    }

    [Theory]
    [InlineData(true, "MotDePasse1", null, StatutCompteMembre.Actif)]
    [InlineData(false, "MotDePasse1", null, StatutCompteMembre.Desactive)]
    [InlineData(true, "", 1, StatutCompteMembre.InvitationEnvoyee)]
    [InlineData(true, "", -1, StatutCompteMembre.InvitationExpiree)]
    public async Task Le_statut_dit_si_la_personne_peut_se_connecter(bool actif, string motDePasse, int? expireDansJours, StatutCompteMembre attendu)
    {
        FauxServiceIdentite.Compte compte = Compte("awa@shwo.cm", motDePasse: motDePasse);
        compte.Actif = actif;
        compte.InvitationExpireLe = expireDansJours is int jours ? Lundi.AddDays(jours) : null;

        Assert.Equal(attendu, Assert.Single(await ListerAsync()).Statut);
    }
}
