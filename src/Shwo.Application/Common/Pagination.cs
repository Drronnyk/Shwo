namespace Shwo.Application.Common;

/// <summary>Les listes de Shwo se lisent par pages de 15, 25 ou 50 lignes, partout pareil.</summary>
public static class Pagination
{
    public static readonly IReadOnlyList<int> TaillesPermises = [15, 25, 50];

    /// <summary>La taille demandée si elle est permise, sinon 15.</summary>
    public static int Taille(int demandee) => TaillesPermises.Contains(demandee) ? demandee : TaillesPermises[0];
}
