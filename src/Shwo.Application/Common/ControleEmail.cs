using Shwo.Application.Abstractions;

namespace Shwo.Application.Common;

/// <summary>
/// Une adresse e-mail ne sert qu'une fois dans un centre : apprenants, membres du personnel et comptes.
/// Seule exception, une même personne et son propre compte : le compte d'un apprenant reprend l'adresse de sa fiche ;
/// le compte d'un membre du personnel, celle de la sienne (ils n'ont pas toujours d'autre lien que l'adresse).
/// </summary>
/// <remarks>
/// Les autres centres ne comptent pas : un apprenant ou un membre du personnel qui change de centre garde son adresse.
/// Sauf pour les directeurs et les administrateurs de Shwo : leur adresse ne sert qu'à eux, tous centres confondus.
/// Le message ne dit jamais où l'adresse est employée.
/// </remarks>
public static class ControleEmail
{
    public const string MessageDejaUtilisee = "Cette adresse e-mail est déjà utilisée.";

    /// <summary>Le refus de nommer directeur quelqu'un dont l'adresse sert aussi dans un autre centre.</summary>
    public const string MessageDirecteur =
        "Un directeur doit avoir une adresse e-mail qui ne sert qu'à lui sur Shwo. Changez d'abord l'adresse de cette personne.";

    /// <param name="apprenantId">L'apprenant modifié ; null pour un nouvel apprenant.</param>
    /// <param name="centreId">Le centre de l'apprenant.</param>
    public static Task<Erreur?> PourApprenantAsync(IUniciteEmail unicite, string? email, Guid? apprenantId, Guid centreId, CancellationToken ct) =>
        VerifierAsync(unicite, email, centreId, estDirecteur: false, usage => usage.Nature switch
        {
            NatureUsageEmail.Apprenant => usage.Id == apprenantId,
            // Le compte de cet apprenant-là, et aucun autre.
            NatureUsageEmail.Compte => apprenantId is not null && usage.ApprenantId == apprenantId,
            _ => false,
        }, ct);

    /// <param name="membreId">Le membre modifié ; null pour un nouveau membre.</param>
    /// <param name="centreId">Le centre du membre.</param>
    /// <param name="estDirecteur">Vrai si son poste est directeur.</param>
    public static Task<Erreur?> PourMembreAsync(IUniciteEmail unicite, string? email, Guid? membreId, Guid centreId, bool estDirecteur, CancellationToken ct) =>
        VerifierAsync(unicite, email, centreId, estDirecteur, usage => usage.Nature switch
        {
            NatureUsageEmail.MembrePersonnel => usage.Id == membreId,
            // Son propre compte : un compte du personnel, pas celui d'un apprenant.
            NatureUsageEmail.Compte => usage.ApprenantId is null,
            _ => false,
        }, ct);

    /// <param name="centreId">Le centre où le compte est créé.</param>
    /// <param name="apprenantId">Pour le compte d'un apprenant : cet apprenant. Null pour un compte du personnel.</param>
    /// <param name="estDirecteur">Vrai pour le compte d'un directeur.</param>
    public static Task<Erreur?> PourCompteAsync(IUniciteEmail unicite, string? email, Guid centreId, Guid? apprenantId, bool estDirecteur, CancellationToken ct) =>
        VerifierAsync(unicite, email, centreId, estDirecteur, usage => usage.Nature switch
        {
            // L'adresse de sa propre fiche : celle de l'apprenant pour son compte, celle du membre pour le sien.
            NatureUsageEmail.Apprenant => apprenantId is not null && usage.Id == apprenantId,
            NatureUsageEmail.MembrePersonnel => apprenantId is null,
            _ => false,
        }, ct);

    /// <summary>Avant de nommer quelqu'un directeur : son adresse, permise jusque-là, ne doit servir dans aucun autre centre.</summary>
    public static async Task<Erreur?> PourNouveauDirecteurAsync(IUniciteEmail unicite, string? email, Guid centreId, CancellationToken ct) =>
        await VerifierAsync(unicite, email, centreId, estDirecteur: true, _ => true, ct) is null ? null : Erreur.Conflit(MessageDirecteur);

    /// <param name="estDirecteur">Vrai si l'adresse est destinée à un directeur : les autres centres comptent alors aussi.</param>
    /// <param name="estAElle">Vrai si cet usage est la personne elle-même : il ne compte pas comme un doublon.</param>
    private static async Task<Erreur?> VerifierAsync(
        IUniciteEmail unicite, string? email, Guid centreId, bool estDirecteur, Func<UsageEmail, bool> estAElle, CancellationToken ct)
    {
        // Le domaine range les adresses en minuscules et sans espaces : on cherche la même forme.
        string adresse = email?.Trim().ToLowerInvariant() ?? string.Empty;
        if (adresse.Length == 0)
        {
            return null;
        }

        IReadOnlyList<UsageEmail> usages = await unicite.UsagesAsync(adresse, ct);
        return usages
            .Where(usage => usage.CentreId == centreId || estDirecteur || usage.EstDirecteur)
            .All(usage => usage.CentreId == centreId && estAElle(usage))
                ? null
                : Erreur.Conflit(MessageDejaUtilisee);
    }
}
