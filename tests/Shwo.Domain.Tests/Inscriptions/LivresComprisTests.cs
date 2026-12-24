using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Tests.Inscriptions;

/// <summary>Un livre compris dans les frais : promis à l'inscription, remis une seule fois, sans rien changer à ce qui est dû.</summary>
public class LivresComprisTests
{
    private static readonly Guid ManuelId = Guid.NewGuid();
    private static readonly DateOnly Le20Mars = new(2027, 3, 20);

    private readonly Inscription _inscription = Inscription.Creer(
        Guid.NewGuid(), Guid.NewGuid(), Tarif.Creer(Guid.NewGuid(), Guid.NewGuid(), Niveau.A1, Montant.Creer(75_000m)), Montant.Creer(10_000m), Le20Mars, 12);

    [Fact]
    public void Un_livre_promis_reste_a_remettre_et_ne_coute_rien()
    {
        LivreCompris livre = _inscription.ComprendreLivre(ManuelId, " Menschen A1 ");

        Assert.Equal((ManuelId, "Menschen A1", (DateOnly?)null), (livre.DocumentId, livre.Titre, livre.RemisLe));
        Assert.Equal(Montant.Creer(85_000m), _inscription.TotalDu);
        Assert.Throws<InvalidOperationException>(() => _inscription.ComprendreLivre(ManuelId, "Menschen A1"));
    }

    [Fact]
    public void Il_se_remet_une_seule_fois_meme_apres_la_fin_du_cours()
    {
        LivreCompris livre = _inscription.ComprendreLivre(ManuelId, "Menschen A1");
        _inscription.Terminer(Le20Mars.AddDays(30));

        _inscription.RemettreLivre(livre.Id, Le20Mars.AddDays(31));

        Assert.Equal(Le20Mars.AddDays(31), livre.RemisLe);
        Assert.Throws<InvalidOperationException>(() => _inscription.RemettreLivre(livre.Id, Le20Mars.AddDays(32)));
        Assert.Throws<InvalidOperationException>(() => _inscription.RemettreLivre(Guid.NewGuid(), Le20Mars));
    }

    [Fact]
    public void Une_remise_annulee_laisse_le_livre_a_remettre()
    {
        LivreCompris livre = _inscription.ComprendreLivre(ManuelId, "Menschen A1");
        Assert.Throws<InvalidOperationException>(() => _inscription.AnnulerRemiseLivre(livre.Id));
        _inscription.RemettreLivre(livre.Id, Le20Mars);

        _inscription.AnnulerRemiseLivre(livre.Id);

        Assert.Null(livre.RemisLe);
    }
}
