import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { FicheOuverte, TypeFiche } from './fiche-ouverte';
import { Role } from './modeles';
import { Session } from './session';

/**
 * Pour les anciennes adresses d'une fiche (/apprenants/:id, …/modifier, …/nouveau) : la fiche n'a plus de page à elle.
 * On affiche la liste, et la fiche s'ouvre par-dessus. Ainsi un lien vers un apprenant (depuis un dossier
 * d'inscription, après un enregistrement…) continue de fonctionner.
 * Le rôle est vérifié ici, avant d'ouvrir : les gardes d'une même route s'exécutent toutes, même si l'une refuse.
 */
export function ouvrirFiche(
  type: TypeFiche,
  liste: string,
  { edition = false, roles = [] as Role[] } = {},
): CanActivateFn {
  return (route) => {
    const router = inject(Router);
    if (roles.length > 0 && !inject(Session).aLeRole(...roles)) {
      return router.createUrlTree(['/']);
    }
    const id = route.paramMap.get('id');
    if (id) {
      inject(FicheOuverte).ouvrir(type, id, { edition });
    } else {
      // /apprenants/nouveau, /personnel/nouveau : le formulaire vide, en panneau lui aussi.
      inject(FicheOuverte).creer(type);
    }
    return router.createUrlTree([liste]);
  };
}
