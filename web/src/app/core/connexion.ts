import {
  HttpBackend, HttpClient, HttpContextToken, HttpErrorResponse, HttpInterceptorFn, HttpRequest,
} from '@angular/common/http';
import { DestroyRef, Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, finalize, firstValueFrom, from, switchMap, tap, throwError } from 'rxjs';
import { URL_API } from './api/configuration';
import { estProbleme } from './api/problemes';
import { Notifications } from './notifications';

/** Au-delà, on dit que le serveur est lent : l'hébergement gratuit met environ une minute à se réveiller. */
export const DELAI_LENTEUR_MS = 8_000;
/** Au-delà, on n'attend plus. Assez long pour laisser le serveur se réveiller. */
export const DELAI_ABANDON_MS = 90_000;
/** Le temps entre deux essais pendant une coupure ; le dernier se répète. */
export const DELAIS_ESSAIS_MS = [1_000, 2_000, 4_000, 8_000, 15_000];

/**
 * - `lente` : une réponse tarde, rien n'est cassé ;
 * - `sans-internet` : le navigateur n'a plus de réseau ;
 * - `sans-serveur` : le réseau semble là, mais le serveur ne répond pas.
 */
export type EtatConnexion = 'normale' | 'lente' | 'sans-internet' | 'sans-serveur';

/** À mettre à `false` sur une lecture qui doit échouer tout de suite au lieu d'attendre le retour de la connexion. */
export const ATTENDRE_LE_RETOUR = new HttpContextToken<boolean>(() => true);

/**
 * Vrai si aucune réponse de l'API n'est arrivée : coupure, délai dépassé, ou relais qui répond à la place de l'API
 * (une page d'erreur au lieu d'un ProblemDetails). Pour un envoi, on ne sait donc pas s'il a été enregistré.
 */
export function estSansReponse(erreur: unknown): boolean {
  return (
    erreur instanceof HttpErrorResponse &&
    (erreur.status === 0 || ([500, 502, 503, 504].includes(erreur.status) && !estProbleme(erreur.error) && !(erreur.error instanceof Blob)))
  );
}

/** L'état de la connexion avec le serveur. Pendant une coupure, il réessaie seul jusqu'au retour. */
@Injectable({ providedIn: 'root' })
export class Connexion {
  // Directement sur le HttpBackend : les essais ne repassent pas par les intercepteurs.
  private readonly http = new HttpClient(inject(HttpBackend));
  private readonly sante = `${inject(URL_API)}/sante`;
  private readonly notifications = inject(Notifications);

  private readonly coupee = signal(false);
  private readonly enLigne = signal(navigator.onLine);
  private readonly attentesLongues = signal(0);

  private essais = 0;
  private minuterie: ReturnType<typeof setTimeout> | undefined;
  private enAttente: (() => void)[] = [];

  readonly etat = computed<EtatConnexion>(() => {
    if (this.coupee()) return this.enLigne() ? 'sans-serveur' : 'sans-internet';
    return this.attentesLongues() > 0 ? 'lente' : 'normale';
  });

  constructor() {
    const perdu = () => {
      this.enLigne.set(false);
      this.signalerCoupure();
    };
    const revenu = () => {
      this.enLigne.set(true);
      if (this.coupee()) this.programmerEssai(0);
    };
    window.addEventListener('offline', perdu);
    window.addEventListener('online', revenu);
    inject(DestroyRef).onDestroy(() => {
      window.removeEventListener('offline', perdu);
      window.removeEventListener('online', revenu);
      clearTimeout(this.minuterie);
    });
    if (!navigator.onLine) this.signalerCoupure();
  }

  signalerCoupure(): void {
    if (this.coupee()) return;
    this.coupee.set(true);
    this.essais = 0;
    this.programmerEssai(DELAIS_ESSAIS_MS[0]);
  }

  /** Attend la fin de la coupure ; aussitôt tenu s'il n'y en a pas. */
  retour(): Promise<void> {
    return this.coupee() ? new Promise((tenir) => this.enAttente.push(tenir)) : Promise.resolve();
  }

  /** Demande au serveur s'il est là. */
  async serveurRepond(): Promise<boolean> {
    try {
      await firstValueFrom(this.http.get(this.sante, { responseType: 'text', timeout: 10_000 }));
      return true;
    } catch {
      return false;
    }
  }

  /** Compte une réponse qui tarde. Rend la fonction à appeler quand elle est arrivée. */
  suivreAttente(): () => void {
    let comptee = false;
    const minuterie = setTimeout(() => {
      comptee = true;
      this.attentesLongues.update((n) => n + 1);
    }, DELAI_LENTEUR_MS);
    return () => {
      clearTimeout(minuterie);
      if (comptee) this.attentesLongues.update((n) => n - 1);
    };
  }

  private programmerEssai(delai: number): void {
    clearTimeout(this.minuterie);
    this.minuterie = setTimeout(() => void this.essayer(), delai);
  }

  private async essayer(): Promise<void> {
    const repond = await this.serveurRepond();
    if (!this.coupee()) return;
    if (!repond) {
      this.essais = Math.min(this.essais + 1, DELAIS_ESSAIS_MS.length - 1);
      this.programmerEssai(DELAIS_ESSAIS_MS[this.essais]);
      return;
    }
    clearTimeout(this.minuterie);
    this.coupee.set(false);
    this.notifications.afficher('Connexion rétablie.');
    this.enAttente.splice(0).forEach((tenir) => tenir());
  }
}

/**
 * Surveille chaque appel de l'API. Une lecture (GET) interrompue attend le retour de la connexion puis repart une fois :
 * la page se remplit seule. Un envoi n'est jamais rejoué ici, il a pu être enregistré avant la coupure.
 */
export const intercepteurConnexion: HttpInterceptorFn = (requete, suivant) => {
  if (!requete.url.startsWith(`${inject(URL_API)}/`)) return suivant(requete);
  const connexion = inject(Connexion);

  const envoyer = () => {
    const arrivee = connexion.suivreAttente();
    return suivant(avecDelai(requete)).pipe(
      tap({
        error: (erreur: unknown) => {
          if (estSansReponse(erreur)) connexion.signalerCoupure();
        },
      }),
      finalize(arrivee),
    );
  };

  return envoyer().pipe(
    catchError((erreur: unknown) =>
      requete.method === 'GET' && requete.context.get(ATTENDRE_LE_RETOUR) && estSansReponse(erreur)
        ? from(connexion.retour()).pipe(switchMap(envoyer))
        : throwError(() => erreur),
    ),
  );
};

/** Une photo peut mettre longtemps à partir sur un réseau lent : seuls les fichiers n'ont pas de limite. */
function avecDelai(requete: HttpRequest<unknown>): HttpRequest<unknown> {
  return requete.body instanceof FormData || requete.timeout !== undefined ? requete : requete.clone({ timeout: DELAI_ABANDON_MS });
}

/**
 * Le code d'une page se télécharge à la première visite. S'il n'arrive pas, le clic resterait sans effet : on dit pourquoi.
 * Au tout premier affichage l'écran serait vide, alors la page s'ouvre seule au retour de la connexion.
 */
export async function pageNonChargee(adresse: string): Promise<void> {
  const connexion = inject(Connexion);
  const router = inject(Router);
  const notifications = inject(Notifications);

  if (await connexion.serveurRepond()) {
    notifications.afficher('La page n’a pas pu s’ouvrir. Actualisez Shwo, puis réessayez.', 'erreur');
    return;
  }
  connexion.signalerCoupure();
  if (router.lastSuccessfulNavigation() === null) {
    await connexion.retour();
    await router.navigateByUrl(adresse);
  }
}
