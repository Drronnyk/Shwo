using Shwo.Domain.Common;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Ventes;

/// <summary>
/// Une personne venue acheter un document sans suivre de cours. Ce n'est pas un apprenant : elle ne figure ni dans
/// la liste des apprenants, ni dans leur nombre, ni dans la limite du forfait. On garde de quoi la retrouver au guichet.
/// </summary>
public sealed class Client : Entite
{
    public const int LongueurMaxNom = 100;

    public string Nom { get; private set; }

    public string Prenom { get; private set; }

    public Telephone Telephone { get; private set; }

    public Guid SiteId { get; private set; }

    private Client(string nom, string prenom, Telephone telephone, Guid siteId)
    {
        Nom = nom;
        Prenom = prenom;
        Telephone = telephone;
        SiteId = siteId;
    }

    public static Client Creer(string nom, string prenom, Telephone telephone, Guid siteId)
    {
        ArgumentNullException.ThrowIfNull(telephone);
        return new Client(
            Garde.TexteObligatoire(nom, "Le nom du client", LongueurMaxNom, nameof(nom)),
            Garde.TexteObligatoire(prenom, "Le prénom du client", LongueurMaxNom, nameof(prenom)),
            telephone,
            Garde.IdObligatoire(siteId, "Le site du client", nameof(siteId)));
    }
}
