using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Apprenants;
using Shwo.Application.Common;
using Shwo.Application.Inscriptions;
using Shwo.Application.Personnel;
using Shwo.Application.Securite;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Personnel;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>
/// Un site fermé n'accepte plus rien de nouveau : ni apprenant, ni inscription, ni compte, ni membre du personnel.
/// Ce qui existe reste consultable et payable.
/// </summary>
public class SiteFermeTests
{
    private readonly FauxSiteDepot _sites = new();
    private readonly FauxApprenantDepot _apprenants = new();
    private readonly FauxLangueDepot _langues = new();
    private readonly FauxTarifDepot _tarifs = new();
    private readonly FauxInscriptionDepot _inscriptions = new();
    private readonly FauxMembrePersonnelDepot _membres = new();
    private readonly FauxServiceIdentite _identite = new();
    private readonly FausseUniteDeTravail _uniteDeTravail = new();
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2026, 12, 16, 9, 0, 0, TimeSpan.Zero));
    private readonly FauxCentreCourant _centre = new(Guid.NewGuid());

    private readonly Site _bastos = Site.Creer("Bastos", "Yaoundé");
    private readonly Langue _anglais = Langue.Creer("Anglais", "en", fraisInscription: Montant.Creer(10_000m));
    private readonly Apprenant _paul;

    public SiteFermeTests()
    {
        _sites.Ajouter(_bastos);
        _anglais.DefinirNiveaux([(Niveau.A1, 12)]);
        _anglais.ActiverSur(_bastos.Id);
        _langues.Ajouter(_anglais);
        _tarifs.Tarifs.Add(Tarif.Creer(_anglais.Id, _bastos.Id, Niveau.A1, Montant.Creer(75_000m)));
        _paul = Apprenant.Creer("Eto", "Paul", Telephone.Creer("699001122"), "paul@bastos.cm", LangueInterface.Francais, _bastos.Id);
        _apprenants.Ajouter(_paul);

        _bastos.Fermer();
    }

    private static void SiteFerme<T>(Resultat<T> resultat, string quoi)
    {
        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.Contains("Bastos est fermé", resultat.Erreur.Message);
        Assert.Contains(quoi, resultat.Erreur.Message);
    }

    [Fact]
    public async Task Un_site_ferme_n_accepte_plus_de_nouvel_apprenant()
    {
        Resultat<ApprenantEnregistre> resultat = await new EnregistrerApprenant(
                _apprenants, _sites, _uniteDeTravail, FauxPerimetre.Tous, new FausseUniciteEmail(), new FauxCentreCourant(Guid.NewGuid()), FauxForfait.SansLimite(), TimeProvider.System)
            .ExecuterAsync(new EnregistrerApprenantCommande("Ngo", "Lydie", "677000999", null, LangueInterface.Francais, _bastos.Id, Profils.Majeur));

        SiteFerme(resultat, "apprenant");
        Assert.Single(_apprenants.Apprenants);
    }

    [Fact]
    public async Task Un_site_ferme_n_accepte_plus_de_nouvelle_inscription()
    {
        FauxSessionDepot sessions = new();
        Guid session = sessions.Cours(_paul.SiteId, _anglais.Id, Niveau.A1, _horloge.AujourdHui());
        Resultat<Guid> resultat = await new InscrireApprenant(
                _apprenants, sessions, new FauxExamenDepot(), _langues, _tarifs, _inscriptions, _uniteDeTravail, _horloge, FauxPerimetre.Tous, _sites, new FauxDocumentDepot())
            .ExecuterAsync(new InscrireApprenantCommande(_paul.Id, session));

        SiteFerme(resultat, "inscription");
        Assert.Empty(_inscriptions.Inscriptions);
    }

    [Fact]
    public async Task Un_site_ferme_n_accepte_plus_de_nouveau_compte_du_personnel()
    {
        Resultat<Guid> resultat = await new CreerUtilisateur(_identite, _sites, new FausseUniciteEmail(), _centre, FauxForfait.SansLimite())
            .ExecuterAsync(new CreerUtilisateurCommande("lydie@bastos.cm", "Secretaire2026", Roles.Secretaire, _bastos.Id));

        SiteFerme(resultat, "compte");
        Assert.Empty(_identite.Comptes);
    }

    [Fact]
    public async Task Un_site_ferme_n_accepte_plus_de_compte_d_apprenant()
    {
        Resultat<Guid> resultat = await new CreerCompteApprenant(
                _apprenants, _identite, FauxPerimetre.Tous, new FausseUniciteEmail(), _centre, _sites)
            .ExecuterAsync(new CreerCompteApprenantCommande(_paul.Id, null, "Apprenant2026"));

        SiteFerme(resultat, "compte");
    }

    [Fact]
    public async Task Un_site_ferme_n_accepte_plus_de_nouveau_membre_du_personnel()
    {
        Resultat<MembrePersonnelDto> resultat = await new EnregistrerMembrePersonnel(
                _membres, _sites, _langues, _uniteDeTravail, _horloge, new FausseUniciteEmail(), _centre)
            .ExecuterAsync(new EnregistrerMembrePersonnelCommande("Ngo", "Lydie", "677000999", null, RolePersonnel.Secretaire, _bastos.Id, [], Profils.Personnel));

        SiteFerme(resultat, "personnel");
        Assert.Empty(_membres.Membres);
    }
}
