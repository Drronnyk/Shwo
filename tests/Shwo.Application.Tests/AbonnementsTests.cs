using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Plateforme;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Centres;
using Shwo.Domain.Plateforme;

namespace Shwo.Application.Tests;

/// <summary>
/// L'abonnement de chaque centre : l'administrateur le règle, le directeur est prévenu avant l'échéance,
/// et l'accès se ferme ce jour-là.
/// </summary>
public class AbonnementsTests
{
    private static readonly DateOnly Aujourdhui = new(2027, 1, 24);

    private readonly FauxPlateformeDepot _plateforme = new();
    private readonly FauxForfaitDepot _forfaits = new();
    private readonly FauxCentreDepot _centres = new();
    private readonly FausseUniteDeTravail _uniteDeTravail = new();
    private readonly FauxEnvoyeurEmail _emails = new();
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 1, 24, 9, 0, 0, TimeSpan.Zero));

    private readonly Forfait _croissance = Forfait.Creer(
        new ReglagesForfait("Croissance", "Pour grandir", null, null, new LimitesForfait(300, 15, 2, null, 0), "Support"), 1);
    private readonly Centre _goethe = Centre.Creer("Goethe Douala", DateTimeOffset.UnixEpoch);

    public AbonnementsTests()
    {
        _forfaits.Ajouter(_croissance);
        _plateforme.Forfaits = _forfaits;
        _plateforme.Centres.Add(_goethe);
        _centres.Centres.Add(_goethe);
        _plateforme.EmailsDirecteurs[_goethe.Id] = ["awa@goethe.cm", "paul@goethe.cm"];
    }

    private void Abonner(DateOnly fin, DateOnly? debut = null) =>
        _goethe.Abonner(Abonnement.Creer(_croissance.Id, debut ?? new DateOnly(2027, 1, 1), fin));

    private DefinirAbonnement Definir() => new(_plateforme, _forfaits, new FauxFactureDepot(_plateforme), _uniteDeTravail, new SignalAcces(_horloge), _horloge);

    private RappelerAbonnements Rappeler() => new(_plateforme, _forfaits, new FauxFactureDepot(_plateforme), _emails, _uniteDeTravail, _horloge);

    private Task<Erreur?> VerifierAsync() =>
        new VerifierAbonnement(_centres, new FauxCentreCourant(_goethe.Id), _horloge).ExecuterAsync();

    // ---------- Réglage par l'administrateur ----------

    [Fact]
    public async Task L_administrateur_donne_un_abonnement_a_un_centre_qui_n_en_avait_pas()
    {
        Assert.Null((await new ListerCentres(_plateforme, _horloge).ExecuterAsync())[0].Abonnement);

        CentrePlateformeDto centre = (await Definir().ExecuterAsync(
            _goethe.Id, new SaisieAbonnement(_croissance.Id, new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 31)))).Valeur!;

        Assert.Equal(
            new AbonnementDto(
                _croissance.Id, "Croissance", new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 31), EtatAbonnement.BientotFini, 7),
            centre.Abonnement);
        Assert.Equal(1, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Un_centre_ou_un_forfait_inconnu_est_refuse()
    {
        SaisieAbonnement saisie = new(_croissance.Id, new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 31));

        Assert.Equal("introuvable", (await Definir().ExecuterAsync(Guid.NewGuid(), saisie)).Erreur!.Code);
        Assert.Equal(
            "saisie-invalide",
            (await Definir().ExecuterAsync(_goethe.Id, saisie with { ForfaitId = Guid.NewGuid() })).Erreur!.Code);
        Assert.Null(_goethe.Abonnement);
    }

    [Fact]
    public async Task Un_forfait_porte_par_un_centre_ne_se_supprime_pas()
    {
        Abonner(new DateOnly(2027, 1, 31));
        _forfaits.Utilises.Add(_croissance.Id);

        Resultat<IReadOnlyList<ForfaitDto>> resultat =
            await new SupprimerForfait(_forfaits, _uniteDeTravail).ExecuterAsync(_croissance.Id);

        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.Single(await _forfaits.ListerAsync(default));
    }

    // ---------- Rappel ----------

    [Fact]
    public async Task Sept_jours_avant_l_echeance_chaque_directeur_recoit_un_seul_rappel()
    {
        Abonner(Aujourdhui.AddDays(7));

        Assert.Equal(1, await Rappeler().ExecuterAsync());
        Assert.Equal(0, await Rappeler().ExecuterAsync());

        Assert.Equal(["awa@goethe.cm", "paul@goethe.cm"], _emails.Envoyes.Select(e => e.Destinataire));
        MessageEmail message = _emails.Envoyes[0];
        Assert.Contains("31 janvier 2027", message.Objet);
        Assert.Contains("Croissance", message.Texte);
        Assert.Contains("Goethe Douala", message.Texte);
        Assert.Contains("Vos données", message.Texte);

        // Quatre jours plus tard : le deuxième rappel, à trois jours.
        _horloge.Advance(TimeSpan.FromDays(4));
        Assert.Equal(1, await Rappeler().ExecuterAsync());
        Assert.Contains("dans 3 jours", _emails.Envoyes[^1].Texte);
    }

    [Fact]
    public async Task Rien_ne_part_a_huit_jours_ni_a_l_echeance()
    {
        Abonner(Aujourdhui.AddDays(8));
        Assert.Equal(0, await Rappeler().ExecuterAsync());

        Abonner(Aujourdhui);
        Assert.Equal(0, await Rappeler().ExecuterAsync());
        Assert.Empty(_emails.Envoyes);
    }

    [Fact]
    public async Task Un_rappel_que_personne_n_a_recu_est_retente()
    {
        Abonner(Aujourdhui.AddDays(7));
        _emails.EnPanne = true;
        Assert.Equal(0, await Rappeler().ExecuterAsync());

        _emails.EnPanne = false;
        _horloge.Advance(TimeSpan.FromDays(2));
        Assert.Equal(1, await Rappeler().ExecuterAsync());
        Assert.Contains("dans 5 jours", _emails.Envoyes[0].Texte);
    }

    // ---------- Blocage à l'échéance ----------

    [Fact]
    public async Task L_acces_reste_ouvert_sans_abonnement_et_jusqu_a_la_veille_de_l_echeance()
    {
        Assert.Null(await VerifierAsync());

        Abonner(Aujourdhui.AddDays(1));
        Assert.Null(await VerifierAsync());

        // Un abonnement qui n'a pas commencé ne bloque pas : le directeur prépare son centre.
        Abonner(Aujourdhui.AddMonths(2), debut: Aujourdhui.AddMonths(1));
        Assert.Null(await VerifierAsync());
    }

    [Fact]
    public async Task L_acces_se_ferme_a_l_echeance_et_se_rouvre_au_renouvellement()
    {
        Abonner(Aujourdhui);
        Erreur? erreur = await VerifierAsync();
        Assert.Equal("abonnement-termine", erreur!.Code);
        Assert.Contains("24 janvier 2027", erreur.Message);

        Abonner(Aujourdhui.AddMonths(1));
        Assert.Null(await VerifierAsync());
    }

    [Fact]
    public async Task Un_centre_bloque_est_ferme_meme_avec_un_abonnement_en_cours()
    {
        Abonner(Aujourdhui.AddMonths(1));
        _goethe.Suspendre();
        Assert.Equal("centre-suspendu", (await VerifierAsync())!.Code);

        _goethe.Reactiver();
        Assert.Null(await VerifierAsync());
    }

    // ---------- La cloche ----------

    [Fact]
    public async Task Le_directeur_lit_l_abonnement_de_son_centre_ou_rien_s_il_n_en_a_pas()
    {
        ObtenirAbonnement obtenir = new(_centres, _forfaits, new FauxCentreCourant(_goethe.Id), _horloge);
        Assert.Null(await obtenir.ExecuterAsync());

        Abonner(Aujourdhui.AddDays(3));
        AbonnementDto abonnement = (await obtenir.ExecuterAsync())!;
        Assert.Equal(("Croissance", EtatAbonnement.BientotFini, 3), (abonnement.Forfait, abonnement.Etat, abonnement.JoursRestants));
    }
}
