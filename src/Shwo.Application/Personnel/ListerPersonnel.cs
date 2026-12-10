using System.Globalization;
using Shwo.Application.Abstractions;
using Shwo.Domain.Personnel;

namespace Shwo.Application.Personnel;

public enum StatutMembre
{
    Actif,
    Desactive,
}

/// <param name="SiteId">Le site affiché en haut. Null : tout le personnel.</param>
/// <param name="Texte">Facultatif : nom, prénom, téléphone ou e-mail.</param>
/// <param name="Page">À partir de 1. Au-delà de la dernière page, on renvoie la dernière.</param>
/// <param name="Taille">15, 25 ou 50. Toute autre valeur donne 15.</param>
public sealed record ListerPersonnelRequete(
    Guid? SiteId,
    string? Texte = null,
    RolePersonnel? Role = null,
    StatutMembre? Statut = null,
    int Page = 1,
    int Taille = 15);

/// <summary>Les chiffres du site entier (directeurs compris), quels que soient la recherche et les filtres.</summary>
public sealed record IndicateursPersonnelDto(int Total, int Secretaires, int Enseignants, int Desactives);

/// <param name="TotalFiltre">Le nombre de membres qui répondent à la recherche et aux filtres.</param>
public sealed record PagePersonnelDto(
    IReadOnlyList<MembrePersonnelDto> Membres,
    int Page,
    int Taille,
    int TotalFiltre,
    int NombreDePages,
    IndicateursPersonnelDto Indicateurs);

/// <summary>
/// La liste du personnel d'un site, et les directeurs, page par page, avec recherche, filtres et indicateurs.
/// </summary>
/// <remarks>Comme pour les apprenants, en mémoire : un centre compte quelques dizaines de personnes.</remarks>
public sealed class ListerPersonnel(IMembrePersonnelDepot membres)
{
    public static readonly IReadOnlyList<int> TaillesPermises = [15, 25, 50];

    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR");
    private const CompareOptions SansAccentNiCasse = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;

    public async Task<PagePersonnelDto> ExecuterAsync(ListerPersonnelRequete requete, CancellationToken ct = default)
    {
        StringComparer ordre = StringComparer.Create(Francais, ignoreCase: true);
        List<MembrePersonnelDto> tous = (await membres.ListerParSiteAsync(requete.SiteId, ct))
            .Select(MembrePersonnelDto.Depuis)
            .OrderBy(m => m.Nom, ordre)
            .ThenBy(m => m.Prenom, ordre)
            .ToList();

        IndicateursPersonnelDto indicateurs = new(
            tous.Count,
            tous.Count(m => m.Role == RolePersonnel.Secretaire),
            tous.Count(m => m.Role == RolePersonnel.Enseignant),
            tous.Count(m => !m.Actif));

        List<MembrePersonnelDto> filtres = tous
            .Where(m => Correspond(m, requete.Texte))
            .Where(m => requete.Role is null || m.Role == requete.Role)
            .Where(m => requete.Statut is null || m.Actif == (requete.Statut == StatutMembre.Actif))
            .ToList();

        int taille = TaillesPermises.Contains(requete.Taille) ? requete.Taille : TaillesPermises[0];
        int nombreDePages = (int)Math.Ceiling(filtres.Count / (double)taille);
        int page = Math.Clamp(requete.Page, 1, Math.Max(1, nombreDePages));

        return new PagePersonnelDto(
            filtres.Skip((page - 1) * taille).Take(taille).ToList(),
            page,
            taille,
            filtres.Count,
            nombreDePages,
            indicateurs);
    }

    /// <summary>Sans accents ni majuscules pour les noms ; chiffres seuls pour le téléphone (« 677 12 »).</summary>
    private static bool Correspond(MembrePersonnelDto membre, string? texte)
    {
        string cherche = texte?.Trim() ?? string.Empty;
        if (cherche.Length == 0)
        {
            return true;
        }

        string chiffres = new(cherche.Where(char.IsAsciiDigit).ToArray());
        return Contient($"{membre.Prenom} {membre.Nom}", cherche)
            || Contient($"{membre.Nom} {membre.Prenom}", cherche)
            || (chiffres.Length >= 2 && membre.Telephone.Contains(chiffres, StringComparison.Ordinal))
            || (membre.Email is not null && Contient(membre.Email, cherche));
    }

    private static bool Contient(string source, string cherche) =>
        Francais.CompareInfo.IndexOf(source, cherche, SansAccentNiCasse) >= 0;
}
