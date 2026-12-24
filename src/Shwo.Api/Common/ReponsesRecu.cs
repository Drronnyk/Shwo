using Microsoft.AspNetCore.Mvc;
using Shwo.Application.Common;
using Shwo.Application.Recus;

namespace Shwo.Api.Common;

internal static class ReponsesRecu
{
    /// <summary>Le fichier avec son nom de téléchargement (« REC-000042.pdf »), ou l'erreur.</summary>
    public static ActionResult VersFichier(this ControllerBase controleur, Resultat<FichierRecu> resultat) =>
        resultat.EstSucces
            ? controleur.File(resultat.Valeur!.Contenu, resultat.Valeur.TypeMime, resultat.Valeur.Nom)
            : controleur.VersProbleme(resultat.Erreur!);
}
