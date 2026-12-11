namespace Shwo.Domain.Inscriptions;

public enum TypeEcheance
{
    FraisInscription = 1,
    /// <summary>Ancien modèle, avant le prix par niveau : gardé pour les inscriptions déjà faites.</summary>
    Mensualite = 2,

    /// <summary>Le prix du niveau entier, dû à la fin du niveau.</summary>
    PrixNiveau = 3,
}
