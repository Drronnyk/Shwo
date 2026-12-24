using Shwo.Domain.Images;

namespace Shwo.Application.Abstractions;

public interface IPhotoDepot
{
    /// <summary>La photo d'une fiche, suivie : on la remplace ou on la retire.</summary>
    Task<Photo?> TrouverAsync(Guid sujetId, CancellationToken ct);

    void Ajouter(Photo photo);

    void Retirer(Photo photo);
}
