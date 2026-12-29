using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Common;
using Shwo.Application.Inscriptions;
using Shwo.Application.Recus;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;

namespace Shwo.Api.Controllers;

/// <summary>Corps de la requête d'enregistrement d'un paiement.</summary>
/// <param name="ReferencePartagee">Confirme qu'une seule transaction a payé pour deux personnes (erreur « reference-partagee »).</param>
public sealed record PaiementRequete(decimal Montant, ModePaiement Mode, string? Reference, bool ReferencePartagee = false);

/// <summary>Corps de la requête d'annulation d'un paiement.</summary>
public sealed record AnnulationRequete(string Motif);

/// <summary>Corps de la requête de vente d'un document à l'apprenant. La référence est demandée pour tout sauf les espèces.</summary>
/// <param name="PaiementId">Le paiement de cours fait juste avant : réglés ensemble, ils partagent une facture.</param>
public sealed record VenteDocumentRequete(Guid DocumentId, int Quantite, ModePaiement Mode, string? Reference, Guid? PaiementId = null,
    bool ReferencePartagee = false);

/// <summary>Corps de la requête de fin d'inscription. Sans date, la fin est aujourd'hui.</summary>
public sealed record FinRequete(DateOnly? DateFin);

/// <summary>La session de cours du niveau d'après.</summary>
public sealed record NiveauSuivantRequete(Guid SessionId);

/// <summary>La session du même cours, à un autre créneau.</summary>
public sealed record ChangementCreneauRequete(Guid SessionId);

