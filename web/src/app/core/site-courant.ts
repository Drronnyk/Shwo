import { Injectable, computed, effect, inject, signal } from '@angular/core';
import { Referentiel } from './referentiel';
import { Session } from './session';

const CLE_STOCKAGE = 'shwo.site';

/**
 * Le site sur lequel on travaille, affiché en haut de chaque page.
 * - La secrétaire et l'enseignant sont rattachés à un site : il ne change pas.
 * - Le directeur travaille toujours sur un site précis : le premier par défaut, puis celui qu'il choisit
 *   d'un clic. Il n'y a pas de vue « tous les sites » : chaque site se gère à part.
 */
@Injectable({ providedIn: 'root' })
export class SiteCourant {
  private readonly session = inject(Session);
  private readonly referentiel = inject(Referentiel);
  private readonly choix = signal<string | null>(sessionStorage.getItem(CLE_STOCKAGE));

  /** Seul le directeur, rattaché à aucun site, peut changer. */
  readonly peutChanger = computed(() => this.session.utilisateur()?.siteId === null);

  /** Null seulement tant que la liste des sites n'est pas chargée (ou hors connexion). */
  readonly id = computed(() => {
    const utilisateur = this.session.utilisateur();
    if (!utilisateur) {
      return null;
    }
    if (utilisateur.siteId) {
      return utilisateur.siteId;
    }
    const sites = this.referentiel.sites();
    const choix = this.choix();
    // Un site choisi puis supprimé, ou venu d'une autre base : on retombe sur le premier.
    if (choix && (sites.length === 0 || sites.some((s) => s.id === choix))) {
      return choix;
    }
    return sites[0]?.id ?? null;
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
