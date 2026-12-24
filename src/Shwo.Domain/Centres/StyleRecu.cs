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
}
