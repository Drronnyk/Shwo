import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { URL_API } from './api/configuration';
import { Role } from './modeles';
import { Session } from './session';

/**
 * Ajoute le jeton à chaque appel de l'API. Si l'API répond 401 (jeton expiré ou refusé),
 * on renvoie vers l'écran de connexion au lieu de laisser l'écran en erreur.
 */
export const intercepteurJeton: HttpInterceptorFn = (requete, suivant) => {
  const session = inject(Session);
  const jeton = session.jeton();
  // Le jeton ne part que vers notre API, jamais vers un site tiers (cartes, paiement…).
  const versApi = requete.url.startsWith(`${inject(URL_API)}/`);
  const avecJeton =
    jeton && versApi && !requete.headers.has('Authorization')
      ? requete.clone({ setHeaders: { Authorization: `Bearer ${jeton}` } })
      : requete;

  return suivant(avecJeton).pipe(
    catchError((erreur: unknown) => {
      if (erreur instanceof HttpErrorResponse && erreur.status === 401 && !requete.url.endsWith('/auth/connexion')) {
        session.deconnecter();
      }
      return throwError(() => erreur);
    }),
  );
};

/** Empêche d'ouvrir une page de l'application sans être connecté. */
export const exigeConnexion: CanActivateFn = (_, etat) => {
  const session = inject(Session);
  return session.estConnecte()
    ? true
    : inject(Router).createUrlTree(['/connexion'], { queryParams: { retour: etat.url } });
};

/** L'écran de connexion n'a pas de sens si l'on est déjà connecté. */
export const exigeDeconnexion: CanActivateFn = () =>
  inject(Session).estConnecte() ? inject(Router).createUrlTree(['/']) : true;

/**
 * Réserve une page à certains rôles. Les autres reviennent à l'accueil au lieu d'ouvrir une page
 * que l'API refuserait (403). Ce n'est qu'un confort : la vraie protection reste dans l'API.
 */
export const exigeRole =
  (...roles: Role[]): CanActivateFn =>
  () =>
    inject(Session).aLeRole(...roles) ? true : inject(Router).createUrlTree(['/']);
