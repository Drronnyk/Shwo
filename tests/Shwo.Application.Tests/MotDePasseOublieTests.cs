using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Securite;
using Shwo.Application.Tests.Fakes;

namespace Shwo.Application.Tests;

/// <summary>« Mot de passe oublié » : la personne demande un lien par e-mail, puis choisit un nouveau mot de passe.</summary>
public class MotDePasseOublieTests
{
    private static readonly DateTimeOffset Lundi = new(2027, 5, 17, 9, 0, 0, TimeSpan.Zero);

    private readonly FauxServiceIdentite _identite = new() { Maintenant = Lundi };
    private readonly FauxEnvoyeurEmail _envoyeur = new();
    private readonly FakeTimeProvider _horloge = new(Lundi);
    private readonly FauxServiceIdentite.Compte _awa = new(Guid.NewGuid(), "awa@shwo.cm", "Ancien2026!!", Roles.Secretaire, Guid.NewGuid());

    public MotDePasseOublieTests() => _identite.Comptes.Add(_awa);

    private Task DemanderAsync(string email = "awa@shwo.cm") =>
        new DemanderReinitialisation(_identite, _envoyeur, new FauxLiensFront(), _horloge, NullLogger<DemanderReinitialisation>.Instance)
            .ExecuterAsync(email);

    private Task<Resultat<bool>> ChoisirAsync(string? jeton, string? motDePasse, string? confirmation) =>
        new ReinitialiserParLien(_identite, NullLogger<ReinitialiserParLien>.Instance).ExecuterAsync(new(jeton, motDePasse, confirmation));

    private string JetonEnvoye() => _envoyeur.Envoyes.Last().Texte.Split("jeton=")[1].Split('\n')[0].Trim();

    private void Avancer(TimeSpan duree)
    {
        _horloge.Advance(duree);
        _identite.Maintenant = _horloge.GetUtcNow();
    }

    [Fact]
    public async Task La_demande_envoie_un_lien_a_l_adresse_du_compte()
    {
        await DemanderAsync(" Awa@Shwo.cm ");

        MessageEmail message = Assert.Single(_envoyeur.Envoyes);
        Assert.Equal("awa@shwo.cm", message.Destinataire);
        Assert.Contains("https://shwo.test/reinitialiser-mot-de-passe?jeton=", message.Texte);
        Assert.Contains("https://shwo.test/reinitialiser-mot-de-passe?jeton=", message.Html);
        Assert.Contains("une heure", message.Texte);
    }

    [Fact]
    public async Task Demander_un_lien_ne_change_pas_encore_le_mot_de_passe()
    {
        await DemanderAsync();

        Assert.NotNull(await _identite.VerifierAsync("awa@shwo.cm", "Ancien2026!!", CancellationToken.None));
    }

    [Fact]
    public async Task Une_adresse_inconnue_ne_recoit_rien()
    {
        await DemanderAsync("inconnu@shwo.cm");

        Assert.Empty(_envoyeur.Envoyes);
    }

    [Fact]
    public async Task Un_compte_desactive_ne_recoit_rien()
    {
        _awa.Actif = false;

        await DemanderAsync();

        Assert.Empty(_envoyeur.Envoyes);
    }

    [Fact]
    public async Task Un_compte_invite_qui_n_a_pas_encore_de_mot_de_passe_ne_recoit_rien()
    {
        _awa.MotDePasse = string.Empty;

        await DemanderAsync();

        Assert.Empty(_envoyeur.Envoyes);
    }

    [Fact]
    public async Task Deux_demandes_rapprochees_n_envoient_qu_un_e_mail()
    {
        await DemanderAsync();
        await DemanderAsync();
        Assert.Single(_envoyeur.Envoyes);

        Avancer(DemanderReinitialisation.DelaiEntreDeuxEnvois);
        await DemanderAsync();

        Assert.Equal(2, _envoyeur.Envoyes.Count);
    }

    [Fact]
    public async Task Le_lien_permet_de_choisir_un_nouveau_mot_de_passe_une_seule_fois()
    {
        await DemanderAsync();
        string jeton = JetonEnvoye();
        string ancienTampon = _awa.Tampon;

        Assert.Equal("awa@shwo.cm", (await new VerifierReinitialisation(_identite).ExecuterAsync(jeton)).Valeur!.Email);
        Assert.True((await ChoisirAsync(jeton, "Nouveau2027!", "Nouveau2027!")).EstSucces);

        Assert.NotNull(await _identite.VerifierAsync("awa@shwo.cm", "Nouveau2027!", CancellationToken.None));
        Assert.NotEqual(ancienTampon, _awa.Tampon);
        Assert.False((await new VerifierReinitialisation(_identite).ExecuterAsync(jeton)).EstSucces);
        Assert.False((await ChoisirAsync(jeton, "Autre2027!!", "Autre2027!!")).EstSucces);
    }

    [Fact]
    public async Task Le_lien_expire_au_bout_d_une_heure()
    {
        await DemanderAsync();

        Avancer(TimeSpan.FromHours(1));

        Assert.False((await new VerifierReinitialisation(_identite).ExecuterAsync(JetonEnvoye())).EstSucces);
    }

    [Theory]
    [InlineData(null, null, "Saisissez votre nouveau mot de passe.")]
    [InlineData("Nouveau2027!", "Nouveau2028!", "Les deux mots de passe ne sont pas identiques.")]
    public async Task La_saisie_est_verifiee_avant_de_toucher_au_compte(string? motDePasse, string? confirmation, string attendu)
    {
        await DemanderAsync();

        Resultat<bool> resultat = await ChoisirAsync(JetonEnvoye(), motDePasse, confirmation);

        Assert.Equal(attendu, resultat.Erreur!.Message);
        Assert.Equal("Ancien2026!!", _awa.MotDePasse);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("jeton-invente")]
    public async Task Un_lien_inconnu_est_refuse_avec_un_message_qui_dit_quoi_faire(string? jeton)
    {
        Resultat<LienReinitialisationDto> resultat = await new VerifierReinitialisation(_identite).ExecuterAsync(jeton);

        Assert.Contains("Demandez un nouveau lien", resultat.Erreur!.Message);
    }

    [Fact]
    public async Task Une_adresse_de_deux_centres_recoit_un_lien_par_centre_et_chacun_ne_change_que_le_sien()
    {
        Guid goethe = Guid.NewGuid();
        _identite.NomsDesCentres[goethe] = "Goethe Douala";
        _identite.Comptes.Add(new(Guid.NewGuid(), "awa@shwo.cm", "Goethe2026!!", Roles.Enseignant, null) { CentreId = goethe });

        await DemanderAsync();

        Assert.Equal(2, _envoyeur.Envoyes.Count);
        MessageEmail message = Assert.Single(_envoyeur.Envoyes, m => m.Texte.Contains("pour Goethe Douala"));
        string jeton = message.Texte.Split("jeton=")[1].Split('\n')[0].Trim();
        Assert.True((await ChoisirAsync(jeton, "Nouveau2027!", "Nouveau2027!")).EstSucces);
        Assert.Equal("Ancien2026!!", _awa.MotDePasse);
    }
}
