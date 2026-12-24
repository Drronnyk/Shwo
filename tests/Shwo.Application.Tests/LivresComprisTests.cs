using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Common;
using Shwo.Application.Documents;
using Shwo.Application.Inscriptions;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Documents;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>La remise d'un livre compris dans les frais : rien à payer, mais un exemplaire sort du stock du site.</summary>
public class LivresComprisTests
{
    private readonly FauxInscriptionDepot _inscriptions = new();
    private readonly FauxDocumentDepot _documents = new();
    private readonly FauxSiteDepot _sites = new();
    private readonly FausseUniteDeTravail _uniteDeTravail = new();
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 3, 22, 9, 30, 0, TimeSpan.Zero));

    private readonly Site _akwa = Site.Creer("Akwa", "Douala");
    private readonly Document _menschen = Document.Creer("Menschen A1", null, null, Montant.Creer(15_000m));
    private readonly Inscription _inscription;
    private readonly LivreCompris _livre;

    public LivresComprisTests()
    {
        _sites.Ajouter(_akwa);
        _documents.Ajouter(_menschen);
        Tarif tarif = Tarif.Creer(Guid.NewGuid(), _akwa.Id, Niveau.A1, Montant.Creer(60_000m));
        _inscription = Inscription.Creer(Guid.NewGuid(), _akwa.Id, tarif, Montant.Zero, new DateOnly(2027, 3, 22), 12);
        _livre = _inscription.ComprendreLivre(_menschen.Id, _menschen.Titre);
        _inscriptions.Ajouter(_inscription);
    }

    private Task<Resultat<InscriptionDto>> RemettreAsync(Guid? siteImpose = null) =>
        new RemettreLivreCompris(_inscriptions, _documents, _sites, _uniteDeTravail, _horloge, new FauxPerimetre(siteImpose))
            .ExecuterAsync(_inscription.Id, _livre.Id);

    private Task<Resultat<InscriptionDto>> AnnulerAsync(Guid? siteImpose = null) =>
        new AnnulerRemiseLivre(_inscriptions, _documents, _uniteDeTravail, _horloge, new FauxPerimetre(siteImpose))
            .ExecuterAsync(_inscription.Id, _livre.Id);

    [Fact]
    public async Task Le_livre_remis_sort_du_stock_sans_vente_ni_dette()
    {
        _menschen.MettreEnStock(_akwa.Id, 2, _horloge.GetUtcNow());

        InscriptionDto dossier = (await RemettreAsync(_akwa.Id)).Valeur!;

        Assert.Equal(new DateOnly(2027, 3, 22), Assert.Single(dossier.LivresCompris).RemisLe);
        Assert.Empty(dossier.Ventes);
        Assert.Equal(60_000m, dossier.TotalDu);
        Assert.Equal(1, _menschen.QuantiteEnStock(_akwa.Id));
        MouvementStock sortie = _menschen.Mouvements[^1];
        Assert.Equal((TypeMouvementStock.Remise, 1, (Guid?)_livre.Id), (sortie.Type, sortie.StockApres, sortie.LivreComprisId));
    }

    [Fact]
    public async Task Epuise_il_reste_a_remettre_et_rien_n_est_enregistre()
    {
        Resultat<InscriptionDto> resultat = await RemettreAsync();

        Assert.Equal("Il n'y a plus aucun exemplaire de « Menschen A1 » à Akwa.", resultat.Erreur!.Message);
        Assert.Null(_livre.RemisLe);
        Assert.Equal(0, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Il_ne_se_remet_pas_deux_fois()
    {
        _menschen.MettreEnStock(_akwa.Id, 5, _horloge.GetUtcNow());
        await RemettreAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => RemettreAsync());

        Assert.Equal(4, _menschen.QuantiteEnStock(_akwa.Id));
    }

    [Fact]
    public async Task Retire_du_catalogue_un_livre_promis_se_remet_quand_meme()
    {
        _menschen.MettreEnStock(_akwa.Id, 1, _horloge.GetUtcNow());
        _menschen.Retirer();

        Assert.True((await RemettreAsync()).EstSucces);
    }

    [Fact]
    public async Task Une_remise_annulee_rend_l_exemplaire_au_stock()
    {
        _menschen.MettreEnStock(_akwa.Id, 1, _horloge.GetUtcNow());
        await RemettreAsync();

        InscriptionDto dossier = (await AnnulerAsync()).Valeur!;

        Assert.Null(dossier.LivresCompris[0].RemisLe);
        Assert.Equal(1, _menschen.QuantiteEnStock(_akwa.Id));
        Assert.Equal(TypeMouvementStock.RetourRemise, _menschen.Mouvements[^1].Type);
    }

    [Fact]
    public async Task La_secretaire_d_un_autre_site_ne_touche_a_rien()
    {
        Guid ailleurs = Guid.NewGuid();
        Assert.Equal("introuvable", (await RemettreAsync(ailleurs)).Erreur!.Code);
        Assert.Equal("introuvable", (await AnnulerAsync(ailleurs)).Erreur!.Code);

        _documents.Sorties.AddRange([new SortiesSiteDto(_akwa.Id, 3, 1, 0), new SortiesSiteDto(ailleurs, 2, 0, 4)]);
        Assert.Equal(
            [new SortiesSiteDto(ailleurs, 2, 0, 4)],
            (await new CompterSortiesDocument(_documents, new FauxPerimetre(ailleurs)).ExecuterAsync(_menschen.Id)).Valeur!);
    }
}
