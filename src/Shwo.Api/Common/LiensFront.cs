using Shwo.Application.Abstractions;

namespace Shwo.Api.Common;

/// <summary>
/// Les liens des e-mails pointent vers le front, dont l'adresse vient de « Front:Url » : http://localhost:4200 en
/// développement, l'adresse publique en production (variable Front__Url).
/// </summary>
public sealed class LiensFront(IConfiguration configuration) : ILiensFront
{
    private readonly string _base = (configuration["Front:Url"] ?? "http://localhost:4200").TrimEnd('/');

    public string CreerMotDePasse(string jeton) => $"{_base}/creer-mot-de-passe?jeton={Uri.EscapeDataString(jeton)}";

    public string ReinitialiserMotDePasse(string jeton) =>
        $"{_base}/reinitialiser-mot-de-passe?jeton={Uri.EscapeDataString(jeton)}";
}
