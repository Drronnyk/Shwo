using Shwo.Domain.Common;
using Shwo.Domain.Images;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Apprenants;

/// <summary>
/// Une personne connue d'un site du centre : elle suit des cours, ou elle est seulement cliente (un livre acheté au comptoir).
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

    /// <summary>
    /// Vrai pour qui achète sans suivre de cours. Un client a une fiche comme les autres, mais il ne compte ni parmi
    /// les apprenants ni dans la limite du forfait. Sa première inscription en fait un apprenant, pour toujours.
    /// </summary>
    public bool EstClient { get; private set; }

    /// <summary>La pièce et la date de naissance sont là : c'est ce qu'on demande pour s'inscrire.</summary>
    public bool FicheComplete => Piece is not null && EtatCivil is not null;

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

    /// <summary>Un client : son nom et son téléphone suffisent, le reste se complète s'il s'inscrit un jour.</summary>
    public static Apprenant CreerClient(string nom, string prenom, Telephone telephone, Guid siteId)
    {
        Apprenant client = Creer(nom, prenom, telephone, null, LangueInterface.Francais, siteId);
        client.EstClient = true;
        return client;
    }

    /// <summary>Le client s'inscrit à son premier cours. Sans effet sur un apprenant.</summary>
    public void DevenirApprenant()
    {
        if (!EstClient)
        {
            return;
        }

        if (!FicheComplete)
        {
            throw new InvalidOperationException(
                $"Complétez d'abord la fiche de {Prenom} {Nom} : la pièce d'identité et la date de naissance.");
        }

        EstClient = false;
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

    /// <summary>Archivé par erreur, ou de retour : il réapparaît dans la liste avec tout son dossier.</summary>
    public void RemettreDansLaListe()
    {
        if (!EstArchive)
        {
            throw new InvalidOperationException("Cet apprenant n'est pas archivé.");
        }

        ArchiveLe = null;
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
