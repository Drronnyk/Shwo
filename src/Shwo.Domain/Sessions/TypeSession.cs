namespace Shwo.Domain.Sessions;

public enum TypeSession
{
    /// <summary>Un cours de langue à un niveau : son prix vient de la grille des tarifs.</summary>
    Cours = 1,

    /// <summary>La préparation d'un examen précis : son prix est fixé sur la session.</summary>
    Preparation = 2,
}
