using System.Net;
using System.Text.Json;

namespace Shwo.Api.Tests;

/// <summary>
/// Le parcours d'une journée au centre, de bout en bout, à travers la vraie API.
/// </summary>
public sealed class ParcoursTests(ApiShwo api) : IClassFixture<ApiShwo>
{
    /// <summary>
    /// Le directeur prépare un site, une langue ouverte sur ce site avec son niveau B1 et son prix,
    /// les frais d'inscription du centre et le compte d'une secrétaire.
    /// </summary>
    private async Task<(Guid SiteId, Guid LangueId, Guid TarifId, HttpClient Secretaire)> PreparerCentreAsync()
    {
        HttpClient directeur = await api.DirecteurAsync();
        int n = Outils.Unique();

        Guid siteId = (await directeur.PosterAsync("/api/sites", new { nom = $"Akwa {n}", ville = "Douala" }, HttpStatusCode.Created)).EnGuid();
        Guid langueId = (await directeur.PosterAsync(
            "/api/langues",
            new
            {
                nom = "Anglais",
                code = Outils.CodeLangue(),
                fraisInscription = 10_000,
                niveaux = new[] { new { niveau = "B1", dureeSemaines = 12 } },
                sites = new[] { siteId },
            },
            HttpStatusCode.Created)).EnGuid();
        Guid tarifId = (await directeur.PosterAsync(
            "/api/tarifs",
            new { langueId, siteId, niveau = "B1", prix = 25_000 },
            HttpStatusCode.Created)).EnGuid();

        string email = $"secretaire{n}@tests.cm";
        await directeur.PosterAsync(
            "/api/utilisateurs",
            new { email, motDePasse = "Secretaire2026!", role = "Secretaire", siteId },
            HttpStatusCode.Created);

        return (siteId, langueId, tarifId, await api.ClientConnecteAsync(email, "Secretaire2026!"));
    }

    [Fact]
    public async Task La_liste_des_apprenants_est_paginee_filtree_et_donne_les_indicateurs_du_site()
    {
        (Guid siteId, Guid langueId, Guid tarifId, HttpClient secretaire) = await PreparerCentreAsync();

        Guid inscritId = (await secretaire.PosterAsync(
            "/api/apprenants",
            new { nom = "Abena", prenom = "Marie", telephone = "677 00 00 01", langueInterface = "Francais", siteId, profil = Outils.Profil() },
            HttpStatusCode.Created)).Champ("apprenantId");
        await secretaire.PosterAsync(
            "/api/apprenants",
            new { nom = "Bassa", prenom = "Paul", telephone = "677 00 00 02", langueInterface = "Francais", siteId, profil = Outils.Profil() },
            HttpStatusCode.Created);
        await secretaire.InscrireAsync(inscritId, siteId, langueId, "B1");

        JsonElement page = await secretaire.LireAsync($"/api/apprenants/liste?siteId={siteId}&taille=25&situation=SansInscription");

        Assert.Equal(25, page.GetProperty("taille").GetInt32());
        Assert.Equal(1, page.GetProperty("totalFiltre").GetInt32());
        Assert.Equal("Bassa", page.GetProperty("apprenants")[0].GetProperty("nom").GetString());
        Assert.Equal("SansInscription", page.GetProperty("apprenants")[0].GetProperty("situation").GetString());
        JsonElement indicateurs = page.GetProperty("indicateurs");
        Assert.Equal(2, indicateurs.GetProperty("total").GetInt32());
        Assert.Equal(1, indicateurs.GetProperty("inscrits").GetInt32());
    }

