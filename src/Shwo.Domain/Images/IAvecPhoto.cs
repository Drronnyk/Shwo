namespace Shwo.Domain.Images;

/// <summary>Une fiche qui peut porter une photo : apprenant, membre du personnel, examen, document.</summary>
public interface IAvecPhoto
{
    Guid Id { get; }

    /// <summary>Le moment du dernier import, qui sert de version de l'image dans les navigateurs. Null : pas de photo.</summary>
    DateTimeOffset? PhotoModifieeLe { get; }

    /// <summary>Note l'import d'une photo, ou son retrait si la date est null. Une fiche fermée le refuse.</summary>
    void NoterPhoto(DateTimeOffset? modifieeLe);
}
