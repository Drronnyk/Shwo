using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Abstractions;
using Shwo.Application.Apprenants;
using Shwo.Application.Common;
using Shwo.Application.Personnel;
using Shwo.Application.Securite;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Personnel;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>
/// Chaque cas d'usage qui enregistre une adresse e-mail la refuse si elle sert déjà ailleurs sur la plateforme,
/// même dans un autre centre, avec un message neutre et le code 409 ; rien n'est alors enregistré.
/// </summary>
public class EmailsUniquesTests
{
    private const string Prise = "deja@prise.cm";

    private static readonly Guid BingDeutsch = Guid.NewGuid();
    private static readonly Guid AutreCentre = Guid.NewGuid();

    private readonly FauxApprenantDepot _apprenants = new();
    private readonly FauxSiteDepot _sites = new();
    private readonly FauxLangueDepot _langues = new();
    private readonly FauxMembrePersonnelDepot _membres = new();
    private readonly FauxServiceIdentite _identite = new();
    private readonly FausseUniteDeTravail _uniteDeTravail = new();
    private readonly FausseUniciteEmail _unicite = new();
    private readonly FauxCentreCourant _centre = new(BingDeutsch);
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2026, 12, 16, 9, 0, 0, TimeSpan.Zero));

    private readonly Site _akwa = Site.Creer("Akwa", "Douala");

    public EmailsUniquesTests()
    {
        _sites.Ajouter(_akwa);
        // L'adresse appartient à un apprenant d'un autre centre.
        _unicite.Ajouter(Prise, new UsageEmail(NatureUsageEmail.Apprenant, Guid.NewGuid(), AutreCentre));
    }

    private static void DejaUtilisee<T>(Resultat<T> resultat)
    {
        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.Equal("Cette adresse e-mail est déjà utilisée.", resultat.Erreur.Message);
    }

    private Apprenant Aicha(string? email = "aicha@bing.cm")
    {
        Apprenant aicha = Apprenant.Creer("Mbarga", "Aïcha", Telephone.Creer("677123456"), email, LangueInterface.Francais, _akwa.Id);
        _apprenants.Ajouter(aicha);
        return aicha;
    }

    [Fact]
    public async Task Enregistrer_un_apprenant_avec_l_adresse_d_un_autre_centre_est_refuse()
    {
        EnregistrerApprenant enregistrer = new(_apprenants, _sites, _uniteDeTravail, FauxPerimetre.Tous, _unicite, FauxForfait.SansLimite(), TimeProvider.System);

        DejaUtilisee(await enregistrer.ExecuterAsync(
            new EnregistrerApprenantCommande("Eto", "Paul", "699001122", Prise, LangueInterface.Francais, _akwa.Id, Profils.Majeur)));
        Assert.Empty(_apprenants.Apprenants);
        Assert.Equal(0, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Modifier_un_apprenant_vers_une_adresse_prise_est_refuse_mais_garder_la_sienne_est_permis()
    {
        Apprenant aicha = Aicha();
        _unicite.Ajouter("aicha@bing.cm", new UsageEmail(NatureUsageEmail.Apprenant, aicha.Id, BingDeutsch));
        ModifierApprenant modifier = new(_apprenants, _uniteDeTravail, FauxPerimetre.Tous, _unicite, TimeProvider.System);

        DejaUtilisee(await modifier.ExecuterAsync(
            new ModifierApprenantCommande(aicha.Id, "Mbarga", "Aïcha", "677123456", Prise, LangueInterface.Francais, Profils.Majeur)));
        Assert.Equal("aicha@bing.cm", aicha.Email);

        Resultat<ApprenantDto> garde = await modifier.ExecuterAsync(
            new ModifierApprenantCommande(aicha.Id, "Mbarga", "Aïcha Grace", "677123456", "aicha@bing.cm", LangueInterface.Francais, Profils.Majeur));
        Assert.True(garde.EstSucces);
    }

    [Fact]
    public async Task Enregistrer_un_membre_du_personnel_avec_une_adresse_prise_est_refuse()
    {
        EnregistrerMembrePersonnel enregistrer = new(_membres, _sites, _langues, _uniteDeTravail, _horloge, _unicite, _centre);

        DejaUtilisee(await enregistrer.ExecuterAsync(new EnregistrerMembrePersonnelCommande(
            "Ngo", "Esther", "677000111", Prise, RolePersonnel.Secretaire, _akwa.Id, [], Profils.Personnel)));
        Assert.Empty(_membres.Membres);
    }

    [Fact]
    public async Task Modifier_un_membre_du_personnel_vers_une_adresse_prise_est_refuse()
    {
        MembrePersonnel esther = MembrePersonnel.Creer(
            "Ngo", "Esther", Telephone.Creer("677000111"), "esther@bing.cm", RolePersonnel.Secretaire, _akwa.Id, [], _horloge.GetUtcNow());
        _membres.Ajouter(esther);
        ModifierMembrePersonnel modifier = new(_membres, _langues, _uniteDeTravail, _unicite, _centre, _horloge);

        DejaUtilisee(await modifier.ExecuterAsync(new ModifierMembrePersonnelCommande(esther.Id, "Ngo", "Esther", "677000111", Prise, [], Profils.Personnel)));
        Assert.Equal("esther@bing.cm", esther.Email);
    }

    [Fact]
    public async Task Creer_un_compte_avec_une_adresse_prise_est_refuse_mais_celui_d_une_fiche_du_centre_est_permis()
    {
        CreerUtilisateur creer = new(_identite, _sites, _unicite, _centre, FauxForfait.SansLimite());

        DejaUtilisee(await creer.ExecuterAsync(new CreerUtilisateurCommande(Prise, "Secretaire2026", Roles.Secretaire, _akwa.Id)));
        Assert.Empty(_identite.Comptes);

        // Esther a une fiche de personnel dans ce centre : son compte reprend la même adresse.
        _unicite.Ajouter("esther@bing.cm", new UsageEmail(NatureUsageEmail.MembrePersonnel, Guid.NewGuid(), BingDeutsch));
        Assert.True((await creer.ExecuterAsync(
            new CreerUtilisateurCommande("esther@bing.cm", "Secretaire2026", Roles.Secretaire, _akwa.Id))).EstSucces);
    }

    [Fact]
    public async Task Le_compte_d_un_apprenant_reprend_l_adresse_de_sa_fiche_mais_pas_une_adresse_prise()
    {
        Apprenant aicha = Aicha();
        _unicite.Ajouter("aicha@bing.cm", new UsageEmail(NatureUsageEmail.Apprenant, aicha.Id, BingDeutsch));
        CreerCompteApprenant creer = new(_apprenants, _identite, FauxPerimetre.Tous, _unicite, _centre, _sites);

        DejaUtilisee(await creer.ExecuterAsync(new CreerCompteApprenantCommande(aicha.Id, Prise, "Apprenant2026")));
        Assert.True((await creer.ExecuterAsync(new CreerCompteApprenantCommande(aicha.Id, null, "Apprenant2026"))).EstSucces);
    }
}
