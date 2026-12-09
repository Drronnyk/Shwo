import { Injectable, computed, effect, inject, signal } from '@angular/core';
import { Session } from './session';

const CLE_STOCKAGE = 'shwo.site';

/**
 * Le site sur lequel on travaille, affiché en haut de chaque page.
 * - La secrétaire et l'enseignant sont rattachés à un site : il ne change pas.
 * - Le directeur voit tous les sites par défaut, et peut se placer sur un seul d'un clic.
 *   Les écrans qui filtrent par site (les impayés…) partent de ce choix.
 */
@Injectable({ providedIn: 'root' })
export class SiteCourant {
  private readonly session = inject(Session);
  private readonly choix = signal<string | null>(sessionStorage.getItem(CLE_STOCKAGE));

  /** Seul le directeur, rattaché à aucun site, peut changer. */
  readonly peutChanger = computed(() => this.session.utilisateur()?.siteId === null);

  /** Null : tous les sites. */
  readonly id = computed(() => {
    const utilisateur = this.session.utilisateur();
    if (!utilisateur) {
      return null;
    }
    return utilisateur.siteId ?? this.choix();
  });

  constructor() {
    // À la déconnexion, le choix du directeur ne doit pas passer au compte suivant.
    effect(() => {
      if (!this.session.utilisateur()) {
        this.choisir(null);
      }
    });
  }

  choisir(siteId: string | null): void {
    if (siteId) {
      sessionStorage.setItem(CLE_STOCKAGE, siteId);
    } else {
      sessionStorage.removeItem(CLE_STOCKAGE);
    }
    this.choix.set(siteId);
  }
}
