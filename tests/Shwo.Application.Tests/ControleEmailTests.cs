using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Tests.Fakes;

namespace Shwo.Application.Tests;

/// <summary>
/// Une adresse e-mail ne sert qu'une fois sur toute la plateforme, tous centres confondus.
/// Seule exception : la fiche d'une personne et son propre compte (le compte d'un apprenant lié à sa fiche,
/// le compte d'un membre du personnel de ce centre).
/// </summary>
public class ControleEmailTests
{
    private const string Adresse = "aicha@exemple.cm";

    private static readonly Guid BingDeutsch = Guid.NewGuid();
    private static readonly Guid AutreCentre = Guid.NewGuid();

    private readonly FausseUniciteEmail _unicite = new();

    private static void DejaUtilisee(Erreur? erreur)
    {
        Assert.NotNull(erreur);
        Assert.Equal("conflit", erreur.Code);
        Assert.Equal("Cette adresse e-mail est déjà utilisée.", erreur.Message);
    }

    // ---------- Apprenant ----------

    [Fact]
    public async Task Un_apprenant_ne_peut_pas_prendre_l_adresse_d_un_apprenant_d_un_autre_centre()
    {
        _unicite.Ajouter(Adresse, new UsageEmail(NatureUsageEmail.Apprenant, Guid.NewGuid(), AutreCentre));

        DejaUtilisee(await ControleEmail.PourApprenantAsync(_unicite, Adresse, apprenantId: null, CancellationToken.None));
    }

    [Fact]
    public async Task Un_apprenant_garde_sa_propre_adresse_et_celle_de_son_propre_compte()
    {
        Guid aicha = Guid.NewGuid();
        _unicite.Ajouter(Adresse, new UsageEmail(NatureUsageEmail.Apprenant, aicha, BingDeutsch));
        _unicite.Ajouter(Adresse, new UsageEmail(NatureUsageEmail.Compte, Guid.NewGuid(), BingDeutsch, ApprenantId: aicha));

        Assert.Null(await ControleEmail.PourApprenantAsync(_unicite, Adresse, aicha, CancellationToken.None));
    }

