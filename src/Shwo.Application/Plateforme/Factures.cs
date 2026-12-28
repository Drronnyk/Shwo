using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Recus;
using Shwo.Domain.Centres;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Plateforme;

namespace Shwo.Application.Plateforme;

/// <param name="MontantFcfa">Taxes comprises.</param>
public sealed record FactureDto(
    Guid Id, string Numero, Guid CentreId, string Centre, string Forfait, decimal MontantFcfa, DateOnly EmiseLe, DateOnly Echeance,
    StatutFacture Statut, DateOnly? RegleeLe, ModePaiement? Mode, string? Reference)
{
    internal static IReadOnlyList<FactureDto> Depuis(IEnumerable<FactureDeCentre> factures) =>
        factures.Select(f => Depuis(f.Facture, f.Centre)).ToList();

    private static FactureDto Depuis(Facture f, string centre) => new(
        f.Id, f.NumeroLisible, f.CentreId, centre, f.Forfait, f.Montant.Valeur, f.EmiseLe, f.Echeance,
        f.Statut, f.RegleeLe, f.Mode, f.Reference);
}

/// <param name="Reference">La référence Orange Money, du virement… Facultative.</param>
public sealed record ReglerFactureCommande(ModePaiement Mode, string? Reference);

public sealed class ListerFactures(IFactureDepot factures, ICentreCourant courant)
{
    public async Task<IReadOnlyList<FactureDto>> ToutesAsync(CancellationToken ct = default) =>
        FactureDto.Depuis(await factures.ListerAsync(centreId: null, ct));

    /// <summary>Pour le directeur : celles de son centre, sauf les annulées, qui ne lui demandent rien.</summary>
    public async Task<IReadOnlyList<FactureDto>> DeMonCentreAsync(CancellationToken ct = default) =>
        FactureDto.Depuis((await factures.ListerAsync(courant.CentreId ?? Guid.Empty, ct))
            .Where(f => f.Facture.Statut != StatutFacture.Annulee));
}

/// <summary>
/// Émet la facture du mois suivant de chaque centre, sept jours avant son échéance. On peut l'appeler aussi souvent qu'on veut :
/// une échéance n'a qu'une facture, et une facture manquée est rattrapée, même après l'échéance.
/// </summary>
public sealed class EmettreFactures(
    IPlateformeDepot plateforme, IForfaitDepot forfaits, IFactureDepot factures, IUniteDeTravail uniteDeTravail, TimeProvider horloge)
{
    /// <returns>Le nombre de factures émises.</returns>
    public async Task<int> ExecuterAsync(CancellationToken ct = default)
    {
        DateOnly aujourdHui = horloge.AujourdHui();
        List<Centre> centres = await plateforme.ListerCentresFinissantAsync(
            DateOnly.MinValue, aujourdHui.AddDays(Abonnement.JoursAvantPremierRappel), ct);
        List<Forfait> catalogue = await forfaits.ListerAsync(ct);

        int emises = 0;
        foreach (Centre centre in centres)
        {
            if (await EmissionFacture.EmettreSiDueAsync(factures, centre, catalogue, aujourdHui, ct))
            {
                // Une par une : le numéro suivant se lit en base.
                await uniteDeTravail.SauvegarderAsync(ct);
                emises++;
            }
        }

        return emises;
    }
}

/// <summary>
/// L'administrateur note qu'une facture est payée : le centre est débloqué aussitôt et le mois suivant s'ouvre.
/// Un centre bloqué à la main le reste : c'est une autre décision.
/// </summary>
public sealed class ReglerFacture(
    IFactureDepot factures, IPlateformeDepot plateforme, IUniteDeTravail uniteDeTravail, SignalAcces signal, TimeProvider horloge)
{
    public async Task<Resultat<IReadOnlyList<FactureDto>>> ExecuterAsync(
        Guid id, ReglerFactureCommande commande, CancellationToken ct = default)
    {
        Facture? facture = await factures.TrouverAsync(id, ct);
        Centre? centre = facture is null ? null : await plateforme.TrouverCentreAsync(facture.CentreId, ct);
        if (facture is null || centre?.Abonnement is null)
        {
            return Erreur.Introuvable("La facture");
        }

        DateOnly aujourdHui = horloge.AujourdHui();
        facture.Regler(commande.Mode, commande.Reference, aujourdHui);
        centre.Abonner(centre.Abonnement.Renouveler(aujourdHui));
        await uniteDeTravail.SauvegarderAsync(ct);
        signal.Signaler(centre.Id);
        return Resultat<IReadOnlyList<FactureDto>>.Succes(FactureDto.Depuis(await factures.ListerAsync(centreId: null, ct)));
    }
}

