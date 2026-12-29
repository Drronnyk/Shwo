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

    /// <summary>À confirmer : le code distingue ce refus d'un conflit, pour que l'écran propose de continuer quand même.</summary>
    public static Erreur ReferencePartagee(string message) => new("reference-partagee", message);

    /// <summary>Même code que les saisies refusées par le domaine, pour un client qui n'en gère qu'un.</summary>
    public static Erreur Invalide(string message) => new("saisie-invalide", message);

    /// <summary>Identifiants incorrects. Le message ne dit jamais lequel des deux est faux.</summary>
    /// <summary>Connecté, mais pas le droit (par exemple : agir sur un autre site).</summary>
    public static Erreur Interdit(string message) => new("interdit", message);

    /// <summary>Le centre n'a plus accès à Shwo tant que son abonnement n'est pas renouvelé.</summary>
    public static Erreur AbonnementTermine(string message) => new("abonnement-termine", message);

    /// <summary>L'administrateur de la plateforme a bloqué le centre.</summary>
    public static Erreur CentreSuspendu(string message) => new("centre-suspendu", message);

    public static Erreur NonAutorise(string message) => new("non-autorise", message);
}