    [Theory]
    [InlineData(NatureUsageEmail.MembrePersonnel)]
    [InlineData(NatureUsageEmail.Compte)]
    public async Task Un_apprenant_ne_peut_pas_prendre_l_adresse_du_personnel_ni_d_un_autre_compte(NatureUsageEmail nature)
    {
        _unicite.Ajouter(Adresse, new UsageEmail(nature, Guid.NewGuid(), BingDeutsch));

        DejaUtilisee(await ControleEmail.PourApprenantAsync(_unicite, Adresse, Guid.NewGuid(), CancellationToken.None));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Sans_adresse_il_n_y_a_rien_a_verifier(string? email)
    {
        Assert.Null(await ControleEmail.PourApprenantAsync(_unicite, email, null, CancellationToken.None));
        Assert.Null(await ControleEmail.PourMembreAsync(_unicite, email, null, BingDeutsch, CancellationToken.None));
    }

    [Fact]
    public async Task La_casse_et_les_espaces_ne_trompent_pas_la_verification()
    {
        _unicite.Ajouter(Adresse, new UsageEmail(NatureUsageEmail.Apprenant, Guid.NewGuid(), AutreCentre));

        DejaUtilisee(await ControleEmail.PourApprenantAsync(_unicite, "  AICHA@Exemple.cm ", null, CancellationToken.None));
    }

    // ---------- Membre du personnel ----------

    [Fact]
    public async Task Un_membre_du_personnel_peut_avoir_la_meme_adresse_que_son_compte_dans_son_centre()
    {
        _unicite.Ajouter(Adresse, new UsageEmail(NatureUsageEmail.Compte, Guid.NewGuid(), BingDeutsch));

        Assert.Null(await ControleEmail.PourMembreAsync(_unicite, Adresse, null, BingDeutsch, CancellationToken.None));
    }

    [Fact]
    public async Task Un_membre_du_personnel_ne_peut_pas_prendre_l_adresse_d_un_compte_d_un_autre_centre()
    {
        _unicite.Ajouter(Adresse, new UsageEmail(NatureUsageEmail.Compte, Guid.NewGuid(), AutreCentre));

        DejaUtilisee(await ControleEmail.PourMembreAsync(_unicite, Adresse, null, BingDeutsch, CancellationToken.None));
    }

    [Fact]
    public async Task Un_membre_du_personnel_ne_peut_pas_prendre_l_adresse_du_compte_d_un_apprenant()
    {
        _unicite.Ajouter(Adresse, new UsageEmail(NatureUsageEmail.Compte, Guid.NewGuid(), BingDeutsch, ApprenantId: Guid.NewGuid()));

        DejaUtilisee(await ControleEmail.PourMembreAsync(_unicite, Adresse, null, BingDeutsch, CancellationToken.None));
    }

    [Fact]
    public async Task Un_membre_garde_sa_propre_adresse_mais_pas_celle_d_un_autre_membre_ou_d_un_apprenant()
    {
        Guid esther = Guid.NewGuid();
        _unicite.Ajouter(Adresse, new UsageEmail(NatureUsageEmail.MembrePersonnel, esther, BingDeutsch));
        Assert.Null(await ControleEmail.PourMembreAsync(_unicite, Adresse, esther, BingDeutsch, CancellationToken.None));

        DejaUtilisee(await ControleEmail.PourMembreAsync(_unicite, Adresse, Guid.NewGuid(), BingDeutsch, CancellationToken.None));

        _unicite.Usages.Clear();
        _unicite.Ajouter(Adresse, new UsageEmail(NatureUsageEmail.Apprenant, Guid.NewGuid(), AutreCentre));
        DejaUtilisee(await ControleEmail.PourMembreAsync(_unicite, Adresse, esther, BingDeutsch, CancellationToken.None));
    }

    // ---------- Compte ----------

    [Fact]
    public async Task Le_compte_d_un_membre_peut_reprendre_l_adresse_de_sa_fiche_dans_son_centre()
    {
        _unicite.Ajouter(Adresse, new UsageEmail(NatureUsageEmail.MembrePersonnel, Guid.NewGuid(), BingDeutsch));

        Assert.Null(await ControleEmail.PourCompteAsync(_unicite, Adresse, BingDeutsch, apprenantId: null, CancellationToken.None));
        DejaUtilisee(await ControleEmail.PourCompteAsync(_unicite, Adresse, AutreCentre, apprenantId: null, CancellationToken.None));
    }

    [Fact]
    public async Task Un_compte_ne_peut_pas_prendre_l_adresse_d_un_autre_compte_ni_d_un_apprenant()
    {
        _unicite.Ajouter(Adresse, new UsageEmail(NatureUsageEmail.Compte, Guid.NewGuid(), AutreCentre));
        DejaUtilisee(await ControleEmail.PourCompteAsync(_unicite, Adresse, BingDeutsch, null, CancellationToken.None));

        _unicite.Usages.Clear();
        _unicite.Ajouter(Adresse, new UsageEmail(NatureUsageEmail.Apprenant, Guid.NewGuid(), BingDeutsch));
        DejaUtilisee(await ControleEmail.PourCompteAsync(_unicite, Adresse, BingDeutsch, null, CancellationToken.None));
    }

    [Fact]
    public async Task Le_compte_d_un_apprenant_reprend_l_adresse_de_sa_fiche_et_d_aucune_autre()
    {
        Guid aicha = Guid.NewGuid();
        _unicite.Ajouter(Adresse, new UsageEmail(NatureUsageEmail.Apprenant, aicha, BingDeutsch));

        Assert.Null(await ControleEmail.PourCompteAsync(_unicite, Adresse, BingDeutsch, aicha, CancellationToken.None));
        DejaUtilisee(await ControleEmail.PourCompteAsync(_unicite, Adresse, BingDeutsch, Guid.NewGuid(), CancellationToken.None));
    }
}
