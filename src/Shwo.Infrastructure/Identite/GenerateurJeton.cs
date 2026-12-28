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

    /// <summary>Le centre de langues du compte : toutes ses requêtes s'y limitent.</summary>
    public const string RevendicationCentre = "centre_id";

    /// <summary>Le prénom et le nom de la personne, quand Shwo les connaît.</summary>
    public const string RevendicationNom = "nom";

    /// <summary>Le prénom seul, pour la saluer.</summary>
    public const string RevendicationPrenom = "prenom";

    /// <summary>Le tampon de sécurité du compte au moment de la connexion (voir <see cref="IdentiteVerifiee"/>).</summary>
    public const string RevendicationTampon = "tampon";

    /// <summary>Pour un compte apprenant : l'apprenant dont c'est l'espace.</summary>
    public const string RevendicationApprenant = "apprenant_id";

    /// <summary>Présente (« true ») seulement pour l'administrateur de la plateforme : la politique « Plateforme » l'exige.</summary>
    public const string RevendicationAdministrateurPlateforme = "admin_plateforme";

    public Jeton Generer(IdentiteVerifiee identite)
    {
        UtilisateurConnecte utilisateur = identite.Utilisateur;
        OptionsJwt jwt = options.Value;
        DateTime maintenant = horloge.GetUtcNow().UtcDateTime;
        DateTime expiration = maintenant.AddMinutes(jwt.DureeEnMinutes);

        List<Claim> revendications =
        [
            new(JwtRegisteredClaimNames.Sub, utilisateur.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, utilisateur.Email),
            new("role", utilisateur.Role),
            new(RevendicationTampon, identite.Tampon),
        ];
        if (utilisateur.CentreId is Guid centreId)
        {
            revendications.Add(new Claim(RevendicationCentre, centreId.ToString()));
        }

        if (utilisateur.SiteId is Guid siteId)
        {
            revendications.Add(new Claim(RevendicationSite, siteId.ToString()));
        }

        if (utilisateur.ApprenantId is Guid apprenantId)
        {
            revendications.Add(new Claim(RevendicationApprenant, apprenantId.ToString()));
        }

        if (utilisateur.Nom is string nom)
        {
            revendications.Add(new Claim(RevendicationNom, nom));
        }

        if (utilisateur.Prenom is string prenom)
        {
            revendications.Add(new Claim(RevendicationPrenom, prenom));
        }

        if (utilisateur.EstAdministrateurPlateforme)
        {
            revendications.Add(new Claim(RevendicationAdministrateurPlateforme, "true"));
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
