using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Common;
using Shwo.Application.Referentiel;
using Shwo.Domain.Referentiel;

namespace Shwo.Api.Controllers;

/// <summary>Les nouvelles informations d'une langue. Le code ne change pas.</summary>
public sealed record ModifierLangueRequete(string Nom, string? Drapeau, string? Couleur, string? Description, decimal FraisInscription);

/// <summary>Les niveaux proposés, leur durée en semaines et leur description. Ils remplacent les anciens.</summary>
public sealed record DefinirNiveauxRequete(IReadOnlyList<NiveauLangueDto> Niveaux);

/// <summary>Les cases de la grille niveau × site. Un prix vide retire le prix de la case.</summary>
public sealed record DefinirGrilleRequete(IReadOnlyList<CaseGrilleTarifs> Cases);

/// <summary>Les niveaux qu'un enseignant prend dans la langue. Vide : tous les niveaux.</summary>
public sealed record DefinirNiveauxEnseignantRequete(IReadOnlyList<Niveau> Niveaux);

/// <summary>
/// L'onglet Langues : le directeur paramètre, la secrétaire consulte son site.
/// La liste simple (GET /api/langues) reste ouverte à tout le personnel : chaque écran en a besoin pour les noms.
/// </summary>
[ApiController]
[Route("api/langues")]
[Produces("application/json")]
public sealed class LanguesController : ControllerBase
{
    /// <summary>Ajoute une langue enseignée, pour tout le centre (US-02), ouverte sur les sites donnés.</summary>
    /// <response code="201">La langue est créée.</response>
    /// <response code="400">Une information est invalide (code, couleur, drapeau, frais, niveaux, site).</response>
    /// <response code="409">Une langue porte déjà ce code.</response>
    [HttpPost]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<Guid>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<Guid>> Creer(
        CreerLangueCommande commande,
        [FromServices] CreerLangue creerLangue,
        CancellationToken ct)
    {
        Resultat<Guid> resultat = await creerLangue.ExecuterAsync(commande, ct);

        return resultat.EstSucces
            ? Created($"/api/langues/{resultat.Valeur}", resultat.Valeur)
            : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Corrige les informations d'une langue (US-02). Le code ISO ne change pas.</summary>
    /// <response code="200">La langue modifiée.</response>
    /// <response code="400">Une information est invalide.</response>
    /// <response code="404">La langue n'existe pas.</response>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<LangueDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LangueDto>> Modifier(
        Guid id,
        ModifierLangueRequete requete,
        [FromServices] ModifierLangue modifierLangue,
        CancellationToken ct)
    {
        Resultat<LangueDto> resultat = await modifierLangue.ExecuterAsync(
            new ModifierLangueCommande(id, requete.Nom, requete.Drapeau, requete.Couleur, requete.Description, requete.FraisInscription), ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Remplace les niveaux proposés, leur durée en semaines et leur description.</summary>
    /// <response code="200">La langue avec ses nouveaux niveaux.</response>
    /// <response code="400">Un niveau en double ou une durée impossible.</response>
    /// <response code="404">La langue n'existe pas.</response>
    [HttpPut("{id:guid}/niveaux")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<LangueDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LangueDto>> DefinirNiveaux(
        Guid id,
        DefinirNiveauxRequete requete,
        [FromServices] DefinirNiveauxLangue definir,
        CancellationToken ct)
    {
        Resultat<LangueDto> resultat = await definir.ExecuterAsync(new DefinirNiveauxLangueCommande(id, requete.Niveaux), ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Ouvre la langue sur un site.</summary>
    /// <response code="200">La langue avec ses sites ouverts.</response>
    /// <response code="404">La langue ou le site n'existe pas.</response>
    [HttpPut("{id:guid}/sites/{siteId:guid}")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<LangueDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<ActionResult<LangueDto>> Ouvrir(Guid id, Guid siteId, [FromServices] ChangerOuvertureLangue changer, CancellationToken ct) =>
        ChangerOuverture(new ChangerOuvertureLangueCommande(id, siteId, true), changer, ct);

    /// <summary>Ferme la langue sur un site : plus de nouvelle inscription, celles en cours continuent.</summary>
    /// <response code="200">La langue avec ses sites ouverts.</response>
    /// <response code="404">La langue ou le site n'existe pas.</response>
    [HttpDelete("{id:guid}/sites/{siteId:guid}")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<LangueDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<ActionResult<LangueDto>> Fermer(Guid id, Guid siteId, [FromServices] ChangerOuvertureLangue changer, CancellationToken ct) =>
        ChangerOuverture(new ChangerOuvertureLangueCommande(id, siteId, false), changer, ct);

    /// <summary>Enregistre la grille des prix niveau × site de la langue.</summary>
    /// <response code="200">La grille complète de la langue.</response>
    /// <response code="400">Un montant est invalide ou une case est en double.</response>
    /// <response code="404">La langue ou un site n'existe pas.</response>
    [HttpPut("{id:guid}/tarifs")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<IReadOnlyList<TarifDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<TarifDto>>> DefinirGrille(
        Guid id,
        DefinirGrilleRequete requete,
        [FromServices] DefinirGrilleTarifs definir,
        CancellationToken ct)
    {
        Resultat<IReadOnlyList<TarifDto>> resultat = await definir.ExecuterAsync(new DefinirGrilleTarifsCommande(id, requete.Cases), ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Liste les langues enseignées, avec leurs niveaux et leurs sites ouverts.</summary>
    [HttpGet]
    [Authorize(Policy = Politiques.Lecture)]
    [ProducesResponseType<IReadOnlyList<LangueDto>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<LangueDto>> Lister([FromServices] ListerLangues listerLangues, CancellationToken ct) =>
        await listerLangues.ExecuterAsync(ct);

    /// <summary>Pour chaque langue : inscrits, encaissements, et si elle est prête site par site.</summary>
    /// <param name="siteId">Facultatif : un seul site. Une secrétaire ne voit que le sien, quoi qu'elle demande.</param>
    [HttpGet("apercu")]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<IReadOnlyList<ApercuLangueDto>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<ApercuLangueDto>> Apercu(
        [FromQuery] Guid? siteId,
        [FromServices] ApercuLangues apercu,
        CancellationToken ct) =>
        await apercu.ExecuterAsync(siteId, ct);

    /// <summary>Inscrits et encaissements de la langue, par niveau et par site.</summary>
    /// <response code="200">Les chiffres de la langue.</response>
    /// <response code="404">La langue n'existe pas.</response>
    [HttpGet("{id:guid}/statistiques")]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<StatistiquesLangueDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StatistiquesLangueDto>> Statistiques(
        Guid id,
        [FromQuery] Guid? siteId,
        [FromServices] StatistiquesLangue statistiques,
        CancellationToken ct)
    {
        Resultat<StatistiquesLangueDto> resultat = await statistiques.ExecuterAsync(id, siteId, ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Les enseignants de la langue et leurs niveaux.</summary>
    /// <response code="200">Les enseignants, actifs d'abord.</response>
    /// <response code="404">La langue n'existe pas.</response>
    [HttpGet("{id:guid}/enseignants")]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<IReadOnlyList<EnseignantLangueDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<EnseignantLangueDto>>> Enseignants(
        Guid id,
        [FromServices] ListerEnseignantsLangue lister,
        CancellationToken ct)
    {
        Resultat<IReadOnlyList<EnseignantLangueDto>> resultat = await lister.ExecuterAsync(id, ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Précise les niveaux qu'un enseignant prend dans la langue.</summary>
    /// <response code="200">L'enseignant et ses niveaux.</response>
    /// <response code="400">Un niveau n'est pas proposé par la langue, ou le membre est désactivé.</response>
    /// <response code="404">La langue n'existe pas, ou ce membre ne l'enseigne pas.</response>
    [HttpPut("{id:guid}/enseignants/{membreId:guid}")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<EnseignantLangueDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EnseignantLangueDto>> DefinirNiveauxEnseignant(
        Guid id,
        Guid membreId,
        DefinirNiveauxEnseignantRequete requete,
        [FromServices] DefinirNiveauxEnseignant definir,
        CancellationToken ct)
    {
        Resultat<EnseignantLangueDto> resultat = await definir.ExecuterAsync(
            new DefinirNiveauxEnseignantCommande(id, membreId, requete.Niveaux), ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    private async Task<ActionResult<LangueDto>> ChangerOuverture(
        ChangerOuvertureLangueCommande commande, ChangerOuvertureLangue changer, CancellationToken ct)
    {
        Resultat<LangueDto> resultat = await changer.ExecuterAsync(commande, ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }
}
