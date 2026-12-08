import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import type { IconNode } from 'lucide';

/**
 * Une icône de la bibliothèque Lucide (https://lucide.dev), dessinée en SVG au trait :
 *   import { Wallet } from 'lucide';
 *   <shwo-icone [icone]="Wallet" />                          → décorative, ignorée des lecteurs d'écran
 *   <shwo-icone [icone]="LogOut" libelle="Se déconnecter" /> → porteuse de sens, annoncée
 *
 * Seules les icônes importées entrent dans l'application : les 1 500 autres ne pèsent rien.
 * L'icône prend la couleur et la taille du texte qui l'entoure (currentColor, 1.25em par défaut).
 */
@Component({
  selector: 'shwo-icone',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '[style.--taille-icone]': 'taille()',
  },
  template: `
    <svg
      xmlns="http://www.w3.org/2000/svg"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      [attr.stroke-width]="epaisseur()"
      stroke-linecap="round"
      stroke-linejoin="round"
      [attr.role]="libelle() ? 'img' : null"
      [attr.aria-label]="libelle() || null"
      [attr.aria-hidden]="libelle() ? null : 'true'"
      focusable="false"
    >
      @for (element of icone(); track $index) {
        @let a = element[1];
        @switch (element[0]) {
          @case ('path') {
            <svg:path [attr.d]="a['d']" />
          }
          @case ('circle') {
            <svg:circle [attr.cx]="a['cx']" [attr.cy]="a['cy']" [attr.r]="a['r']" />
          }
          @case ('rect') {
            <svg:rect
              [attr.x]="a['x']"
              [attr.y]="a['y']"
              [attr.width]="a['width']"
              [attr.height]="a['height']"
              [attr.rx]="a['rx']"
              [attr.ry]="a['ry']"
            />
          }
          @case ('line') {
            <svg:line [attr.x1]="a['x1']" [attr.y1]="a['y1']" [attr.x2]="a['x2']" [attr.y2]="a['y2']" />
          }
          @case ('ellipse') {
            <svg:ellipse [attr.cx]="a['cx']" [attr.cy]="a['cy']" [attr.rx]="a['rx']" [attr.ry]="a['ry']" />
          }
          @case ('polyline') {
            <svg:polyline [attr.points]="a['points']" />
          }
        }
      }
    </svg>
  `,
  styles: `
    :host { display: inline-flex; flex-shrink: 0; width: var(--taille-icone); height: var(--taille-icone); }
    svg { width: 100%; height: 100%; }
  `,
})
export class Icone {
  readonly icone = input.required<IconNode>();
  /** Laisser vide quand le texte à côté dit déjà la même chose : l'icône est alors décorative. */
  readonly libelle = input<string>();
  readonly taille = input('1.25em');
  /** 1.75 : un trait un peu plus fin que le 2 par défaut de Lucide, plus calme à côté du texte. */
  readonly epaisseur = input(1.75);
}
