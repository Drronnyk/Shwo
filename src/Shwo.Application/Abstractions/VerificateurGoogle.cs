namespace Shwo.Application.Abstractions;

/// <summary>Ce que Google garantit sur la personne qui vient de se connecter chez lui.</summary>
/// <param name="Sujet">L'identifiant du compte Google (« sub ») : il ne change jamais, même si l'adresse change.</param>
/// <param name="EmailVerifie">Vrai si Google a vérifié que la personne possède bien cette adresse.</param>
public sealed record IdentiteGoogle(string Sujet, string Email, bool EmailVerifie);

/// <summary>
/// Vérifie le jeton d'identité renvoyé par le bouton Google (signature, émetteur, destinataire, expiration).
/// L'implémentation, qui parle aux clés publiques de Google, est dans l'Infrastructure.
/// </summary>
public interface IVerificateurGoogle
{
    /// <summary>L'identité portée par le jeton, ou null si le jeton est invalide ou que Google n'est pas configuré.</summary>
    Task<IdentiteGoogle?> VerifierAsync(string jetonGoogle, CancellationToken ct);
}
