namespace Shwo.Application.Common;

/// <summary>
/// Issue d'un cas d'usage : un succès avec une valeur, ou un échec avec une erreur attendue
/// (introuvable, doublon…). Les bugs et les règles du domaine violées restent des exceptions.
/// </summary>
public sealed record Resultat<T>
{
    public bool EstSucces { get; }

    public T? Valeur { get; }

    public Erreur? Erreur { get; }

    private Resultat(bool estSucces, T? valeur, Erreur? erreur)
    {
        EstSucces = estSucces;
        Valeur = valeur;
        Erreur = erreur;
    }

    public static Resultat<T> Succes(T valeur) => new(true, valeur, null);

    public static Resultat<T> Echec(Erreur erreur) => new(false, default, erreur);

    public static implicit operator Resultat<T>(Erreur erreur) => Echec(erreur);
}

/// <summary>
/// Une erreur attendue, avec un code stable (pour l'API) et un message lisible en français.
/// </summary>
public sealed record Erreur(string Code, string Message)
{
    public static Erreur Introuvable(string quoi) => new("introuvable", $"{quoi} est introuvable.");

    public static Erreur Conflit(string message) => new("conflit", message);
}
