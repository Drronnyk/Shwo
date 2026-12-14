namespace Shwo.Domain.Referentiel;

/// <summary>
/// Niveaux du Cadre européen commun de référence pour les langues (CECRL).
/// </summary>
public enum Niveau
{
    A1 = 1,
    A2 = 2,
    B1 = 3,
    B2 = 4,
    C1 = 5,
    C2 = 6,
}

public static class NiveauExtensions
{
    /// <summary>Le niveau qui suit dans le CECRL (A1 → A2 … C1 → C2) ; aucun après le C2.</summary>
    public static Niveau? Suivant(this Niveau niveau) => niveau == Niveau.C2 ? null : niveau + 1;
}
