using Shwo.Api.Taches;

namespace Shwo.Api.Tests;

/// <summary>Le calcul de l'heure de passage de la tâche quotidienne (1 h du matin à Douala).</summary>
public class TacheMensualitesTests
{
    [Fact]
    public void En_fin_d_apres_midi_la_tache_attend_1_h_du_matin_le_lendemain()
    {
        // 15 h UTC = 16 h à Douala : prochain passage à 1 h le lendemain, soit dans 9 h.
        DateTimeOffset maintenant = new(2027, 3, 20, 15, 0, 0, TimeSpan.Zero);

        Assert.Equal(TimeSpan.FromHours(9), TacheMensualites.DelaiAvantProchainPassage(maintenant));
    }

    [Fact]
    public void Juste_apres_minuit_a_Douala_la_tache_attend_1_h_le_jour_meme()
    {
        // 23 h 30 UTC le 19 = 0 h 30 le 20 à Douala : passage à 1 h le 20, dans 30 minutes.
        DateTimeOffset maintenant = new(2027, 3, 19, 23, 30, 0, TimeSpan.Zero);

        Assert.Equal(TimeSpan.FromMinutes(30), TacheMensualites.DelaiAvantProchainPassage(maintenant));
    }

    [Fact]
    public void Pile_a_1_h_la_tache_attend_le_lendemain()
    {
        // 0 h UTC = 1 h à Douala : le passage du jour vient d'avoir lieu.
        DateTimeOffset maintenant = new(2027, 3, 20, 0, 0, 0, TimeSpan.Zero);

        Assert.Equal(TimeSpan.FromDays(1), TacheMensualites.DelaiAvantProchainPassage(maintenant));
    }
}
