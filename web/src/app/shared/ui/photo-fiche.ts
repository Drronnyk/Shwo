import {
  ChangeDetectionStrategy, Component, DestroyRef, ElementRef, afterNextRender, computed, inject, input, resource, signal,
} from '@angular/core';
import { SujetPhoto } from '../../core/api/photos-api';
import { PhotosFiches } from '../../core/photos-fiches';

/**
 * La photo d'une fiche ou, tant qu'elle n'en a pas, ce qu'on met entre les balises :
 *   <shwo-photo-fiche sujet="apprenants" [id]="a.id" [version]="a.photoModifieeLe" taille="2rem">
 *     <shwo-avatar [nom]="a.nom" [prenom]="a.prenom" taille="2rem" />
 *   </shwo-photo-fiche>
 * Un visage est rond, le logo d'un examen tient en entier dans un carré blanc, la couverture d'un document est en hauteur.
 * Elle n'est demandée au serveur qu'à l'approche de l'écran : une longue liste ne charge pas toutes ses photos d'un coup.
 * Décorative : le nom de la fiche est toujours écrit à côté.
 */
@Component({
  selector: 'shwo-photo-fiche',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[style.--taille-photo]': 'taille()' },
  template: `
    @if (adresse.value(); as url) {
      <img class="photo photo--{{ sujet() }}" [src]="url" alt="" />
    } @else {
      <ng-content />
    }
  `,
  styles: `
    /* La même largeur avec ou sans photo : dans une liste, les noms restent alignés. */
    :host { display: inline-grid; place-items: center; flex: none; min-width: var(--taille-photo); }
    .photo {
      display: block;
      width: var(--taille-photo);
      height: var(--taille-photo);
      border-radius: var(--bulle);
      object-fit: cover;
      box-shadow: 0 0 0 1px var(--trait);
    }
    .photo--examens { padding: 2px; border-radius: 6px; background: #fff; object-fit: contain; }
    .photo--documents { width: calc(var(--taille-photo) * 0.75); border-radius: 4px; }
  `,
})
export class PhotoFiche {
  private readonly photos = inject(PhotosFiches);

  readonly sujet = input.required<SujetPhoto>();
  readonly id = input.required<string>();
  /** La date de la photo (photoModifieeLe). Vide : pas de photo, rien n'est demandé au serveur. */
  readonly version = input<string | null>();
  readonly taille = input('2.5rem');

  /** Devient vrai quand la ligne arrive à l'écran, ou s'en approche. */
  private readonly approchee = signal(typeof IntersectionObserver === 'undefined');

  private readonly demande = computed(() => {
    const version = this.version();
    return version && this.approchee() ? { sujet: this.sujet(), id: this.id(), version } : undefined;
  });
  protected readonly adresse = resource({
    params: () => this.demande(),
    loader: ({ params }) => this.photos.adresse(params.sujet, params.id, params.version),
  });

  constructor() {
    if (this.approchee()) {
      return; // Pas d'observateur (tests, très vieux navigateur) : on charge tout de suite.
    }
    const element: HTMLElement = inject(ElementRef).nativeElement;
    const destruction = inject(DestroyRef);
    afterNextRender(() => {
      const observateur = new IntersectionObserver(
        (entrees) => {
          if (entrees.some((e) => e.isIntersecting)) {
            this.approchee.set(true);
            observateur.disconnect();
          }
        },
        { rootMargin: '200px' },
      );
      observateur.observe(element);
      destruction.onDestroy(() => observateur.disconnect());
    });
  }
}
