using Shwo.Domain.Common;
using Shwo.Domain.Images;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Apprenants;

/// <summary>
/// Une personne qui suit des cours dans un site du centre.
/// </summary>
public sealed class Apprenant : Entite, IAvecPhoto
{
    public const int LongueurMaxNom = 100;
    public const int LongueurMaxEmail = 254;

    public string Nom { get; private set; }

    public string Prenom { get; private set; }

    public Telephone Telephone { get; private set; }

    public string? Email { get; private set; }

    public LangueInterface LangueInterface { get; private set; }

    public Guid SiteId { get; private set; }

    /// <summary>Null sur une fiche créée avant que la pièce soit demandée : elle se complète à la première modification.</summary>
    public PieceIdentite? Piece { get; private set; }

    /// <summary>Null, comme la pièce, sur une fiche ancienne.</summary>
    public EtatCivil? EtatCivil { get; private set; }

    public NiveauEtudes? NiveauEtudes { get; private set; }

    public string? Profession { get; private set; }

    public Objectif? Objectif { get; private set; }

    /// <summary>Le parent ou tuteur. Toujours là pour un mineur dont la fiche est complète.</summary>
    public Responsable? Responsable { get; private set; }

    /// <summary>
    /// Null tant que l'apprenant est actif. On archive au lieu de supprimer : ses inscriptions,
    /// ses paiements et les reçus déjà remis restent vérifiables.
    /// </summary>
    public DateTimeOffset? ArchiveLe { get; private set; }

    public bool EstArchive => ArchiveLe is not null;

    /// <inheritdoc />
    public DateTimeOffset? PhotoModifieeLe { get; private set; }

    private Apprenant(string nom, string prenom, Telephone telephone, string? email, LangueInterface langueInterface, Guid siteId)
    {
        Nom = nom;
        Prenom = prenom;
        Telephone = telephone;
        Email = email;
        LangueInterface = langueInterface;
        SiteId = siteId;
    }

    public static Apprenant Creer(
        string nom,
        string prenom,
        Telephone telephone,
        string? email,
        LangueInterface langueInterface,
        Guid siteId)
    {
        ArgumentNullException.ThrowIfNull(telephone);

        if (!Enum.IsDefined(langueInterface))
        {
            throw new ArgumentException("La langue d'interface est inconnue.", nameof(langueInterface));
        }

        return new Apprenant(
            Garde.TexteObligatoire(nom, "Le nom de l'apprenant", LongueurMaxNom, nameof(nom)),
            Garde.TexteObligatoire(prenom, "Le prénom de l'apprenant", LongueurMaxNom, nameof(prenom)),
            telephone,
            Garde.EmailFacultatif(email, LongueurMaxEmail, nameof(email)),
            langueInterface,
            Garde.IdObligatoire(siteId, "Le site de l'apprenant", nameof(siteId)));
    }

    /// <summary>Corrige la fiche entière. Tout est vérifié avant de changer quoi que ce soit.</summary>
    public void Modifier(string nom, string prenom, Telephone telephone, string? email, LangueInterface langueInterface)
    {
        ExigerActif("modifier");
        ArgumentNullException.ThrowIfNull(telephone);

        string nomValide = Garde.TexteObligatoire(nom, "Le nom de l'apprenant", LongueurMaxNom, nameof(nom));
        string prenomValide = Garde.TexteObligatoire(prenom, "Le prénom de l'apprenant", LongueurMaxNom, nameof(prenom));
        string? emailNormalise = Garde.EmailFacultatif(email, LongueurMaxEmail, nameof(email));
        if (!Enum.IsDefined(langueInterface))
        {
            throw new ArgumentException("La langue d'interface est inconnue.", nameof(langueInterface));
        }

        Nom = nomValide;
        Prenom = prenomValide;
        Telephone = telephone;
        Email = emailNormalise;
        LangueInterface = langueInterface;
    }

    /// <summary>Remplace tout le profil. Il a déjà été vérifié à sa création.</summary>
    public void Renseigner(ProfilApprenant profil)
    {
        ExigerActif("modifier");
        ArgumentNullException.ThrowIfNull(profil);

        Piece = profil.Piece;
        EtatCivil = profil.EtatCivil;
        NiveauEtudes = profil.NiveauEtudes;
        Profession = profil.Profession;
        Objectif = profil.Objectif;
        Responsable = profil.Responsable;
    }

    public void Archiver(DateTimeOffset maintenant)
    {
        ExigerActif("archiver");
        ArchiveLe = maintenant;
    }

    private void ExigerActif(string action)
    {
        if (EstArchive)
        {
            throw new InvalidOperationException($"Impossible de {action}{(action.EndsWith('\'') ? string.Empty : " ")}un apprenant archivé.");
        }
    }

    public void ModifierCoordonnees(Telephone telephone, string? email)
    {
        ArgumentNullException.ThrowIfNull(telephone);

        string? emailNormalise = Garde.EmailFacultatif(email, LongueurMaxEmail, nameof(email));

        Telephone = telephone;
        Email = emailNormalise;
    }

    public void ChangerDeSite(Guid siteId)
    {
        SiteId = Garde.IdObligatoire(siteId, "Le site de l'apprenant", nameof(siteId));
    }

    public void NoterPhoto(DateTimeOffset? modifieeLe)
    {
        ExigerActif("changer la photo d'");
        PhotoModifieeLe = modifieeLe;
    }
}
