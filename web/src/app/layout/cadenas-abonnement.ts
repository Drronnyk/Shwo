import { ChangeDetectionStrategy, Component, ElementRef, computed, effect, inject, viewChild } from '@angular/core';
import { LockKeyhole, LogOut } from 'lucide';
import { Session } from '../core/session';
import { Bouton } from '../shared/ui/bouton';
import { Icone } from '../shared/ui/icone';

/**
 * Le cadenas affiché quand l'abonnement du centre est terminé. Il couvre toute l'application, et le fermer
 * (bouton ou touche Échap) déconnecte aussitôt. Ce n'est que l'explication : le vrai blocage est dans l'API, qui répond 402.
 */
@Component({
  selector: 'shwo-cadenas-abonnement',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Bouton, Icone],
  template: `
    <dialog #dialogue class="cadenas" aria-labelledby="cadenas-titre" aria-describedby="cadenas-texte" (close)="session.deconnecter()">
      <span class="cadenas__icone" aria-hidden="true"><shwo-icone [icone]="icones.cadenas" taille="1.75rem" /></span>
      <h2 id="cadenas-titre" class="cadenas__titre">Abonnement terminé</h2>
      <div id="cadenas-texte" class="cadenas__texte">
        <p>{{ session.abonnementTermine() }}</p>
        <p>{{ conseil() }}</p>
        <p>Vos données sont conservées.</p>
      </div>
      <button shwoBouton type="button" autofocus (click)="dialogue.close()">
        <shwo-icone [icone]="icones.sortir" taille="1.1em" />
        Fermer et se déconnecter
      </button>
    </dialog>
  `,
  styles: `
    .cadenas {
      width: min(26rem, calc(100vw - 2 * var(--e4)));
      margin: auto;
      padding: var(--e6) var(--e5);
      border: 0;
      border-radius: var(--rayon-panneau);
      background: var(--surface);
      color: var(--texte);
      text-align: center;
    }
    /* Assez opaque pour ne plus rien laisser lire derrière. */
    .cadenas::backdrop { background: rgb(28 18 54 / 82%); backdrop-filter: blur(6px); }
    .cadenas__icone {
      display: inline-grid;
      place-items: center;
      width: 3.75rem;
      height: 3.75rem;
      border-radius: 50%;
      background: var(--rouge-fond);
      color: var(--rouge);
    }
    .cadenas__titre { margin: var(--e4) 0 var(--e3); font-size: var(--taille-l); }
    .cadenas__texte { display: grid; gap: var(--e2); margin-bottom: var(--e5); }
  `,
})
export class CadenasAbonnement {
  protected readonly icones = { cadenas: LockKeyhole, sortir: LogOut };
  protected readonly session = inject(Session);
  private readonly dialogue = viewChild.required<ElementRef<HTMLDialogElement>>('dialogue');

  protected readonly conseil = computed(() =>
    this.session.aLeRole('Directeur')
      ? 'Contactez l’équipe Shwo pour le renouveler : l’accès de tous vos sites sera rétabli aussitôt.'
      : 'Prévenez la direction de votre centre : l’accès sera rétabli dès le renouvellement.',
  );

  constructor() {
    effect(() => {
      const dialogue = this.dialogue().nativeElement;
      if (this.session.abonnementTermine() && !dialogue.open) {
        dialogue.showModal();
      }
    });
  }
}
