using Shwo.Application.Abstractions;

namespace Shwo.Infrastructure.Tests;

/// <summary>Pour les tests où l'adresse n'a qu'un compte : ce compte, ou null.</summary>
internal static class ComptesDeTest
{
    public static async Task<IdentiteVerifiee?> VerifierAsync(
        this IServiceIdentite identite, string email, string motDePasse, CancellationToken ct) =>
        (await identite.VerifierAsync(email, motDePasse, null, ct)).SingleOrDefault()?.Identite;

    public static async Task<IdentiteVerifiee?> TrouverPourGoogleAsync(
        this IServiceIdentite identite, string sujet, string email, CancellationToken ct) =>
        (await identite.TrouverPourGoogleAsync(sujet, email, null, ct)).SingleOrDefault()?.Identite;
}
