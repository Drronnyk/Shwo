using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Common;
using Shwo.Application.Inscriptions;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

public class InscriptionsTests
{
    private readonly FauxApprenantDepot _apprenants = new();
    private readonly FauxTarifDepot _tarifs = new();
    private readonly FauxInscriptionDepot _inscriptions = new();
    private readonly FausseUniteDeTravail _uniteDeTravail = new();

    // Le 20 mars 2027 à 10 h, heure de Douala.
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 3, 20, 9, 0, 0, TimeSpan.Zero));

    private readonly Apprenant _aicha = Apprenant.Creer(
        "Mbarga", "Aïcha", Telephone.Creer("677123456"), null, LangueInterface.Francais, Guid.NewGuid());

    private readonly Tarif _anglaisB1 = Tarif.Creer(
        Guid.NewGuid(), Niveau.B1, Montant.Creer(25_000m), Montant.Creer(10_000m));

    public InscriptionsTests()
    {
        _apprenants.Ajouter(_aicha);
        _tarifs.Tarifs.Add(_anglaisB1);
    }

    private InscrireApprenant Inscrire() => new(_apprenants, _tarifs, _inscriptions, _uniteDeTravail, _horloge, FauxPerimetre.Tous);

    private EnregistrerPaiement Payer() => new(_inscriptions, _uniteDeTravail, _horloge, FauxPerimetre.Tous, NullLogger<EnregistrerPaiement>.Instance);

    private async Task<Inscription> InscriptionDAicha()
    {
        Resultat<Guid> resultat = await Inscrire().ExecuterAsync(new InscrireApprenantCommande(_aicha.Id, _anglaisB1.Id, null));
        return Assert.Single(_inscriptions.Inscriptions, i => i.Id == resultat.Valeur);
    }

    [Fact]
    public async Task Sans_date_l_inscription_commence_aujourd_hui_dans_le_site_de_l_apprenant()
    {
        Inscription inscription = await InscriptionDAicha();

        Assert.Equal(new DateOnly(2027, 3, 20), inscription.DateDebut);
        Assert.Equal(_aicha.SiteId, inscription.SiteId);
        Assert.Equal(Montant.Creer(35_000m), inscription.ResteAPayer);
    }

    [Fact]
    public async Task La_date_du_jour_est_celle_de_Douala_et_non_celle_de_UTC()
    {
        _horloge.SetUtcNow(new DateTimeOffset(2027, 3, 20, 23, 30, 0, TimeSpan.Zero));

        Inscription inscription = await InscriptionDAicha();

        Assert.Equal(new DateOnly(2027, 3, 21), inscription.DateDebut);
    }

    [Fact]
    public async Task Une_date_de_debut_explicite_est_respectee()
    {
        DateOnly le1erAvril = new(2027, 4, 1);

        Resultat<Guid> resultat = await Inscrire().ExecuterAsync(
            new InscrireApprenantCommande(_aicha.Id, _anglaisB1.Id, le1erAvril));

        Assert.Equal(le1erAvril, _inscriptions.Inscriptions.Single(i => i.Id == resultat.Valeur).DateDebut);
    }

    [Fact]
    public async Task Inscrire_un_apprenant_ou_un_tarif_inconnu_est_refuse()
    {
        Resultat<Guid> sansApprenant = await Inscrire().ExecuterAsync(
            new InscrireApprenantCommande(Guid.NewGuid(), _anglaisB1.Id, null));
        Resultat<Guid> sansTarif = await Inscrire().ExecuterAsync(
            new InscrireApprenantCommande(_aicha.Id, Guid.NewGuid(), null));

        Assert.Equal("introuvable", sansApprenant.Erreur!.Code);
        Assert.Equal("introuvable", sansTarif.Erreur!.Code);
        Assert.Empty(_inscriptions.Inscriptions);
    }

    [Fact]
    public async Task Un_paiement_est_date_du_jour_et_renvoie_le_reste_a_payer()
    {
        Inscription inscription = await InscriptionDAicha();

        Resultat<PaiementEnregistre> resultat = await Payer().ExecuterAsync(
            new EnregistrerPaiementCommande(inscription.Id, 20_000m, ModePaiement.OrangeMoney, "OM-4521"));

        Assert.True(resultat.EstSucces);
        Assert.Equal(15_000m, resultat.Valeur!.ResteAPayer);
        Paiement paiement = Assert.Single(inscription.Paiements);
        Assert.Equal(new DateOnly(2027, 3, 20), paiement.DatePaiement);
    }

    [Fact]
    public async Task Un_paiement_met_d_abord_les_mensualites_a_jour()
    {
        Inscription inscription = await InscriptionDAicha();
        _horloge.Advance(TimeSpan.FromDays(31));

        Resultat<PaiementEnregistre> resultat = await Payer().ExecuterAsync(
            new EnregistrerPaiementCommande(inscription.Id, 35_000m, ModePaiement.Especes, null));

        Assert.Equal(25_000m, resultat.Valeur!.ResteAPayer);
    }

    [Fact]
    public async Task Payer_une_inscription_inconnue_est_refuse()
    {
        Resultat<PaiementEnregistre> resultat = await Payer().ExecuterAsync(
            new EnregistrerPaiementCommande(Guid.NewGuid(), 1_000m, ModePaiement.Especes, null));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
    }
}
