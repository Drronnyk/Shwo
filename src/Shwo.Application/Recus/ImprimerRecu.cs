using Shwo.Application.Abstractions;
using Shwo.Application.Centres;
using Shwo.Application.Common;
using Shwo.Application.Inscriptions;
using Shwo.Application.Ventes;
using Shwo.Domain.Centres;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.Recus;

public enum FormatRecu
{
    /// <summary>Le fichier à télécharger, à envoyer ou à archiver.</summary>
    Pdf,

    /// <summary>La même feuille en PNG, affichée et imprimée par l'écran du reçu.</summary>
    Image,
}

public sealed record FichierRecu(byte[] Contenu, string TypeMime, string Nom);

/// <summary>Le reçu d'un paiement, mis en page dans le style du centre. Les droits de lecture sont ceux d'<see cref="ObtenirRecu"/>.</summary>
public sealed class ImprimerRecu(ObtenirRecu obtenir, ICentreDepot centres, ICentreCourant courant, IGenerateurRecu generateur)
{
    public async Task<Resultat<FichierRecu>> ExecuterAsync(
        Guid inscriptionId, Guid paiementId, FormatRecu format, CancellationToken ct = default)
    {
        Resultat<RecuDto> recu = await obtenir.ExecuterAsync(inscriptionId, paiementId, ct);
        if (!recu.EstSucces)
        {
            return recu.Erreur!;
        }

        Centre? centre = await CentreDeLaPersonne.TrouverAsync(centres, courant, ct);
        return MiseEnPage.Generer(generateur, RecuImprimable.Depuis(recu.Valeur!, centre?.Logo?.Contenu), centre, format);
    }
}

/// <summary>Le reçu d'une vente de document, sur la même feuille que celui d'un paiement.</summary>
/// <remarks>Une vente réglée avec un cours n'a pas de feuille à elle : on rend la facture commune.</remarks>
public sealed class ImprimerRecuVente(
    ObtenirRecuVente obtenir, ImprimerRecu imprimerPaiement, ICentreDepot centres, ICentreCourant courant, IGenerateurRecu generateur)
{
    public async Task<Resultat<FichierRecu>> ExecuterAsync(
        Guid inscriptionId, Guid venteId, FormatRecu format, CancellationToken ct = default)
    {
        Resultat<RecuVenteDto> recu = await obtenir.ExecuterAsync(inscriptionId, venteId, ct);
        if (!recu.EstSucces)
        {
            return recu.Erreur!;
        }

        if (recu.Valeur!.PaiementId is Guid paiementId)
        {
            return await imprimerPaiement.ExecuterAsync(inscriptionId, paiementId, format, ct);
        }

        Centre? centre = await CentreDeLaPersonne.TrouverAsync(centres, courant, ct);
        return MiseEnPage.Generer(generateur, RecuImprimable.Depuis(recu.Valeur!, centre?.Logo?.Contenu), centre, format);
    }
}

/// <summary>Le reçu d'une vente au comptoir, sur la même feuille.</summary>
public sealed class ImprimerRecuVenteComptoir(
    ObtenirRecuVenteComptoir obtenir, ICentreDepot centres, ICentreCourant courant, IGenerateurRecu generateur)
{
    public async Task<Resultat<FichierRecu>> ExecuterAsync(Guid venteId, FormatRecu format, CancellationToken ct = default)
    {
        Resultat<RecuVenteDto> recu = await obtenir.ExecuterAsync(venteId, ct);
        if (!recu.EstSucces)
        {
            return recu.Erreur!;
        }

        Centre? centre = await CentreDeLaPersonne.TrouverAsync(centres, courant, ct);
        return MiseEnPage.Generer(generateur, RecuImprimable.Depuis(recu.Valeur!, centre?.Logo?.Contenu), centre, format);
    }
}

/// <param name="MentionsRecu">Les mentions en cours de saisie : l'aperçu les montre avant l'enregistrement.</param>
public sealed record ApercuRecuCommande(StyleRecu Style, string? MentionsRecu);

/// <summary>Un reçu d'exemple au nom du centre, pour choisir un style dans les Paramètres. Rien n'est enregistré.</summary>
public sealed class ApercuRecu(ICentreDepot centres, ICentreCourant courant, IGenerateurRecu generateur, TimeProvider horloge)
{
    public async Task<Resultat<FichierRecu>> ExecuterAsync(ApercuRecuCommande commande, CancellationToken ct = default)
    {
        Centre? centre = await CentreDeLaPersonne.TrouverAsync(centres, courant, ct);
        if (centre is null)
        {
            return Erreur.Introuvable("Le centre");
        }

        string? mentions = string.IsNullOrWhiteSpace(commande.MentionsRecu) ? null : commande.MentionsRecu.Trim();
        if (!Enum.IsDefined(commande.Style) || mentions?.Length > Centre.LongueurMaxMentionsRecu)
        {
            return Erreur.Invalide("Cet aperçu n'est pas possible : vérifiez le style et la longueur des mentions.");
        }

        RecuDto exemple = new(
            ObtenirRecu.FormaterNumero(1),
            horloge.AujourdHui(),
            "Aïcha Mbarga",
            "+237677123456",
            "Akwa",
            "Anglais",
            Niveau.B1,
            50_000m,
            ModePaiement.OrangeMoney,
            "MP250108.1234.A56789",
            false,
            null,
            35_000m,
            0m,
            CentreDto.Depuis(centre) with { MentionsRecu = mentions },
            Ventes: [new VenteJointeDto(ObtenirRecu.FormaterNumero(2), "Manuel B1", 1, 12_500m, 12_500m)]);

        byte[] image = generateur.Image(RecuImprimable.Depuis(exemple, centre.Logo?.Contenu), commande.Style);
        return Resultat<FichierRecu>.Succes(new FichierRecu(image, "image/png", "apercu.png"));
    }
}

internal static class MiseEnPage
{
    public static Resultat<FichierRecu> Generer(IGenerateurRecu generateur, RecuImprimable recu, Centre? centre, FormatRecu format)
    {
        StyleRecu style = centre?.StyleRecu ?? StyleRecu.FactureA5;
        return Resultat<FichierRecu>.Succes(format == FormatRecu.Pdf
            ? new FichierRecu(generateur.Pdf(recu, style), "application/pdf", $"{recu.Numero}.pdf")
            : new FichierRecu(generateur.Image(recu, style), "image/png", $"{recu.Numero}.png"));
    }
}
