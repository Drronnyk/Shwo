using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Plateforme;

namespace Shwo.Application.Tests;

/// <summary>Les écrans ouverts d'un centre attendent d'être prévenus que leur accès a changé.</summary>
public class SignalAccesTests
{
    private static readonly TimeSpan Delai = TimeSpan.FromSeconds(25);
    private static readonly Guid Goethe = Guid.NewGuid();

    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 1, 25, 9, 0, 0, TimeSpan.Zero));
    private readonly SignalAcces _signal;

    public SignalAccesTests() => _signal = new SignalAcces(_horloge);

    private Task<string> Attendre(string? connue, Guid? centre = null, CancellationToken ct = default) =>
        _signal.AttendreAsync(centre ?? Goethe, connue, Delai, ct);

    [Fact]
    public async Task Un_signal_reveille_tous_les_ecrans_de_ce_centre_et_d_aucun_autre()
    {
        string version = await Attendre(null);
        Task<string> premier = Attendre(version);
        Task<string> second = Attendre(version);
        Guid lingua = Guid.NewGuid();
        Task<string> autreCentre = Attendre(await Attendre(null, lingua), lingua);
        Assert.False(premier.IsCompleted);

        _signal.Signaler(Goethe);

        Assert.NotEqual(version, await premier);
        Assert.Equal(await premier, await second);
        Assert.False(autreCentre.IsCompleted);
    }

    [Fact]
    public async Task Un_signal_arrive_entre_deux_attentes_n_est_pas_perdu()
    {
        string version = await Attendre(null);
        _signal.Signaler(Goethe);
        Assert.NotEqual(version, await Attendre(version));
    }

    [Fact]
    public async Task Sans_changement_l_attente_finit_et_minuit_change_la_version()
    {
        string version = await Attendre(null);
        Task<string> attente = Attendre(version);
        _horloge.Advance(Delai);
        Assert.Equal(version, await attente);

        // Un abonnement peut finir ce jour-là sans que personne n'agisse.
        _horloge.Advance(TimeSpan.FromDays(1));
        Assert.NotEqual(version, await Attendre(version));
    }

    [Fact]
    public async Task Un_ecran_ferme_n_attend_plus()
    {
        using CancellationTokenSource ferme = new();
        Task<string> attente = Attendre(await Attendre(null), ct: ferme.Token);
        await ferme.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => attente);
    }
}
