using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Plateforme;

namespace Shwo.Api.Tests;

/// <summary>
/// J18 : l'administrateur de la plateforme (le premier directeur, drapeau dans son jeton) ouvre et suspend des centres,
/// sans voir leurs données ; une adresse e-mail ne sert qu'une fois sur toute la plateforme.
/// </summary>
public sealed class PlateformeTests(ApiShwo api) : IClassFixture<ApiShwo>
{
    private const string MotDePasse = "Directrice2026!";

    /// <summary>L'administrateur ouvre un centre, et sa directrice active son compte ; renvoie l'Id du centre et l'adresse.</summary>
    private async Task<(Guid CentreId, string Email)> OuvrirUnCentreAsync(HttpClient administrateur)
    {
        (Guid centreId, string email) = await OuvrirSansActiverAsync(administrateur);
        await ActiverAsync(email, "Ndongo", HttpStatusCode.NoContent);
        return (centreId, email);
    }

    /// <summary>La directrice ouvre le lien du dernier e-mail reçu, donne son nom et choisit son mot de passe.</summary>
    private Task<JsonElement> ActiverAsync(string email, string? nom, HttpStatusCode attendu) =>
        api.CreateClient().PosterAsync(
            "/api/auth/invitation/acceptation",
            new { jeton = DernierJeton(email), motDePasse = MotDePasse, confirmation = MotDePasse, prenom = "Awa", nom },
            attendu);

    private string DernierJeton(string email) =>
        Uri.UnescapeDataString(api.BoiteDEnvoi.Pour(email)[^1].Texte.Split("jeton=")[1].Split('\n')[0].Trim());

    private static async Task<(Guid CentreId, string Email)> OuvrirSansActiverAsync(HttpClient administrateur)
    {
        string email = $"directrice-{Outils.Unique()}-{Guid.NewGuid():N}@goethe.cm";
        JsonElement cree = await administrateur.PosterAsync(
            "/api/plateforme/centres",
            new
            {
                nomCentre = $"Goethe {Outils.Unique()}", emailDirecteur = email,
                abonnement = Abonnement(-1, 30),
            },
            HttpStatusCode.Created);
        return (cree.Champ("centreId"), email);
    }

    /// <summary>Un abonnement au forfait Essentiel, dont les dates sont comptées en jours à partir d'aujourd'hui.</summary>
    private static object Abonnement(int debut, int fin, string forfait = "019b5000-0000-7000-8000-000000000001") => new
    {
        forfaitId = forfait,
        debut = TimeProvider.System.AujourdHui().AddDays(debut),
        fin = TimeProvider.System.AujourdHui().AddDays(fin),
    };

    private async Task<HttpStatusCode> ConnexionAsync(string email, string motDePasse)
    {
        HttpResponseMessage reponse = await api.CreateClient().PostAsJsonAsync("/api/auth/connexion", new { email, motDePasse });
        return reponse.StatusCode;
    }

