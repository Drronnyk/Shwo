import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { CanActivateFn, CanMatchFn, Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { URL_API } from './api/configuration';
import { lireProbleme } from './api/problemes';
import { Role } from './modeles';
import { Referentiel } from './referentiel';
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
      // Un refus à la connexion (mot de passe ou Google) s'affiche sur la page : rien à déconnecter.
      const connexion = requete.url.endsWith('/auth/connexion') || requete.url.endsWith('/auth/google');
      if (erreur instanceof HttpErrorResponse && erreur.status === 401 && !connexion) {
        session.deconnecter();
      }
      // 402 : l'abonnement du centre est terminé. Le cadenas s'affiche par-dessus toute l'application.
      if (erreur instanceof HttpErrorResponse && erreur.status === 402 && versApi) {
        session.signalerAbonnementTermine(lireProbleme(erreur).detail ?? 'L’abonnement de votre centre à Shwo est terminé.');
      }
      return throwError(() => erreur);
    }),
  );
};

/** Empêche d'ouvrir une page de l'application sans être connecté. Verrouillé : on redemande le mot de passe. */
export const exigeConnexion: CanActivateFn = (_, etat) => {
  const session = inject(Session);
  if (session.estConnecte()) {
    return true;
  }
  const ecran = session.estVerrouillee() ? '/verrouillage' : '/connexion';
  return inject(Router).createUrlTree([ecran], { queryParams: { retour: etat.url } });
};

/** Ni connecté, ni verrouillé : quelqu'un qui découvre Shwo, à qui « / » montre la page d'accueil publique. */
export const estVisiteur: CanMatchFn = () => {
  const session = inject(Session);
  return !session.estConnecte() && !session.estVerrouillee();
};

/** L'écran de connexion n'a pas de sens si l'on est déjà connecté, ni quand la session attend son mot de passe. */
export const exigeDeconnexion: CanActivateFn = () => {
  const session = inject(Session);
  if (session.estConnecte()) {
    return inject(Router).createUrlTree(['/']);
  }
  return session.estVerrouillee() ? inject(Router).createUrlTree(['/verrouillage']) : true;
};

/** L'écran de verrouillage ne sert qu'à une session verrouillée. */
export const exigeVerrouillage: CanActivateFn = () => {
  const session = inject(Session);
  if (session.estVerrouillee()) {
    return true;
  }
  return inject(Router).createUrlTree([session.estConnecte() ? '/' : '/connexion']);
};

/**
 * Réserve une page à certains rôles. Les autres reviennent à l'accueil au lieu d'ouvrir une page
 * que l'API refuserait (403). Ce n'est qu'un confort : la vraie protection reste dans l'API.
 */
export const exigeRole =
  (...roles: Role[]): CanActivateFn =>
  () =>
    inject(Session).aLeRole(...roles) ? true : inject(Router).createUrlTree(['/']);

/**
 * Les pages qui montrent les données d'un site n'ont rien à montrer tant que le centre n'en a aucun : elles
 * chargeraient sans fin. On revient à l'accueil, qui guide vers la création du premier site.
 */
export const exigeUnSite: CanActivateFn = async () => {
  const referentiel = inject(Referentiel);
  const router = inject(Router);
  // Une lecture qui échoue ne prouve rien : la page s'ouvre et affiche elle-même son erreur.
  await referentiel.charger().catch(() => undefined);
  return referentiel.sansSite() ? router.createUrlTree(['/']) : true;
};

/** L'espace de l'administrateur de la plateforme. L'API refuse de toute façon (403) à qui ne l'est pas. */
export const exigeAdministrateurPlateforme: CanActivateFn = () =>
  inject(Session).utilisateur()?.estAdministrateurPlateforme === true ? true : inject(Router).createUrlTree(['/']);
