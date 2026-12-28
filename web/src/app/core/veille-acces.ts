import { HttpBackend, HttpClient, HttpContext, HttpErrorResponse } from '@angular/common/http';
import { DestroyRef, Injectable, computed, effect, inject, signal, untracked } from '@angular/core';
import { Subject, firstValueFrom, takeUntil } from 'rxjs';
import { URL_API } from './api/configuration';
import { ATTENDRE_LE_RETOUR } from './connexion';
import { Session } from './session';

/** L'API garde l'appel 25 secondes au plus ; bien au-delà, c'est qu'il est perdu. */
const DELAI_ATTENTE_MS = 45_000;
/** Après un échec (coupure, serveur qui redémarre), on laisse passer un peu de temps. */
export const PAUSE_APRES_ECHEC_MS = 5_000;

/**
 * Apprend le blocage ou le déblocage du centre au moment où il arrive, sans attendre un clic. Un appel reste ouvert
 * vers l'API, qui y répond dès que l'accès a pu changer ; on vérifie alors si le centre a toujours accès.
 *
 * Un onglet caché n'attend rien : il vérifie en redevenant visible. L'API et la base peuvent ainsi se mettre en veille.
 */
@Injectable({ providedIn: 'root' })
export class VeilleAcces {
  private readonly session = inject(Session);
  private readonly api = inject(HttpClient);
  // Sans les intercepteurs : cet appel dure par nature, il ne doit pas annoncer un serveur lent.
  private readonly direct = new HttpClient(inject(HttpBackend));
  private readonly url = `${inject(URL_API)}/acces`;

  private readonly visible = signal(document.visibilityState !== 'hidden');
  /** Le jeton à surveiller. L'administrateur de la plateforme n'est jamais bloqué. */
  private readonly jeton = computed(() =>
    this.visible() && !this.session.utilisateur()?.estAdministrateurPlateforme ? this.session.jeton() : null,
  );

  constructor() {
    const noter = () => this.visible.set(document.visibilityState !== 'hidden');
    document.addEventListener('visibilitychange', noter);
    inject(DestroyRef).onDestroy(() => document.removeEventListener('visibilitychange', noter));

    effect((nettoyer) => {
      const jeton = this.jeton();
      if (jeton) {
        const arret = new Subject<void>();
        nettoyer(() => arret.next());
        untracked(() => void this.surveiller(jeton, arret));
      }
    });
  }

  private async surveiller(jeton: string, arret: Subject<void>): Promise<void> {
    let arretee = false;
    arret.subscribe(() => (arretee = true));
    let connue = '';
    while (!arretee) {
      try {
        const { version } = await firstValueFrom(
          this.direct
            .get<{ version: string }>(`${this.url}/changements`, {
              params: { connue }, headers: { Authorization: `Bearer ${jeton}` }, timeout: DELAI_ATTENTE_MS,
            })
            .pipe(takeUntil(arret)),
        );
        if (version !== connue) {
          await this.verifier(arret);
          connue = version;
        }
      } catch {
        if (!arretee) {
          await new Promise((suite) => setTimeout(suite, PAUSE_APRES_ECHEC_MS));
        }
      }
    }
  }

  /** Un refus passe par l'intercepteur, comme pour n'importe quel appel : c'est lui qui affiche le blocage. */
  private async verifier(arret: Subject<void>): Promise<void> {
    try {
      await firstValueFrom(
        this.api.get(this.url, { context: new HttpContext().set(ATTENDRE_LE_RETOUR, false) }).pipe(takeUntil(arret)),
        { defaultValue: null },
      );
    } catch (erreur) {
      if (erreur instanceof HttpErrorResponse && erreur.status === 402) {
        return;
      }
      throw erreur;
    }
  }
}
