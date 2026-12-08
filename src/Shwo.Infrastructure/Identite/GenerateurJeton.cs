using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Shwo.Application.Abstractions;

namespace Shwo.Infrastructure.Identite;

/// <summary>
/// Fabrique un jeton JWT signé avec la clé secrète du serveur. Le jeton contient l'identité,
/// le rôle et le site : l'API n'a pas besoin de relire la base à chaque requête.
/// </summary>
public sealed class GenerateurJeton(IOptions<OptionsJwt> options, TimeProvider horloge) : IGenerateurJeton
{
    public const string RevendicationSite = "site_id";

    public Jeton Generer(UtilisateurConnecte utilisateur)
    {
        OptionsJwt jwt = options.Value;
        DateTime maintenant = horloge.GetUtcNow().UtcDateTime;
        DateTime expiration = maintenant.AddMinutes(jwt.DureeEnMinutes);

        List<Claim> revendications =
        [
            new(JwtRegisteredClaimNames.Sub, utilisateur.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, utilisateur.Email),
            new("role", utilisateur.Role),
        ];
        if (utilisateur.SiteId is Guid siteId)
        {
            revendications.Add(new Claim(RevendicationSite, siteId.ToString()));
        }

        SecurityTokenDescriptor description = new()
        {
            Issuer = jwt.Emetteur,
            Audience = jwt.Audience,
            Subject = new ClaimsIdentity(revendications),
            IssuedAt = maintenant,
            NotBefore = maintenant,
            Expires = expiration,
            SigningCredentials = new SigningCredentials(CleDeSignature(jwt), SecurityAlgorithms.HmacSha256),
        };

        return new Jeton(new JsonWebTokenHandler().CreateToken(description), new DateTimeOffset(expiration, TimeSpan.Zero));
    }

    public static SymmetricSecurityKey CleDeSignature(OptionsJwt jwt) => new(Encoding.UTF8.GetBytes(jwt.Cle));
}
