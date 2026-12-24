using Shwo.Application.Calendrier;
using Shwo.Application.Tests.Fakes;

namespace Shwo.Application.Tests;

/// <summary>Paramètres, Calendrier : saisir une fermeture, et ajouter les jours fériés sans doublon.</summary>
public class JoursFermesTests
{
    private readonly FauxJourFermeDepot _jours = new();
    private readonly FausseUniteDeTravail _unite = new();

    [Fact]
    public async Task Une_fermeture_se_cree_se_modifie_et_s_efface()
    {
        JourFermeDto cree = (await new CreerJourFerme(_jours, _unite).ExecuterAsync(new("Ramadan", new(2027, 3, 10), null))).Valeur!;
        Assert.Equal(cree.Debut, cree.Fin);

        JourFermeDto modifie = (await new ModifierJourFerme(_jours, _unite)
            .ExecuterAsync(cree.Id, new("Congés", new(2027, 3, 10), new(2027, 3, 12)))).Valeur!;
        Assert.Equal(("Congés", new DateOnly(2027, 3, 12)), (modifie.Nom, modifie.Fin));

        Assert.Null(await new SupprimerJourFerme(_jours, _unite).ExecuterAsync(cree.Id));
        Assert.Empty(await new ListerJoursFermes(_jours).ExecuterAsync());
        Assert.Equal("introuvable", (await new SupprimerJourFerme(_jours, _unite).ExecuterAsync(cree.Id))!.Code);
        Assert.Equal("introuvable", (await new ModifierJourFerme(_jours, _unite).ExecuterAsync(cree.Id, new("X", new(2027, 3, 10), null))).Erreur!.Code);
    }

    [Fact]
    public async Task Les_jours_feries_s_ajoutent_une_seule_fois_et_laissent_les_dates_deja_fermees()
    {
        await new CreerJourFerme(_jours, _unite).ExecuterAsync(new("Congés de Noël", new(2027, 12, 20), new(2027, 12, 31)));
        AjouterJoursFeries ajouter = new(_jours, _unite);

        IReadOnlyList<JourFermeDto> apres = await ajouter.ExecuterAsync(new(2027));
        Assert.Equal(8, apres.Count);
        Assert.DoesNotContain(apres, j => j.Nom == "Noël");
        Assert.Equal("Jour de l'an", apres[0].Nom);

        Assert.Equal(8, (await ajouter.ExecuterAsync(new(2027))).Count);
    }
}
