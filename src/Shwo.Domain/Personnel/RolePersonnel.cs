namespace Shwo.Domain.Personnel;

/// <summary>Le poste d'un membre du personnel. Les mêmes noms que les rôles des comptes de connexion.</summary>
public enum RolePersonnel
{
    /// <summary>Dirige le centre, sur tous les sites.</summary>
    Directeur = 1,

    /// <summary>Tient le guichet d'un site : apprenants, inscriptions, paiements.</summary>
    Secretaire = 2,

    /// <summary>Enseigne une ou plusieurs langues dans un site.</summary>
    Enseignant = 3,
}
