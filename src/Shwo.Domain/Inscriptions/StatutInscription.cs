namespace Shwo.Domain.Inscriptions;

public enum StatutInscription
{
    Active = 1,
    Suspendue = 2,
    Terminee = 3,

    /// <summary>Faite par erreur : plus rien n'est dû et la place est libre.</summary>
    Annulee = 4,
}
