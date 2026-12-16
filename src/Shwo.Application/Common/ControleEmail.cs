using Shwo.Application.Abstractions;

namespace Shwo.Application.Common;

/// <summary>
/// Une adresse e-mail ne sert qu'une fois sur toute la plateforme, tous centres confondus :
/// apprenants, membres du personnel et comptes. Seule exception, une même personne et son propre compte :
/// le compte d'un apprenant reprend l'adresse de sa fiche ; le compte d'un membre du personnel, celle de sa fiche
/// dans le même centre (fiche et compte n'ont pas d'autre lien que l'adresse et le centre).
/// </summary>
/// <remarks>
/// Le message ne dit jamais où l'adresse est employée : un centre n'apprend rien des personnes d'un autre.
/// </remarks>
public static class ControleEmail
{
    public const string MessageDejaUtilisee = "Cette adresse e-mail est déjà utilisée.";

    /// <param name="apprenantId">L'apprenant modifié ; null pour un nouvel apprenant.</param>
    public static Task<Erreur?> PourApprenantAsync(IUniciteEmail unicite, string? email, Guid? apprenantId, CancellationToken ct) =>
        VerifierAsync(unicite, email, usage => usage.Nature switch
        {
            NatureUsageEmail.Apprenant => usage.Id == apprenantId,
            // Le compte de cet apprenant-là, et aucun autre.
            NatureUsageEmail.Compte => apprenantId is not null && usage.ApprenantId == apprenantId,
            _ => false,
        }, ct);

    /// <param name="membreId">Le membre modifié ; null pour un nouveau membre.</param>
    /// <param name="centreId">Le centre du membre : son compte, s'il en a un, est dans ce centre.</param>
    public static Task<Erreur?> PourMembreAsync(IUniciteEmail unicite, string? email, Guid? membreId, Guid centreId, CancellationToken ct) =>
        VerifierAsync(unicite, email, usage => usage.Nature switch
        {
            NatureUsageEmail.MembrePersonnel => usage.Id == membreId,
            // Son propre compte : un compte du personnel (pas d'un apprenant) dans le même centre.
            NatureUsageEmail.Compte => usage.CentreId == centreId && usage.ApprenantId is null,
            _ => false,
        }, ct);

    /// <param name="centreId">Le centre où le compte est créé.</param>
    /// <param name="apprenantId">Pour le compte d'un apprenant : cet apprenant. Null pour un compte du personnel.</param>
    public static Task<Erreur?> PourCompteAsync(IUniciteEmail unicite, string? email, Guid centreId, Guid? apprenantId, CancellationToken ct) =>
        VerifierAsync(unicite, email, usage => usage.Nature switch
        {
            // L'adresse de sa propre fiche : celle de l'apprenant pour son compte, celle du membre dans son centre.
            NatureUsageEmail.Apprenant => apprenantId is not null && usage.Id == apprenantId,
            NatureUsageEmail.MembrePersonnel => apprenantId is null && usage.CentreId == centreId,
            _ => false,
        }, ct);

    /// <param name="estAElle">Vrai si cet usage est la personne elle-même : il ne compte pas comme un doublon.</param>
    private static async Task<Erreur?> VerifierAsync(
        IUniciteEmail unicite, string? email, Func<UsageEmail, bool> estAElle, CancellationToken ct)
    {
        // Le domaine range les adresses en minuscules et sans espaces : on cherche la même forme.
        string adresse = email?.Trim().ToLowerInvariant() ?? string.Empty;
        if (adresse.Length == 0)
        {
            return null;
        }

        IReadOnlyList<UsageEmail> usages = await unicite.UsagesAsync(adresse, ct);
        return usages.All(estAElle) ? null : Erreur.Conflit(MessageDejaUtilisee);
    }
}
