using Shwo.Application.Abstractions;
using Shwo.Application.Common;

namespace Shwo.Application.Securite;

/// <summary>Le prénom et le nom que l'on saisit pour soi : à l'invitation, puis dans « Mon compte ».</summary>
public static class SaisieNom
{
    /// <summary>La taille des colonnes du compte, pour le prénom comme pour le nom.</summary>
    public const int LongueurMax = 80;

    /// <summary>« Awa   Marie » devient « Awa Marie » : ce nom s'affiche tel quel dans l'application.</summary>
    public static NomPersonne Nettoyer(string? prenom, string? nom) => new(SansEspacesEnTrop(prenom), SansEspacesEnTrop(nom));

    public static Erreur? Verifier(NomPersonne nom) => Verifier(nom.Prenom, "prénom") ?? Verifier(nom.Nom, "nom");

    private static string SansEspacesEnTrop(string? texte) =>
        string.Join(' ', (texte ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static Erreur? Verifier(string valeur, string champ) => valeur.Length switch
    {
        0 => Erreur.Invalide($"Saisissez votre {champ}."),
        > LongueurMax => Erreur.Invalide($"Votre {champ} ne peut pas dépasser {LongueurMax} caractères."),
        _ => null,
    };
}

public sealed record ChangerMonNomCommande(Guid UtilisateurId, string? Prenom, string? Nom);

/// <summary>
/// Chacun corrige son propre prénom et son propre nom. La fiche du personnel suit : il n'y a qu'un nom par personne.
/// Le nom est écrit dans le jeton : la réponse en contient un nouveau, à utiliser à la place de l'ancien.
/// </summary>
public sealed class ChangerMonNom(IServiceIdentite identite, IGenerateurJeton generateur)
{
    public async Task<Resultat<Jeton>> ExecuterAsync(ChangerMonNomCommande commande, CancellationToken ct = default)
    {
        NomPersonne nom = SaisieNom.Nettoyer(commande.Prenom, commande.Nom);
        if (SaisieNom.Verifier(nom) is Erreur erreur)
        {
            return erreur;
        }

        Resultat<IdentiteVerifiee> resultat = await identite.ChangerNomAsync(commande.UtilisateurId, nom, ct);
        return resultat.EstSucces ? Resultat<Jeton>.Succes(generateur.Generer(resultat.Valeur!)) : resultat.Erreur!;
    }
}
