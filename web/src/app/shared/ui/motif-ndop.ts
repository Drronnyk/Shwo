import { ChangeDetectionStrategy, Component, input } from '@angular/core';

let prochainId = 0;

/**
 * Le motif signature de Shwo, inspiré du ndop : l'étoffe teinte à la réserve des Grassfields
 * de l'Ouest Cameroun, où se répètent losanges, damiers et lignes brisées. Ici le bleu indigo
 * devient violet, et le motif est dessiné en SVG : net à toutes les tailles, sans image à charger.
 * Purement décoratif : il est caché aux lecteurs d'écran.
 */
@Component({
  selector: 'shwo-motif-ndop',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <svg width="100%" height="100%" aria-hidden="true" focusable="false">
      <defs>
        <pattern [id]="id" width="48" height="48" patternUnits="userSpaceOnUse">
          <!-- losange central évidé -->
          <path d="M24 6 L42 24 L24 42 L6 24 Z" fill="none" [attr.stroke]="couleur()" stroke-width="2.5" />
          <path d="M24 16 L32 24 L24 32 L16 24 Z" [attr.fill]="couleur()" />
          <!-- petits carrés aux coins, comme les points de réserve cousus -->
          <rect x="0" y="0" width="5" height="5" [attr.fill]="couleur()" />
          <rect x="43" y="0" width="5" height="5" [attr.fill]="couleur()" />
          <rect x="0" y="43" width="5" height="5" [attr.fill]="couleur()" />
          <rect x="43" y="43" width="5" height="5" [attr.fill]="couleur()" />
          <!-- ligne brisée entre les losanges -->
          <path d="M0 24 L3 21 L6 24 M42 24 L45 27 L48 24" fill="none" [attr.stroke]="couleur()" stroke-width="2" />
        </pattern>
      </defs>
      <rect width="100%" height="100%" [attr.fill]="'url(#' + id + ')'" />
    </svg>
  `,
  styles: `
    :host { display: block; overflow: hidden; }
    svg { display: block; }
  `,
})
export class MotifNdop {
  readonly couleur = input('#ede7f5');
  protected readonly id = `ndop-${prochainId++}`;
}
