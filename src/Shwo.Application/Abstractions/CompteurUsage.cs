namespace Shwo.Application.Abstractions;

/// <summary>Ce qu'un centre utilise aujourd'hui, face aux limites de son forfait.</summary>
/// <param name="Etudiants">Les apprenants dont la fiche n'est pas archivée.</param>
/// <param name="Comptes">Les comptes actifs du personnel, directeur compris. Ceux des apprenants n'y sont pas.</param>
/// <param name="Emplacements">Les sites ouverts.</param>
/// <param name="EmailsDuMois">Les relances envoyées aux apprenants ce mois-ci.</param>
public sealed record UsageCentre(int Etudiants, int Comptes, int Emplacements, int EmailsDuMois);

public interface ICompteurUsage
{
    Task<UsageCentre> CompterAsync(Guid centreId, DateOnly aujourdHui, CancellationToken ct);
}
