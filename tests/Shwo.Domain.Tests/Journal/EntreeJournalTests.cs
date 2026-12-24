using Shwo.Domain.Journal;

namespace Shwo.Domain.Tests.Journal;

public sealed class EntreeJournalTests
{
    private static readonly DateTimeOffset Maintenant = new(2026, 12, 24, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Une_entree_dit_qui_a_fait_quoi_et_quand()
    {
        EntreeJournal entree = EntreeJournal.Creer(Maintenant, CategorieJournal.Argent, "awa@shwo.cm", "Paiement annulé");

        Assert.Equal(
            (Maintenant, CategorieJournal.Argent, "awa@shwo.cm", "Paiement annulé"),
            (entree.Le, entree.Categorie, entree.Auteur, entree.Texte));
    }

    [Fact]
    public void Un_texte_trop_long_est_coupe_sans_bloquer_l_action()
    {
        EntreeJournal entree = EntreeJournal.Creer(Maintenant, CategorieJournal.Argent, "awa@shwo.cm", new string('x', 1000));

        Assert.Equal(EntreeJournal.LongueurMaxTexte, entree.Texte.Length);
        Assert.EndsWith("…", entree.Texte);
    }
}
