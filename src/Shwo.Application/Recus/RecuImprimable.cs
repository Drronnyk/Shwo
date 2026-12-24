using System.Globalization;
using Shwo.Application.Centres;
using Shwo.Application.Inscriptions;
using Shwo.Domain.Centres;
using Shwo.Domain.Inscriptions;

namespace Shwo.Application.Recus;

/// <summary>Le centre qui émet le reçu. Un champ null ne s'imprime pas.</summary>
public sealed record EnTeteRecu(string Nom, string Site, string? Adresse, string? Contacts, string? NumerosOfficiels, string? Mentions);

/// <summary>Une ligne du reçu : « Règlement », « Virement bancaire, référence VIR-1 ».</summary>
public sealed record LigneRecu(string Libelle, string Valeur);

/// <summary>
/// Tout ce qui s'imprime sur un reçu, déjà rédigé : le reçu d'un paiement et celui d'une vente ont la même forme.
/// Les styles ne décident que de la mise en page, jamais du contenu.
/// </summary>
/// <param name="Annulation">Le motif, quand le paiement ou la vente a été annulé.</param>
/// <param name="Solde">Ce qui reste dû ou l'avance. Null pour une vente, payée comptant.</param>
/// <param name="Logo">L'image du centre. Null : le logo de Shwo.</param>
public sealed record RecuImprimable(
    string Titre,
    string Numero,
    DateOnly Date,
    EnTeteRecu EnTete,
    string? Annulation,
    IReadOnlyList<LigneRecu> Lignes,
    decimal Montant,
    string? Solde,
    byte[]? Logo)
{
    private const string Separateur = " · ";
    private const string IndicatifCameroun = "+237";
    private const string Voyelles = "aeiouyéèêh";

    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR");

    public static RecuImprimable Depuis(RecuDto recu, byte[]? logo) => new(
        "Reçu de paiement",
        recu.Numero,
        recu.DatePaiement,
        EnTeteDe(recu.Centre, recu.Site),
        recu.EstAnnule ? $"Paiement annulé : {recu.MotifAnnulation}" : null,
        [
            new("Reçu de", $"{recu.Apprenant}, {Telephone(recu.Telephone)}"),
            new("Pour", recu.Examen is null ? $"Cours {De(recu.Langue)}, niveau {recu.Niveau}" : $"Préparation à l'examen {recu.Examen}"),
            new("Règlement", Reglement(recu.Mode, recu.Reference)),
        ],
        recu.Montant,
        recu switch
        {
            { ResteAPayer: > 0 } => $"Reste à payer à ce jour : {Fcfa(recu.ResteAPayer)}",
            { Avance: > 0 } => $"Inscription à jour, avec une avance de {Fcfa(recu.Avance)}",
            _ => "Inscription à jour.",
        },
        logo);

    public static RecuImprimable Depuis(RecuVenteDto recu, byte[]? logo) => new(
        "Reçu de vente",
        recu.Numero,
        recu.DateVente,
        EnTeteDe(recu.Centre, recu.Site),
        recu.EstAnnulee ? $"Vente annulée : {recu.MotifAnnulation}" : null,
        [
            new("Reçu de", $"{recu.Apprenant}, {Telephone(recu.Telephone)}"),
            new("Pour", $"{recu.Document}, {recu.Quantite} × {Fcfa(recu.PrixUnitaire)}"),
            new("Règlement", Reglement(recu.Mode, recu.Reference)),
        ],
        recu.Montant,
        Solde: null,
        logo);

    /// <summary>« 20 000 FCFA », sans coupure de ligne au milieu du montant.</summary>
    public static string Fcfa(decimal montant) =>
        montant.ToString("N0", Francais).Replace('\u202f', '\u00a0') + "\u00a0FCFA";

    /// <summary>« 20 mars 2027 ».</summary>
    public static string DateLongue(DateOnly date) => date.ToString("d MMMM yyyy", Francais);

    private static EnTeteRecu EnTeteDe(CentreDto? centre, string site) => centre is null
        ? new EnTeteRecu("Shwo", site, null, null, null, null)
        : new EnTeteRecu(
            centre.Nom,
            site,
            centre.Adresse,
            Joindre(centre.Telephone is null ? null : Telephone(centre.Telephone), centre.Email),
            Joindre(
                centre.NumeroAgrement is null ? null : $"Agrément n° {centre.NumeroAgrement}",
                centre.NumeroContribuable is null ? null : $"Contribuable n° {centre.NumeroContribuable}"),
            centre.MentionsRecu);

    private static string? Joindre(params string?[] morceaux)
    {
        string texte = string.Join(Separateur, morceaux.Where(m => !string.IsNullOrEmpty(m)));
        return texte.Length == 0 ? null : texte;
    }

    private static string Reglement(ModePaiement mode, string? reference)
    {
        string libelle = mode switch
        {
            ModePaiement.Especes => "Espèces",
            ModePaiement.OrangeMoney => "Orange Money",
            ModePaiement.MtnMobileMoney => "MTN MoMo",
            ModePaiement.VirementBancaire => "Virement bancaire",
            _ => mode.ToString(),
        };
        return reference is null ? libelle : $"{libelle}, référence {reference}";
    }

    /// <summary>« d'anglais », « de français ».</summary>
    private static string De(string langue)
    {
        string nom = langue.ToLower(Francais);
        return Voyelles.Contains(nom[0], StringComparison.Ordinal) ? $"d'{nom}" : $"de {nom}";
    }

    /// <summary>Un numéro camerounais s'écrit « 6 77 12 34 56 », comme dans l'application ; un autre garde son indicatif.</summary>
    private static string Telephone(string numero)
    {
        if (!numero.StartsWith(IndicatifCameroun, StringComparison.Ordinal) || numero.Length != IndicatifCameroun.Length + 9)
        {
            return numero;
        }

        string n = numero[IndicatifCameroun.Length..];
        return $"{n[0]} {n[1..3]} {n[3..5]} {n[5..7]} {n[7..9]}";
    }
}

/// <summary>Dessine un reçu. Le moteur PDF vit dans l'Infrastructure : l'Application ne le connaît pas.</summary>
public interface IGenerateurRecu
{
    byte[] Pdf(RecuImprimable recu, StyleRecu style);

    /// <summary>La même feuille en PNG, pour l'écran.</summary>
    byte[] Image(RecuImprimable recu, StyleRecu style);
}
