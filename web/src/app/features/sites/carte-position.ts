import {
  ChangeDetectionStrategy, Component, DestroyRef, ElementRef, afterNextRender, effect, inject, input, output, signal, viewChild,
} from '@angular/core';
import { SitesApi } from '../../core/api/sites-api';
import { GoogleCartes } from '../../core/google-cartes';
import { PositionSite } from '../../core/modeles';
import { Theme } from '../../core/theme';
import { FondDeCarte, OptionsFond } from './fond-de-carte';
import { ouvrirGoogleMaps } from './fond-google';
import { ouvrirOpenStreetMap } from './fond-openstreetmap';
import { VueCarte, versPosition } from './localisation';

/**
 * Une carte où l'on place un repère : un clic le pose, on le glisse pour l'ajuster.
 *   <shwo-carte-position [position]="brouillon()" [depart]="vue" (choisir)="brouillon.set($event)" />
 * La carte ne garde rien : elle montre la position reçue et propose la nouvelle.
 * C'est Google Maps si une clé est configurée, sinon OpenStreetMap, qui prend aussi le relais quand Google ne répond pas.
 */
@Component({
  selector: 'shwo-carte-position',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div #cadre class="carte-position" role="application" aria-label="Carte : cliquez pour placer le site"></div>
    @if (enPanne()) {
      <p class="carte-position__panne" role="status">Le fond de carte ne se charge pas : vérifiez la connexion.</p>
    } @else if (secours()) {
      <p class="carte-position__secours" role="status">Google Maps ne répond pas ou refuse la clé : voici OpenStreetMap à la place.</p>
    }
  `,
  styles: `
    /* isolation : les couches de Leaflet (z-index jusqu'à 1000) restent sous les alertes de la fiche. */
    :host { position: relative; display: block; isolation: isolate; }
    .carte-position {
      height: clamp(16rem, 45dvh, 26rem);
      border: var(--filet) solid var(--trait);
      border-radius: var(--rayon-panneau);
      background: var(--lavande);
      font: inherit;
      cursor: crosshair;
      overflow: hidden;
    }
    .carte-position:focus-visible { outline: none; box-shadow: var(--focus); }
    .carte-position__panne {
      position: absolute;
      inset: var(--e3) var(--e3) auto auto;
      z-index: 1000;
      max-width: calc(100% - 5rem);
      padding: var(--e2) var(--e3);
      border-radius: var(--rayon-controle);
      background: var(--ocre-fond);
      color: var(--ocre);
      font-size: var(--taille-s);
    }
    .carte-position__secours { margin-top: var(--e2); font-size: var(--taille-s); color: var(--texte-doux); }
    :host-context([data-theme='sombre']) ::ng-deep .leaflet-tile-pane { filter: brightness(0.75) saturate(0.8); }
  `,
})
export class CartePosition {
  readonly position = input.required<PositionSite | null>();
  /** Ce que la carte montre tant que rien n'est placé. En changer déplace la carte, sans en ouvrir une neuve. */
  readonly depart = input.required<VueCarte>();
  readonly choisir = output<PositionSite>();

  protected readonly enPanne = signal(false);
  /** Une clé Google est configurée, mais Google Maps n'a pas pu s'afficher. */
  protected readonly secours = signal(false);
  private readonly api = inject(SitesApi);
  private readonly google = inject(GoogleCartes);
  private readonly theme = inject(Theme);
  private readonly cadre = viewChild.required<ElementRef<HTMLElement>>('cadre');
  private readonly fond = signal<FondDeCarte | null>(null);
  /** Google Maps est à l'écran : s'il refuse la clé après coup, il faut le remplacer. */
  private surGoogle = false;
  /** Le dernier point choisi sur la carte : il est déjà sous les yeux, on ne recentre pas dessus. */
  private choisiIci: PositionSite | null = null;
  private detruite = false;

  constructor() {
    afterNextRender(() => void this.ouvrir());
    effect(() => {
      const position = this.position();
      const choisiIci = this.choisiIci?.latitude === position?.latitude && this.choisiIci?.longitude === position?.longitude;
      this.fond()?.montrer(position, !choisiIci);
    });
    effect(() => {
      const depart = this.depart();
      if (!this.position()) {
        this.fond()?.aller(depart);
      }
    });
    effect(() => {
      if (this.google.refusee() && this.surGoogle) {
        void this.ouvrirSecours();
      }
    });
    inject(DestroyRef).onDestroy(() => {
      this.detruite = true;
      this.fond()?.detruire();
    });
  }

  private async ouvrir(): Promise<void> {
    // Sans réponse de l'API, on fait comme sans clé : une carte vaut mieux que pas de carte.
    const { cleGoogle } = await this.api.configurationCarte().catch(() => ({ cleGoogle: null }));
    if (!cleGoogle) {
      await this.ouvrirOpenStreetMap();
      return;
    }

    try {
      const maps = await this.google.charger(cleGoogle);
      if (!this.google.refusee()) {
        this.surGoogle = true;
        await this.installer((options) => ouvrirGoogleMaps(maps, options, this.theme.mode() === 'sombre'));
        return;
      }
    } catch {
      // Hors ligne, ou Google bloqué par une extension du navigateur : OpenStreetMap prend le relais.
    }
    await this.ouvrirSecours();
  }

  private async ouvrirSecours(): Promise<void> {
    this.surGoogle = false;
    this.secours.set(true);
    await this.ouvrirOpenStreetMap();
  }

  private async ouvrirOpenStreetMap(): Promise<void> {
    try {
      await this.installer((options) => ouvrirOpenStreetMap(options, (panne) => this.enPanne.set(panne)));
    } catch {
      this.enPanne.set(true);
    }
  }

  /** Remplace la carte à l'écran. Chacune reçoit un élément neuf : aucune ne nettoie parfaitement derrière elle. */
  private async installer(ouvrir: (options: OptionsFond) => FondDeCarte | Promise<FondDeCarte>): Promise<void> {
    if (this.detruite) {
      return;
    }
    this.fond()?.detruire();
    this.fond.set(null);

    const cadre = document.createElement('div');
    cadre.style.height = '100%';
    this.cadre().nativeElement.replaceChildren(cadre);
    const fond = await ouvrir({ cadre, depart: this.depart(), choisir: (latitude, longitude) => this.proposer(latitude, longitude) });
    if (this.detruite) {
      fond.detruire();
      return;
    }
    this.choisiIci = null; // une carte neuve doit d'abord aller au repère
    this.fond.set(fond);
  }

  private proposer(latitude: number, longitude: number): void {
    const position = versPosition(latitude, longitude);
    if (position) {
      this.choisiIci = position;
      this.choisir.emit(position);
    }
  }
}
