using Shwo.Domain.Common;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Inscriptions;

/// <summary>
/// Racine de l'agrégat Inscription : un apprenant suit une langue à un niveau, dans un site,
/// à partir d'une date. Le tarif est copié à la création pour ne jamais changer ensuite.
/// </summary>
/// <remarks>
/// Cycle de vie : Active ⇄ Suspendue, puis Terminee (état final).
/// Les mensualités et les paiements s'ajouteront à cet agrégat au J4.
/// </remarks>
public sealed class Inscription : Entite
{
    public Guid ApprenantId { get; private set; }

    public Guid SiteId { get; private set; }

    public Guid LangueId { get; private set; }

    public Niveau Niveau { get; private set; }

    public DateOnly DateDebut { get; private set; }

    public DateOnly? DateFin { get; private set; }

    public StatutInscription Statut { get; private set; }

    /// <summary>Mensualité copiée depuis le tarif au moment de l'inscription.</summary>
    public Montant Mensualite { get; private set; }

    /// <summary>Frais d'inscription copiés depuis le tarif au moment de l'inscription.</summary>
    public Montant FraisInscription { get; private set; }

    private Inscription(Guid apprenantId, Guid siteId, Tarif tarif, DateOnly dateDebut)
    {
        ApprenantId = apprenantId;
        SiteId = siteId;
        LangueId = tarif.LangueId;
        Niveau = tarif.Niveau;
        Mensualite = tarif.Mensualite;
        FraisInscription = tarif.FraisInscription;
        DateDebut = dateDebut;
        Statut = StatutInscription.Active;
    }

    public static Inscription Creer(Guid apprenantId, Guid siteId, Tarif tarif, DateOnly dateDebut)
    {
        Garde.IdObligatoire(apprenantId, "L'apprenant de l'inscription", nameof(apprenantId));
        Garde.IdObligatoire(siteId, "Le site de l'inscription", nameof(siteId));
        ArgumentNullException.ThrowIfNull(tarif);

        if (dateDebut == default)
        {
            throw new ArgumentException("La date de début de l'inscription est obligatoire.", nameof(dateDebut));
        }

        return new Inscription(apprenantId, siteId, tarif, dateDebut);
    }

    public void Suspendre()
    {
        if (Statut != StatutInscription.Active)
        {
            throw new InvalidOperationException("Seule une inscription active peut être suspendue.");
        }

        Statut = StatutInscription.Suspendue;
    }

    public void Reprendre()
    {
        if (Statut != StatutInscription.Suspendue)
        {
            throw new InvalidOperationException("Seule une inscription suspendue peut reprendre.");
        }

        Statut = StatutInscription.Active;
    }

    public void Terminer(DateOnly dateFin)
    {
        if (Statut == StatutInscription.Terminee)
        {
            throw new InvalidOperationException("L'inscription est déjà terminée.");
        }

        if (dateFin < DateDebut)
        {
            throw new ArgumentException("La date de fin ne peut pas précéder la date de début.", nameof(dateFin));
        }

        DateFin = dateFin;
        Statut = StatutInscription.Terminee;
    }
}
