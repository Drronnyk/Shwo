using Shwo.Application.Abstractions;
using Shwo.Application.Common;

namespace Shwo.Application.Tests.Fakes;

public sealed class FauxServiceIdentite : IServiceIdentite
{
    public sealed record Compte(Guid Id, string Email, string MotDePasse, string Role, Guid? SiteId);

    public List<Compte> Comptes { get; } = [];

    public Task<UtilisateurConnecte?> VerifierAsync(string email, string motDePasse, CancellationToken ct)
    {
        Compte? compte = Comptes.SingleOrDefault(c =>
            string.Equals(c.Email, email, StringComparison.OrdinalIgnoreCase) && c.MotDePasse == motDePasse);

        return Task.FromResult(compte is null ? null : new UtilisateurConnecte(compte.Id, compte.Email, compte.Role, compte.SiteId));
    }

    public Task<bool> EmailExisteAsync(string email, CancellationToken ct) =>
        Task.FromResult(Comptes.Any(c => string.Equals(c.Email, email, StringComparison.OrdinalIgnoreCase)));

    public Task<Resultat<Guid>> CreerAsync(string email, string motDePasse, string role, Guid? siteId, CancellationToken ct)
    {
        Compte compte = new(Guid.NewGuid(), email, motDePasse, role, siteId);
        Comptes.Add(compte);
        return Task.FromResult(Resultat<Guid>.Succes(compte.Id));
    }
}

public sealed class FauxGenerateurJeton : IGenerateurJeton
{
    public Jeton Generer(UtilisateurConnecte utilisateur) =>
        new($"jeton-de-{utilisateur.Email}-{utilisateur.Role}", DateTimeOffset.MaxValue);
}