    [Fact]
    public async Task Un_directeur_sans_le_drapeau_d_administrateur_recoit_403()
    {
        HttpClient directeur = await api.DirecteurDUnAutreCentreAsync();

        await directeur.LireAsync("/api/plateforme/centres", HttpStatusCode.Forbidden);
        await directeur.PosterAsync(
            "/api/plateforme/centres",
            new { nomCentre = "Pirate", emailDirecteur = "pirate@tests.cm" },
            HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task L_administrateur_cree_un_centre_et_son_directeur_qui_ne_voit_rien_du_centre_de_l_administrateur()
    {
        HttpClient administrateur = await api.DirecteurAsync();
        int n = Outils.Unique();
        Guid siteAdmin = (await administrateur.PosterAsync(
            "/api/sites", new { nom = $"Akwa {n}", ville = "Douala" }, HttpStatusCode.Created)).EnGuid();
        await administrateur.PosterAsync(
            "/api/apprenants",
            new { nom = "Mbarga", prenom = "Aïcha", telephone = "677 12 34 56", langueInterface = "Francais", siteId = siteAdmin, profil = Outils.Profil() },
            HttpStatusCode.Created);

        (Guid centreId, string email) = await OuvrirUnCentreAsync(administrateur);

        JsonElement centres = await administrateur.LireAsync("/api/plateforme/centres");
        JsonElement nouveau = centres.EnumerateArray().Single(c => c.Champ("id") == centreId);
        Assert.True(nouveau.GetProperty("actif").GetBoolean());
        Assert.Equal(0, nouveau.GetProperty("nombreSites").GetInt32());
        Assert.True(centres[0].GetProperty("nombreApprenants").GetInt32() >= 1);

        // Le nouveau directeur se connecte dans son centre, vide : rien de celui de l'administrateur.
        HttpClient directrice = await api.ClientConnecteAsync(email, MotDePasse);
        Assert.Equal(0, (await directrice.LireAsync("/api/sites")).GetArrayLength());
        Assert.Equal(0, (await directrice.LireAsync("/api/apprenants?q=Mbarga")).GetArrayLength());
        Assert.DoesNotContain(
            (await directrice.LireAsync("/api/utilisateurs")).EnumerateArray(),
            c => c.GetProperty("email").GetString() == ApiShwo.EmailDirecteur);

        // Il n'administre pas la plateforme.
        await directrice.LireAsync("/api/plateforme/centres", HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task La_directrice_active_son_compte_par_e_mail_et_son_nom_la_suit()
    {
        HttpClient administrateur = await api.DirecteurAsync();
        (Guid centreId, string email) = await OuvrirSansActiverAsync(administrateur);
        string premierLien = DernierJeton(email);
        Assert.Equal(email, (await CentreAsync()).GetProperty("invitationDirecteur").GetProperty("email").GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, await ConnexionAsync(email, MotDePasse));

        // L'e-mail s'est perdu : l'administrateur le renvoie, et le premier lien ne vaut plus rien.
        JsonElement renvoi = await administrateur.PosterAsync(
            $"/api/plateforme/centres/{centreId}/invitation", new { email }, HttpStatusCode.OK);
        Assert.True(renvoi.GetProperty("emailEnvoye").GetBoolean());
        await api.CreateClient().PosterAsync("/api/auth/invitation/verification", new { jeton = premierLien }, HttpStatusCode.BadRequest);

        await ActiverAsync(email, null, HttpStatusCode.BadRequest);
        await ActiverAsync(email, "Ndongo", HttpStatusCode.NoContent);

        HttpClient directrice = await api.ClientConnecteAsync(email, MotDePasse);
        Assert.Equal("Awa Ndongo", (await directrice.LireAsync("/api/auth/moi")).GetProperty("nom").GetString());
        Assert.Equal(JsonValueKind.Null, (await CentreAsync()).GetProperty("invitationDirecteur").ValueKind);
        await administrateur.PosterAsync($"/api/plateforme/centres/{centreId}/invitation", new { email }, HttpStatusCode.Conflict);

        async Task<JsonElement> CentreAsync() =>
            (await administrateur.LireAsync("/api/plateforme/centres")).EnumerateArray().Single(c => c.Champ("id") == centreId);
    }

    [Fact]
    public async Task Un_centre_bloque_est_prevenu_aussitot_et_tout_lui_est_refuse_jusqu_au_deblocage()
    {
        HttpClient administrateur = await api.DirecteurAsync();
        (Guid centreId, string email) = await OuvrirUnCentreAsync(administrateur);
        HttpClient directrice = await api.ClientConnecteAsync(email, MotDePasse);
        await directrice.LireAsync("/api/sites");
        await directrice.LireAsync("/api/acces", HttpStatusCode.NoContent);
        Task<string> prevenue = await AttendreAsync();

        JsonElement suspendu = await administrateur.PosterAsync(
            $"/api/plateforme/centres/{centreId}/suspension", new { }, HttpStatusCode.OK);
        Assert.False(suspendu.GetProperty("actif").GetBoolean());

        // Son écran ouvert l'apprend sans rien demander, et une saisie en cours ne passe plus.
        await prevenue.WaitAsync(TimeSpan.FromSeconds(5));
        JsonElement refus = await directrice.LireAsync("/api/acces", HttpStatusCode.PaymentRequired);
        Assert.Equal("centre-suspendu", refus.GetProperty("title").GetString());
        await directrice.PosterAsync("/api/sites", new { nom = "Akwa", ville = "Douala" }, HttpStatusCode.PaymentRequired);
        await directrice.PosterAsync(
            "/api/auth/mot-de-passe", new { ancienMotDePasse = MotDePasse, nouveauMotDePasse = "Nouvelle2026!" }, HttpStatusCode.PaymentRequired);

        // La connexion ne passe qu'avec le bon mot de passe, et n'ouvre rien d'autre que l'explication.
        Assert.Equal(HttpStatusCode.Unauthorized, await ConnexionAsync(email, "Mauvais2026!"));
        HttpClient reconnectee = await api.ClientConnecteAsync(email, MotDePasse);
        await reconnectee.LireAsync("/api/auth/moi");
        await reconnectee.LireAsync("/api/sites", HttpStatusCode.PaymentRequired);

        // Le déblocage prévient aussi, et rend l'accès sans se reconnecter.
        prevenue = await AttendreAsync();
        await administrateur.PosterAsync($"/api/plateforme/centres/{centreId}/reactivation", new { }, HttpStatusCode.OK);
        await prevenue.WaitAsync(TimeSpan.FromSeconds(5));
        await directrice.LireAsync("/api/sites");

        // Sans jeton, on n'attend rien.
        await api.CreateClient().LireAsync("/api/acces/changements", HttpStatusCode.Unauthorized);

        async Task<Task<string>> AttendreAsync()
        {
            string connue = await VersionAsync(null);
            return VersionAsync(connue);
        }

        async Task<string> VersionAsync(string? connue) =>
            (await directrice.LireAsync($"/api/acces/changements?connue={connue}")).GetProperty("version").GetString()!;
    }

    [Fact]
    public async Task L_abonnement_se_choisit_a_l_ouverture_puis_ferme_l_acces_a_l_echeance_jusqu_au_renouvellement()
    {
        HttpClient administrateur = await api.DirecteurAsync();
        (Guid centreId, string email) = await OuvrirUnCentreAsync(administrateur);
        string route = $"/api/plateforme/centres/{centreId}/abonnement";
        HttpClient directrice = await api.ClientConnecteAsync(email, MotDePasse);

        JsonElement abonnement = await directrice.LireAsync("/api/centre/abonnement");
        Assert.Equal("Essentiel", abonnement.GetProperty("forfait").GetString());
        Assert.Equal("EnCours", abonnement.GetProperty("etat").GetString());

        // Des dates à l'envers ou un forfait inconnu ne changent rien.
        await administrateur.ModifierAsync(route, Abonnement(10, 5), HttpStatusCode.BadRequest);
        await administrateur.ModifierAsync(route, Abonnement(0, 5, Guid.NewGuid().ToString()), HttpStatusCode.BadRequest);

        // La veille, tout marche encore ; le jour de l'échéance tout se ferme, y compris les jetons déjà émis.
        await administrateur.ModifierAsync(route, Abonnement(-30, 1), HttpStatusCode.OK);
        await directrice.LireAsync("/api/sites");
        await administrateur.ModifierAsync(route, Abonnement(-31, 0), HttpStatusCode.OK);
        JsonElement refus = await directrice.LireAsync("/api/sites", HttpStatusCode.PaymentRequired);
        Assert.Equal("abonnement-termine", refus.GetProperty("title").GetString());
        await directrice.PosterAsync("/api/sites", new { nom = "Akwa", ville = "Douala" }, HttpStatusCode.PaymentRequired);

        // On peut encore se connecter : c'est là que l'écran explique le blocage.
        Assert.Equal(HttpStatusCode.OK, await ConnexionAsync(email, MotDePasse));
        await directrice.LireAsync("/api/auth/moi");

        // Le renouvellement rouvre aussitôt l'accès, sans se reconnecter. Le journal du centre garde la trace.
        await administrateur.ModifierAsync(route, Abonnement(0, 30), HttpStatusCode.OK);
        await directrice.LireAsync("/api/sites");
        Assert.Contains("Abonnement Essentiel, du", (await directrice.LireAsync("/api/journal")).GetRawText());
    }

    [Fact]
    public async Task L_administrateur_n_est_jamais_bloque_et_un_centre_sans_abonnement_non_plus()
    {
        HttpClient administrateur = await api.DirecteurAsync();
        HttpClient sansAbonnement = await api.DirecteurDUnAutreCentreAsync();
        Assert.Equal(HttpStatusCode.NoContent, (await sansAbonnement.GetAsync("/api/centre/abonnement")).StatusCode);
        await sansAbonnement.LireAsync("/api/sites");

        Guid sonCentre = (await administrateur.LireAsync("/api/plateforme/centres"))[0].Champ("id");
        string route = $"/api/plateforme/centres/{sonCentre}/abonnement";
        await administrateur.ModifierAsync(route, Abonnement(-31, -1), HttpStatusCode.OK);

        await administrateur.LireAsync("/api/sites");
        await administrateur.ModifierAsync(route, Abonnement(0, 365), HttpStatusCode.OK);
    }

    [Fact]
    public async Task Le_rappel_part_une_seule_fois_au_directeur_du_centre()
    {
        HttpClient administrateur = await api.DirecteurAsync();
        (Guid centreId, string email) = await OuvrirUnCentreAsync(administrateur);
        await administrateur.ModifierAsync($"/api/plateforme/centres/{centreId}/abonnement", Abonnement(-20, 7), HttpStatusCode.OK);

        await RappelerAsync();
        await RappelerAsync();

        MessageEmail message = Assert.Single(api.BoiteDEnvoi.Pour(email), m => !m.Texte.Contains("jeton="));
        Assert.Contains("dans 7 jours", message.Texte);

        async Task RappelerAsync()
        {
            await using AsyncServiceScope portee = api.Services.CreateAsyncScope();
            await portee.ServiceProvider.GetRequiredService<RappelerAbonnements>().ExecuterAsync();
        }
    }

    [Fact]
    public async Task Le_directeur_bloque_telecharge_sa_facture_et_son_paiement_note_le_debloque()
    {
        HttpClient administrateur = await api.DirecteurAsync();
        (Guid centreId, string email) = await OuvrirUnCentreAsync(administrateur);
        (_, string autreEmail) = await OuvrirUnCentreAsync(administrateur);
        await administrateur.ModifierAsync(
            "/api/plateforme/emetteur-factures",
            new { nom = "KR Test", tauxTva = 19.25m, consignesPaiement = "Orange Money" }, HttpStatusCode.OK);
        await administrateur.ModifierAsync($"/api/plateforme/centres/{centreId}/abonnement", Abonnement(-30, 0), HttpStatusCode.OK);

        // Bloqué, il lit et télécharge quand même sa facture. Un autre centre ne la voit pas.
        HttpClient directrice = await api.ClientConnecteAsync(email, MotDePasse);
        await directrice.LireAsync("/api/sites", HttpStatusCode.PaymentRequired);
        JsonElement facture = Assert.Single((await directrice.LireAsync("/api/centre/factures")).EnumerateArray());
        Assert.Equal("APayer", facture.GetProperty("statut").GetString());
        string pdf = $"/api/centre/factures/{facture.Champ("id")}/pdf";
        HttpResponseMessage fichier = await directrice.GetAsync(pdf);
        Assert.Equal("application/pdf", fichier.Content.Headers.ContentType!.MediaType);
        HttpClient autre = await api.ClientConnecteAsync(autreEmail, MotDePasse);
        Assert.Equal(HttpStatusCode.NotFound, (await autre.GetAsync(pdf)).StatusCode);
        await directrice.LireAsync("/api/plateforme/factures", HttpStatusCode.Forbidden);

        // Le passage automatique n'en émet pas une deuxième.
        await using (AsyncServiceScope portee = api.Services.CreateAsyncScope())
        {
            await portee.ServiceProvider.GetRequiredService<EmettreFactures>().ExecuterAsync();
        }

        Assert.Single((await directrice.LireAsync("/api/centre/factures")).EnumerateArray());

        string reglement = $"/api/plateforme/factures/{facture.Champ("id")}/reglement";
        await administrateur.PosterAsync(reglement, new { mode = "OrangeMoney", reference = "MP25" }, HttpStatusCode.OK);
        await directrice.LireAsync("/api/sites");
        Assert.Equal("EnCours", (await directrice.LireAsync("/api/centre/abonnement")).GetProperty("etat").GetString());
        await administrateur.PosterAsync(reglement, new { mode = "OrangeMoney" }, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Un_forfait_choisi_par_un_centre_ne_se_supprime_pas()
    {
        HttpClient administrateur = await api.DirecteurAsync();
        await OuvrirUnCentreAsync(administrateur);

        HttpResponseMessage refus = await administrateur.DeleteAsync("/api/plateforme/forfaits/019b5000-0000-7000-8000-000000000001");

        Assert.Equal(HttpStatusCode.Conflict, refus.StatusCode);
    }

    [Fact]
    public async Task L_administrateur_ne_peut_pas_suspendre_son_propre_centre()
    {
        HttpClient administrateur = await api.DirecteurAsync();

        // Le centre créé au démarrage avec l'administrateur : le plus ancien.
        Guid sonCentre = (await administrateur.LireAsync("/api/plateforme/centres"))[0].Champ("id");

        await administrateur.PosterAsync($"/api/plateforme/centres/{sonCentre}/suspension", new { }, HttpStatusCode.Conflict);
        Assert.Equal(HttpStatusCode.OK, await ConnexionAsync(ApiShwo.EmailDirecteur, ApiShwo.MotDePasseDirecteur));
    }

    [Fact]
    public async Task Un_apprenant_ne_peut_pas_prendre_l_adresse_d_un_apprenant_d_un_autre_centre()
    {
        string email = $"partagee-{Guid.NewGuid():N}@tests.cm";
        HttpClient autreDirecteur = await api.DirecteurDUnAutreCentreAsync();
        Guid siteAutre = (await autreDirecteur.PosterAsync(
            "/api/sites", new { nom = "Bastos", ville = "Yaoundé" }, HttpStatusCode.Created)).EnGuid();
        await autreDirecteur.PosterAsync(
            "/api/apprenants",
            new { nom = "Eto", prenom = "Paul", telephone = "699 00 11 22", email, langueInterface = "Francais", siteId = siteAutre, profil = Outils.Profil() },
            HttpStatusCode.Created);

        HttpClient administrateur = await api.DirecteurAsync();
        Guid site = (await administrateur.PosterAsync(
            "/api/sites", new { nom = $"Deido {Outils.Unique()}", ville = "Douala" }, HttpStatusCode.Created)).EnGuid();
        JsonElement refus = await administrateur.PosterAsync(
            "/api/apprenants",
            new { nom = "Ngo", prenom = "Lydie", telephone = "677 00 99 88", email = email.ToUpperInvariant(), langueInterface = "Francais", siteId = site, profil = Outils.Profil() },
            HttpStatusCode.Conflict);

        // Le message ne dit pas où l'adresse sert : un centre n'apprend rien d'un autre.
        Assert.Equal("Cette adresse e-mail est déjà utilisée.", refus.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Moi_dit_au_front_qui_administre_la_plateforme()
    {
        HttpClient administrateur = await api.DirecteurAsync();
        HttpClient autre = await api.DirecteurDUnAutreCentreAsync();

        System.Text.Json.JsonElement moiAdmin = await administrateur.LireAsync("/api/auth/moi");
        System.Text.Json.JsonElement moiAutre = await autre.LireAsync("/api/auth/moi");

        Assert.True(moiAdmin.GetProperty("estAdministrateurPlateforme").GetBoolean());
        Assert.False(moiAutre.GetProperty("estAdministrateurPlateforme").GetBoolean());
        Assert.NotEqual(Guid.Empty, moiAutre.Champ("centreId"));
    }

    [Fact]
    public async Task Le_forfait_refuse_l_etudiant_et_le_site_de_trop_mais_une_fiche_archivee_libere_sa_place()
    {
        HttpClient administrateur = await api.DirecteurAsync();
        string nom = $"Mini {Outils.Unique()}";
        JsonElement forfaits = await administrateur.PosterAsync(
            "/api/plateforme/forfaits",
            new
            {
                nom, pourQui = "Pour essayer", prixMensuelFcfa = 5000, prixImportFcfa = 0, support = "E-mail",
                limites = new { etudiants = 2, comptes = 1, emplacements = 1, emailsParMois = 10, smsParMois = 0 },
                misEnAvant = false, publie = false,
            },
            HttpStatusCode.OK);
        string forfait = forfaits.EnumerateArray().Single(f => f.GetProperty("nom").GetString() == nom).Champ("id").ToString();
        (Guid centreId, string email) = await OuvrirUnCentreAsync(administrateur);
        await administrateur.ModifierAsync($"/api/plateforme/centres/{centreId}/abonnement", Abonnement(-1, 30, forfait), HttpStatusCode.OK);
        HttpClient directrice = await api.ClientConnecteAsync(email, MotDePasse);

        Guid site = (await directrice.PosterAsync("/api/sites", new { nom = "Akwa", ville = "Douala" }, HttpStatusCode.Created)).EnGuid();
        JsonElement siteDeTrop = await directrice.PosterAsync("/api/sites", new { nom = "Bastos", ville = "Yaoundé" }, HttpStatusCode.Conflict);
        Assert.Contains("1 emplacement", siteDeTrop.GetProperty("detail").GetString());

        // Le compte de la directrice occupe déjà le seul compte du forfait.
        await directrice.PosterAsync(
            "/api/utilisateurs",
            new { email = $"s{Guid.NewGuid():N}@goethe.cm", motDePasse = "Secretaire2026!", role = "Secretaire", siteId = site },
            HttpStatusCode.Conflict);

        Task<JsonElement> Etudiant(string nomEtudiant, HttpStatusCode attendu) => directrice.PosterAsync(
            "/api/apprenants",
            new { nom = nomEtudiant, prenom = "Aïcha", telephone = "677 12 34 56", langueInterface = "Francais", siteId = site, profil = Outils.Profil() },
            attendu);
        Guid premier = (await Etudiant("Mbarga", HttpStatusCode.Created)).Champ("apprenantId");
        await Etudiant("Ngo", HttpStatusCode.Created);
        Assert.Contains("2 étudiants", (await Etudiant("Fotso", HttpStatusCode.Conflict)).GetProperty("detail").GetString());

        JsonElement usage = await directrice.LireAsync("/api/centre/abonnement/usage");
        Assert.Equal(
            [("Etudiants", 2, 2, true), ("Comptes", 1, 1, false), ("Emplacements", 1, 1, false), ("EmailsParMois", 0, 10, false)],
            usage.EnumerateArray().Select(u => (
                u.GetProperty("ressource").GetString(), u.GetProperty("utilise").GetInt32(),
                u.GetProperty("limite").GetInt32(), u.GetProperty("alerte").GetBoolean())));

        await directrice.PosterAsync($"/api/apprenants/{premier}/archivage", new { }, HttpStatusCode.OK);
        await Etudiant("Fotso", HttpStatusCode.Created);
    }
}
