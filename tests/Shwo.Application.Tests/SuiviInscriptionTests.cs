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
        // Anglais B1 : 75 000 FCFA le niveau, 12 semaines (fin le 12 juin), 10 000 FCFA de frais.
        Tarif anglaisB1 = Tarif.Creer(Guid.NewGuid(), Guid.NewGuid(), Niveau.B1, Montant.Creer(75_000m));
        _inscription = Inscription.Creer(Guid.NewGuid(), Guid.NewGuid(), anglaisB1, Montant.Creer(10_000m), new DateOnly(2027, 3, 20), 12);
        _inscriptions.Ajouter(_inscription);
    }

    private ObtenirInscription Obtenir() => new(_inscriptions, _horloge, FauxPerimetre.Tous);

    private AnnulerPaiement Annuler() => new(_inscriptions, _uniteDeTravail, _horloge, FauxPerimetre.Tous, NullLogger<AnnulerPaiement>.Instance);

    private ChangerStatutInscription ChangerStatut() => new(_inscriptions, _uniteDeTravail, _horloge, FauxPerimetre.Tous);

    [Fact]
    public async Task La_consultation_montre_le_prix_les_frais_la_fin_du_niveau_et_la_repartition_des_paiements()
    {
        _inscription.EnregistrerPaiement(Montant.Creer(20_000m), ModePaiement.Especes, null, new DateOnly(2027, 3, 20));
        _horloge.Advance(TimeSpan.FromDays(31));

        Resultat<InscriptionDto> resultat = await Obtenir().ExecuterAsync(_inscription.Id);

        InscriptionDto dto = resultat.Valeur!;
        Assert.Equal(75_000m, dto.Prix);
        Assert.Equal(10_000m, dto.FraisInscription);
        Assert.Equal(new DateOnly(2027, 6, 12), dto.DateFinNiveau);
        Assert.Equal(85_000m, dto.TotalDu);
        Assert.Equal(65_000m, dto.ResteAPayer);
        Assert.Equal(2, dto.Echeances.Count);
        Assert.True(dto.Echeances[0].EstSoldee);                  // frais d'inscription : 10 000
        Assert.Equal(10_000m, dto.Echeances[1].MontantPaye);      // prix du niveau payé en partie
        Assert.False(dto.Echeances[1].EnRetard);                  // le niveau n'est pas fini
    }

    [Fact]
    public async Task La_consultation_signale_les_echeances_en_retard_apres_le_delai_de_grace()
    {
        _horloge.Advance(TimeSpan.FromDays(92)); // 20 juin : plus de 7 jours après la fin du niveau, le 12 juin.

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

        Assert.Equal(85_000m, resultat.Valeur!.ResteAPayer);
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
    public async Task Suspendre_ne_change_pas_ce_qui_est_du()
    {
        _horloge.Advance(TimeSpan.FromDays(31)); // 20 avril

        Resultat<InscriptionDto> resultat = await ChangerStatut().SuspendreAsync(_inscription.Id);

        Assert.Equal(StatutInscription.Suspendue, resultat.Valeur!.Statut);
        Assert.Equal(85_000m, resultat.Valeur.TotalDu);
    }

    [Fact]
    public async Task Reprendre_remet_l_inscription_active_sans_rien_facturer_de_plus()
    {
        await ChangerStatut().SuspendreAsync(_inscription.Id);
        _horloge.Advance(TimeSpan.FromDays(60)); // 19 mai

        Resultat<InscriptionDto> resultat = await ChangerStatut().ReprendreAsync(_inscription.Id);

        Assert.Equal(StatutInscription.Active, resultat.Valeur!.Statut);
        Assert.Equal(85_000m, resultat.Valeur.TotalDu);
    }

    [Fact]
    public async Task Terminer_sans_date_termine_aujourd_hui()
    {
        Resultat<InscriptionDto> resultat = await ChangerStatut().TerminerAsync(_inscription.Id, null);

        Assert.Equal(StatutInscription.Terminee, resultat.Valeur!.Statut);
        Assert.Equal(new DateOnly(2027, 3, 20), resultat.Valeur.DateFin);
    }

    [Fact]
    public async Task Terminer_avant_la_fin_du_niveau_laisse_le_prix_du_niveau_du()
    {
        _horloge.Advance(TimeSpan.FromDays(61)); // 20 mai

        Resultat<InscriptionDto> resultat = await ChangerStatut().TerminerAsync(_inscription.Id, new DateOnly(2027, 4, 10));

        Assert.Equal(85_000m, resultat.Valeur!.TotalDu);
    }

    private Task<Resultat<InscriptionDto>> AnnulerInscriptionAsync(string motif = "Mauvais niveau") =>
        new AnnulerInscription(_inscriptions, _uniteDeTravail, _horloge, FauxPerimetre.Tous, NullLogger<AnnulerInscription>.Instance)
            .ExecuterAsync(new AnnulerInscriptionCommande(_inscription.Id, motif));

    [Fact]
    public async Task Annuler_une_inscription_efface_ce_qui_est_du_et_garde_le_motif()
    {
        InscriptionDto dto = (await AnnulerInscriptionAsync()).Valeur!;

        Assert.Equal((StatutInscription.Annulee, "Mauvais niveau"), (dto.Statut, dto.MotifAnnulation));
        Assert.Equal((0m, 0m), (dto.TotalDu, dto.ResteAPayer));
        Assert.Empty(dto.Echeances);
        Assert.Equal(75_000m, dto.Prix);
        Assert.Equal(1, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Une_inscription_payee_ne_s_annule_pas_avant_ses_paiements()
    {
        _inscription.EnregistrerPaiement(Montant.Creer(5_000m), ModePaiement.Especes, null, new DateOnly(2027, 3, 20));

        await Assert.ThrowsAsync<InvalidOperationException>(() => AnnulerInscriptionAsync());

        Assert.Equal(0, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Changer_le_statut_d_une_inscription_inconnue_est_refuse()
    {
        Resultat<InscriptionDto> resultat = await ChangerStatut().SuspendreAsync(Guid.NewGuid());

        Assert.Equal("introuvable", resultat.Erreur!.Code);
    }
}
