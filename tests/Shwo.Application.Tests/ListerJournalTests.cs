using Shwo.Application.Abstractions;
using Shwo.Application.Journal;
using Shwo.Domain.Journal;

namespace Shwo.Application.Tests;

public sealed class ListerJournalTests
{
    private sealed class FauxJournal(int nombre) : IJournalDepot
    {
        private readonly List<EntreeJournal> _entrees = Enumerable.Range(0, nombre)
            .Select(i => EntreeJournal.Creer(DateTimeOffset.UnixEpoch.AddDays(-i), CategorieJournal.Argent, "awa@shwo.cm", $"Action {i}"))
            .ToList();

        public Task<IReadOnlyList<EntreeJournal>> ListerAsync(CategorieJournal? categorie, int passer, int prendre, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<EntreeJournal>>(_entrees.Skip(passer).Take(prendre).ToList());
    }

    [Theory]
    [InlineData(1, 50, true, "Action 0")]
    [InlineData(2, 50, false, "Action 50")]
    [InlineData(0, 50, true, "Action 0")] // une page absurde vaut la première
    public async Task Le_journal_se_lit_par_pages_de_50(int page, int attendues, bool suite, string premiere)
    {
        PageJournalDto lue = await new ListerJournal(new FauxJournal(100)).ExecuterAsync(null, page);

        Assert.Equal((attendues, suite, premiere), (lue.Entrees.Count, lue.Suite, lue.Entrees[0].Texte));
    }
}
