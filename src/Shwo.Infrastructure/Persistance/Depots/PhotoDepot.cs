using Microsoft.EntityFrameworkCore;
using Shwo.Application.Abstractions;
using Shwo.Domain.Images;

namespace Shwo.Infrastructure.Persistance.Depots;

internal sealed class PhotoDepot(ShwoDbContext db) : IPhotoDepot
{
    public Task<Photo?> TrouverAsync(Guid sujetId, CancellationToken ct) =>
        db.Photos.SingleOrDefaultAsync(p => p.SujetId == sujetId, ct);

    public void Ajouter(Photo photo) => db.Photos.Add(photo);

    public void Retirer(Photo photo) => db.Photos.Remove(photo);
}
