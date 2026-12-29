using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Common;
using Shwo.Application.Inscriptions;
using Shwo.Application.Tests.Fakes;
using Shwo.Application.Ventes;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Documents;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>
/// Une transaction Mobile Money ou un virement ne paie qu'une fois un cours. Elle peut couvrir aussi les documents
/// de la même personne : le cours et son livre se règlent souvent ensemble.
/// </summary>
public class ReferencesPaiementTests
{
    private readonly FauxInscriptionDepot _inscriptions = new();
    private readonly FauxVenteComptoirDepot _ventes = new();
    private readonly FauxDocumentDepot _documents = new();
    private readonly FauxSiteDepot _sites = new();
    private readonly FauxApprenantDepot _apprenants = new();
    private readonly FausseUniteDeTravail _uniteDeTravail = new();
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 3, 22, 9, 30, 0, TimeSpan.Zero));

    private readonly Site _akwa = Site.Creer("Akwa", "Douala");
    private readonly Apprenant _paul;
    private readonly Apprenant _rose;
    private readonly Inscription _dePaul;
    private readonly Inscription _deRose;
    private readonly Document _menschen = Document.Creer("Menschen A1", null, null, Montant.Creer(15_000m));

    public ReferencesPaiementTests()
    {
        _sites.Ajouter(_akwa);
        _paul = Apprenant.Creer("Ndongo", "Paul", Telephone.Creer("677001122"), null, LangueInterface.Francais, _akwa.Id);
        _rose = Apprenant.Creer("Éto", "Rose", Telephone.Creer("699887766"), null, LangueInterface.Francais, _akwa.Id);
        _apprenants.Ajouter(_paul);
        _apprenants.Ajouter(_rose);
        _dePaul = Inscrire(_paul);
        _deRose = Inscrire(_rose);
        _menschen.MettreEnStock(_akwa.Id, 10, _horloge.GetUtcNow());
        _documents.Ajouter(_menschen);
    }

    private Inscription Inscrire(Apprenant apprenant)
    {
        Tarif tarif = Tarif.Creer(Guid.NewGuid(), _akwa.Id, Niveau.A1, Montant.Creer(60_000m));
        Inscription inscription = Inscription.Creer(apprenant.Id, _akwa.Id, tarif, Montant.Zero, new DateOnly(2027, 3, 22), 12);
        _inscriptions.Ajouter(inscription);
        return inscription;
    }

    private FauxReferencePaiementDepot References() => new(_inscriptions, _ventes);

    private Task<Resultat<PaiementEnregistre>> EncaisserAsync(Inscription inscription, string? reference, ModePaiement mode = ModePaiement.OrangeMoney, bool partagee = false) =>
        new EnregistrerPaiement(
                _inscriptions, _uniteDeTravail, _horloge, FauxPerimetre.Tous, new FauxCentreDepot(), new FauxCentreCourant(null),
                References(), NullLogger<EnregistrerPaiement>.Instance)
            .ExecuterAsync(new EnregistrerPaiementCommande(inscription.Id, 20_000m, mode, reference, partagee));

    private Task<Resultat<VenteEnregistree>> VendreAsync(Inscription inscription, string reference) =>
        new VendreDocument(
                _inscriptions, _documents, _sites, _uniteDeTravail, _horloge, FauxPerimetre.Tous, new FauxCentreDepot(),
                new FauxCentreCourant(null), References(), NullLogger<VendreDocument>.Instance)
            .ExecuterAsync(new VendreDocumentCommande(inscription.Id, _menschen.Id, 1, ModePaiement.OrangeMoney, reference));

    private Task<Resultat<VenteEnregistree>> VendreAuComptoirAsync(Apprenant acheteur, string reference) =>
        new VendreAuComptoir(
                _ventes, _documents, _apprenants, _sites, _uniteDeTravail, _horloge, FauxPerimetre.Tous, new FauxCentreDepot(),
                new FauxCentreCourant(null), References(), NullLogger<VendreAuComptoir>.Instance)
            .ExecuterAsync(new VendreAuComptoirCommande(_akwa.Id, _menschen.Id, acheteur.Id, 1, ModePaiement.OrangeMoney, reference));

    [Fact]
    public async Task Une_reference_deja_encaissee_est_refusee_en_nommant_le_recu()
    {
        await EncaisserAsync(_dePaul, "MP250108.1234.A56789");

        Resultat<PaiementEnregistre> autre = await EncaisserAsync(_deRose, " mp250108.1234.a56789 ");

        Assert.Equal("reference-partagee", autre.Erreur!.Code);
        Assert.Contains("REC-000000", autre.Erreur.Message);
        Assert.Empty(_deRose.Paiements);
        Assert.False((await EncaisserAsync(_dePaul, "MP250108.1234.A56789", ModePaiement.MtnMobileMoney)).EstSucces);
        Assert.Equal(1, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Un_seul_virement_pour_deux_personnes_passe_une_fois_confirme()
    {
        await EncaisserAsync(_dePaul, "OM-1");

        Assert.True((await EncaisserAsync(_deRose, "OM-1", partagee: true)).EstSucces);
        // La confirmation ne permet pas d'encaisser deux fois la même personne.
        Assert.Equal("conflit", (await EncaisserAsync(_deRose, "OM-1", partagee: true)).Erreur!.Code);
    }

    [Fact]
    public async Task La_reference_d_un_paiement_annule_ressert()
    {
        await EncaisserAsync(_dePaul, "OM-1");
        _dePaul.AnnulerPaiement(_dePaul.Paiements[0].Id, "Mauvais dossier");

        Assert.True((await EncaisserAsync(_deRose, "OM-1")).EstSucces);
    }

    [Fact]
    public async Task Les_especes_n_ont_pas_de_reference_a_verifier()
    {
        await EncaisserAsync(_dePaul, null, ModePaiement.Especes);

        Assert.True((await EncaisserAsync(_dePaul, null, ModePaiement.Especes)).EstSucces);
    }

    [Fact]
    public async Task Une_reference_absente_reste_signalee_par_sa_propre_erreur() =>
        await Assert.ThrowsAsync<ArgumentException>(() => EncaisserAsync(_dePaul, " "));

    [Fact]
    public async Task Le_cours_et_les_livres_d_une_meme_personne_partagent_une_transaction()
    {
        await VendreAuComptoirAsync(_paul, "OM-1");

        Assert.True((await EncaisserAsync(_dePaul, "OM-1")).EstSucces);
        Assert.True((await VendreAsync(_dePaul, "OM-1")).EstSucces);
        Assert.True((await VendreAuComptoirAsync(_paul, "OM-1")).EstSucces);
        Assert.False((await EncaisserAsync(_dePaul, "OM-1")).EstSucces);
    }

    [Fact]
    public async Task La_transaction_d_une_autre_personne_est_refusee_pour_une_vente_aussi()
    {
        await EncaisserAsync(_dePaul, "OM-1");

        Assert.Equal("reference-partagee", (await VendreAsync(_deRose, "OM-1")).Erreur!.Code);
        Assert.Equal("reference-partagee", (await VendreAuComptoirAsync(_rose, "OM-1")).Erreur!.Code);
        Assert.Equal(10, _menschen.QuantiteEnStock(_akwa.Id));

        await VendreAuComptoirAsync(_rose, "OM-2");
        Assert.Equal("reference-partagee", (await EncaisserAsync(_dePaul, "OM-2")).Erreur!.Code);
    }

    [Fact]
    public async Task On_n_encaisse_plus_sur_une_inscription_annulee()
    {
        _dePaul.Annuler("Erreur", new DateOnly(2027, 3, 22));

        Assert.Equal("conflit", (await EncaisserAsync(_dePaul, "OM-1")).Erreur!.Code);
        Assert.Equal("conflit", (await VendreAsync(_dePaul, "OM-1")).Erreur!.Code);
    }
}
