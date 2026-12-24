using Shwo.Domain.Common;

namespace Shwo.Domain.Inscriptions;

/// <summary>
/// Un livre compris dans les frais du niveau : l'apprenant y a droit sans rien payer de plus.
/// Il appartient à l'agrégat Inscription.
/// </summary>
/// <remarks>
/// Avoir droit au livre et le recevoir sont deux choses : le stock ne baisse que le jour de la remise.
/// Le titre est copié à l'inscription, comme les prix : changer le réglage du niveau ne touche pas les inscrits.
/// </remarks>
public sealed class LivreCompris : Entite
{
    public const int LongueurMaxTitre = 150;

    public Guid DocumentId { get; private set; }

    public string Titre { get; private set; }

    /// <summary>Le jour où l'apprenant l'a reçu. Null : il reste à remettre.</summary>
    public DateOnly? RemisLe { get; private set; }

    private LivreCompris(Guid documentId, string titre)
    {
        DocumentId = documentId;
        Titre = titre;
    }

    internal static LivreCompris Creer(Guid documentId, string titre)
    {
        Garde.IdObligatoire(documentId, "Le livre compris", nameof(documentId));
        return new LivreCompris(documentId, Garde.TexteObligatoire(titre, "Le titre du livre", LongueurMaxTitre, nameof(titre)));
    }

    internal void Remettre(DateOnly le)
    {
        if (le == default)
        {
            throw new ArgumentException("La date de la remise est obligatoire.", nameof(le));
        }

        if (RemisLe is not null)
        {
            throw new InvalidOperationException($"« {Titre} » a déjà été remis pour cette inscription.");
        }

        RemisLe = le;
    }

    internal void AnnulerRemise()
    {
        if (RemisLe is null)
        {
            throw new InvalidOperationException($"« {Titre} » n'a pas encore été remis.");
        }

        RemisLe = null;
    }
}
