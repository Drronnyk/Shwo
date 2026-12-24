using Shwo.Domain.Common;

namespace Shwo.Domain.Plateforme;

/// <param name="ConsignesPaiement">Comment payer : numéro Orange Money, compte bancaire…</param>
public sealed record CoordonneesEmetteur(
    string Nom, string? Adresse, string? Telephone, string? Email, string? NumeroContribuable, decimal? TauxTva, string? ConsignesPaiement);

/// <summary>
/// Celui qui facture les abonnements : ce qui s'imprime en tête des factures. Une seule fiche pour toute la plateforme,
/// réglée par l'administrateur. Un champ vide ne s'imprime pas.
/// </summary>
public sealed class EmetteurFactures : Entite
{
    public const int LongueurMaxNom = 100;
    public const int LongueurMaxTexte = 200;
    public const int LongueurMaxConsignes = 500;

    public string Nom { get; private set; } = "Shwo";

    public string? Adresse { get; private set; }

    public string? Telephone { get; private set; }

    public string? Email { get; private set; }

    public string? NumeroContribuable { get; private set; }

    /// <summary>En pour cent, comprise dans les prix. Null : aucune ligne de TVA.</summary>
    public decimal? TauxTva { get; private set; }

    public string? ConsignesPaiement { get; private set; }

    public void Modifier(CoordonneesEmetteur c)
    {
        ArgumentNullException.ThrowIfNull(c);
        ValiderTaux(c.TauxTva);
        string nom = Garde.TexteObligatoire(c.Nom, "Le nom", LongueurMaxNom, nameof(c));
        string? adresse = Facultatif(c.Adresse, "L'adresse", LongueurMaxTexte);
        string? telephone = Facultatif(c.Telephone, "Le téléphone", LongueurMaxTexte);
        string? email = Garde.EmailFacultatif(c.Email, LongueurMaxTexte, nameof(c));
        string? contribuable = Facultatif(c.NumeroContribuable, "Le numéro de contribuable", LongueurMaxTexte);
        string? consignes = Facultatif(c.ConsignesPaiement, "Les consignes de paiement", LongueurMaxConsignes);

        (Nom, Adresse, Telephone, Email) = (nom, adresse, telephone, email);
        (NumeroContribuable, TauxTva, ConsignesPaiement) = (contribuable, c.TauxTva, consignes);
    }

    internal static void ValiderTaux(decimal? taux)
    {
        if (taux is <= 0 or >= 100)
        {
            throw new ArgumentException("Le taux de TVA doit être compris entre 0 et 100, ou laissé vide.", nameof(taux));
        }
    }

    private static string? Facultatif(string? valeur, string libelle, int longueurMax) =>
        string.IsNullOrWhiteSpace(valeur) ? null : Garde.TexteObligatoire(valeur, libelle, longueurMax, nameof(valeur));
}
