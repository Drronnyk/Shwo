using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Encaissements;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;
using Shwo.Domain.Ventes;

namespace Shwo.Application.Tests;

/// <summary>Le point de caisse : ce qui est entré un jour donné sur un site, cours et documents, mode par mode.</summary>
public class PointDeCaisseTests
{
    private static readonly Guid Akwa = Guid.NewGuid();
    private static readonly Guid Bastos = Guid.NewGuid();
    private static readonly DateOnly LeJour = new(2027, 5, 20);

    private readonly FauxApprenantDepot _apprenants = new();
    private readonly FauxInscriptionDepot _inscriptions = new();
    private readonly FauxVenteComptoirDepot _ventes = new();
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 5, 20, 9, 0, 0, TimeSpan.Zero));

    private Task<PointDeCaisseDto> Obtenir(Guid? siteId, DateOnly? date = null, Guid? siteImpose = null) =>
        new ObtenirPointDeCaisse(_apprenants, _inscriptions, _ventes, _horloge, new FauxPerimetre(siteImpose))
            .ExecuterAsync(new PointDeCaisseRequete(siteId, date));

    private Inscription Inscrire(Guid site)
    {
        Apprenant aicha = Apprenant.Creer("Mbarga", "Aïcha", Telephone.Creer("677123456"), null, LangueInterface.Francais, site);
        _apprenants.Ajouter(aicha);
        Tarif tarif = Tarif.Creer(Guid.NewGuid(), site, Niveau.B1, Montant.Creer(75_000m));
        Inscription inscription = Inscription.Creer(aicha.Id, site, tarif, Montant.Zero, new DateOnly(2027, 5, 1), 12);
        _inscriptions.Ajouter(inscription);
        return inscription;
    }

    [Fact]
    public async Task Le_point_du_jour_additionne_cours_et_documents_par_mode_sans_les_annulations()
    {
        Inscription aicha = Inscrire(Akwa);
        aicha.EnregistrerPaiement(Montant.Creer(20_000m), ModePaiement.Especes, null, LeJour);
        aicha.EnregistrerPaiement(Montant.Creer(99_000m), ModePaiement.Especes, null, LeJour.AddDays(-1));
        Paiement errone = aicha.EnregistrerPaiement(Montant.Creer(50_000m), ModePaiement.Especes, null, LeJour);
        aicha.AnnulerPaiement(errone.Id, "Montant mal saisi");
        aicha.VendreDocument(Guid.NewGuid(), "Headway B1", Montant.Creer(12_000m), 1, ModePaiement.OrangeMoney, "OM-1", LeJour);
        _ventes.Ajouter(VenteComptoir.Creer(
            _apprenants.Apprenants[0], Akwa, Guid.NewGuid(), "Menschen", Montant.Creer(8_000m), 2, ModePaiement.Especes, null, LeJour));
        Inscrire(Bastos).EnregistrerPaiement(Montant.Creer(1_000m), ModePaiement.Especes, null, LeJour);

        PointDeCaisseDto point = await Obtenir(Akwa);

        Assert.Equal(LeJour, point.Date);
        Assert.Equal(new TotauxCaisseDto(48_000m, 36_000m, 12_000m, 0m, 0m, 3), point.Totaux);
        Assert.Equal(point.Totaux, Assert.Single(point.ParPersonne).Totaux);
        // L'opération annulée se voit, pour pointer les reçus, mais ne compte pas.
        Assert.Equal(4, point.Lignes.Count);
        Assert.Equal(50_000m, Assert.Single(point.Lignes, l => l.EstAnnulee).Montant);
        Assert.All(point.Lignes, l => Assert.Equal("Aïcha Mbarga", l.Payeur));
    }

    [Fact]
    public async Task On_relit_un_autre_jour_et_une_secretaire_reste_sur_son_site()
    {
        Inscrire(Akwa).EnregistrerPaiement(Montant.Creer(5_000m), ModePaiement.Especes, null, LeJour.AddDays(-3));

        Assert.Equal(5_000m, (await Obtenir(Bastos, LeJour.AddDays(-3), siteImpose: Akwa)).Totaux.Total);
        Assert.Empty((await Obtenir(Akwa)).Lignes);
    }
}
