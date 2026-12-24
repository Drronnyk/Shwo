using Shwo.Application.Abstractions;
using Shwo.Domain.Journal;

namespace Shwo.Application.Journal;

public sealed record EntreeJournalDto(Guid Id, DateTimeOffset Le, CategorieJournal Categorie, string Auteur, string Texte);

/// <param name="Suite">Vrai s'il reste des actions plus anciennes : on peut demander la page suivante.</param>
public sealed record PageJournalDto(IReadOnlyList<EntreeJournalDto> Entrees, bool Suite);

/// <summary>Paramètres, Journal d'activité : qui a fait quoi dans le centre, du plus récent au plus ancien.</summary>
public sealed class ListerJournal(IJournalDepot journal)
{
    public const int TaillePage = 50;

    /// <param name="page">À partir de 1.</param>
    public async Task<PageJournalDto> ExecuterAsync(CategorieJournal? categorie, int page, CancellationToken ct = default)
    {
        int passer = (Math.Clamp(page, 1, 100_000) - 1) * TaillePage;
        // Une de plus que la page : elle dit s'il y a une suite, sans compter tout le journal.
        IReadOnlyList<EntreeJournal> lues = await journal.ListerAsync(categorie, passer, TaillePage + 1, ct);
        return new PageJournalDto(
            lues.Take(TaillePage).Select(e => new EntreeJournalDto(e.Id, e.Le, e.Categorie, e.Auteur, e.Texte)).ToList(),
            lues.Count > TaillePage);
    }
}
