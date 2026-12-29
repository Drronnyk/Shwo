using Shwo.Application.Centres;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Personnel;
using Shwo.Domain.Referentiel;
using Shwo.Domain.Sessions;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>Le guide d'un nouveau centre : chaque étape se coche d'après ce qui est vraiment enregistré.</summary>
public class EtapesDeDemarrageTests
{
    private readonly FauxSiteDepot _sites = new();
    private readonly FauxLangueDepot _langues = new();
    private readonly FauxTarifDepot _tarifs = new();
    private readonly FauxCreneauDepot _creneaux = new();
    private readonly FauxSessionDepot _sessions = new();
    private readonly FauxMembrePersonnelDepot _membres = new();

    private Task<EtapesDeDemarrageDto> LireAsync() =>
        new EtapesDeDemarrage(_sites, _langues, _tarifs, _creneaux, _sessions, _membres).ExecuterAsync();

    private void Enregistrer(RolePersonnel role, Guid? siteId, params Guid[] langues) => _membres.Ajouter(MembrePersonnel.Creer(
        "Talla", "Paul", Telephone.Creer("677123456"), null, role, siteId, langues, new DateTimeOffset(2027, 1, 1, 8, 0, 0, TimeSpan.Zero)));

    [Fact]
    public async Task Un_centre_qui_vient_d_ouvrir_a_tout_a_faire_meme_avec_la_fiche_de_sa_direction()
    {
        Enregistrer(RolePersonnel.Directeur, null);

        Assert.Equal(new EtapesDeDemarrageDto(false, false, false, false, false), await LireAsync());
    }

    [Fact]
    public async Task Chaque_etape_se_coche_quand_elle_est_faite()
    {
        Site akwa = Site.Creer("Akwa", "Douala");
        _sites.Ajouter(akwa);
        Assert.Equal(new EtapesDeDemarrageDto(true, false, false, false, false), await LireAsync());

        Langue anglais = Langue.Creer("Anglais", "en");
        anglais.DefinirNiveaux([(Niveau.A1, 8), (Niveau.A2, 8)]);
        anglais.ActiverSur(akwa.Id);
        _langues.Ajouter(anglais);
        Assert.False((await LireAsync()).LanguesEtPrix);

        // Un seul niveau avec un prix suffit : les autres ne sont simplement pas encore proposés.
        _tarifs.Tarifs.Add(Tarif.Creer(anglais.Id, akwa.Id, Niveau.A1, Montant.Creer(50_000m)));
        Assert.True((await LireAsync()).LanguesEtPrix);

        Creneau matin = Creneau.Creer("Matin", new TimeOnly(8, 0), new TimeOnly(10, 0));
        _creneaux.Ajouter(matin);
        _sessions.Cours(akwa.Id, anglais.Id, Niveau.A1, new DateOnly(2027, 1, 4));
        Enregistrer(RolePersonnel.Enseignant, akwa.Id, anglais.Id);
        Assert.Equal(new EtapesDeDemarrageDto(true, true, true, true, true), await LireAsync());

        matin.Retirer();
        Assert.False((await LireAsync()).Creneaux);
    }

    [Fact]
    public async Task Un_prix_sur_un_site_ou_la_langue_n_est_pas_ouverte_ne_compte_pas()
    {
        Langue anglais = Langue.Creer("Anglais", "en");
        anglais.DefinirNiveaux([(Niveau.A1, 8)]);
        _langues.Ajouter(anglais);
        _tarifs.Tarifs.Add(Tarif.Creer(anglais.Id, Guid.NewGuid(), Niveau.A1, Montant.Creer(50_000m)));

        Assert.False((await LireAsync()).LanguesEtPrix);
    }
}
