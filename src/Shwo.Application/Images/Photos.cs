using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Images;

namespace Shwo.Application.Images;

/// <summary>Les fiches qui portent une photo.</summary>
public enum SujetPhoto
{
    Apprenant,
    MembrePersonnel,
    Examen,
    Document,
}

/// <summary>Null après un retrait : la fiche reprend ses initiales, son drapeau ou son icône.</summary>
public sealed record PhotoModifieeDto(DateTimeOffset? PhotoModifieeLe);

public sealed record PhotoDto(byte[] Contenu, string TypeMime);

/// <summary>
/// Retrouve la fiche dont on veut la photo, avec les mêmes limites que la fiche elle-même :
/// qui ne peut pas voir un apprenant ne voit pas non plus son visage.
/// </summary>
public sealed class FichesAvecPhoto(
    IApprenantDepot apprenants,
    IMembrePersonnelDepot membres,
    IExamenDepot examens,
    IDocumentDepot documents,
    IPerimetreUtilisateur perimetre)
{
    public async Task<Resultat<IAvecPhoto>> TrouverAsync(SujetPhoto sujet, Guid id, CancellationToken ct)
    {
        (IAvecPhoto? fiche, string nom) = sujet switch
        {
            SujetPhoto.Apprenant => (await ApprenantVisibleAsync(id, ct), "L'apprenant"),
            SujetPhoto.MembrePersonnel => (await membres.TrouverAsync(id, ct), "Le membre du personnel"),
            SujetPhoto.Examen => (await examens.TrouverAsync(id, ct), "L'examen"),
            SujetPhoto.Document => ((IAvecPhoto?)await documents.TrouverAsync(id, ct), "Le document"),
            _ => throw new ArgumentOutOfRangeException(nameof(sujet)),
        };

        return fiche is null ? Erreur.Introuvable(nom) : Resultat<IAvecPhoto>.Succes(fiche);
    }

    private async Task<Apprenant?> ApprenantVisibleAsync(Guid id, CancellationToken ct) =>
        await apprenants.TrouverAsync(id, ct) is Apprenant apprenant && perimetre.AutoriseApprenant(apprenant.Id, apprenant.SiteId)
            ? apprenant
            : null;
}

/// <summary>Importe la photo d'une fiche, ou remplace celle qu'elle avait.</summary>
public sealed class DefinirPhoto(FichesAvecPhoto fiches, IPhotoDepot photos, IUniteDeTravail uniteDeTravail, TimeProvider horloge)
{
    public async Task<Resultat<PhotoModifieeDto>> ExecuterAsync(SujetPhoto sujet, Guid id, byte[] contenu, CancellationToken ct = default)
    {
        Resultat<IAvecPhoto> trouvee = await fiches.TrouverAsync(sujet, id, ct);
        if (!trouvee.EstSucces)
        {
            return trouvee.Erreur!;
        }

        IAvecPhoto fiche = trouvee.Valeur!;
        if (await photos.TrouverAsync(id, ct) is Photo photo)
        {
            photo.Remplacer(contenu);
        }
        else
        {
            photos.Ajouter(Photo.Creer(id, contenu));
        }

        fiche.NoterPhoto(horloge.GetUtcNow());
        await uniteDeTravail.SauvegarderAsync(ct);
        return Resultat<PhotoModifieeDto>.Succes(new PhotoModifieeDto(fiche.PhotoModifieeLe));
    }
}

/// <summary>Retire la photo d'une fiche et l'efface vraiment de la base. Sans effet si elle n'en a pas.</summary>
public sealed class RetirerPhoto(FichesAvecPhoto fiches, IPhotoDepot photos, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<PhotoModifieeDto>> ExecuterAsync(SujetPhoto sujet, Guid id, CancellationToken ct = default)
    {
        Resultat<IAvecPhoto> trouvee = await fiches.TrouverAsync(sujet, id, ct);
        if (!trouvee.EstSucces)
        {
            return trouvee.Erreur!;
        }

        if (await photos.TrouverAsync(id, ct) is Photo photo)
        {
            trouvee.Valeur!.NoterPhoto(null);
            photos.Retirer(photo);
            await uniteDeTravail.SauvegarderAsync(ct);
        }

        return Resultat<PhotoModifieeDto>.Succes(new PhotoModifieeDto(null));
    }
}

/// <summary>L'image elle-même, pour les listes, les fiches et les formulaires.</summary>
public sealed class ObtenirPhoto(FichesAvecPhoto fiches, IPhotoDepot photos)
{
    public async Task<Resultat<PhotoDto>> ExecuterAsync(SujetPhoto sujet, Guid id, CancellationToken ct = default)
    {
        Resultat<IAvecPhoto> trouvee = await fiches.TrouverAsync(sujet, id, ct);
        if (!trouvee.EstSucces)
        {
            return trouvee.Erreur!;
        }

        return await photos.TrouverAsync(id, ct) is Photo photo
            ? Resultat<PhotoDto>.Succes(new PhotoDto(photo.Contenu, photo.TypeMime))
            : Erreur.Introuvable("La photo");
    }
}
