using Shwo.Domain.Common;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Plateforme;

/// <summary>Ce que comprend un forfait. Null : sans limite. Zéro e-mail ou zéro SMS : non compris.</summary>
public sealed record LimitesForfait(int? Etudiants, int? Comptes, int? Emplacements, int? EmailsParMois, int? SmsParMois);

/// <param name="PourQui">À quel centre il s'adresse, en une phrase.</param>
/// <param name="PrixMensuel">Null : pas encore fixé, la page affiche « Prix sur demande ».</param>
/// <param name="PrixImport">L'import des données du centre, payé une seule fois. Zéro : offert. Null : sur demande.</param>
/// <param name="Support">Le niveau d'accompagnement, en quelques mots.</param>
public sealed record ReglagesForfait(
    string Nom, string PourQui, Montant? PrixMensuel, Montant? PrixImport, LimitesForfait Limites, string Support);

/// <summary>Un abonnement à Shwo proposé aux centres de langues, réglé par l'administrateur de la plateforme.</summary>
/// <remarks>
/// Il n'appartient à aucun centre. À ne pas confondre avec <see cref="Referentiel.Tarif"/>, le prix d'un niveau de langue
/// que paie un apprenant à son centre.
/// </remarks>
public sealed class Forfait : Entite
{
    public const int LongueurMaxNom = 40;
    public const int LongueurMaxPourQui = 120;
    public const int LongueurMaxSupport = 80;

    /// <summary>Au-delà, c'est sûrement un zéro de trop.</summary>
    public const decimal PrixMax = 100_000_000m;

    public string Nom { get; private set; } = string.Empty;

    public string PourQui { get; private set; } = string.Empty;

    public Montant? PrixMensuel { get; private set; }

    public Montant? PrixImport { get; private set; }

    public LimitesForfait Limites { get; private set; } = null!;

    public string Support { get; private set; } = string.Empty;

    /// <summary>Sa place sur la page, du plus petit au plus grand.</summary>
    public int Ordre { get; private set; }

    /// <summary>Le forfait conseillé, présenté en couleur.</summary>
    public bool MisEnAvant { get; private set; }

    /// <summary>Faux : seul l'administrateur le voit, le temps de le préparer.</summary>
    public bool Publie { get; private set; }

    private Forfait()
    {
    }

    public static Forfait Creer(ReglagesForfait reglages, int ordre)
    {
        Forfait forfait = new() { Ordre = ordre };
        forfait.Modifier(reglages);
        return forfait;
    }

    /// <summary>Tout est vérifié avant d'être appliqué : une erreur ne laisse pas le forfait à moitié modifié.</summary>
    public void Modifier(ReglagesForfait reglages)
    {
        ArgumentNullException.ThrowIfNull(reglages);

        string nom = Garde.TexteObligatoire(reglages.Nom, "Le nom du forfait", LongueurMaxNom, nameof(reglages));
        string pourQui = Garde.TexteObligatoire(reglages.PourQui, "La phrase de présentation", LongueurMaxPourQui, nameof(reglages));
        string support = Garde.TexteObligatoire(reglages.Support, "Le support", LongueurMaxSupport, nameof(reglages));
        VerifierPrix(reglages.PrixMensuel);
        VerifierPrix(reglages.PrixImport);
        VerifierLimites(reglages.Limites);

        Nom = nom;
        PourQui = pourQui;
        Support = support;
        PrixMensuel = reglages.PrixMensuel;
        PrixImport = reglages.PrixImport;
        Limites = reglages.Limites;
    }

    public void Placer(int ordre) => Ordre = ordre;

    public void MettreEnAvant(bool misEnAvant) => MisEnAvant = misEnAvant;

    public void Publier(bool publie) => Publie = publie;

    private static void VerifierPrix(Montant? prix)
    {
        if (prix?.Valeur > PrixMax)
        {
            throw new ArgumentException("Ce prix est trop élevé : vérifiez le nombre de zéros.", nameof(prix));
        }
    }

    private static void VerifierLimites(LimitesForfait? limites)
    {
        if (limites is null)
        {
            throw new ArgumentException("Les limites du forfait sont obligatoires.", nameof(limites));
        }

        AuMoins(1, limites.Etudiants, "d'étudiants");
        AuMoins(1, limites.Comptes, "de comptes utilisateurs");
        AuMoins(1, limites.Emplacements, "d'emplacements");
        AuMoins(0, limites.EmailsParMois, "d'e-mails par mois");
        AuMoins(0, limites.SmsParMois, "de SMS par mois");
    }

    private static void AuMoins(int minimum, int? limite, string quoi)
    {
        if (limite < minimum)
        {
            throw new ArgumentException($"Le nombre {quoi} doit être d'au moins {minimum}.", nameof(limite));
        }
    }
}
