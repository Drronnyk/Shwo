using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Shwo.Api.Tests;

/// <summary>Le journal d'activité, rempli par les vraies actions de l'API : l'argent, les réglages et les accès.</summary>
public sealed class JournalTests(ApiShwo api) : IClassFixture<ApiShwo>
{
    private static async Task<List<(string Auteur, string Texte)>> JournalAsync(HttpClient directeur, string? categorie = null)
    {
        JsonElement page = await directeur.LireAsync($"/api/journal{(categorie is null ? "" : $"?categorie={categorie}")}");
        // Du plus ancien au plus récent : le test se lit dans l'ordre des actions.
        return page.GetProperty("entrees").EnumerateArray()
            .Select(e => (e.GetProperty("auteur").GetString()!, e.GetProperty("texte").GetString()!.Replace('\u00a0', ' '))).Reverse().ToList();
    }

    [Fact]
    public async Task L_argent_est_note_avec_son_auteur_et_les_echecs_ne_laissent_rien()
    {
        HttpClient directeur = await api.DirecteurDUnAutreCentreAsync();
        string patron = (await directeur.LireAsync("/api/auth/moi")).GetProperty("email").GetString()!;
        int n = Outils.Unique();
        Guid siteId = (await directeur.PosterAsync("/api/sites", new { nom = "Akwa", ville = "Douala" }, HttpStatusCode.Created)).EnGuid();
        Guid langueId = (await directeur.PosterAsync(
            "/api/langues",
            new { nom = "Allemand", code = "de", fraisInscription = 10_000, niveaux = new[] { new { niveau = "A1", dureeSemaines = 12 } }, sites = new[] { siteId } },
            HttpStatusCode.Created)).EnGuid();
        Guid tarifId = (await directeur.PosterAsync("/api/tarifs", new { langueId, siteId, niveau = "A1", prix = 60_000 }, HttpStatusCode.Created)).EnGuid();
        await directeur.PutAsJsonAsync($"/api/tarifs/{tarifId}", new { prix = 65_000 });
        string awa = $"awa{n}@tests.cm";
        await directeur.PosterAsync("/api/utilisateurs", new { email = awa, motDePasse = "Secretaire2026!", role = "Secretaire", siteId }, HttpStatusCode.Created);
        HttpClient secretaire = await api.ClientConnecteAsync(awa, "Secretaire2026!");

        Guid documentId = (await directeur.PosterAsync(
            "/api/documents", new { titre = "Menschen A1", langueId, niveau = "A1", prix = 15_000 }, HttpStatusCode.Created)).Champ("id");
        await secretaire.PosterAsync($"/api/documents/{documentId}/stock", new { siteId, quantite = 3 }, HttpStatusCode.OK);
        Guid apprenantId = (await secretaire.PosterAsync(
            "/api/apprenants", new { nom = "Ngono", prenom = "Paul", telephone = "677 00 11 22", langueInterface = "Francais", siteId, profil = Outils.Profil() },
            HttpStatusCode.Created)).Champ("apprenantId");
        string inscription = $"/api/inscriptions/{(await secretaire.InscrireAsync(apprenantId, siteId, langueId, "A1")).EnGuid()}";

        JsonElement paiement = await secretaire.PosterAsync($"{inscription}/paiements", new { montant = 20_000, mode = "Especes" }, HttpStatusCode.Created);
        await secretaire.PosterAsync($"{inscription}/paiements", new { montant = 5_000, mode = "OrangeMoney" }, HttpStatusCode.BadRequest);
        await directeur.PosterAsync(
            $"{inscription}/paiements/{paiement.Champ("paiementId")}/annulation", new { motif = "Billet refusé" }, HttpStatusCode.OK);
        await secretaire.PosterAsync($"{inscription}/ventes", new { documentId, quantite = 2, mode = "OrangeMoney", reference = "OM-1" }, HttpStatusCode.Created);
        await secretaire.PosterAsync($"{inscription}/annulation", new { motif = "Mauvais niveau" }, HttpStatusCode.OK);

        Assert.Equal(
            [
                (patron, "Frais d'inscription, Allemand : 10 000 FCFA"),
                (patron, "Prix du cours Allemand A1, site Akwa : 60 000 FCFA"),
                (patron, "Prix du cours Allemand A1, site Akwa : 65 000 FCFA au lieu de 60 000 FCFA"),
                (patron, "Prix du document « Menschen A1 » : 15 000 FCFA"),
                (awa, $"Paiement {paiement.GetProperty("numeroRecu").GetString()} : 20 000 FCFA de Paul Ngono, espèces"),
                (patron, $"Paiement {paiement.GetProperty("numeroRecu").GetString()} annulé : 20 000 FCFA de Paul Ngono. Motif : Billet refusé"),
                (awa, "Vente REC-000002 : 2 × « Menschen A1 » à Paul Ngono, 30 000 FCFA, Orange Money"),
                (awa, "Inscription de Paul Ngono annulée : Allemand A1. Motif : Mauvais niveau"),
            ],
            await JournalAsync(directeur, "Argent"));

        // Le point de caisse dit la même chose : la vente à la secrétaire, le paiement annulé dans aucun total.
        JsonElement caisse = await directeur.LireAsync($"/api/encaissements/point-de-caisse?siteId={siteId}");
        JsonElement deAwa = Assert.Single(caisse.GetProperty("parPersonne").EnumerateArray());
        Assert.Equal((awa, 30_000m), (deAwa.GetProperty("nom").GetString(), deAwa.GetProperty("totaux").GetProperty("orangeMoney").GetDecimal()));
        Assert.Equal(2, caisse.GetProperty("lignes").GetArrayLength());

        // Le journal est au directeur, et à celui de ce centre seulement.
        await secretaire.LireAsync("/api/journal", HttpStatusCode.Forbidden);
        Assert.DoesNotContain(await JournalAsync(await api.DirecteurAsync()), l => l.Texte.Contains("Paul Ngono"));
    }

