using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Tests.Inscriptions;

public class InscriptionTests
{
    private static readonly Guid ApprenantId = Guid.NewGuid();
    private static readonly Guid SiteId = Guid.NewGuid();
    private static readonly DateOnly Le20Mars = new(2027, 3, 20);

    private static Tarif TarifAnglaisB1() =>
        Tarif.Creer(Guid.NewGuid(), SiteId, Niveau.B1, Montant.Creer(75_000m));

    private static Inscription InscriptionActive() =>
        Inscription.Creer(ApprenantId, SiteId, TarifAnglaisB1(), Montant.Creer(10_000m), Le20Mars, 12);

    [Fact]
    public void Une_nouvelle_inscription_est_active_et_copie_le_tarif()
    {
        Tarif tarif = TarifAnglaisB1();

        Inscription inscription = Inscription.Creer(ApprenantId, SiteId, tarif, Montant.Creer(10_000m), Le20Mars, 12);

        Assert.Equal(StatutInscription.Active, inscription.Statut);
        Assert.Equal(ApprenantId, inscription.ApprenantId);
        Assert.Equal(SiteId, inscription.SiteId);
        Assert.Equal(tarif.LangueId, inscription.LangueId);
        Assert.Equal(Niveau.B1, inscription.Niveau);
        Assert.Equal(Montant.Creer(75_000m), inscription.Prix);
        Assert.Equal(Montant.Creer(10_000m), inscription.FraisInscription);
        Assert.Equal(Le20Mars, inscription.DateDebut);
        Assert.Null(inscription.DateFin);
    }

    [Fact]
    public void Modifier_le_tarif_apres_coup_ne_change_pas_l_inscription()
    {
        Tarif tarif = TarifAnglaisB1();
        Inscription inscription = Inscription.Creer(ApprenantId, SiteId, tarif, Montant.Creer(10_000m), Le20Mars, 12);

        tarif.ModifierPrix(Montant.Creer(90_000m));

        Assert.Equal(Montant.Creer(75_000m), inscription.Prix);
        Assert.Equal(Montant.Creer(10_000m), inscription.FraisInscription);
    }

    [Fact]
    public void Une_inscription_sans_apprenant_sans_site_ou_sans_tarif_est_refusee()
    {
        Assert.Throws<ArgumentException>(() => Inscription.Creer(Guid.Empty, SiteId, TarifAnglaisB1(), Montant.Creer(10_000m), Le20Mars, 12));
        Assert.Throws<ArgumentException>(() => Inscription.Creer(ApprenantId, Guid.Empty, TarifAnglaisB1(), Montant.Creer(10_000m), Le20Mars, 12));
        Assert.Throws<ArgumentNullException>(() => Inscription.Creer(ApprenantId, SiteId, null!, Montant.Zero, Le20Mars, 12));
    }

    [Fact]
    public void Une_inscription_sans_date_de_debut_est_refusee()
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => Inscription.Creer(ApprenantId, SiteId, TarifAnglaisB1(), Montant.Creer(10_000m), default, 12));

        Assert.Contains("date de début", exception.Message);
    }

    [Fact]
    public void Une_inscription_active_peut_etre_suspendue_puis_reprendre()
    {
        Inscription inscription = InscriptionActive();

        inscription.Suspendre();
        Assert.Equal(StatutInscription.Suspendue, inscription.Statut);

        inscription.Reprendre(Le20Mars.AddDays(10));
        Assert.Equal(StatutInscription.Active, inscription.Statut);
    }

    [Fact]
    public void Suspendre_une_inscription_deja_suspendue_est_refuse()
    {
        Inscription inscription = InscriptionActive();
        inscription.Suspendre();

        Assert.Throws<InvalidOperationException>(inscription.Suspendre);
    }

    [Fact]
    public void Reprendre_une_inscription_active_est_refuse()
    {
        Assert.Throws<InvalidOperationException>(() => InscriptionActive().Reprendre(Le20Mars));
    }

    [Fact]
    public void Terminer_une_inscription_active_enregistre_la_date_de_fin()
    {
        Inscription inscription = InscriptionActive();
        DateOnly le30Juin = new(2027, 6, 30);

        inscription.Terminer(le30Juin);

        Assert.Equal(StatutInscription.Terminee, inscription.Statut);
        Assert.Equal(le30Juin, inscription.DateFin);
    }

    [Fact]
    public void Une_inscription_suspendue_peut_etre_terminee()
    {
        Inscription inscription = InscriptionActive();
        inscription.Suspendre();

        inscription.Terminer(Le20Mars);

        Assert.Equal(StatutInscription.Terminee, inscription.Statut);
    }

    [Fact]
    public void Une_date_de_fin_avant_la_date_de_debut_est_refusee_et_ne_change_rien()
    {
        Inscription inscription = InscriptionActive();

        Assert.Throws<ArgumentException>(() => inscription.Terminer(Le20Mars.AddDays(-1)));

        Assert.Equal(StatutInscription.Active, inscription.Statut);
        Assert.Null(inscription.DateFin);
    }

    [Fact]
    public void Une_inscription_terminee_ne_peut_plus_changer_de_statut()
    {
        Inscription inscription = InscriptionActive();
        inscription.Terminer(Le20Mars);

        Assert.Throws<InvalidOperationException>(inscription.Suspendre);
        Assert.Throws<InvalidOperationException>(() => inscription.Reprendre(Le20Mars));
        Assert.Throws<InvalidOperationException>(() => inscription.Terminer(Le20Mars.AddDays(10)));
    }
}
