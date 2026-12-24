using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Centres;
using Shwo.Application.Common;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Centres;
using Shwo.Domain.Inscriptions;

namespace Shwo.Application.Tests;

/// <summary>L'onglet Paramètres : le directeur règle le nom, les coordonnées, les mentions et le logo de son centre.</summary>
public class ParametresCentreTests
{
    // L'en-tête d'un vrai PNG de 500 × 500 pixels (bloc IHDR), la taille minimale d'un logo.
    private static readonly byte[] Png =
        [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 0x49, 0x48, 0x44, 0x52, 0, 0, 0x01, 0xF4, 0, 0, 0x01, 0xF4, 8, 6, 0, 0, 0];

    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2026, 12, 16, 15, 0, 0, TimeSpan.Zero));
    private readonly FauxCentreDepot _centres = new();
    private readonly FausseUniteDeTravail _unite = new();
    private readonly Centre _bingDeutsch;

    public ParametresCentreTests()
    {
        _bingDeutsch = Centre.Creer("BingDeutsch", _horloge.GetUtcNow());
        _centres.Centres.Add(_bingDeutsch);
    }

    private FauxCentreCourant Courant() => new(_bingDeutsch.Id);

    [Fact]
    public async Task Les_parametres_sont_ceux_du_centre_de_la_personne_connectee()
    {
        _centres.Centres.Add(Centre.Creer("Autre centre", _horloge.GetUtcNow()));

        Resultat<CentreDto> resultat = await new ObtenirCentre(_centres, Courant()).ExecuterAsync();

        Assert.Equal("BingDeutsch", resultat.Valeur!.Nom);
        Assert.False(resultat.Valeur.ALogo);
    }

    [Fact]
    public async Task Sans_centre_connu_les_parametres_sont_introuvables()
    {
        Resultat<CentreDto> resultat = await new ObtenirCentre(_centres, new FauxCentreCourant(null)).ExecuterAsync();

        Assert.Equal("introuvable", resultat.Erreur!.Code);
    }

    [Fact]
    public async Task Modifier_les_parametres_change_le_centre_et_sauvegarde()
    {
        ModifierCentre modifier = new(_centres, Courant(), _unite);

        Resultat<CentreDto> resultat = await modifier.ExecuterAsync(new ModifierCentreCommande(
            "BingDeutsch Douala", "Rue Joss, Akwa", "677 12 34 56", "contact@bingdeutsch.cm", "Frais non remboursables."));

        Assert.Equal("BingDeutsch Douala", _bingDeutsch.Nom);
        Assert.Equal("+237677123456", resultat.Valeur!.Telephone);
        Assert.Equal("Frais non remboursables.", resultat.Valeur.MentionsRecu);
        Assert.Equal(1, _unite.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Un_telephone_invalide_est_refuse_sans_rien_changer()
    {
        ModifierCentre modifier = new(_centres, Courant(), _unite);

        Resultat<CentreDto> resultat = await modifier.ExecuterAsync(
            new ModifierCentreCommande("Nouveau nom", null, "123", null, null));

        Assert.Equal("saisie-invalide", resultat.Erreur!.Code);
        Assert.Equal("BingDeutsch", _bingDeutsch.Nom);
        Assert.Equal(0, _unite.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Importer_un_logo_le_garde_avec_l_heure_de_l_import()
    {
        DefinirLogoCentre definir = new(_centres, Courant(), _unite, _horloge);

        Resultat<CentreDto> resultat = await definir.ExecuterAsync(Png);

        Assert.True(resultat.Valeur!.ALogo);
        Assert.Equal(_horloge.GetUtcNow(), resultat.Valeur.LogoModifieLe);
        Assert.Equal("image/png", _bingDeutsch.Logo!.TypeMime);
        Assert.Equal(1, _unite.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Un_fichier_qui_n_est_pas_une_image_est_refuse()
    {
        DefinirLogoCentre definir = new(_centres, Courant(), _unite, _horloge);

        Resultat<CentreDto> resultat = await definir.ExecuterAsync([.. "%PDF-1.7"u8]);

        Assert.Equal("saisie-invalide", resultat.Erreur!.Code);
        Assert.Null(_bingDeutsch.Logo);
    }

    [Fact]
    public async Task Un_logo_de_moins_de_500_pixels_de_cote_est_refuse_avec_sa_taille()
    {
        DefinirLogoCentre definir = new(_centres, Courant(), _unite, _horloge);
        byte[] petit = [.. Png];
        petit[18] = 0x01;
        petit[19] = 0x40; // Largeur : 320 pixels.

        Resultat<CentreDto> resultat = await definir.ExecuterAsync(petit);

        Assert.Equal("saisie-invalide", resultat.Erreur!.Code);
        Assert.Contains("au moins 500 × 500 pixels (celui-ci fait 320 × 500)", resultat.Erreur.Message);
        Assert.Null(_bingDeutsch.Logo);
    }

    [Fact]
    public async Task Le_logo_se_lit_avec_son_type_et_se_retire()
    {
        await new DefinirLogoCentre(_centres, Courant(), _unite, _horloge).ExecuterAsync(Png);

        Resultat<LogoDto> lu = await new ObtenirLogoCentre(_centres, Courant()).ExecuterAsync();
        Assert.Equal("image/png", lu.Valeur!.TypeMime);
        Assert.Equal(Png, lu.Valeur.Contenu);

        await new RetirerLogoCentre(_centres, Courant(), _unite).ExecuterAsync();

        Resultat<LogoDto> apres = await new ObtenirLogoCentre(_centres, Courant()).ExecuterAsync();
        Assert.Equal("introuvable", apres.Erreur!.Code);
    }

    [Fact]
    public async Task Les_mentions_legales_s_enregistrent_sans_toucher_au_reste_du_centre()
    {
        Resultat<CentreDto> resultat = await new ModifierMentionsLegales(_centres, Courant(), _unite)
            .ExecuterAsync(new ModifierMentionsLegalesCommande("123/MINEFOP", "M012345678901A"));

        Assert.Equal(
            ("BingDeutsch", "123/MINEFOP", "M012345678901A"),
            (resultat.Valeur!.Nom, resultat.Valeur.NumeroAgrement, resultat.Valeur.NumeroContribuable));
        Assert.Equal(1, _unite.NombreDeSauvegardes);

        Resultat<CentreDto> tropLong = await new ModifierMentionsLegales(_centres, Courant(), _unite)
            .ExecuterAsync(new ModifierMentionsLegalesCommande(new string('1', 51), null));
        Assert.Equal("saisie-invalide", tropLong.Erreur!.Code);
        Assert.Equal(1, _unite.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Le_directeur_choisit_le_style_des_recus()
    {
        Resultat<CentreDto> resultat = await new ChoisirStyleRecu(_centres, Courant(), _unite)
            .ExecuterAsync(new ChoisirStyleRecuCommande(StyleRecu.Moderne));

        Assert.Equal(StyleRecu.Moderne, resultat.Valeur!.StyleRecu);
        Assert.Equal(1, _unite.NombreDeSauvegardes);
    }

    // ---------- Moyens de paiement ----------

    [Fact]
    public async Task Le_directeur_choisit_les_moyens_de_paiement_de_son_centre()
    {
        Resultat<CentreDto> resultat = await new ChoisirModesPaiement(_centres, Courant(), _unite)
            .ExecuterAsync(new ChoisirModesPaiementCommande([ModePaiement.Especes, ModePaiement.VirementBancaire]));

        Assert.Equal([ModePaiement.Especes, ModePaiement.VirementBancaire], resultat.Valeur!.ModesPaiement);
        Assert.Equal(1, _unite.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Refuser_tous_les_moyens_de_paiement_est_impossible()
    {
        Resultat<CentreDto> resultat = await new ChoisirModesPaiement(_centres, Courant(), _unite)
            .ExecuterAsync(new ChoisirModesPaiementCommande([]));

        Assert.Equal("saisie-invalide", resultat.Erreur!.Code);
        Assert.Contains("au moins un moyen de paiement", resultat.Erreur.Message, StringComparison.Ordinal);
        Assert.Equal(0, _unite.NombreDeSauvegardes);
    }
}
