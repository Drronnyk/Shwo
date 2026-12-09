import { ChangeDetectionStrategy, Component, ElementRef, inject, input, model } from '@angular/core';

/**
 * Un panneau qui s'ouvre sous un bouton : sélecteur de site, menu du compte, notifications.
 *   <shwo-deroulant #menu libelle="Votre compte">
 *     <button declencheur (click)="menu.basculer()" [attr.aria-expanded]="menu.ouvert()">…</button>
 *     …contenu du panneau…
 *   </shwo-deroulant>
 * Il se ferme au clic en dehors, à la touche Échap (le focus revient alors au bouton) et après un choix
 * si le contenu appelle fermer().
 */
@Component({
  selector: 'shwo-deroulant',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '(document:click)': 'clicAilleurs($event)',
    '(keydown.escape)': 'echap()',
  },
  template: `
    <ng-content select="[declencheur]" />
    @if (ouvert()) {
      <div class="deroulant__panneau" [class.deroulant__panneau--debut]="alignement() === 'debut'" role="group" [attr.aria-label]="libelle()">
        <ng-content />
      </div>
    }
  `,
  styles: `
    :host { position: relative; display: inline-flex; }
    .deroulant__panneau {
      position: absolute;
      top: calc(100% + var(--e2));
      right: 0;
      z-index: 30;
      min-width: 16rem;
      padding: var(--e2);
      border: 1px solid var(--trait);
      border-radius: var(--rayon-panneau);
      background: var(--surface);
      box-shadow: var(--ombre-flottante);
      transform-origin: top right;
      animation: apparition 140ms ease-out;
    }
    .deroulant__panneau--debut { right: auto; left: 0; transform-origin: top left; }
    @keyframes apparition { from { opacity: 0; transform: translateY(-4px) scale(0.98); } }
  `,
})
export class Deroulant {
  readonly ouvert = model(false);
  readonly libelle = input.required<string>();
  /** Par défaut le panneau s'aligne sur le bord droit du bouton (il est en haut à droite de l'écran). */
  readonly alignement = input<'debut' | 'fin'>('fin');

  private readonly hote = inject<ElementRef<HTMLElement>>(ElementRef);

  basculer(): void {
    this.ouvert.update((o) => !o);
  }

  fermer(): void {
    this.ouvert.set(false);
  }

  protected clicAilleurs(evenement: MouseEvent): void {
    if (this.ouvert() && !this.hote.nativeElement.contains(evenement.target as Node)) {
      this.fermer();
    }
  }

  protected echap(): void {
    if (this.ouvert()) {
      this.fermer();
      this.hote.nativeElement.querySelector<HTMLElement>('[declencheur]')?.focus();
    }
  }
}
