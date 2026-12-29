using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Apprenants;
using Shwo.Application.Common;
using Shwo.Application.Inscriptions;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>
/// Une secrétaire ou un enseignant ne voit et ne modifie que son site. Le directeur voit tout.
/// Une ressource d'un autre site répond « introuvable » : on ne révèle même pas qu'elle existe.
/// </summary>
public class PerimetreSiteTests
{
    private readonly FauxSiteDepot _sites = new();
    private readonly FauxApprenantDepot _apprenants = new();
    private readonly FauxTarifDepot _tarifs = new();
    private readonly FauxLangueDepot _langues = new();
    private readonly FauxInscriptionDepot _inscriptions = new();
    private readonly FausseUniteDeTravail _uniteDeTravail = new();
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 3, 20, 9, 0, 0, TimeSpan.Zero));

    private readonly Site _akwa = Site.Creer("Akwa", "Douala");
    private readonly Site _bastos = Site.Creer("Bastos", "Yaoundé");
    private readonly Apprenant _paulABastos;
    private readonly Inscription _inscriptionABastos;
    private readonly Tarif _tarif;

    // La secrétaire d'Akwa.
    private readonly FauxPerimetre _akwaSeulement;

    public PerimetreSiteTests()
    {
        _akwaSeulement = new FauxPerimetre(_akwa.Id);
        _sites.Sites.AddRange([_akwa, _bastos]);

        Langue anglais = Langue.Creer("Anglais", "en");
        _langues.Langues.Add(anglais);
        _tarif = Tarif.Creer(anglais.Id, Guid.NewGuid(), Niveau.A1, Montant.Creer(20_000m));
        _tarifs.Tarifs.Add(_tarif);

        _paulABastos = Apprenant.Creer("Eto", "Paul", Telephone.Creer("699001122"), null, LangueInterface.Anglais, _bastos.Id);
        _apprenants.Ajouter(_paulABastos);

        _inscriptionABastos = Inscription.Creer(_paulABastos.Id, _bastos.Id, _tarif, Montant.Zero, new DateOnly(2027, 3, 1), 4);
        _inscriptions.Ajouter(_inscriptionABastos);
    }

    [Fact]
    public async Task Une_secretaire_ne_peut_pas_enregistrer_un_apprenant_dans_un_autre_site()
    {
        Resultat<ApprenantEnregistre> resultat = await new EnregistrerApprenant(_apprenants, _sites, _uniteDeTravail, _akwaSeulement, new FausseUniciteEmail(), FauxForfait.SansLimite(), TimeProvider.System)
            .ExecuterAsync(new EnregistrerApprenantCommande("Ngo", "Anne", "677112233", null, LangueInterface.Francais, _bastos.Id, Profils.Majeur));

        Assert.Equal("interdit", resultat.Erreur!.Code);
        Assert.Equal(0, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Une_secretaire_enregistre_normalement_dans_son_site()
    {
        Resultat<ApprenantEnregistre> resultat = await new EnregistrerApprenant(_apprenants, _sites, _uniteDeTravail, _akwaSeulement, new FausseUniciteEmail(), FauxForfait.SansLimite(), TimeProvider.System)
            .ExecuterAsync(new EnregistrerApprenantCommande("Ngo", "Anne", "677112233", null, LangueInterface.Francais, _akwa.Id, Profils.Majeur));

        Assert.True(resultat.EstSucces);
    }

    [Fact]
    public async Task Un_apprenant_d_un_autre_site_est_introuvable()
    {
        Resultat<ApprenantDto> resultat = await new ObtenirApprenant(_apprenants, _akwaSeulement).ExecuterAsync(_paulABastos.Id);

        Assert.Equal("introuvable", resultat.Erreur!.Code);
    }

    [Fact]
    public async Task Le_directeur_voit_les_apprenants_de_tous_les_sites()
    {
        Resultat<ApprenantDto> resultat = await new ObtenirApprenant(_apprenants, FauxPerimetre.Tous).ExecuterAsync(_paulABastos.Id);

        Assert.True(resultat.EstSucces);
    }

    [Fact]
    public async Task La_recherche_d_une_secretaire_est_limitee_a_son_site_meme_si_elle_en_demande_un_autre()
    {
        IReadOnlyList<ApprenantDto> resultats = await new RechercherApprenants(_apprenants, _akwaSeulement)
            .ExecuterAsync(new RechercherApprenantsRequete("Eto", _bastos.Id));

        Assert.Empty(resultats);
    }

    [Fact]
    public async Task Une_secretaire_ne_peut_pas_inscrire_un_apprenant_d_un_autre_site()
    {
        FauxSessionDepot sessions = new();
        Guid session = sessions.Cours(_bastos.Id, _tarif.LangueId, Niveau.A1, _horloge.AujourdHui());
        Resultat<Guid> resultat = await new InscrireApprenant(
                _apprenants, sessions, new FauxExamenDepot(), _langues, _tarifs, _inscriptions, _uniteDeTravail, _horloge, _akwaSeulement, _sites, new FauxDocumentDepot(), FauxForfait.SansLimite())
            .ExecuterAsync(new InscrireApprenantCommande(_paulABastos.Id, session));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
    }

    [Fact]
    public async Task Une_inscription_d_un_autre_site_est_introuvable_pour_toutes_les_operations()
    {
        Guid id = _inscriptionABastos.Id;
        Guid paiementId = _inscriptionABastos
            .EnregistrerPaiement(Montant.Creer(5_000m), ModePaiement.Especes, null, new DateOnly(2027, 3, 1)).Id;
        ChangerStatutInscription statut = new(_inscriptions, _uniteDeTravail, _horloge, _akwaSeulement);

        List<Erreur?> erreurs =
        [
            (await new ObtenirInscription(_inscriptions, _horloge, _akwaSeulement).ExecuterAsync(id)).Erreur,
            (await new EnregistrerPaiement(
                _inscriptions, _uniteDeTravail, _horloge, _akwaSeulement, new FauxCentreDepot(), new FauxCentreCourant(null),
                new FauxReferencePaiementDepot(_inscriptions), NullLogger<EnregistrerPaiement>.Instance)
                .ExecuterAsync(new EnregistrerPaiementCommande(id, 1_000m, ModePaiement.Especes, null))).Erreur,
            (await new AnnulerPaiement(_inscriptions, _uniteDeTravail, _horloge, _akwaSeulement, NullLogger<AnnulerPaiement>.Instance)
                .ExecuterAsync(new AnnulerPaiementCommande(id, paiementId, "Erreur"))).Erreur,
            (await new ObtenirRecu(_inscriptions, _apprenants, _sites, _langues, _akwaSeulement, new FauxCentreDepot(), new FauxCentreCourant(null))
                .ExecuterAsync(id, paiementId)).Erreur,
            (await statut.SuspendreAsync(id)).Erreur,
            (await statut.ReprendreAsync(id)).Erreur,
            (await statut.TerminerAsync(id, null)).Erreur,
            (await new AnnulerInscription(_inscriptions, _uniteDeTravail, _horloge, _akwaSeulement, NullLogger<AnnulerInscription>.Instance)
                .ExecuterAsync(new AnnulerInscriptionCommande(id, "Erreur"))).Erreur,
        ];

        Assert.All(erreurs, e => Assert.Equal("introuvable", e!.Code));
        Assert.Equal(0, _uniteDeTravail.NombreDeSauvegardes);
        Assert.Equal(StatutInscription.Active, _inscriptionABastos.Statut);
    }
}
