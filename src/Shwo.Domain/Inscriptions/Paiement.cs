using Shwo.Domain.Common;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Inscriptions;

/// <summary>
/// Une somme reçue pour une inscription. Un paiement ne se supprime jamais :
/// il s'annule avec un motif, pour garder la trace en cas de litige.
/// </summary>
public sealed class Paiement : Entite
{
    public const int LongueurMaxReference = 50;
    public const int LongueurMaxMotif = 250;

    /// <summary>Assez pour une adresse e-mail, quand le compte n'a pas de nom.</summary>
    public const int LongueurMaxEncaissePar = 256;

    public Montant Montant { get; private set; }

    public ModePaiement Mode { get; private set; }

    /// <summary>Référence de la transaction Mobile Money ou du virement. Absente pour les espèces.</summary>
    public string? Reference { get; private set; }

    public DateOnly DatePaiement { get; private set; }

    public bool EstAnnule { get; private set; }

    public string? MotifAnnulation { get; private set; }

    /// <summary>
    /// Numéro du reçu, attribué par la base de données au moment de l'enregistrement.
    /// Vaut 0 tant que le paiement n'est pas enregistré. Le domaine ne le choisit jamais :
    /// seule la base peut garantir deux numéros différents quand deux secrétaires encaissent en même temps.
    /// </summary>
    public long NumeroRecu { get; private set; }

    /// <summary>
    /// Qui a encaissé, pour le point de caisse. Rempli à l'enregistrement avec la personne connectée, comme le journal :
    /// le nom est copié et ne change plus ensuite. Null pour les plus anciens paiements.
    /// </summary>
    public string? EncaissePar { get; private set; }

    private Paiement(Montant montant, ModePaiement mode, string? reference, DateOnly datePaiement)
    {
        Montant = montant;
        Mode = mode;
        Reference = reference;
        DatePaiement = datePaiement;
    }

    internal static Paiement Creer(Montant montant, ModePaiement mode, string? reference, DateOnly datePaiement)
    {
        ArgumentNullException.ThrowIfNull(montant);

        if (montant == Montant.Zero)
        {
            throw new ArgumentException("Le montant d'un paiement doit être strictement positif.", nameof(montant));
        }

        if (datePaiement == default)
        {
            throw new ArgumentException("La date du paiement est obligatoire.", nameof(datePaiement));
        }

        string? referenceNormalisee = ReferencePaiement.Verifier(mode, reference);

        return new Paiement(montant, mode, referenceNormalisee, datePaiement);
    }

    internal void Annuler(string motif)
    {
        if (EstAnnule)
        {
            throw new InvalidOperationException("Ce paiement est déjà annulé.");
        }

        MotifAnnulation = Garde.TexteObligatoire(motif, "Le motif d'annulation", LongueurMaxMotif, nameof(motif));
        EstAnnule = true;
    }
}
