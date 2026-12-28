using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Apprenants;
using Shwo.Application.Common;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

public class EnregistrerApprenantTests
{
    private readonly FauxApprenantDepot _apprenants = new();
    private readonly FauxSiteDepot _sites = new();
    private readonly FausseUniteDeTravail _uniteDeTravail = new();
    private readonly Site _douala = Site.Creer("Douala Akwa", "Douala");

    // Le 20 mai 2027.
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 5, 20, 9, 0, 0, TimeSpan.Zero));

    public EnregistrerApprenantTests() => _sites.Ajouter(_douala);

    private EnregistrerApprenant CasDUsage() => new(_apprenants, _sites, _uniteDeTravail, FauxPerimetre.Tous, new FausseUniciteEmail(), new FauxCentreCourant(Guid.NewGuid()), FauxForfait.SansLimite(), _horloge);

    private EnregistrerApprenantCommande Commande(string telephone = "677 12 34 56", Guid? siteId = null, ProfilApprenantDto? profil = null) =>
        new("Mbarga", "Aïcha", telephone, null, LangueInterface.Francais, siteId ?? _douala.Id, profil ?? Profils.Majeur);

    [Fact]
    public async Task Un_apprenant_est_enregistre_dans_son_site()
    {
        Resultat<ApprenantEnregistre> resultat = await CasDUsage().ExecuterAsync(Commande());

        Assert.True(resultat.EstSucces);
        Apprenant apprenant = Assert.Single(_apprenants.Apprenants);
        Assert.Equal(_douala.Id, apprenant.SiteId);
        Assert.False(resultat.Valeur!.TelephoneDejaConnu);
        Assert.Equal(1, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Un_numero_deja_connu_donne_un_avertissement_mais_enregistre_quand_meme()
    {
        await CasDUsage().ExecuterAsync(Commande("677123456"));

        Resultat<ApprenantEnregistre> resultat = await CasDUsage().ExecuterAsync(Commande("+237 677 12 34 56"));

        Assert.True(resultat.EstSucces);
        Assert.True(resultat.Valeur!.TelephoneDejaConnu);
        Assert.Equal(2, _apprenants.Apprenants.Count);
    }

    [Fact]
    public async Task Un_site_inconnu_est_refuse()
    {
        Resultat<ApprenantEnregistre> resultat = await CasDUsage().ExecuterAsync(Commande(siteId: Guid.NewGuid()));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
        Assert.Empty(_apprenants.Apprenants);
        Assert.Equal(0, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Une_regle_du_domaine_violee_remonte_en_exception_sans_rien_sauvegarder()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => CasDUsage().ExecuterAsync(Commande("123")));

        Assert.Equal(0, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Le_profil_est_enregistre_en_entier()
    {
        ProfilApprenantDto profil = new(
            new PieceIdentiteDto(TypePiece.Passeport, "aa123456", new DateOnly(2030, 1, 31)),
            new EtatCivilDto(new DateOnly(1998, 4, 12), "Bafoussam", Sexe.Feminin, "CM", "Douala", "Makepe"),
            NiveauEtudes.Licence,
            "Infirmière",
            Objectif.Visa,
            Profils.Mere);

        await CasDUsage().ExecuterAsync(Commande(profil: profil));

        Apprenant apprenant = Assert.Single(_apprenants.Apprenants);
        ProfilApprenantDto attendu = profil with
        {
            Piece = profil.Piece! with { Numero = "AA123456" },
            Responsable = Profils.Mere with { Telephone = "+237699887766" },
        };
        Assert.Equal(attendu, ProfilApprenantDto.Depuis(apprenant, avecPiece: true));
    }

    [Fact]
    public async Task Sans_piece_ou_sans_date_de_naissance_rien_n_est_enregistre()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => CasDUsage().ExecuterAsync(Commande(profil: Profils.Majeur with { Piece = null })));
        await Assert.ThrowsAsync<ArgumentException>(
            () => CasDUsage().ExecuterAsync(Commande(profil: Profils.Majeur with { EtatCivil = null })));

        Assert.Empty(_apprenants.Apprenants);
        Assert.Equal(0, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task L_age_se_calcule_a_la_date_du_jour_un_mineur_a_besoin_d_un_parent_ou_tuteur()
    {
        // 18 ans demain.
        ProfilApprenantDto mineur = Profils.Majeur with { EtatCivil = new EtatCivilDto(new DateOnly(2009, 5, 21)) };

        await Assert.ThrowsAsync<ArgumentException>(() => CasDUsage().ExecuterAsync(Commande(profil: mineur)));
        Assert.Empty(_apprenants.Apprenants);

        Assert.True((await CasDUsage().ExecuterAsync(Commande(profil: mineur with { Responsable = Profils.Mere }))).EstSucces);
    }
}