[ApiController]
[Route("api/inscriptions")]
[Produces("application/json")]
public sealed class InscriptionsController : ControllerBase
{
    /// <summary>Inscrit un apprenant à une session de cours ou de préparation (US-06).</summary>
    /// <response code="201">L'inscription est créée ; les frais sont dus le premier jour, le prix du niveau à sa fin.</response>
    /// <response code="400">Le niveau n'a pas de prix sur ce site.</response>
    /// <response code="403">Seul le directeur peut dater l'arrivée d'un autre jour.</response>
    /// <response code="404">L'apprenant ou la session n'existe pas sur ce site.</response>
    /// <response code="409">Session complète, fermée ou trop avancée, ou cours déjà suivi.</response>
    [HttpPost]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<Guid>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<Guid>> Inscrire(
        InscrireApprenantCommande commande,
        [FromServices] InscrireApprenant inscrire,
        CancellationToken ct)
    {
        Resultat<Guid> resultat = await inscrire.ExecuterAsync(commande, ct);

        return resultat.EstSucces
            ? CreatedAtAction(nameof(Obtenir), new { id = resultat.Valeur }, resultat.Valeur)
            : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>
    /// Le registre des inscriptions d'un site : indicateurs, vues, recherche, filtres langue et niveau, pages.
    /// Une secrétaire voit toujours son site.
    /// </summary>
    /// <param name="siteId">Le site voulu. Sans site, le directeur voit tous les sites.</param>
    /// <param name="texte">Le nom, le prénom ou un morceau du téléphone de l'apprenant.</param>
    /// <param name="vue">EnCours, Suspendues, FinissentBientot, PretesPourNiveauSuivant, EnRetard, Terminees ou Annulees.</param>
    /// <param name="langueId">Seulement cette langue.</param>
    /// <param name="niveau">Seulement ce niveau (A1 à C2).</param>
    /// <param name="lister">Le cas d'usage, fourni par l'injection de dépendances.</param>
    /// <param name="ct">Annulation de la requête.</param>
    /// <param name="page">À partir de 1.</param>
    /// <param name="taille">15, 25 ou 50 lignes par page.</param>
    [HttpGet]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<PageInscriptionsDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PageInscriptionsDto>> Lister(
        [FromQuery] Guid? siteId,
        [FromQuery] string? texte,
        [FromQuery] VueInscriptions? vue,
        [FromQuery] Guid? langueId,
        [FromQuery] Niveau? niveau,
        [FromServices] ListerInscriptions lister,
        CancellationToken ct,
        [FromQuery] int page = 1,
        [FromQuery] int taille = 15) =>
        Ok(await lister.ExecuterAsync(new ListerInscriptionsRequete(siteId, texte, vue, langueId, niveau, page, taille), ct));

    /// <summary>
    /// Débute le niveau suivant d'un niveau fini et soldé : nouvelle inscription au niveau d'après (sans nouveaux frais),
    /// et l'ancienne se termine à la fin de son niveau.
    /// </summary>
    /// <response code="201">La nouvelle inscription est créée.</response>
    /// <response code="400">La session n'est pas un cours du niveau suivant, ou ce niveau n'a pas de prix sur ce site.</response>
    /// <response code="409">Le niveau n'est pas fini ou pas soldé, l'inscription n'est pas en cours, ou la session n'accepte plus d'inscription.</response>
    [HttpPost("{id:guid}/niveau-suivant")]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<Guid>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<Guid>> NiveauSuivant(
        Guid id,
        NiveauSuivantRequete requete,
        [FromServices] PasserAuNiveauSuivant passer,
        CancellationToken ct)
    {
        Resultat<Guid> resultat = await passer.ExecuterAsync(new PasserAuNiveauSuivantCommande(id, requete.SessionId), ct);

        return resultat.EstSucces
            ? CreatedAtAction(nameof(Obtenir), new { id = resultat.Valeur }, resultat.Valeur)
            : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>
    /// Passe un inscrit à un autre créneau : une session du même cours, dans le même site et aux mêmes dates.
    /// Ses paiements et ce qu'il doit ne changent pas.
    /// </summary>
    /// <response code="409">Ce n'est pas le même cours aux mêmes dates, ou la session est complète ou fermée.</response>
    [HttpPost("{id:guid}/creneau")]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<InscriptionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InscriptionDto>> ChangerCreneau(
        Guid id, ChangementCreneauRequete requete, [FromServices] ChangerDeCreneau changer, CancellationToken ct) =>
        Repondre(await changer.ExecuterAsync(id, requete.SessionId, ct));

    /// <summary>Situation d'une inscription : échéances, paiements, reste à payer et retards (US-09).</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = Politiques.Lecture)]
    [ProducesResponseType<InscriptionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<InscriptionDto>> Obtenir(
        Guid id,
        [FromServices] ObtenirInscription obtenir,
        CancellationToken ct) =>
        Repondre(await obtenir.ExecuterAsync(id, ct));

    /// <summary>Enregistre un paiement, daté du jour (US-08).</summary>
    /// <response code="201">Le paiement est enregistré ; la réponse donne le numéro de reçu, le reste à payer et l'avance.
    /// L'en-tête Location pointe vers le reçu.</response>
    /// <response code="400">Montant invalide, ou référence manquante pour un paiement mobile.</response>
    [HttpPost("{id:guid}/paiements")]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<PaiementEnregistre>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PaiementEnregistre>> Payer(
        Guid id,
        PaiementRequete requete,
        [FromServices] EnregistrerPaiement payer,
        CancellationToken ct)
    {
        Resultat<PaiementEnregistre> resultat = await payer.ExecuterAsync(
            new EnregistrerPaiementCommande(id, requete.Montant, requete.Mode, requete.Reference, requete.ReferencePartagee), ct);

        return resultat.EstSucces
            ? CreatedAtAction(nameof(Recu), new { id, paiementId = resultat.Valeur!.PaiementId }, resultat.Valeur)
            : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Le reçu numéroté d'un paiement, à imprimer ou à envoyer à l'apprenant (US-11).</summary>
    [HttpGet("{id:guid}/paiements/{paiementId:guid}/recu")]
    [Authorize(Policy = Politiques.Lecture)]
    [ProducesResponseType<RecuDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RecuDto>> Recu(
        Guid id,
        Guid paiementId,
        [FromServices] ObtenirRecu obtenirRecu,
        CancellationToken ct)
    {
        Resultat<RecuDto> resultat = await obtenirRecu.ExecuterAsync(id, paiementId, ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Le reçu d'un paiement en PDF, dans le style choisi par le centre.</summary>
    [HttpGet("{id:guid}/paiements/{paiementId:guid}/recu/pdf")]
    [Authorize(Policy = Politiques.Lecture)]
    [Produces("application/pdf", "application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> RecuPdf(Guid id, Guid paiementId, [FromServices] ImprimerRecu imprimer, CancellationToken ct) =>
        this.VersFichier(await imprimer.ExecuterAsync(id, paiementId, FormatRecu.Pdf, ct));

    /// <summary>La même feuille en PNG, pour l'écran.</summary>
    [HttpGet("{id:guid}/paiements/{paiementId:guid}/recu/image")]
    [Authorize(Policy = Politiques.Lecture)]
    [Produces("image/png", "application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> RecuImage(Guid id, Guid paiementId, [FromServices] ImprimerRecu imprimer, CancellationToken ct) =>
        this.VersFichier(await imprimer.ExecuterAsync(id, paiementId, FormatRecu.Image, ct));

    /// <summary>Annule un paiement, avec un motif obligatoire (US-10). Le paiement reste visible.</summary>
    /// <response code="409">Le paiement est déjà annulé.</response>
    [HttpPost("{id:guid}/paiements/{paiementId:guid}/annulation")]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<InscriptionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InscriptionDto>> AnnulerPaiement(
        Guid id,
        Guid paiementId,
        AnnulationRequete requete,
        [FromServices] AnnulerPaiement annuler,
        CancellationToken ct) =>
        Repondre(await annuler.ExecuterAsync(new AnnulerPaiementCommande(id, paiementId, requete.Motif), ct));

    /// <summary>Vend un document à l'apprenant, payé comptant : les exemplaires sortent du stock du site de l'inscription.</summary>
    /// <response code="201">La vente est enregistrée ; la réponse donne le numéro de reçu et le stock restant.
    /// L'en-tête Location pointe vers le reçu.</response>
    /// <response code="400">Quantité invalide, ou référence manquante pour un paiement mobile.</response>
    /// <response code="409">Pas assez d'exemplaires dans le site, document retiré, inscription terminée ou site fermé.</response>
    [HttpPost("{id:guid}/ventes")]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<VenteEnregistree>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<VenteEnregistree>> Vendre(
        Guid id,
        VenteDocumentRequete requete,
        [FromServices] VendreDocument vendre,
        CancellationToken ct)
    {
        Resultat<VenteEnregistree> resultat = await vendre.ExecuterAsync(
            new VendreDocumentCommande(id, requete.DocumentId, requete.Quantite, requete.Mode, requete.Reference, requete.PaiementId, requete.ReferencePartagee), ct);

        return resultat.EstSucces
            ? CreatedAtAction(nameof(RecuVente), new { id, venteId = resultat.Valeur!.VenteId }, resultat.Valeur)
            : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Le reçu numéroté d'une vente de document.</summary>
    [HttpGet("{id:guid}/ventes/{venteId:guid}/recu")]
    [Authorize(Policy = Politiques.Lecture)]
    [ProducesResponseType<RecuVenteDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RecuVenteDto>> RecuVente(
        Guid id,
        Guid venteId,
        [FromServices] ObtenirRecuVente obtenirRecu,
        CancellationToken ct)
    {
        Resultat<RecuVenteDto> resultat = await obtenirRecu.ExecuterAsync(id, venteId, ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Le reçu d'une vente en PDF, dans le style choisi par le centre.</summary>
    [HttpGet("{id:guid}/ventes/{venteId:guid}/recu/pdf")]
    [Authorize(Policy = Politiques.Lecture)]
    [Produces("application/pdf", "application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> RecuVentePdf(Guid id, Guid venteId, [FromServices] ImprimerRecuVente imprimer, CancellationToken ct) =>
        this.VersFichier(await imprimer.ExecuterAsync(id, venteId, FormatRecu.Pdf, ct));

    /// <summary>La même feuille en PNG, pour l'écran.</summary>
    [HttpGet("{id:guid}/ventes/{venteId:guid}/recu/image")]
    [Authorize(Policy = Politiques.Lecture)]
    [Produces("image/png", "application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> RecuVenteImage(Guid id, Guid venteId, [FromServices] ImprimerRecuVente imprimer, CancellationToken ct) =>
        this.VersFichier(await imprimer.ExecuterAsync(id, venteId, FormatRecu.Image, ct));

    /// <summary>Annule une vente, avec un motif obligatoire : elle reste visible, et les exemplaires reviennent en stock.</summary>
    /// <response code="409">La vente est déjà annulée.</response>
    [HttpPost("{id:guid}/ventes/{venteId:guid}/annulation")]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<InscriptionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InscriptionDto>> AnnulerVente(
        Guid id,
        Guid venteId,
        AnnulationRequete requete,
        [FromServices] AnnulerVenteDocument annuler,
        CancellationToken ct) =>
        Repondre(await annuler.ExecuterAsync(new AnnulerVenteDocumentCommande(id, venteId, requete.Motif), ct));

    /// <summary>Remet à l'apprenant un livre compris dans ses frais : un exemplaire sort du stock, sans rien encaisser.</summary>
    /// <response code="409">Le livre a déjà été remis, ou il n'en reste plus dans le site.</response>
    [HttpPost("{id:guid}/livres/{livreId:guid}/remise")]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<InscriptionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InscriptionDto>> RemettreLivre(
        Guid id, Guid livreId, [FromServices] RemettreLivreCompris remettre, CancellationToken ct) =>
        Repondre(await remettre.ExecuterAsync(id, livreId, ct));

    /// <summary>Annule une remise : le livre est de nouveau à remettre, et l'exemplaire revient en stock.</summary>
    /// <response code="409">Le livre n'a pas été remis.</response>
    [HttpDelete("{id:guid}/livres/{livreId:guid}/remise")]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<InscriptionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InscriptionDto>> AnnulerRemise(
        Guid id, Guid livreId, [FromServices] AnnulerRemiseLivre annuler, CancellationToken ct) =>
        Repondre(await annuler.ExecuterAsync(id, livreId, ct));

    /// <summary>Suspend une inscription active (US-07) : une pause. Ce qui est dû ne change pas.</summary>
    /// <response code="409">L'inscription n'est pas active.</response>
    [HttpPost("{id:guid}/suspension")]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<InscriptionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InscriptionDto>> Suspendre(
        Guid id,
        [FromServices] ChangerStatutInscription statut,
        CancellationToken ct) =>
        Repondre(await statut.SuspendreAsync(id, ct));

    /// <summary>Reprend une inscription suspendue, à la date du jour (US-07).</summary>
    /// <response code="409">L'inscription n'est pas suspendue.</response>
    [HttpPost("{id:guid}/reprise")]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<InscriptionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InscriptionDto>> Reprendre(
        Guid id,
        [FromServices] ChangerStatutInscription statut,
        CancellationToken ct) =>
        Repondre(await statut.ReprendreAsync(id, ct));

    /// <summary>Termine une inscription (US-07). Les sommes déjà dues restent à payer.</summary>
    /// <response code="409">L'inscription est déjà terminée.</response>
    [HttpPost("{id:guid}/fin")]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<InscriptionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InscriptionDto>> Terminer(
        Guid id,
        FinRequete requete,
        [FromServices] ChangerStatutInscription statut,
        CancellationToken ct) =>
        Repondre(await statut.TerminerAsync(id, requete.DateFin, ct));

    /// <summary>Annule une inscription faite par erreur, avec un motif obligatoire : plus rien n'est dû et la place se libère.</summary>
    /// <response code="409">Elle est déjà annulée, ou il reste un paiement valide ou un livre remis à annuler d'abord.</response>
    [HttpPost("{id:guid}/annulation")]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<InscriptionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InscriptionDto>> Annuler(
        Guid id,
        AnnulationRequete requete,
        [FromServices] AnnulerInscription annuler,
        CancellationToken ct) =>
        Repondre(await annuler.ExecuterAsync(new AnnulerInscriptionCommande(id, requete.Motif), ct));

    private ActionResult<InscriptionDto> Repondre(Resultat<InscriptionDto> resultat) =>
        resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
}