    [Fact]
    public async Task Une_secretaire_inscrit_un_apprenant_encaisse_et_remet_un_recu()
    {
        (Guid siteId, Guid langueId, Guid tarifId, HttpClient secretaire) = await PreparerCentreAsync();

        Guid apprenantId = (await secretaire.PosterAsync(
            "/api/apprenants",
            new { nom = "Mbarga", prenom = "Aïcha", telephone = "677 12 34 56", langueInterface = "Francais", siteId, profil = Outils.Profil() },
            HttpStatusCode.Created)).Champ("apprenantId");

        Guid inscriptionId = (await secretaire.InscrireAsync(apprenantId, siteId, langueId, "B1")).EnGuid();

        JsonElement paiement = await secretaire.PosterAsync(
            $"/api/inscriptions/{inscriptionId}/paiements",
            new { montant = 20_000, mode = "OrangeMoney", reference = "OM-4521" },
            HttpStatusCode.Created);
        Assert.Equal(15_000, paiement.GetProperty("resteAPayer").GetDecimal());
        Assert.StartsWith("REC-", paiement.GetProperty("numeroRecu").GetString());

        JsonElement recu = await secretaire.LireAsync(
            $"/api/inscriptions/{inscriptionId}/paiements/{paiement.Champ("paiementId")}/recu");
        Assert.Equal("Aïcha Mbarga", recu.GetProperty("apprenant").GetString());
        Assert.Equal("+237677123456", recu.GetProperty("telephone").GetString());
        Assert.Equal(paiement.GetProperty("numeroRecu").GetString(), recu.GetProperty("numero").GetString());
        Assert.False(string.IsNullOrEmpty(recu.GetProperty("centre").GetProperty("nom").GetString()));

        // Le même reçu, en vrai PDF à télécharger et en image pour l'écran.
        string adresseRecu = $"/api/inscriptions/{inscriptionId}/paiements/{paiement.Champ("paiementId")}/recu";
        HttpResponseMessage pdf = await secretaire.GetAsync($"{adresseRecu}/pdf");
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType!.MediaType);
        Assert.Equal($"{recu.GetProperty("numero").GetString()}.pdf", pdf.Content.Headers.ContentDisposition!.FileNameStar);
        Assert.Equal("image/png", (await secretaire.GetAsync($"{adresseRecu}/image")).Content.Headers.ContentType!.MediaType);

        JsonElement fiche = await secretaire.LireAsync($"/api/inscriptions/{inscriptionId}");
        Assert.Equal("Active", fiche.GetProperty("statut").GetString());
        Assert.Equal(35_000, fiche.GetProperty("totalDu").GetDecimal());
        Assert.Equal(2, fiche.GetProperty("echeances").GetArrayLength());

        // Depuis la fiche de l'apprenant, la secrétaire retrouve son dossier.
        JsonElement dossiers = await secretaire.LireAsync($"/api/apprenants/{apprenantId}/inscriptions");
        JsonElement dossier = Assert.Single(dossiers.EnumerateArray());
        Assert.Equal(inscriptionId, dossier.Champ("id"));
        Assert.Equal(15_000, dossier.GetProperty("resteAPayer").GetDecimal());

        // Le paiement apparaît aussitôt dans l'onglet Encaissements, avec le solde qui restait après lui.
        JsonElement encaissements = await secretaire.LireAsync("/api/encaissements?texte=aicha&taille=25");
        JsonElement ligne = Assert.Single(encaissements.GetProperty("lignes").EnumerateArray());
        Assert.Equal(paiement.Champ("paiementId"), ligne.Champ("paiementId"));
        Assert.Equal(15_000, ligne.GetProperty("soldeApres").GetDecimal());
        Assert.Equal("OrangeMoney", ligne.GetProperty("mode").GetString());
        Assert.Equal(paiement.GetProperty("numeroRecu").GetString(), ligne.GetProperty("numeroRecu").GetString());
        Assert.Equal(25, encaissements.GetProperty("taille").GetInt32());

        // Et l'assistant la propose encore : il reste 15 000 à payer en anglais B1.
        JsonElement aEncaisser = await secretaire.LireAsync("/api/encaissements/a-encaisser");
        JsonElement dueAicha = Assert.Single(aEncaisser.EnumerateArray());
        Assert.Equal(inscriptionId, dueAicha.Champ("inscriptionId"));
        Assert.Equal(15_000, dueAicha.GetProperty("resteAPayer").GetDecimal());

        await secretaire.LireAsync("/api/encaissements?du=2027-05-31&au=2027-05-01", HttpStatusCode.BadRequest);

