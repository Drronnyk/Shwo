using Shwo.Domain.Common;
using Shwo.Domain.Images;
using Shwo.Domain.Referentiel;

namespace Shwo.Domain.Examens;

/// <summary>
/// Un examen ou une certification que le centre prépare : « Goethe-Zertifikat B1 » en allemand, « IELTS » en anglais…
/// Le directeur tient ce catalogue ; les sessions de préparation y prennent leur examen.
/// </summary>
/// <remarks>
/// Un examen n'est jamais supprimé : retiré du catalogue, il reste lisible sur les sessions déjà créées.
/// Le niveau est celui que l'on vise ; un examen passé à plusieurs niveaux se crée une fois par niveau.
/// </remarks>
public sealed class Examen : Entite, IAvecPhoto
{
    public const int LongueurMaxNom = 100;
    public const int LongueurMaxOrganisme = 100;

    public string Nom { get; private set; }

    /// <summary>Qui délivre l'examen (« Goethe-Institut »). Facultatif.</summary>
    public string? Organisme { get; private set; }

    public Guid LangueId { get; private set; }

    public Niveau Niveau { get; private set; }

    /// <summary>Faux une fois retiré du catalogue : plus de nouvelle session de préparation.</summary>
    public bool Actif { get; private set; }

    /// <inheritdoc />
    public DateTimeOffset? PhotoModifieeLe { get; private set; }

    private Examen(string nom, string? organisme, Guid langueId, Niveau niveau)
    {
        Nom = nom;
        Organisme = organisme;
        LangueId = langueId;
        Niveau = niveau;
        Actif = true;
    }

    public static Examen Creer(string nom, string? organisme, Guid langueId, Niveau niveau)
    {
        Garde.IdObligatoire(langueId, "La langue de l'examen", nameof(langueId));
        if (!Enum.IsDefined(niveau))
        {
            throw new ArgumentException("Le niveau de l'examen est inconnu.", nameof(niveau));
        }

        (string nomValide, string? organismeValide) = Verifier(nom, organisme);
        return new Examen(nomValide, organismeValide, langueId, niveau);
    }

    /// <summary>
    /// Corrige le nom et l'organisme. La langue et le niveau ne changent pas : des sessions et des inscriptions
    /// les ont déjà repris. Un examen créé dans la mauvaise langue se retire, puis se recrée.
    /// </summary>
    public void Modifier(string nom, string? organisme) => (Nom, Organisme) = Verifier(nom, organisme);

    public void Retirer()
    {
        if (!Actif)
        {
            throw new InvalidOperationException("Cet examen est déjà retiré du catalogue.");
        }

        Actif = false;
    }

    public void Remettre()
    {
        if (Actif)
        {
            throw new InvalidOperationException("Cet examen est déjà au catalogue.");
        }

        Actif = true;
    }

    private static (string Nom, string? Organisme) Verifier(string nom, string? organisme) => (
        Garde.TexteObligatoire(nom, "Le nom de l'examen", LongueurMaxNom, nameof(nom)),
        string.IsNullOrWhiteSpace(organisme)
            ? null
            : Garde.TexteObligatoire(organisme, "L'organisme", LongueurMaxOrganisme, nameof(organisme)));

    public void NoterPhoto(DateTimeOffset? modifieeLe) => PhotoModifieeLe = modifieeLe;
}
