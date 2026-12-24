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

    /// <summary>Un livre compris dans les frais, remis à l'apprenant : il sort du stock sans rien rapporter.</summary>
    Remise = 4,

    /// <summary>Une remise annulée : l'exemplaire revient dans le stock du site.</summary>
    RetourRemise = 5,
}
