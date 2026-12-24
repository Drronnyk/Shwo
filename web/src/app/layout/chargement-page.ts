import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { Router } from '@angular/router';
import { Chargement } from '../shared/ui/chargement';

/** Le même délai que l'écran de démarrage d'index.html, compté depuis l'ouverture de l'application. */
const DELAI = 300;

/**
 * Le logo qui tourne au centre de l'écran pendant qu'une page arrive : son code est chargé à la demande
 * (loadComponent), ce qui peut durer sur une connexion lente. Au premier affichage, il prend la suite du
 * logo d'index.html, au même endroit et à la même taille.
 */
@Component({
  selector: 'shwo-chargement-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Chargement],
  template: `
    @if (enNavigation()) {
      <shwo-chargement forme="page" libelle="Ouverture de la page…" [delai]="delai()" />
    }
  `,
})
export class ChargementPage {
  private readonly router = inject(Router);

  protected readonly enNavigation = computed(() => this.router.currentNavigation() !== null);
  protected readonly delai = computed(() => {
    const premiere = this.router.currentNavigation()?.previousNavigation === null;
    return premiere ? Math.max(0, DELAI - performance.now()) : DELAI;
  });
}
