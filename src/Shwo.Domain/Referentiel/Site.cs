using Shwo.Domain.Common;

namespace Shwo.Domain.Referentiel;

/// <summary>
/// Un lieu physique du centre, par exemple « Douala Akwa ».
/// </summary>
public sealed class Site : Entite
{
    public const int LongueurMaxNom = 100;
    public const int LongueurMaxVille = 100;

    public string Nom { get; private set; }

    public string Ville { get; private set; }

    private Site(string nom, string ville)
    {
        Nom = nom;
        Ville = ville;
    }

    public static Site Creer(string nom, string ville)
    {
        return new Site(
            Garde.TexteObligatoire(nom, "Le nom du site", LongueurMaxNom, nameof(nom)),
            Garde.TexteObligatoire(ville, "La ville du site", LongueurMaxVille, nameof(ville)));
    }

    public void Renommer(string nom)
    {
        Nom = Garde.TexteObligatoire(nom, "Le nom du site", LongueurMaxNom, nameof(nom));
    }

    /// <summary>
    /// Change le nom et la ville. Les deux sont vérifiés avant d'être appliqués :
    /// une ville invalide ne laisse pas un site à moitié modifié.
    /// </summary>
    public void Modifier(string nom, string ville)
    {
        string nouveauNom = Garde.TexteObligatoire(nom, "Le nom du site", LongueurMaxNom, nameof(nom));
        string nouvelleVille = Garde.TexteObligatoire(ville, "La ville du site", LongueurMaxVille, nameof(ville));

        Nom = nouveauNom;
        Ville = nouvelleVille;
    }
}