        // Le registre des inscriptions la montre en cours, avec ce qui reste dû.
        JsonElement registre = await secretaire.LireAsync("/api/inscriptions?vue=EnCours&texte=aicha");
        JsonElement enCours = Assert.Single(registre.GetProperty("lignes").EnumerateArray());
        Assert.Equal(inscriptionId, enCours.Champ("inscriptionId"));
        Assert.Equal(15_000, enCours.GetProperty("resteAPayer").GetDecimal());
        Assert.Equal("B2", enCours.GetProperty("niveauSuivant").GetString());
        Assert.False(enCours.GetProperty("pretePourNiveauSuivant").GetBoolean());
        Assert.True(registre.GetProperty("indicateurs").GetProperty("enCours").GetInt32() >= 1);

        // Le niveau n'est ni fini ni soldé : pas de niveau suivant, et le dossier le dit.
        Assert.False(fiche.GetProperty("pretePourNiveauSuivant").GetBoolean());
        await secretaire.PosterAsync($"/api/inscriptions/{inscriptionId}/niveau-suivant", new { sessionId = Guid.NewGuid() }, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Une_inscription_faite_par_erreur_s_annule_et_l_apprenant_se_reinscrit_a_la_meme_session()
    {
        (Guid siteId, Guid langueId, _, HttpClient secretaire) = await PreparerCentreAsync();
        Guid apprenantId = (await secretaire.PosterAsync(
            "/api/apprenants",
            new { nom = "Ekwalla", prenom = "Danielle", telephone = "677 12 34 57", langueInterface = "Francais", siteId, profil = Outils.Profil() },
            HttpStatusCode.Created)).Champ("apprenantId");
        Guid sessionId = await secretaire.OuvrirSessionAsync(siteId, langueId, "B1", Outils.AujourdHui.AddDays(20));
        async Task<string> InscrireAsync() =>
            $"/api/inscriptions/{(await secretaire.PosterAsync("/api/inscriptions", new { apprenantId, sessionId }, HttpStatusCode.Created)).EnGuid()}";
        string inscription = await InscrireAsync();
        string reference = $"OM-{Outils.Unique()}-annulation";
        JsonElement paiement = await secretaire.PosterAsync(
            $"{inscription}/paiements", new { montant = 5_000, mode = "OrangeMoney", reference }, HttpStatusCode.Created);
        await secretaire.PosterAsync(
            $"{inscription}/paiements", new { montant = 5_000, mode = "OrangeMoney", reference }, HttpStatusCode.Conflict);

        await secretaire.PosterAsync($"{inscription}/annulation", new { motif = "Mauvaise session" }, HttpStatusCode.Conflict);
        await secretaire.PosterAsync(
            $"{inscription}/paiements/{paiement.Champ("paiementId")}/annulation", new { motif = "Remboursé" }, HttpStatusCode.OK);
        await secretaire.PosterAsync($"{inscription}/annulation", new { motif = "" }, HttpStatusCode.BadRequest);
        JsonElement annulee = await secretaire.PosterAsync($"{inscription}/annulation", new { motif = "Mauvaise session" }, HttpStatusCode.OK);

        Assert.Equal("Annulee", annulee.GetProperty("statut").GetString());
        Assert.Equal(0, annulee.GetProperty("resteAPayer").GetDecimal());
        JsonElement fiche = await secretaire.LireAsync($"/api/sessions/{sessionId}");
        Assert.Equal(0, fiche.GetProperty("session").GetProperty("placesPrises").GetInt32());
        Assert.Empty(fiche.GetProperty("inscrits").EnumerateArray());

        // La place et la référence resservent.
        await secretaire.PosterAsync(
            $"{await InscrireAsync()}/paiements", new { montant = 5_000, mode = "OrangeMoney", reference }, HttpStatusCode.Created);
    }

    [Fact]
    public async Task Une_secretaire_ne_voit_que_son_site_dans_la_liste_des_sites()
    {
        (Guid siteId, _, _, HttpClient secretaire) = await PreparerCentreAsync();
        HttpClient directeur = await api.DirecteurAsync();

        JsonElement sitesSecretaire = await secretaire.LireAsync("/api/sites");
        Assert.Equal(siteId, Assert.Single(sitesSecretaire.EnumerateArray()).Champ("id"));

        JsonElement sitesDirecteur = await directeur.LireAsync("/api/sites");
        Assert.True(sitesDirecteur.GetArrayLength() > 1);

        await secretaire.PosterAsync("/api/sites", new { nom = "Interdit", ville = "Douala" }, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Le_directeur_corrige_le_referentiel_sans_toucher_aux_inscriptions_existantes()
    {
        (Guid siteId, Guid langueId, Guid tarifId, HttpClient secretaire) = await PreparerCentreAsync();
        HttpClient directeur = await api.DirecteurAsync();
        int n = Outils.Unique();

        Guid apprenantId = (await secretaire.PosterAsync(
            "/api/apprenants",
            new { nom = "Ngo", prenom = "Paul", telephone = "699 00 11 22", langueInterface = "Francais", siteId, profil = Outils.Profil() },
            HttpStatusCode.Created)).Champ("apprenantId");
        Guid inscriptionId = (await secretaire.InscrireAsync(apprenantId, siteId, langueId, "B1")).EnGuid();

        JsonElement site = await directeur.ModifierAsync(
            $"/api/sites/{siteId}", new { nom = $"Bonapriso {n}", ville = "Douala" }, HttpStatusCode.OK);
        Assert.Equal($"Bonapriso {n}", site.GetProperty("nom").GetString());

        JsonElement tarif = await directeur.ModifierAsync(
            $"/api/tarifs/{tarifId}", new { prix = 30_000 }, HttpStatusCode.OK);
        Assert.Equal(30_000, tarif.GetProperty("prix").GetDecimal());

        // L'inscription a copié l'ancien tarif : 25 000 + 10 000 de frais.
        JsonElement fiche = await secretaire.LireAsync($"/api/inscriptions/{inscriptionId}");
        Assert.Equal(35_000, fiche.GetProperty("totalDu").GetDecimal());

        Guid autreLangueId = (await directeur.PosterAsync(
            "/api/langues", new { nom = "Alemand", code = Outils.CodeLangue() }, HttpStatusCode.Created)).EnGuid();
        JsonElement langue = await directeur.ModifierAsync(
            $"/api/langues/{autreLangueId}", new { nom = "Allemand", fraisInscription = 5_000 }, HttpStatusCode.OK);
        Assert.Equal("Allemand", langue.GetProperty("nom").GetString());

        // Seul le directeur modifie le référentiel.
        await secretaire.ModifierAsync($"/api/sites/{siteId}", new { nom = "Pirate", ville = "Douala" }, HttpStatusCode.Forbidden);
        await secretaire.ModifierAsync($"/api/tarifs/{tarifId}", new { prix = 1_000 }, HttpStatusCode.Forbidden);
        await directeur.ModifierAsync($"/api/tarifs/{Guid.NewGuid()}", new { prix = 1_000 }, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task La_secretaire_voit_les_impayes_de_son_site_et_l_enseignant_n_y_a_pas_acces()
    {
        (Guid siteId, Guid langueId, Guid tarifId, HttpClient secretaire) = await PreparerCentreAsync();
        (Guid autreSiteId, _, _, _) = await PreparerCentreAsync();
        HttpClient directeur = await api.DirecteurAsync();

        Guid apprenantId = (await secretaire.PosterAsync(
            "/api/apprenants",
            new { nom = "Ngono", prenom = "Paul", telephone = $"699 {Outils.Unique():000000}", langueInterface = "Francais", siteId, profil = Outils.Profil() },
            HttpStatusCode.Created)).Champ("apprenantId");
        // Inscrit il y a 20 jours sans rien payer : les frais sont en retard, le niveau (12 semaines) n'est pas fini.
        DateOnly debut = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(1)).AddDays(-20);
        Guid sessionId = await directeur.OuvrirSessionAsync(siteId, langueId, "B1", debut);
        await secretaire.PosterAsync("/api/inscriptions", new { apprenantId, sessionId, dateArrivee = debut }, HttpStatusCode.Forbidden);
        Guid inscriptionId = (await directeur.PosterAsync(
            "/api/inscriptions", new { apprenantId, sessionId, dateArrivee = debut }, HttpStatusCode.Created)).EnGuid();

        JsonElement liste = await secretaire.LireAsync($"/api/impayes?siteId={autreSiteId}");
        JsonElement dossier = Assert.Single(liste.GetProperty("dossiers").EnumerateArray());
        Assert.Equal(inscriptionId, dossier.Champ("inscriptionId"));
        Assert.Equal("Ngono", dossier.GetProperty("nom").GetString());
        Assert.Equal(10_000, dossier.GetProperty("montantEnRetard").GetDecimal());

        JsonElement autreSite = await directeur.LireAsync($"/api/impayes?siteId={autreSiteId}");
        Assert.Equal(0, autreSite.GetProperty("dossiers").GetArrayLength());

        string emailProf = $"prof{Outils.Unique()}@tests.cm";
        await directeur.PosterAsync(
            "/api/utilisateurs",
            new { email = emailProf, motDePasse = "Enseignant2026!", role = "Enseignant", siteId },
            HttpStatusCode.Created);
        HttpClient enseignant = await api.ClientConnecteAsync(emailProf, "Enseignant2026!");
        await enseignant.LireAsync("/api/impayes", HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task La_secretaire_relance_un_impaye_par_e_mail_et_la_liste_retient_la_date()
    {
        (Guid siteId, Guid langueId, _, HttpClient secretaire) = await PreparerCentreAsync();
        HttpClient directeur = await api.DirecteurAsync();
        string email = $"relance{Outils.Unique()}@tests.cm";
        Guid apprenantId = (await secretaire.PosterAsync(
            "/api/apprenants",
            new { nom = "Ngono", prenom = "Paul", telephone = $"699 {Outils.Unique():000000}", email, langueInterface = "Francais", siteId, profil = Outils.Profil() },
            HttpStatusCode.Created)).Champ("apprenantId");
        DateOnly debut = Outils.AujourdHui.AddDays(-20);
        Guid sessionId = await directeur.OuvrirSessionAsync(siteId, langueId, "B1", debut);
        Guid inscriptionId = (await directeur.PosterAsync(
            "/api/inscriptions", new { apprenantId, sessionId, dateArrivee = debut }, HttpStatusCode.Created)).EnGuid();
        string adresse = $"/api/impayes/{inscriptionId}/relance";

        await secretaire.ModifierAsync("/api/centre/relances/message", new { message = "Bonjour" }, HttpStatusCode.Forbidden);
        string message = (await secretaire.LireAsync(adresse)).GetProperty("message").GetString()!;
        Assert.Contains("10 000 FCFA", message);
        Assert.Empty(api.BoiteDEnvoi.Pour(email));

        await secretaire.PosterAsync(adresse, new { message = "" }, HttpStatusCode.BadRequest);
        await secretaire.PosterAsync(adresse, new { message }, HttpStatusCode.OK);

        Assert.Equal(message, Assert.Single(api.BoiteDEnvoi.Pour(email)).Texte);
        JsonElement dossier = Assert.Single((await secretaire.LireAsync("/api/impayes")).GetProperty("dossiers").EnumerateArray());
        Assert.Equal(email, dossier.GetProperty("email").GetString());
        Assert.NotEqual(JsonValueKind.Null, dossier.GetProperty("relanceLe").ValueKind);

        await secretaire.PosterAsync($"{adresse}/whatsapp", new { }, HttpStatusCode.OK);
        Assert.Single(api.BoiteDEnvoi.Pour(email));
    }

    [Fact]
    public async Task Une_saisie_invalide_donne_un_400_lisible()
    {
        (Guid siteId, _, _, HttpClient secretaire) = await PreparerCentreAsync();

        JsonElement probleme = await secretaire.PosterAsync(
            "/api/apprenants",
            new { nom = "Eto", prenom = "Paul", telephone = "123", langueInterface = "Anglais", siteId, profil = Outils.Profil() },
            HttpStatusCode.BadRequest);

        Assert.Equal("saisie-invalide", probleme.GetProperty("title").GetString());
        Assert.Contains("numéro camerounais", probleme.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Sans_jeton_l_api_repond_401()
    {
        await api.CreateClient().LireAsync("/api/langues", HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Un_mauvais_mot_de_passe_repond_401()
    {
        JsonElement probleme = await api.CreateClient().PosterAsync(
            "/api/auth/connexion",
            new { email = ApiShwo.EmailDirecteur, motDePasse = "PasLeBon2026!" },
            HttpStatusCode.Unauthorized);

        Assert.Equal("E-mail ou mot de passe incorrect.", probleme.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Chaque_role_n_a_acces_qu_a_ses_routes()
    {
        (Guid siteId, _, _, HttpClient secretaire) = await PreparerCentreAsync();
        HttpClient directeur = await api.DirecteurAsync();
        string emailProf = $"prof{Outils.Unique()}@tests.cm";
        await directeur.PosterAsync(
            "/api/utilisateurs",
            new { email = emailProf, motDePasse = "Enseignant2026!", role = "Enseignant", siteId },
            HttpStatusCode.Created);
        HttpClient enseignant = await api.ClientConnecteAsync(emailProf, "Enseignant2026!");

        // La secrétaire ne touche pas au référentiel ni aux comptes.
        await secretaire.PosterAsync("/api/langues", new { nom = "Allemand", code = Outils.CodeLangue() }, HttpStatusCode.Forbidden);
        await secretaire.PosterAsync("/api/utilisateurs", new { }, HttpStatusCode.Forbidden);
        await secretaire.LireAsync("/api/tarifs");

        // L'enseignant ne voit pas la caisse.
        await enseignant.LireAsync("/api/encaissements", HttpStatusCode.Forbidden);

        // L'enseignant consulte, mais ne modifie rien.
        await enseignant.LireAsync("/api/apprenants?q=Mbarga");
        await enseignant.PosterAsync(
            "/api/apprenants",
            new { nom = "X", prenom = "Y", telephone = "699001122", langueInterface = "Anglais", siteId, profil = Outils.Profil() },
            HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Une_secretaire_ne_voit_pas_les_inscriptions_d_un_autre_site()
    {
        (Guid siteA, Guid langueId, _, _) = await PreparerCentreAsync();
        (_, _, _, HttpClient secretaireB) = await PreparerCentreAsync();
        HttpClient directeur = await api.DirecteurAsync();

        Guid apprenantId = (await directeur.PosterAsync(
            "/api/apprenants",
            new { nom = "Manga", prenom = "Joël", telephone = "655443322", langueInterface = "Francais", siteId = siteA, profil = Outils.Profil() },
            HttpStatusCode.Created)).Champ("apprenantId");
        Guid inscriptionId = (await directeur.InscrireAsync(apprenantId, siteA, langueId, "B1")).EnGuid();

        await secretaireB.LireAsync($"/api/inscriptions/{inscriptionId}", HttpStatusCode.NotFound);
        await secretaireB.PosterAsync(
            $"/api/inscriptions/{inscriptionId}/paiements", new { montant = 1_000, mode = "Especes" }, HttpStatusCode.NotFound);
        await secretaireB.PosterAsync(
            "/api/apprenants",
            new { nom = "X", prenom = "Y", telephone = "699001122", langueInterface = "Anglais", siteId = siteA, profil = Outils.Profil() },
            HttpStatusCode.Forbidden);

        await directeur.LireAsync($"/api/inscriptions/{inscriptionId}");
    }

    [Fact]
    public async Task Le_directeur_voit_les_recettes_du_mois_par_site_et_la_secretaire_n_y_a_pas_acces()
    {
        (Guid siteId, Guid langueId, Guid tarifId, HttpClient secretaire) = await PreparerCentreAsync();
        HttpClient directeur = await api.DirecteurAsync();

        Guid apprenantId = (await secretaire.PosterAsync(
            "/api/apprenants",
            new { nom = "Ekane", prenom = "Joëlle", telephone = "655 44 33 22", langueInterface = "Francais", siteId, profil = Outils.Profil() },
            HttpStatusCode.Created)).Champ("apprenantId");
        Guid inscriptionId = (await secretaire.InscrireAsync(apprenantId, siteId, langueId, "B1")).EnGuid();
        await secretaire.PosterAsync(
            $"/api/inscriptions/{inscriptionId}/paiements",
            new { montant = 12_000, mode = "MtnMobileMoney", reference = "MOMO-77" },
            HttpStatusCode.Created);

        JsonElement tableau = await directeur.LireAsync($"/api/tableau-de-bord?siteId={siteId}&periode=Trimestre");
        Assert.Equal("Trimestre", tableau.GetProperty("periode").GetString());
        JsonElement finances = tableau.GetProperty("finances");
        Assert.Equal(12_000, finances.GetProperty("recettes").GetDecimal());
        Assert.Equal(12_000, finances.GetProperty("mtnMobileMoney").GetDecimal());
        Assert.Equal(1, tableau.GetProperty("effectifs").GetProperty("actives").GetInt32());
        Assert.Equal(12, tableau.GetProperty("evolution").GetArrayLength());
        JsonElement bilan = tableau.GetProperty("parSite").EnumerateArray().Single(s => s.Champ("siteId") == siteId);
        Assert.Equal(12_000, bilan.GetProperty("recettes").GetDecimal());

        // La secrétaire voit le tableau de son site, sans la comparaison des sites.
        JsonElement sien = await secretaire.LireAsync("/api/tableau-de-bord");
        Assert.Equal(siteId, sien.Champ("siteId"));
        Assert.Equal(JsonValueKind.Null, sien.GetProperty("parSite").ValueKind);

        await directeur.LireAsync("/api/tableau-de-bord?date=1999-01-01", HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Le_directeur_parametre_une_langue_et_la_secretaire_la_consulte_sans_la_modifier()
    {
        (Guid siteId, Guid langueId, _, HttpClient secretaire) = await PreparerCentreAsync();
        HttpClient directeur = await api.DirecteurAsync();

        // Un niveau A1 ajouté sans prix : la langue reste prête, et le site ne propose que le B1.
        await directeur.ModifierAsync(
            $"/api/langues/{langueId}/niveaux",
            new { niveaux = new[] { new { niveau = "A1", dureeSemaines = 10, description = "Se présenter." }, new { niveau = "B1", dureeSemaines = 12, description = "" } } },
            HttpStatusCode.OK);
        JsonElement relue = (await secretaire.LireAsync("/api/langues")).EnumerateArray().Single(l => l.Champ("id") == langueId);
        Assert.Equal("Se présenter.", relue.GetProperty("niveaux")[0].GetProperty("description").GetString());
        JsonElement apercu = (await secretaire.LireAsync($"/api/langues/apercu")).EnumerateArray()
            .Single(a => a.GetProperty("langueId").GetGuid() == langueId);
        JsonElement site = apercu.GetProperty("sites").EnumerateArray().Single();
        Assert.Equal(siteId, site.GetProperty("siteId").GetGuid());
        Assert.True(site.GetProperty("prete").GetBoolean());
        Assert.Equal("B1", Assert.Single(site.GetProperty("niveauxProposes").EnumerateArray()).GetString());

        // La secrétaire ne peut pas inscrire en A1 tant qu'il n'a pas de prix, ni toucher la grille.
        Guid apprenantId = (await secretaire.PosterAsync(
            "/api/apprenants",
            new { nom = "Tchoua", prenom = "Lina", telephone = $"677 {Outils.Unique():000000}", langueInterface = "Francais", siteId, profil = Outils.Profil() },
            HttpStatusCode.Created)).GetProperty("apprenantId").GetGuid();
        await secretaire.InscrireAsync(apprenantId, siteId, langueId, "A1", HttpStatusCode.BadRequest);
        object grille = new { cases = new[] { new { siteId, niveau = "A1", prix = 18_000 } } };
        await secretaire.ModifierAsync($"/api/langues/{langueId}/tarifs", grille, HttpStatusCode.Forbidden);

        // Le directeur remplit la case : l'inscription passe, avec le prix du niveau et sa fin (10 semaines).
        await directeur.ModifierAsync($"/api/langues/{langueId}/tarifs", grille, HttpStatusCode.OK);
        Guid inscriptionId = (await secretaire.InscrireAsync(apprenantId, siteId, langueId, "A1")).EnGuid();
        JsonElement dossier = await secretaire.LireAsync($"/api/inscriptions/{inscriptionId}");
        Assert.Equal(18_000, dossier.GetProperty("prix").GetDecimal());
        Assert.Equal(
            dossier.GetProperty("dateDebut").GetDateTime().AddDays(70),
            dossier.GetProperty("dateFinNiveau").GetDateTime());

        JsonElement stats = await secretaire.LireAsync($"/api/langues/{langueId}/statistiques");
        Assert.Equal(1, stats.GetProperty("total").GetProperty("inscrits").GetInt32());
        await secretaire.LireAsync($"/api/langues/{langueId}/enseignants");
        await secretaire.ModifierAsync(
            $"/api/langues/{langueId}", new { nom = "Anglais", fraisInscription = 0 }, HttpStatusCode.Forbidden);
    }
}
