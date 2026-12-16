using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Common;
using Shwo.Application.Inscriptions;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

public class RecuTests
{
    private readonly FauxInscriptionDepot _inscriptions = new();
    private readonly FauxApprenantDepot _apprenants = new();
    private readonly FauxSiteDepot _sites = new();
    private readonly FauxLangueDepot _langues = new();
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 3, 20, 9, 0, 0, TimeSpan.Zero));

    private readonly Inscription _inscription;
    private readonly Paiement _paiement;

    public RecuTests()
    {
        Site akwa = Site.Creer("Akwa", "Douala");
        Langue anglais = Langue.Creer("Anglais", "en");
        Apprenant aicha = Apprenant.Creer(
            "Mbarga", "Aïcha", Telephone.Creer("677123456"), null, LangueInterface.Francais, akwa.Id);
        Tarif tarif = Tarif.Creer(anglais.Id, Guid.NewGuid(), Niveau.B1, Montant.Creer(25_000m));

        _sites.Sites.Add(akwa);
        _langues.Langues.Add(anglais);
        _apprenants.Ajouter(aicha);

        _inscription = Inscription.Creer(aicha.Id, akwa.Id, tarif, Montant.Creer(10_000m), new DateOnly(2027, 3, 20), 4);
        _paiement = _inscription.EnregistrerPaiement(
            Montant.Creer(20_000m), ModePaiement.OrangeMoney, "OM-4521", new DateOnly(2027, 3, 20));
        _inscriptions.Ajouter(_inscription);
    }

    private readonly FauxCentreDepot _centres = new();
    private readonly Shwo.Domain.Centres.Centre _centre = Shwo.Domain.Centres.Centre.Creer("BingDeutsch", DateTimeOffset.UnixEpoch);

    private ObtenirRecu Obtenir()
    {
        if (!_centres.Centres.Contains(_centre))
        {
            _centres.Centres.Add(_centre);
        }

        return new(_inscriptions, _apprenants, _sites, _langues, FauxPerimetre.Tous, _centres, new FauxCentreCourant(_centre.Id));
    }

    [Fact]
    public async Task Le_recu_porte_en_tete_le_nom_et_les_mentions_du_centre()
    {
        _centre.ModifierInformations("BingDeutsch", "Rue Joss, Akwa", null, "contact@bingdeutsch.cm", "Frais non remboursables.");

        RecuDto recu = (await Obtenir().ExecuterAsync(_inscription.Id, _paiement.Id)).Valeur!;

        Assert.Equal("BingDeutsch", recu.Centre!.Nom);
        Assert.Equal("Rue Joss, Akwa", recu.Centre.Adresse);
        Assert.Equal("Frais non remboursables.", recu.Centre.MentionsRecu);
        Assert.False(recu.Centre.ALogo);
    }

    [Fact]
    public async Task Le_recu_reprend_l_apprenant_le_site_la_formation_et_le_paiement()
    {
        Resultat<RecuDto> resultat = await Obtenir().ExecuterAsync(_inscription.Id, _paiement.Id);

        RecuDto recu = resultat.Valeur!;
        Assert.Equal("Aïcha Mbarga", recu.Apprenant);
        Assert.Equal("+237677123456", recu.Telephone);
        Assert.Equal("Akwa", recu.Site);
        Assert.Equal("Anglais", recu.Langue);
        Assert.Equal(Niveau.B1, recu.Niveau);
        Assert.Equal(20_000m, recu.Montant);
        Assert.Equal("OM-4521", recu.Reference);
        Assert.Equal(15_000m, recu.ResteAPayer);
    }

    [Fact]
    public async Task Le_numero_affiche_est_complete_par_des_zeros()
    {
        RecuDto recu = (await Obtenir().ExecuterAsync(_inscription.Id, _paiement.Id)).Valeur!;

        Assert.Equal("REC-000000", recu.Numero); // 0 : le faux dépôt ne passe pas par PostgreSQL
    }

    [Fact]
    public async Task Le_recu_d_un_paiement_annule_le_signale()
    {
        _inscription.AnnulerPaiement(_paiement.Id, "Transaction refusée");

        RecuDto recu = (await Obtenir().ExecuterAsync(_inscription.Id, _paiement.Id)).Valeur!;

        Assert.True(recu.EstAnnule);
        Assert.Equal("Transaction refusée", recu.MotifAnnulation);
    }

    [Fact]
    public async Task Un_recu_d_inscription_ou_de_paiement_inconnu_est_refuse()
    {
        Resultat<RecuDto> sansInscription = await Obtenir().ExecuterAsync(Guid.NewGuid(), _paiement.Id);
        Resultat<RecuDto> sansPaiement = await Obtenir().ExecuterAsync(_inscription.Id, Guid.NewGuid());

        Assert.Equal("introuvable", sansInscription.Erreur!.Code);
        Assert.Equal("introuvable", sansPaiement.Erreur!.Code);
    }
}
