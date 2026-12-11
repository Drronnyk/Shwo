using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Common;
using Shwo.Application.TableauDeBord;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>
/// US-11 : le directeur voit les recettes du mois et le total des impayés, site par site.
/// </summary>
public class TableauDeBordTests
{
    private readonly FauxSiteDepot _sites = new();
    private readonly FauxInscriptionDepot _inscriptions = new();

    // Le 20 mai 2027 à 10 h, heure de Douala.
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 5, 20, 9, 0, 0, TimeSpan.Zero));

    // Niveau à 25 000 en 4 semaines, frais d'inscription 10 000.
    private readonly Tarif _anglaisB1 = Tarif.Creer(Guid.NewGuid(), Guid.NewGuid(), Niveau.B1, Montant.Creer(25_000m));

    private readonly Site _akwa = Site.Creer("Akwa", "Douala");
    private readonly Site _bastos = Site.Creer("Bastos", "Yaoundé");

    public TableauDeBordTests()
    {
        _sites.Ajouter(_akwa);
        _sites.Ajouter(_bastos);
    }

    private ObtenirTableauDeBord CasDUsage() => new(_sites, _inscriptions, _horloge);

    private Inscription Inscrire(Site site, DateOnly debut)
    {
        Inscription inscription = Inscription.Creer(Guid.NewGuid(), site.Id, _anglaisB1, Montant.Creer(10_000m), debut, 4);
        _inscriptions.Ajouter(inscription);
        return inscription;
    }

    private static Paiement Payer(Inscription inscription, decimal montant, ModePaiement mode, DateOnly date) =>
        inscription.EnregistrerPaiement(
            Montant.Creer(montant), mode, mode == ModePaiement.Especes ? null : $"REF-{Guid.NewGuid():N}"[..12], date);

    private static BilanSiteDto Bilan(TableauDeBordDto tableau, Site site) =>
        tableau.Sites.Single(s => s.SiteId == site.Id);

    [Fact]
    public async Task Les_recettes_du_mois_sont_comptees_par_site_et_par_mode()
    {
        Inscription aicha = Inscrire(_akwa, new DateOnly(2027, 4, 2));
        Payer(aicha, 35_000m, ModePaiement.Especes, new DateOnly(2027, 4, 2));      // avril : hors du mois
        Payer(aicha, 15_000m, ModePaiement.OrangeMoney, new DateOnly(2027, 5, 2));
        Payer(aicha, 10_000m, ModePaiement.Especes, new DateOnly(2027, 5, 31));
        Inscription paul = Inscrire(_bastos, new DateOnly(2027, 5, 1));
        Payer(paul, 20_000m, ModePaiement.MtnMobileMoney, new DateOnly(2027, 5, 1));

        Resultat<TableauDeBordDto> resultat = await CasDUsage().ExecuterAsync(new TableauDeBordRequete(2027, 5));

        TableauDeBordDto tableau = resultat.Valeur!;
        BilanSiteDto akwa = Bilan(tableau, _akwa);
        Assert.Equal(25_000m, akwa.Recettes);
        Assert.Equal(10_000m, akwa.Especes);
        Assert.Equal(15_000m, akwa.OrangeMoney);
        Assert.Equal(0m, akwa.MtnMobileMoney);
        Assert.Equal(2, akwa.NombrePaiements);
        Assert.Equal(20_000m, Bilan(tableau, _bastos).Recettes);
        Assert.Equal(45_000m, tableau.Recettes);
    }

    [Fact]
    public async Task Un_paiement_annule_ne_compte_pas_dans_les_recettes()
    {
        Inscription aicha = Inscrire(_akwa, new DateOnly(2027, 5, 2));
        Paiement errone = Payer(aicha, 50_000m, ModePaiement.Especes, new DateOnly(2027, 5, 2));
        aicha.AnnulerPaiement(errone.Id, "Montant mal saisi");
        Payer(aicha, 5_000m, ModePaiement.Especes, new DateOnly(2027, 5, 2));

        TableauDeBordDto tableau = (await CasDUsage().ExecuterAsync(new TableauDeBordRequete(2027, 5))).Valeur!;

        Assert.Equal(5_000m, Bilan(tableau, _akwa).Recettes);
        Assert.Equal(1, Bilan(tableau, _akwa).NombrePaiements);
    }

    [Fact]
    public async Task Les_impayes_sont_ceux_du_jour_avec_les_inscriptions_terminees()
    {
        // Début le 20 mars, niveau fini le 17 avril, rien payé : frais + niveau en retard (35 000).
        Inscrire(_akwa, new DateOnly(2027, 3, 20));
        // Terminée fin mars : frais + niveau (35 000) restent dus.
        Inscription terminee = Inscrire(_akwa, new DateOnly(2027, 3, 1));
        terminee.Terminer(new DateOnly(2027, 3, 31));
        // À jour : 35 000 payés pour un début le 15 mai.
        Inscription aJour = Inscrire(_bastos, new DateOnly(2027, 5, 15));
        Payer(aJour, 35_000m, ModePaiement.Especes, new DateOnly(2027, 5, 15));

        TableauDeBordDto tableau = (await CasDUsage().ExecuterAsync(new TableauDeBordRequete(null, null))).Valeur!;

        BilanSiteDto akwa = Bilan(tableau, _akwa);
        Assert.Equal(70_000m, akwa.Impayes);
        Assert.Equal(2, akwa.DossiersEnRetard);
        Assert.Equal(1, akwa.InscriptionsActives);
        BilanSiteDto bastos = Bilan(tableau, _bastos);
        Assert.Equal(0m, bastos.Impayes);
        Assert.Equal(0, bastos.DossiersEnRetard);
        Assert.Equal(1, bastos.InscriptionsActives);
        Assert.Equal(70_000m, tableau.Impayes);
    }

    [Fact]
    public async Task Sans_mois_demande_c_est_le_mois_en_cours_a_Douala()
    {
        // Le 31 mai à 23 h 30 UTC, il est déjà le 1er juin à Douala.
        _horloge.SetUtcNow(new DateTimeOffset(2027, 5, 31, 23, 30, 0, TimeSpan.Zero));

        TableauDeBordDto tableau = (await CasDUsage().ExecuterAsync(new TableauDeBordRequete(null, null))).Valeur!;

        Assert.Equal(2027, tableau.Annee);
        Assert.Equal(6, tableau.Mois);
        Assert.Equal(new DateOnly(2027, 6, 1), tableau.Date);
    }

    [Fact]
    public async Task Un_site_sans_inscription_apparait_quand_meme_et_les_sites_sont_tries_par_nom()
    {
        TableauDeBordDto tableau = (await CasDUsage().ExecuterAsync(new TableauDeBordRequete(2027, 5))).Valeur!;

        Assert.Equal(["Akwa", "Bastos"], tableau.Sites.Select(s => s.Nom));
        Assert.All(tableau.Sites, s => Assert.Equal(0m, s.Recettes));
    }

    [Theory]
    [InlineData(2027, 0)]
    [InlineData(2027, 13)]
    [InlineData(null, 5)]
    [InlineData(2027, null)]
    [InlineData(1999, 5)]
    public async Task Un_mois_invalide_ou_incomplet_est_refuse(int? annee, int? mois)
    {
        Resultat<TableauDeBordDto> resultat = await CasDUsage().ExecuterAsync(new TableauDeBordRequete(annee, mois));

        Assert.Equal("saisie-invalide", resultat.Erreur!.Code);
    }
}
