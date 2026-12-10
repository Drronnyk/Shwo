using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Inscriptions;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>
/// La tâche quotidienne : chaque jour, les mensualités arrivées à leur jour anniversaire
/// sont enregistrées en base, même si personne n'ouvre le dossier.
/// </summary>
public class GenererMensualitesTests
{
    private static readonly DateOnly Le20Mars = new(2027, 3, 20);

    private readonly FauxInscriptionDepot _inscriptions = new();
    private readonly FausseUniteDeTravail _uniteDeTravail = new();

    // Le 19 mars 2027 à 23 h 30 UTC, soit déjà le 20 mars à 0 h 30 à Douala.
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 3, 19, 23, 30, 0, TimeSpan.Zero));

    private readonly Tarif _anglaisB1 = Tarif.Creer(Guid.NewGuid(), Guid.NewGuid(), Niveau.B1, Montant.Creer(25_000m));

    private GenererMensualites Generer() => new(_inscriptions, _uniteDeTravail, _horloge, NullLogger<GenererMensualites>.Instance);

    private Inscription Inscrire(DateOnly debut)
    {
        Inscription inscription = Inscription.Creer(Guid.NewGuid(), Guid.NewGuid(), _anglaisB1, Montant.Creer(10_000m), debut);
        _inscriptions.Ajouter(inscription);
        return inscription;
    }

    private static int Mensualites(Inscription inscription) =>
        inscription.Echeances.Count(e => e.Type == TypeEcheance.Mensualite);

    [Fact]
    public async Task Le_jour_anniversaire_la_mensualite_est_ajoutee_et_sauvegardee()
    {
        Inscription inscription = Inscrire(new DateOnly(2027, 2, 20));

        GenerationMensualites bilan = await Generer().ExecuterAsync();

        Assert.Equal(2, Mensualites(inscription));
        Assert.Equal(1, bilan.MensualitesCreees);
        Assert.Equal(1, bilan.InscriptionsConcernees);
        Assert.Equal(1, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Les_mois_manques_quand_le_serveur_etait_arrete_sont_tous_rattrapes()
    {
        Inscription inscription = Inscrire(new DateOnly(2026, 12, 20));

        GenerationMensualites bilan = await Generer().ExecuterAsync();

        // 20 décembre, 20 janvier, 20 février, 20 mars.
        Assert.Equal(4, Mensualites(inscription));
        Assert.Equal(3, bilan.MensualitesCreees);
    }

    [Fact]
    public async Task Une_inscription_suspendue_ou_terminee_n_est_pas_facturee()
    {
        Inscription suspendue = Inscrire(new DateOnly(2027, 2, 20));
        suspendue.Suspendre();
        Inscription terminee = Inscrire(new DateOnly(2027, 2, 20));
        terminee.Terminer(new DateOnly(2027, 3, 1));

        GenerationMensualites bilan = await Generer().ExecuterAsync();

        Assert.Equal(1, Mensualites(suspendue));
        Assert.Equal(1, Mensualites(terminee));
        Assert.Equal(0, bilan.MensualitesCreees);
    }

    [Fact]
    public async Task Une_deuxieme_execution_le_meme_jour_ne_cree_rien_et_ne_sauvegarde_pas()
    {
        Inscription inscription = Inscrire(new DateOnly(2027, 2, 20));
        await Generer().ExecuterAsync();

        GenerationMensualites bilan = await Generer().ExecuterAsync();

        Assert.Equal(2, Mensualites(inscription));
        Assert.Equal(0, bilan.MensualitesCreees);
        Assert.Equal(1, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Avant_le_jour_anniversaire_rien_n_est_ajoute()
    {
        Inscription inscription = Inscrire(new DateOnly(2027, 2, 21));

        GenerationMensualites bilan = await Generer().ExecuterAsync();

        Assert.Equal(1, Mensualites(inscription));
        Assert.Equal(0, bilan.InscriptionsConcernees);
    }

    [Fact]
    public async Task La_date_du_jour_est_celle_de_Douala_et_non_celle_d_UTC()
    {
        // L'horloge est réglée au 19 mars à 23 h 30 UTC : en UTC, le 20 mars n'est pas encore arrivé.
        Inscription inscription = Inscrire(new DateOnly(2027, 2, 20));

        await Generer().ExecuterAsync();

        Assert.Equal(Le20Mars, inscription.Echeances.Max(e => e.DateEcheance));
    }
}
