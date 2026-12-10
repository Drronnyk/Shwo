using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Apprenants;
using Shwo.Application.Common;
using Shwo.Application.Inscriptions;
using Shwo.Application.Sites;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>
/// Les lectures dont l'écran du guichet a besoin : la liste des sites et les inscriptions d'un apprenant.
/// </summary>
public class LecturesGuichetTests
{
    private readonly FauxSiteDepot _sites = new();
    private readonly FauxApprenantDepot _apprenants = new();
    private readonly FauxInscriptionDepot _inscriptions = new();
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 3, 20, 9, 0, 0, TimeSpan.Zero));

    private readonly Site _akwa = Site.Creer("Akwa", "Douala");
    private readonly Site _bastos = Site.Creer("Bastos", "Yaoundé");
    private readonly Apprenant _aicha;
    private readonly Tarif _anglaisB1 = Tarif.Creer(Guid.NewGuid(), Guid.NewGuid(), Niveau.B1, Montant.Creer(25_000m));
    private readonly Tarif _espagnolA1 = Tarif.Creer(Guid.NewGuid(), Guid.NewGuid(), Niveau.A1, Montant.Creer(20_000m));

    public LecturesGuichetTests()
    {
        _sites.Sites.AddRange([_bastos, _akwa]);
        _aicha = Apprenant.Creer("Mbarga", "Aïcha", Telephone.Creer("677123456"), null, LangueInterface.Francais, _akwa.Id);
        _apprenants.Ajouter(_aicha);
    }

    [Fact]
    public async Task Le_directeur_voit_tous_les_sites_par_ordre_alphabetique()
    {
        IReadOnlyList<SiteDto> sites = await new ListerSites(_sites, FauxPerimetre.Tous).ExecuterAsync();

        Assert.Equal(["Akwa", "Bastos"], sites.Select(s => s.Nom));
        Assert.Equal("Douala", sites[0].Ville);
    }

    [Fact]
    public async Task Une_secretaire_ne_voit_que_son_site()
    {
        IReadOnlyList<SiteDto> sites = await new ListerSites(_sites, new FauxPerimetre(_bastos.Id)).ExecuterAsync();

        Assert.Equal(_bastos.Id, Assert.Single(sites).Id);
    }

    [Fact]
    public async Task Les_inscriptions_d_un_apprenant_sont_resumees_de_la_plus_recente_a_la_plus_ancienne()
    {
        Inscription ancienne = Inscription.Creer(_aicha.Id, _akwa.Id, _espagnolA1, Montant.Zero, new DateOnly(2026, 9, 1));
        ancienne.Terminer(new DateOnly(2026, 12, 31));
        Inscription actuelle = Inscription.Creer(_aicha.Id, _akwa.Id, _anglaisB1, Montant.Creer(10_000m), new DateOnly(2027, 1, 10));
        _inscriptions.Ajouter(ancienne);
        _inscriptions.Ajouter(actuelle);
        _inscriptions.Ajouter(Inscription.Creer(Guid.NewGuid(), _akwa.Id, _anglaisB1, Montant.Creer(10_000m), new DateOnly(2027, 1, 10)));

        Resultat<IReadOnlyList<InscriptionResumeDto>> resultat =
            await new ListerInscriptionsApprenant(_apprenants, _inscriptions, _horloge, FauxPerimetre.Tous).ExecuterAsync(_aicha.Id);

        IReadOnlyList<InscriptionResumeDto> resumes = resultat.Valeur!;
        Assert.Equal([actuelle.Id, ancienne.Id], resumes.Select(r => r.Id));

        InscriptionResumeDto premiere = resumes[0];
        Assert.Equal(_anglaisB1.LangueId, premiere.LangueId);
        Assert.Equal(Niveau.B1, premiere.Niveau);
        Assert.Equal(StatutInscription.Active, premiere.Statut);
        // Le résumé reprend exactement les chiffres de la fiche complète.
        InscriptionDto fiche = (await new ObtenirInscription(_inscriptions, _horloge, FauxPerimetre.Tous).ExecuterAsync(actuelle.Id)).Valeur!;
        Assert.Equal(fiche.ResteAPayer, premiere.ResteAPayer);
        Assert.True(premiere.ResteAPayer > 0);
        Assert.Equal(fiche.Echeances.Count(e => e.EnRetard), premiere.EcheancesEnRetard);
        Assert.True(premiere.EcheancesEnRetard > 0);
        Assert.Equal(fiche.ProchaineDateEcheance, premiere.ProchaineDateEcheance);
    }

    [Fact]
    public async Task Les_inscriptions_d_un_apprenant_d_un_autre_site_sont_introuvables()
    {
        Resultat<IReadOnlyList<InscriptionResumeDto>> resultat =
            await new ListerInscriptionsApprenant(_apprenants, _inscriptions, _horloge, new FauxPerimetre(_bastos.Id)).ExecuterAsync(_aicha.Id);

        Assert.Equal("introuvable", resultat.Erreur!.Code);
    }
}
