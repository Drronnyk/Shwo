using System.Net.Mail;
using Shwo.Domain.Common;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Apprenants;

/// <summary>
/// Une personne qui suit des cours dans un site du centre.
/// </summary>
public sealed class Apprenant : Entite
{
    public const int LongueurMaxNom = 100;
    public const int LongueurMaxEmail = 254;

    public string Nom { get; private set; }

    public string Prenom { get; private set; }

    public Telephone Telephone { get; private set; }

    public string? Email { get; private set; }

    public LangueInterface LangueInterface { get; private set; }

    public Guid SiteId { get; private set; }

    /// <summary>
    /// Null tant que l'apprenant est actif. On archive au lieu de supprimer : ses inscriptions,
    /// ses paiements et les reçus déjà remis restent vérifiables.
    /// </summary>
    public DateTimeOffset? ArchiveLe { get; private set; }

    public bool EstArchive => ArchiveLe is not null;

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
            NormaliserEmail(email),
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
        string? emailNormalise = NormaliserEmail(email);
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

    public void Archiver(DateTimeOffset maintenant)
    {
        ExigerActif("archiver");
        ArchiveLe = maintenant;
    }

    private void ExigerActif(string action)
    {
        if (EstArchive)
        {
            throw new InvalidOperationException($"Impossible de {action} un apprenant archivé.");
        }
    }

    public void ModifierCoordonnees(Telephone telephone, string? email)
    {
        ArgumentNullException.ThrowIfNull(telephone);

        string? emailNormalise = NormaliserEmail(email);

        Telephone = telephone;
        Email = emailNormalise;
    }

    public void ChangerDeSite(Guid siteId)
    {
        SiteId = Garde.IdObligatoire(siteId, "Le site de l'apprenant", nameof(siteId));
    }

    /// <summary>
    /// L'email est facultatif : beaucoup d'apprenants n'utilisent que leur téléphone.
    /// </summary>
    private static string? NormaliserEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        string texte = email.Trim().ToLowerInvariant();

        bool estValide = texte.Length <= LongueurMaxEmail
            && MailAddress.TryCreate(texte, out MailAddress? adresse)
            && adresse.Address == texte
            && adresse.Host.Contains('.');

        if (!estValide)
        {
            throw new ArgumentException("L'adresse email n'est pas valide.", nameof(email));
        }

        return texte;
    }
}
