namespace Shwo.Domain.Documents;

/// <summary>Ce qui a fait bouger le stock d'un document dans un site.</summary>
public enum TypeMouvementStock
{
    /// <summary>Des exemplaires reçus et rangés dans le site.</summary>
    Entree = 1,

    /// <summary>Des exemplaires vendus à un apprenant : ils sortent du stock du site.</summary>
    Vente = 2,

    /// <summary>Une vente annulée : les exemplaires reviennent dans le stock du site.</summary>
    RetourVente = 3,
}
