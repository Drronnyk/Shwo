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
}
