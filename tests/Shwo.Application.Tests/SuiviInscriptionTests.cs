using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Common;
using Shwo.Application.Inscriptions;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>
/// Consultation d'une inscription, annulation d'un paiement, suspension, reprise et fin.
/// </summary>
public class SuiviInscriptionTests
{
    private readonly FauxInscriptionDepot _inscriptions = new();
    private readonly FausseUniteDeTravail _uniteDeTravail = new();

    // Le 20 mars 2027 à 10 h, heure de Douala.
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 3, 20, 9, 0, 0, TimeSpan.Zero));

    private readonly Inscription _inscription;

    public SuiviInscriptionTests()
    {
        Tarif anglaisB1 = Tarif.Creer(Guid.NewGuid(), Guid.NewGuid(), Niveau.B1, Montant.Creer(25_000m));
        _inscription = Inscription.Creer(Guid.NewGuid(), Guid.NewGuid(), anglaisB1, Montant.Creer(10_000m), new DateOnly(2027, 3, 20));
        _inscriptions.Ajouter(_inscription);
    }

    private ObtenirInscription Obtenir() => new(_inscriptions, _horloge, FauxPerimetre.Tous);

    private AnnulerPaiement Annuler() => new(_inscriptions, _uniteDeTravail, _horloge, FauxPerimetre.Tous, NullLogger<AnnulerPaiement>.Instance);

    private ChangerStatutInscription ChangerStatut() => new(_inscriptions, _uniteDeTravail, _horloge, FauxPerimetre.Tous);

    [Fact]
    public async Task La_consultation_montre_les_echeances_a_jour_et_la_repartition_des_paiements()
    {
        _inscription.EnregistrerPaiement(Montant.Creer(20_000m), ModePaiement.Especes, null, new DateOnly(2027, 3, 20));
        _horloge.Advance(TimeSpan.FromDays(31)); // 20 avril : la 2e mensualité est due.

        Resultat<InscriptionDto> resultat = await Obtenir().ExecuterAsync(_inscription.Id);

        InscriptionDto dto = resultat.Valeur!;
        Assert.Equal(60_000m, dto.TotalDu);
        Assert.Equal(40_000m, dto.ResteAPayer);
        Assert.Equal(3, dto.Echeances.Count);
        Assert.True(dto.Echeances[0].EstSoldee);                  // frais d'inscription : 10 000
        Assert.Equal(10_000m, dto.Echeances[1].MontantPaye);      // 1re mensualité payée en partie
        Assert.Equal(new DateOnly(2027, 5, 20), dto.ProchaineDateEcheance);
    }

    [Fact]
    public async Task La_consultation_signale_les_echeances_en_retard_apres_le_delai_de_grace()
    {
        _horloge.Advance(TimeSpan.FromDays(8)); // 28 mars : plus de 7 jours après le 20 mars.

        InscriptionDto dto = (await Obtenir().ExecuterAsync(_inscription.Id)).Valeur!;

        Assert.All(dto.Echeances, e => Assert.True(e.EnRetard));
    }

    [Fact]
    public async Task La_consultation_n_enregistre_rien()
    {
        _horloge.Advance(TimeSpan.FromDays(31));

        await Obtenir().ExecuterAsync(_inscription.Id);

        Assert.Equal(0, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Consulter_une_inscription_inconnue_est_refuse()
    {
        Resultat<InscriptionDto> resultat = await Obtenir().ExecuterAsync(Guid.NewGuid());

        Assert.Equal("introuvable", resultat.Erreur!.Code);
    }

    [Fact]
    public async Task Annuler_un_paiement_le_retire_du_total_paye()
    {
        Paiement paiement = _inscription.EnregistrerPaiement(
            Montant.Creer(35_000m), ModePaiement.MtnMobileMoney, "MP-1234", new DateOnly(2027, 3, 20));

        Resultat<InscriptionDto> resultat = await Annuler().ExecuterAsync(
            new AnnulerPaiementCommande(_inscription.Id, paiement.Id, "Transaction refusée par l'opérateur"));

        Assert.Equal(35_000m, resultat.Valeur!.ResteAPayer);
        Assert.True(Assert.Single(resultat.Valeur.Paiements).EstAnnule);
        Assert.Equal(1, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Annuler_un_paiement_inconnu_est_refuse()
    {
        Resultat<InscriptionDto> resultat = await Annuler().ExecuterAsync(
            new AnnulerPaiementCommande(_inscription.Id, Guid.NewGuid(), "Erreur de saisie"));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
        Assert.Equal(0, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Suspendre_facture_d_abord_les_mois_deja_commences()
    {
        _horloge.Advance(TimeSpan.FromDays(31)); // 20 avril

        Resultat<InscriptionDto> resultat = await ChangerStatut().SuspendreAsync(_inscription.Id);

        Assert.Equal(StatutInscription.Suspendue, resultat.Valeur!.Statut);
        Assert.Equal(60_000m, resultat.Valeur.TotalDu);
    }

    [Fact]
    public async Task Reprendre_relance_la_facturation_a_la_date_du_jour()
    {
        await ChangerStatut().SuspendreAsync(_inscription.Id);
        _horloge.Advance(TimeSpan.FromDays(60)); // 19 mai : la suspension a couvert avril.

        Resultat<InscriptionDto> resultat = await ChangerStatut().ReprendreAsync(_inscription.Id);

        Assert.Equal(StatutInscription.Active, resultat.Valeur!.Statut);
        Assert.Equal(60_000m, resultat.Valeur.TotalDu); // frais + mars + reprise du 19 mai
        Assert.Equal(new DateOnly(2027, 6, 19), resultat.Valeur.ProchaineDateEcheance);
    }

    [Fact]
    public async Task Terminer_sans_date_termine_aujourd_hui()
    {
        Resultat<InscriptionDto> resultat = await ChangerStatut().TerminerAsync(_inscription.Id, null);

        Assert.Equal(StatutInscription.Terminee, resultat.Valeur!.Statut);
        Assert.Equal(new DateOnly(2027, 3, 20), resultat.Valeur.DateFin);
    }

    [Fact]
    public async Task Terminer_a_une_date_passee_ne_facture_pas_les_mois_suivants()
    {
        _horloge.Advance(TimeSpan.FromDays(61)); // 20 mai

        Resultat<InscriptionDto> resultat = await ChangerStatut().TerminerAsync(_inscription.Id, new DateOnly(2027, 4, 10));

        Assert.Equal(35_000m, resultat.Valeur!.TotalDu); // frais + mars seulement
    }

    [Fact]
    public async Task Changer_le_statut_d_une_inscription_inconnue_est_refuse()
    {
        Resultat<InscriptionDto> resultat = await ChangerStatut().SuspendreAsync(Guid.NewGuid());

        Assert.Equal("introuvable", resultat.Erreur!.Code);
    }
}
