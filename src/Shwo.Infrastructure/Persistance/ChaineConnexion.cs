using Npgsql;

namespace Shwo.Infrastructure.Persistance;

/// <summary>
/// Les hébergeurs de bases (Neon, Render…) donnent une adresse « postgresql://utilisateur:motdepasse@serveur/base »,
/// alors que Npgsql attend « Host=…;Username=… ». On accepte les deux : l'adresse se colle telle quelle.
/// </summary>
internal static class ChaineConnexion
{
    public static string Normaliser(string connexion)
    {
        string valeur = connexion.Trim();
        if (!valeur.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase)
            && !valeur.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase))
        {
            return valeur;
        }

        // Le message ne cite jamais la valeur reçue : elle contient le mot de passe, et il finira dans les journaux.
        if (!Uri.TryCreate(valeur, UriKind.Absolute, out Uri? adresse)
            || adresse.UserInfo.Split(':', 2) is not [{ Length: > 0 } utilisateur, { Length: > 0 } motDePasse]
            || adresse.AbsolutePath.Trim('/') is not { Length: > 0 } nomBase)
        {
            throw new InvalidOperationException(
                "« ConnectionStrings:Shwo » est incomplète : attendu postgresql://utilisateur:motdepasse@serveur/base.");
        }

        NpgsqlConnectionStringBuilder chaine = new()
        {
            Host = adresse.Host,
            Port = adresse.Port > 0 ? adresse.Port : 5432,
            Database = Uri.UnescapeDataString(nomBase),
            Username = Uri.UnescapeDataString(utilisateur),
            Password = Uri.UnescapeDataString(motDePasse),
        };

        string[] options = adresse.Query.TrimStart('?').Split('&');
        if (options.Contains("sslmode=require") || options.Contains("sslmode=verify-full"))
        {
            // Plus strict que « require » : on vérifie aussi que le serveur est bien celui qu'il prétend être.
            chaine.SslMode = SslMode.VerifyFull;
        }

        if (options.Contains("channel_binding=require"))
        {
            chaine.ChannelBinding = ChannelBinding.Require;
        }

        return chaine.ConnectionString;
    }
}