    [Fact]
    public async Task Les_reglages_et_les_acces_sont_notes_sans_le_bruit_des_connexions()
    {
        HttpClient directeur = await api.DirecteurDUnAutreCentreAsync();
        string patron = (await directeur.LireAsync("/api/auth/moi")).GetProperty("email").GetString()!;
        int departAcces = (await JournalAsync(directeur, "Acces")).Count;

        await directeur.ModifierAsync("/api/centre/modes-paiement", new { modes = new[] { "Especes" } }, HttpStatusCode.OK);
        await directeur.PosterAsync("/api/jours-fermes", new { nom = "Congés", debut = "2027-08-01", fin = "2027-08-15" }, HttpStatusCode.Created);
        await directeur.PosterAsync("/api/jours-fermes/feries", new { annee = 2027 }, HttpStatusCode.OK);
        List<(string Auteur, string Texte)> reglages = await JournalAsync(directeur, "Reglages");
        Assert.Equal(
            [
                (patron, "Paramètres modifiés : moyens de paiement"),
                (patron, "Calendrier : « Congés », du 1 août 2027 au 15 août 2027, ajouté"),
            ],
            reglages.Take(2));
        Assert.Matches(@"^Calendrier : \d+ jours fériés de 2027 ajoutés$", Assert.Single(reglages.Skip(2)).Texte);

        string email = $"prof{Outils.Unique()}@tests.cm";
        string compte = $"/api/utilisateurs/{(await directeur.PosterAsync("/api/utilisateurs", new { email, motDePasse = "Directeur2026!", role = "Directeur" }, HttpStatusCode.Created)).EnGuid()}";
        HttpClient prof = await api.ClientConnecteAsync(email, "Directeur2026!");
        await api.CreateClient().PostAsJsonAsync("/api/auth/connexion", new { email, motDePasse = "Faux" });
        await prof.PosterAsync("/api/auth/mot-de-passe", new { ancienMotDePasse = "Directeur2026!", nouveauMotDePasse = "Nouveau2026x!" }, HttpStatusCode.OK);
        await directeur.PosterAsync($"{compte}/mot-de-passe", new { nouveauMotDePasse = "Provisoire2026!" }, HttpStatusCode.OK);
        Guid siteId = (await directeur.PosterAsync("/api/sites", new { nom = "Bastos", ville = "Yaoundé" }, HttpStatusCode.Created)).EnGuid();
        await directeur.ModifierAsync($"{compte}/role", new { role = "Secretaire", siteId }, HttpStatusCode.OK);
        await directeur.PosterAsync($"{compte}/desactivation", new { }, HttpStatusCode.OK);

        Assert.Equal(
            [
                (patron, $"Compte de {email} créé, directeur"),
                (email, $"Mot de passe de {email} changé"),
                (patron, $"Mot de passe de {email} réinitialisé"),
                (patron, $"Rôle de {email} : secrétaire"),
                (patron, $"Site de {email} : Bastos"),
                (patron, $"Compte de {email} désactivé"),
            ],
            (await JournalAsync(directeur, "Acces")).Skip(departAcces));
    }
}