/// <summary>Le PDF d'une facture, avec les coordonnées actuelles de l'émetteur et du centre.</summary>
public sealed class ImprimerFacture(
    IFactureDepot factures, IPlateformeDepot plateforme, ICentreCourant courant, IGenerateurFacture generateur)
{
    public Task<Resultat<FichierRecu>> PourAdministrateurAsync(Guid id, CancellationToken ct = default) =>
        ImprimerAsync(id, _ => true, ct);

    /// <summary>La facture d'un autre centre est « introuvable », comme si elle n'existait pas.</summary>
    public Task<Resultat<FichierRecu>> DeMonCentreAsync(Guid id, CancellationToken ct = default) =>
        ImprimerAsync(id, f => f.CentreId == courant.CentreId, ct);

    private async Task<Resultat<FichierRecu>> ImprimerAsync(Guid id, Predicate<Facture> autorisee, CancellationToken ct)
    {
        Facture? facture = await factures.TrouverAsync(id, ct);
        if (facture is null || !autorisee(facture) || await plateforme.TrouverCentreAsync(facture.CentreId, ct) is not Centre client)
        {
            return Erreur.Introuvable("La facture");
        }

        EmetteurFactures emetteur = await factures.TrouverEmetteurAsync(ct) ?? new EmetteurFactures();
        byte[] pdf = generateur.Pdf(new FactureImprimable(facture, emetteur, client));
        return Resultat<FichierRecu>.Succes(new FichierRecu(pdf, "application/pdf", $"{facture.NumeroLisible}.pdf"));
    }
}

public sealed record FactureImprimable(Facture Facture, EmetteurFactures Emetteur, Centre Client);

public interface IGenerateurFacture
{
    byte[] Pdf(FactureImprimable facture);
}

/// <summary>Les coordonnées imprimées en tête des factures, et la façon de payer.</summary>
public sealed class ReglerEmetteur(IFactureDepot factures, IUniteDeTravail uniteDeTravail)
{
    public async Task<CoordonneesEmetteur> LireAsync(CancellationToken ct = default) =>
        Lire(await factures.TrouverEmetteurAsync(ct) ?? new EmetteurFactures());

    public async Task<CoordonneesEmetteur> ExecuterAsync(CoordonneesEmetteur saisie, CancellationToken ct = default)
    {
        EmetteurFactures? emetteur = await factures.TrouverEmetteurAsync(ct);
        if (emetteur is null)
        {
            emetteur = new EmetteurFactures();
            factures.AjouterEmetteur(emetteur);
        }

        emetteur.Modifier(saisie);
        await uniteDeTravail.SauvegarderAsync(ct);
        return Lire(emetteur);
    }

    private static CoordonneesEmetteur Lire(EmetteurFactures e) =>
        new(e.Nom, e.Adresse, e.Telephone, e.Email, e.NumeroContribuable, e.TauxTva, e.ConsignesPaiement);
}

internal static class EmissionFacture
{
    /// <summary>Ajoute la facture de la prochaine échéance si elle est due et n'existe pas encore. L'appelant enregistre.</summary>
    public static async Task<bool> EmettreSiDueAsync(
        IFactureDepot factures, Centre centre, IReadOnlyCollection<Forfait> catalogue, DateOnly aujourdHui, CancellationToken ct)
    {
        if (!centre.Actif
            || centre.Abonnement is not Abonnement abonnement
            || abonnement.JoursRestantsLe(aujourdHui) > Abonnement.JoursAvantPremierRappel)
        {
            return false;
        }

        // Un forfait gratuit ou « sur demande » n'a pas de prix à facturer : l'administrateur renouvelle le centre lui-même.
        Forfait forfait = catalogue.Single(f => f.Id == abonnement.ForfaitId);
        if (forfait.PrixMensuel is not { Valeur: > 0 } prix)
        {
            return false;
        }

        bool dejaEmise = (await factures.ListerAsync(centre.Id, ct))
            .Any(f => f.Facture.Echeance == abonnement.Fin && f.Facture.Statut != StatutFacture.Annulee);
        if (dejaEmise)
        {
            return false;
        }

        factures.Ajouter(Facture.Emettre(
            await factures.DernierNumeroAsync(ct) + 1, centre.Id, forfait.Nom, prix,
            (await factures.TrouverEmetteurAsync(ct))?.TauxTva, aujourdHui, abonnement.Fin));
        return true;
    }

    /// <summary>L'abonnement vient de changer à la main : une facture à payer qui n'y correspond plus est annulée.</summary>
    public static async Task AnnulerPerimeesAsync(
        IFactureDepot factures, Centre centre, IEnumerable<Forfait> catalogue, CancellationToken ct)
    {
        Abonnement abonnement = centre.Abonnement!;
        Forfait forfait = catalogue.Single(f => f.Id == abonnement.ForfaitId);
        foreach ((Facture facture, _) in await factures.ListerAsync(centre.Id, ct))
        {
            if (facture.Statut == StatutFacture.APayer
                && (facture.Echeance != abonnement.Fin || facture.Forfait != forfait.Nom || facture.Montant != forfait.PrixMensuel))
            {
                facture.Annuler();
            }
        }
    }
}
