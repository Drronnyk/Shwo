namespace Shwo.Domain.Centres;

/// <summary>La présentation des reçus d'un centre : le contenu est le même, seule la mise en page change.</summary>
public enum StyleRecu
{
    /// <summary>Sobre, en noir et blanc, sur une feuille A5.</summary>
    Classique = 1,

    /// <summary>Un bandeau violet et le montant mis en avant, sur une feuille A5.</summary>
    Moderne = 2,

    /// <summary>Un ticket large et court, qui économise le papier.</summary>
    Compact = 3,

    /// <summary>La facture : logos du centre et de Shwo, lignes détaillées, total en chiffres et en lettres, sur une feuille A4.</summary>
    FactureA4 = 4,

    /// <summary>La même facture sur une feuille A5. C'est la feuille d'un nouveau centre.</summary>
    FactureA5 = 5,
}
