import {
  ChangeDetectionStrategy, Component, DestroyRef, ElementRef, afterNextRender, effect, inject, input, output, signal, viewChild,
} from '@angular/core';
import type { Map as Carte, Marker } from 'leaflet';
import { PositionSite } from '../../core/modeles';
import { VueCarte, versPosition } from './localisation';

/**
 * Le fond de carte : OpenStreetMap, sans clé ni compte, à condition de le créditer sur la carte et de rester raisonnable
 * (https://operations.osmfoundation.org/policies/tiles/). Pour en changer, il suffit de remplacer ces deux lignes.
 */
const TUILES = 'https://tile.openstreetmap.org/{z}/{x}/{y}.png';
const CREDIT = '© <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noopener">OpenStreetMap</a>';

/** Assez près pour distinguer les bâtiments. */
const ZOOM_SITE = 17;

const REPERE = `
  <svg viewBox="0 0 32 42" width="32" height="42" aria-hidden="true">
    <path d="M16 1C7.7 1 1 7.7 1 16c0 11 15 25 15 25s15-14 15-25C31 7.7 24.3 1 16 1Z" />
    <circle cx="16" cy="16" r="5.5" />
  </svg>`;

/**
 * Une carte où l'on place un repère : un clic le pose, on le glisse pour l'ajuster.
 *   <shwo-carte-position [position]="brouillon()" [depart]="vue" (choisir)="brouillon.set($event)" />
 * La carte ne garde rien : elle montre la position reçue et propose la nouvelle.
 */
@Component({
  selector: 'shwo-carte-position',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div #cadre class="carte-position" role="application" aria-label="Carte : cliquez pour placer le site"></div>
    @if (enPanne()) {
      <p class="carte-position__panne" role="status">Le fond de carte ne se charge pas : vérifiez la connexion.</p>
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
    :host ::ng-deep .repere path { fill: var(--violet-500); stroke: var(--blanc); stroke-width: 2; }
    :host ::ng-deep .repere circle { fill: var(--blanc); }
    :host ::ng-deep .repere svg { filter: drop-shadow(0 2px 3px rgb(28 18 54 / 0.4)); }
    :host-context([data-theme='sombre']) ::ng-deep .leaflet-tile-pane { filter: brightness(0.75) saturate(0.8); }
  `,
})
export class CartePosition {
  readonly position = input.required<PositionSite | null>();
  /** Où ouvrir la carte tant que rien n'est placé. */
  readonly depart = input.required<VueCarte>();
  readonly choisir = output<PositionSite>();

  protected readonly enPanne = signal(false);
  private readonly cadre = viewChild.required<ElementRef<HTMLElement>>('cadre');
  private readonly carte = signal<Carte | null>(null);
  private poserRepere: ((position: PositionSite) => Marker) | null = null;
  private repere: Marker | null = null;
  /** Le dernier point choisi sur la carte : il est déjà sous les yeux, on ne recentre pas dessus. */
  private choisiIci: PositionSite | null = null;
  private detruite = false;

  constructor() {
    afterNextRender(() => void this.ouvrir().catch(() => this.enPanne.set(true)));
    effect(() => {
      const carte = this.carte();
      const position = this.position();
      if (carte) {
        this.montrer(carte, position);
      }
    });
    inject(DestroyRef).onDestroy(() => {
      this.detruite = true;
      this.carte()?.remove();
    });
  }

  private async ouvrir(): Promise<void> {
    // Leaflet ne se télécharge qu'ici : les autres écrans n'en paient pas le poids.
    const module = await import('leaflet');
    const L = module.default ?? module;
    if (this.detruite) {
      return;
    }

    const { latitude, longitude, zoom } = this.depart();
    const carte = L.map(this.cadre().nativeElement, { zoomControl: false }).setView([latitude, longitude], zoom);
    carte.attributionControl.setPrefix(false);
    L.control.zoom({ zoomInTitle: 'Zoomer', zoomOutTitle: 'Dézoomer' }).addTo(carte);
    L.tileLayer(TUILES, { maxZoom: 19, attribution: CREDIT })
      .on('tileerror', () => this.enPanne.set(true))
      .on('tileload', () => this.enPanne.set(false))
      .addTo(carte);
    carte.on('click', (e) => this.proposer(e.latlng.wrap()));

    const icone = L.divIcon({ className: 'repere', html: REPERE, iconSize: [32, 42], iconAnchor: [16, 41] });
    this.poserRepere = (p) => {
      const repere = L.marker([p.latitude, p.longitude], { icon: icone, draggable: true, keyboard: false, title: 'Glissez pour ajuster' });
      return repere.on('dragend', () => this.proposer(repere.getLatLng().wrap())).addTo(carte);
    };
    this.carte.set(carte);
  }

  private proposer({ lat, lng }: { lat: number; lng: number }): void {
    const position = versPosition(lat, lng);
    if (position) {
      this.choisiIci = position;
      this.choisir.emit(position);
    }
  }

  private montrer(carte: Carte, position: PositionSite | null): void {
    if (!position) {
      this.repere?.remove();
      this.repere = null;
      return;
    }

    if (this.repere) {
      this.repere.setLatLng([position.latitude, position.longitude]);
    } else {
      this.repere = this.poserRepere!(position);
    }
    const choisiIci = this.choisiIci?.latitude === position.latitude && this.choisiIci.longitude === position.longitude;
    if (!choisiIci) {
      carte.setView([position.latitude, position.longitude], Math.max(carte.getZoom(), ZOOM_SITE));
    }
  }
}
