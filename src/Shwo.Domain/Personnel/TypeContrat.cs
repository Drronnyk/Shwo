namespace Shwo.Domain.Personnel;

public enum TypeContrat
{
    Cdi = 1,
    Cdd = 2,

    /// <summary>Payé à la séance ou à l'heure, sans poste permanent : fréquent pour les enseignants.</summary>
    Vacataire = 3,

    Stagiaire = 4,
}
