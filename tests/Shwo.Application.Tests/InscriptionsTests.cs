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

    private static readonly Guid Akwa = Guid.NewGuid();

    private readonly FauxLangueDepot _langues = new();

    private readonly Apprenant _aicha = Apprenant.Creer(
        "Mbarga", "Aïcha", Telephone.Creer("677123456"), null, LangueInterface.Francais, Akwa);

    // L'anglais, ouvert à Akwa, en A1 (12 semaines) et B1 (10 semaines), avec 10 000 FCFA de frais. Seul B1 a un prix.
    private readonly Langue _anglais = Langue.Creer("Anglais", "en", fraisInscription: Montant.Creer(10_000m));
    private readonly Tarif _anglaisB1;

    public InscriptionsTests()
    {
        _anglais.DefinirNiveaux([(Niveau.A1, 12), (Niveau.B1, 10)]);
        _anglais.ActiverSur(Akwa);
        _langues.Ajouter(_anglais);
        _anglaisB1 = Tarif.Creer(_anglais.Id, Akwa, Niveau.B1, Montant.Creer(75_000m));
        _apprenants.Ajouter(_aicha);
        _tarifs.Tarifs.Add(_anglaisB1);
    }

    private InscrireApprenant Inscrire() =>
        new(_apprenants, _langues, _tarifs, _inscriptions, _uniteDeTravail, _horloge, FauxPerimetre.Tous, new FauxSiteDepot());

    private EnregistrerPaiement Payer() => new(_inscriptions, _uniteDeTravail, _horloge, FauxPerimetre.Tous, NullLogger<EnregistrerPaiement>.Instance);

    private async Task<Inscription> InscriptionDAicha()
    {
        Resultat<Guid> resultat = await Inscrire().ExecuterAsync(new InscrireApprenantCommande(_aicha.Id, _anglais.Id, Niveau.B1, null));
        return Assert.Single(_inscriptions.Inscriptions, i => i.Id == resultat.Valeur);
    }

    [Fact]
    public async Task Sans_date_l_inscription_commence_aujourd_hui_dans_le_site_de_l_apprenant()
    {
        Inscription inscription = await InscriptionDAicha();

        Assert.Equal(new DateOnly(2027, 3, 20), inscription.DateDebut);
        Assert.Equal(_aicha.SiteId, inscription.SiteId);
        Assert.Equal(Montant.Creer(85_000m), inscription.ResteAPayer);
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
            new InscrireApprenantCommande(_aicha.Id, _anglais.Id, Niveau.B1, le1erAvril));

        Assert.Equal(le1erAvril, _inscriptions.Inscriptions.Single(i => i.Id == resultat.Valeur).DateDebut);
    }

    [Fact]
    public async Task Inscrire_un_apprenant_ou_a_une_langue_inconnue_est_refuse()
    {
        Resultat<Guid> sansApprenant = await Inscrire().ExecuterAsync(
            new InscrireApprenantCommande(Guid.NewGuid(), _anglais.Id, Niveau.B1, null));
        Resultat<Guid> sansLangue = await Inscrire().ExecuterAsync(
            new InscrireApprenantCommande(_aicha.Id, Guid.NewGuid(), Niveau.B1, null));

        Assert.Equal("introuvable", sansApprenant.Erreur!.Code);
        Assert.Equal("introuvable", sansLangue.Erreur!.Code);
        Assert.Empty(_inscriptions.Inscriptions);
    }

    [Fact]
    public async Task L_inscription_copie_le_prix_du_site_et_les_frais_et_la_duree_du_niveau_de_la_langue()
    {
        Inscription inscription = await InscriptionDAicha();

        Assert.Equal(Montant.Creer(75_000m), inscription.Prix);
        Assert.Equal(Montant.Creer(10_000m), inscription.FraisInscription);
        Assert.Equal(new DateOnly(2027, 5, 29), inscription.DateFinNiveau);
        Assert.Equal(_anglais.Id, inscription.LangueId);
        Assert.Equal(Niveau.B1, inscription.Niveau);
    }

    [Fact]
    public async Task Une_langue_fermee_sur_le_site_de_l_apprenant_est_refusee()
    {
        _anglais.DesactiverSur(Akwa);

        Resultat<Guid> resultat = await Inscrire().ExecuterAsync(new InscrireApprenantCommande(_aicha.Id, _anglais.Id, Niveau.B1, null));

        Assert.Equal("saisie-invalide", resultat.Erreur!.Code);
        Assert.Contains("pas ouverte", resultat.Erreur.Message);
        Assert.Empty(_inscriptions.Inscriptions);
    }

    [Fact]
    public async Task Un_niveau_que_la_langue_ne_propose_pas_est_refuse()
    {
        Resultat<Guid> resultat = await Inscrire().ExecuterAsync(new InscrireApprenantCommande(_aicha.Id, _anglais.Id, Niveau.C2, null));

        Assert.Equal("saisie-invalide", resultat.Erreur!.Code);
        Assert.Contains("C2", resultat.Erreur.Message);
    }

    [Fact]
    public async Task Un_niveau_sans_prix_sur_le_site_est_refuse()
    {
        Resultat<Guid> resultat = await Inscrire().ExecuterAsync(new InscrireApprenantCommande(_aicha.Id, _anglais.Id, Niveau.A1, null));

        Assert.Equal("saisie-invalide", resultat.Erreur!.Code);
        Assert.Contains("pas encore de prix", resultat.Erreur.Message);
        Assert.Empty(_inscriptions.Inscriptions);
    }

    [Fact]
    public async Task Un_paiement_est_date_du_jour_et_renvoie_le_reste_a_payer()
    {
        Inscription inscription = await InscriptionDAicha();

        Resultat<PaiementEnregistre> resultat = await Payer().ExecuterAsync(
            new EnregistrerPaiementCommande(inscription.Id, 20_000m, ModePaiement.OrangeMoney, "OM-4521"));

        Assert.True(resultat.EstSucces);
        Assert.Equal(65_000m, resultat.Valeur!.ResteAPayer);
        Paiement paiement = Assert.Single(inscription.Paiements);
        Assert.Equal(new DateOnly(2027, 3, 20), paiement.DatePaiement);
    }

    [Fact]
    public async Task Le_prix_du_niveau_se_paie_en_plusieurs_fois_sans_echeancier()
    {
        Inscription inscription = await InscriptionDAicha();
        await Payer().ExecuterAsync(new EnregistrerPaiementCommande(inscription.Id, 35_000m, ModePaiement.Especes, null));
        _horloge.Advance(TimeSpan.FromDays(31));

        Resultat<PaiementEnregistre> resultat = await Payer().ExecuterAsync(
            new EnregistrerPaiementCommande(inscription.Id, 30_000m, ModePaiement.Especes, null));

        Assert.Equal(20_000m, resultat.Valeur!.ResteAPayer);
        Assert.Empty(inscription.Impayes(new DateOnly(2027, 4, 20)));
    }

    [Fact]
    public async Task Payer_une_inscription_inconnue_est_refuse()
    {
        Resultat<PaiementEnregistre> resultat = await Payer().ExecuterAsync(
            new EnregistrerPaiementCommande(Guid.NewGuid(), 1_000m, ModePaiement.Especes, null));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
    }
}
