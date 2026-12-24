using Shwo.Domain.Common;

namespace Shwo.Domain.Journal;

/// <summary>Ce que l'on filtre dans le journal.</summary>
public enum CategorieJournal
{
    /// <summary>Paiements, ventes, annulations, relances et prix.</summary>
    Argent = 1,

    /// <summary>Les réglages du centre : identité, reçus, créneaux, calendrier…</summary>
    Reglages = 2,

    /// <summary>Les comptes : création, rôle, désactivation, mot de passe.</summary>
    Acces = 3,
}

/// <summary>
/// Une ligne du journal d'activité : qui a fait quoi, et quand. Elle ne se modifie pas et ne s'efface pas.
/// </summary>
/// <remarks>
/// L'adresse de l'auteur et le texte sont copiés au moment de l'action : la ligne reste juste si le compte
/// ou l'apprenant change ensuite.
/// </remarks>
public sealed class EntreeJournal : Entite
{
    public const int LongueurMaxAuteur = 256;
    public const int LongueurMaxTexte = 600;

    public DateTimeOffset Le { get; private set; }

    public CategorieJournal Categorie { get; private set; }

    /// <summary>L'e-mail du compte qui a agi.</summary>
    public string Auteur { get; private set; }

    public string Texte { get; private set; }

    private EntreeJournal(DateTimeOffset le, CategorieJournal categorie, string auteur, string texte)
    {
        Le = le;
        Categorie = categorie;
        Auteur = auteur;
        Texte = texte;
    }

    /// <summary>Un texte trop long est coupé, jamais refusé : le journal ne doit pas empêcher l'action qu'il raconte.</summary>
    public static EntreeJournal Creer(DateTimeOffset le, CategorieJournal categorie, string auteur, string texte) =>
        new(le, categorie, Couper(auteur, LongueurMaxAuteur), Couper(texte, LongueurMaxTexte));

    private static string Couper(string texte, int max) => texte.Length <= max ? texte : texte[..(max - 1)] + "…";
}
