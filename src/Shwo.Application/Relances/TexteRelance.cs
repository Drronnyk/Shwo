using System.Globalization;
using Shwo.Domain.Centres;
using Shwo.Domain.Inscriptions;

namespace Shwo.Application.Relances;

/// <summary>
/// Le texte d'une relance : celui du centre ou, à défaut, celui de Shwo. Les mots entre accolades y sont remplacés
/// par les informations du dossier. Un mot inconnu reste tel quel : la personne qui envoie le voit et le corrige.
/// </summary>
public static class TexteRelance
{
    public const string ParDefaut = """
        Bonjour {prénom},

        Sauf erreur de notre part, il reste {montant} à régler pour votre cours : {motif}.
        Merci de passer au centre ou de nous contacter pour régulariser.

        Si vous avez déjà payé, ne tenez pas compte de ce message.

        {centre}
        """;

    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR");

    public static string Du(Centre centre) => centre.MessageRelance ?? ParDefaut.ReplaceLineEndings("\n");

    public static string Remplir(string modele, string prenom, decimal montant, string motif, string centre)
    {
        Dictionary<string, string> valeurs = new()
        {
            ["{prénom}"] = prenom,
            ["{prenom}"] = prenom,
            ["{montant}"] = Montant(montant),
            ["{motif}"] = motif,
            ["{centre}"] = centre,
        };

        // Un seul passage : une valeur qui contiendrait elle-même un mot entre accolades n'est pas remplacée à son tour.
        return System.Text.RegularExpressions.Regex.Replace(
            modele, @"\{\p{L}+\}", m => valeurs.GetValueOrDefault(m.Value.ToLowerInvariant(), m.Value));
    }

    /// <summary>Ce qu'on réclame, en mots : « frais d'inscription », « solde du niveau », ou les deux.</summary>
    public static string Motif(IEnumerable<TypeEcheance> types) =>
        string.Join(" et ", types.Distinct().Select(t => t switch
        {
            TypeEcheance.FraisInscription => "frais d'inscription",
            TypeEcheance.PrixNiveau => "solde du niveau",
            _ => "mensualités",
        }));

    /// <summary>« 50 000 FCFA », avec des espaces simples : les espaces fines s'affichent mal dans certaines messageries.</summary>
    private static string Montant(decimal montant) =>
        montant.ToString("#,0.##", Francais).Replace('\u202f', ' ').Replace('\u00a0', ' ') + " FCFA";
}
