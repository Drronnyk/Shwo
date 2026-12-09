import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, input, signal } from '@angular/core';

/** Une photo de fond, avec de quoi créditer son auteur (licence Unsplash : voir docs/photos.md). */
export interface PhotoFond {
  src: string;
  auteur: string;
  lien: string;
  /** Le point à garder visible quand la photo est recadrée, au format CSS object-position. */
  cadrage?: string;
}

/**
 * Des photos qui se relaient en fondu, derrière une scène (connexion, bienvenue) :
 *   <shwo-carrousel-fond [photos]="photos" />
 * - Légère : seule la photo affichée et la suivante sont chargées.
 * - Discrète : un voile de nuit violet garde le texte posé dessus lisible.
 * - Polie : immobile si le système demande de réduire les animations, en pause si l'onglet est caché.
 * - Robuste : une photo qui ne se charge pas est écartée ; sans photo, la scène reste telle quelle.
 * Décorative : cachée aux lecteurs d'écran, sauf le crédit de l'auteur.
 */
@Component({
  selector: 'shwo-carrousel-fond',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @for (photo of disponibles(); track photo.src; let i = $index) {
      @if (i <= courant() + 1) {
        <img
          class="carrousel__photo"
          [class.carrousel__photo--visible]="i === courant()"
          [src]="photo.src"
          [style.object-position]="photo.cadrage ?? 'center'"
          alt=""
          aria-hidden="true"
          decoding="async"
          [attr.fetchpriority]="i === 0 ? 'high' : 'low'"
          (error)="ecarter(photo)"
        />
      }
    }
    <div class="carrousel__voile" aria-hidden="true"></div>
    @if (affichee(); as photo) {
      <a class="carrousel__credit" [href]="photo.lien" target="_blank" rel="noopener">Photo : {{ photo.auteur }}, Unsplash</a>
    }
  `,
  styles: `
    :host { position: absolute; inset: 0; z-index: -1; overflow: hidden; }
    .carrousel__photo {
      position: absolute; inset: 0; width: 100%; height: 100%;
      object-fit: cover;
      filter: saturate(0.85) brightness(0.8); /* une photo très claire ne délave pas le voile */
      opacity: 0;
      transform: scale(1.04);
      transition: opacity 1400ms ease, transform 9000ms linear;
    }
    .carrousel__photo--visible { opacity: 1; transform: scale(1); }
    .carrousel__voile {
      position: absolute; inset: 0;
      background: var(--voile-carrousel,
        linear-gradient(100deg, rgb(27 20 39 / 0.94) 0%, rgb(27 20 39 / 0.84) 50%, rgb(40 27 72 / 0.62) 100%));
    }
    .carrousel__credit {
      position: absolute; right: var(--e4); bottom: var(--e3);
      font-size: 0.6875rem; color: rgb(255 255 255 / 0.6); text-decoration: none;
    }
    .carrousel__credit:hover { color: #ffffff; text-decoration: underline; }
    @media (prefers-reduced-motion: reduce) {
      .carrousel__photo { transition: none; transform: none; }
    }
  `,
})
export class CarrouselFond implements OnInit {
  readonly photos = input.required<PhotoFond[]>();
  /** Le temps d'affichage de chaque photo, en millisecondes. */
  readonly intervalle = input(7000);

  private readonly ecartees = signal<ReadonlySet<string>>(new Set());
  protected readonly disponibles = computed(() => this.photos().filter((p) => !this.ecartees().has(p.src)));
  private readonly position = signal(0);
  protected readonly courant = computed(() => {
    const nombre = this.disponibles().length;
    return nombre === 0 ? 0 : this.position() % nombre;
  });
  protected readonly affichee = computed(() => this.disponibles()[this.courant()] ?? null);

  private readonly destruction = inject(DestroyRef);

  // Dans ngOnInit et non le constructeur : l'intervalle passé en entrée n'est connu qu'à partir d'ici.
  ngOnInit(): void {
    if (matchMedia('(prefers-reduced-motion: reduce)').matches) {
      return;
    }
    const minuterie = setInterval(() => {
      if (!document.hidden && this.disponibles().length > 1) {
        this.position.update((p) => p + 1);
      }
    }, this.intervalle());
    this.destruction.onDestroy(() => clearInterval(minuterie));
  }

  protected ecarter(photo: PhotoFond): void {
    this.ecartees.update((s) => new Set(s).add(photo.src));
  }
}
