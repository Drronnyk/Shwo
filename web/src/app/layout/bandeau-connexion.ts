import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, afterRenderEffect, computed, inject, viewChild } from '@angular/core';
import { Hourglass, ServerOff, WifiOff } from 'lucide';
import { Connexion } from '../core/connexion';
import { Icone } from '../shared/ui/icone';

const MESSAGES = {
  lente: { icone: Hourglass, titre: 'Le serveur met du temps à répondre', texte: 'Patientez, cela peut prendre une minute.' },
  'sans-internet': { icone: WifiOff, titre: 'Connexion Internet coupée', texte: 'Gardez cette page ouverte pour ne pas perdre votre saisie.' },
  'sans-serveur': { icone: ServerOff, titre: 'Le serveur ne répond plus', texte: 'Gardez cette page ouverte pour ne pas perdre votre saisie.' },
};

/**
 * Le message affiché tant que la connexion est coupée, ou que le serveur tarde. Il part seul au retour.
 * C'est un « popover » natif : lui seul peut passer par-dessus une boîte modale ouverte (fiche, encaissement).
 * Il n'a pas de bouton, car une boîte modale bloque les clics sur tout ce qui est en dehors d'elle.
 */
@Component({
  selector: 'shwo-bandeau-connexion',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icone],
  template: `
    <div #bandeau class="bandeau" popover="manual" role="alert" [class.bandeau--lente]="connexion.etat() === 'lente'">
      @if (message(); as m) {
        <shwo-icone class="bandeau__icone" [icone]="m.icone" taille="1.4em" />
        <p><strong>{{ m.titre }}</strong><br />{{ m.texte }}</p>
      }
    </div>
  `,
  styles: `
    /* Les mêmes couleurs fixes que les notifications : lisibles dans les deux thèmes. */
    .bandeau {
      position: fixed;
      inset: auto auto var(--e5) 50%;
      width: max-content;
      max-width: calc(100vw - 2 * var(--e4));
      margin: 0;
      padding: var(--e3) var(--e4);
      border: 0;
      border-radius: var(--rayon-panneau);
      background: #dc2626;
      box-shadow: var(--ombre-flottante);
      color: #ffffff;
      line-height: 1.45;
      transform: translateX(-50%);
      pointer-events: none;
    }
    .bandeau:popover-open { display: flex; align-items: center; gap: var(--e3); }
    .bandeau--lente { background: #b45309; }
    .bandeau__icone { flex: none; }
    /* Au-dessus des boutons d'un panneau, qui occupe tout l'écran d'un téléphone. */
    @media (max-width: 760px) { .bandeau { bottom: 5.5rem; } }
    @media print { .bandeau { display: none !important; } }
  `,
})
export class BandeauConnexion {
  protected readonly connexion = inject(Connexion);
  private readonly bandeau = viewChild.required<ElementRef<HTMLElement>>('bandeau');

  protected readonly message = computed(() => {
    const etat = this.connexion.etat();
    return etat === 'normale' ? null : MESSAGES[etat];
  });

  constructor() {
    afterRenderEffect(() => this.bandeau().nativeElement.togglePopover?.(this.message() !== null));
    // « toggle » ne remonte pas jusqu'au document : on l'écoute en phase de capture.
    const ecouter = (evenement: Event) => this.repasserDevant(evenement);
    document.addEventListener('toggle', ecouter, true);
    inject(DestroyRef).onDestroy(() => document.removeEventListener('toggle', ecouter, true));
  }

  /** Une boîte ouverte après le message passerait devant lui : on le ferme et on le rouvre pour qu'il reste visible. */
  private repasserDevant(evenement: Event): void {
    const bandeau = this.bandeau().nativeElement;
    if (evenement.target instanceof HTMLDialogElement && evenement.target.open && this.message()) {
      bandeau.hidePopover();
      bandeau.showPopover();
    }
  }
}
