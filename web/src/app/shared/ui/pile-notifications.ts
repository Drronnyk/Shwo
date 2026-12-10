import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { CircleAlert, CircleCheck, TriangleAlert, X } from 'lucide';
import { DUREE_NOTIFICATION_MS, Notifications, TonNotification } from '../../core/notifications';
import { Icone } from './icone';

const ICONES: Record<TonNotification, typeof CircleCheck> = {
  succes: CircleCheck,
  attention: TriangleAlert,
  erreur: CircleAlert,
};

/**
 * Les notifications, empilées en haut à droite de l'écran, au-dessus de toutes les pages.
 * Posée une seule fois, dans le composant racine. La zone existe toujours (même vide) :
 * les lecteurs d'écran annoncent ainsi chaque message qui y arrive.
 */
@Component({
  selector: 'shwo-pile-notifications',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icone],
  template: `
    <div class="pile" aria-live="polite">
      @for (n of notifications.liste(); track n.id) {
        <div
          class="notification notification--{{ n.ton }}"
          [attr.role]="n.ton === 'erreur' ? 'alert' : 'status'"
          (mouseenter)="notifications.suspendre(n.id)"
          (mouseleave)="notifications.reprendre(n.id)"
          (focusin)="notifications.suspendre(n.id)"
          (focusout)="notifications.reprendre(n.id)"
        >
          <shwo-icone class="notification__icone" [icone]="icones[n.ton]" taille="1.25em" />
          <p class="notification__message">{{ n.message }}</p>
          <button type="button" class="notification__fermer" aria-label="Fermer le message" (click)="notifications.fermer(n.id)">
            <shwo-icone [icone]="fermer" taille="1.1em" />
          </button>
          <span class="notification__duree" aria-hidden="true" [style.animation-duration.ms]="duree"></span>
        </div>
      }
    </div>
  `,
  styles: `
    .pile {
      position: fixed;
      top: var(--e4);
      right: var(--e4);
      z-index: 100;
      display: flex;
      flex-direction: column;
      gap: var(--e2);
      width: min(24rem, calc(100vw - 2 * var(--e4)));
      pointer-events: none;
    }
    /*
     * Un fond plein et un texte blanc : le message se voit d'un coup d'œil. Couleurs fixes, identiques dans
     * les deux thèmes, choisies pour que le blanc reste lisible (contraste d'au moins 4,5:1).
     */
    .notification {
      position: relative;
      display: flex;
      align-items: flex-start;
      gap: var(--e3);
      overflow: hidden;
      padding: var(--e3) var(--e3) var(--e3) var(--e4);
      border-radius: var(--rayon-panneau);
      background: var(--fond-notification);
      box-shadow: var(--ombre-flottante);
      color: #ffffff;
      font-weight: 550;
      pointer-events: auto;
      animation: notification-arrivee 200ms ease-out;
    }
    .notification--succes { --fond-notification: #15803d; }
    .notification--attention { --fond-notification: #b45309; }
    .notification--erreur { --fond-notification: #dc2626; }
    .notification__icone { flex: none; margin-top: 1px; color: #ffffff; }
    .notification__message { flex: 1; line-height: 1.45; }
    .notification__fermer {
      flex: none;
      display: inline-grid;
      place-items: center;
      width: 2rem;
      height: 2rem;
      margin: -4px -4px 0 0;
      border: 0;
      border-radius: var(--rayon-controle);
      background: transparent;
      color: #ffffff;
      cursor: pointer;
    }
    .notification__fermer:hover { background: rgb(255 255 255 / 0.2); }
    .notification__fermer:focus-visible { outline: 2px solid #ffffff; outline-offset: 1px; }
    /* Une fine barre qui se vide pendant DUREE_NOTIFICATION_MS (durée posée dans le gabarit), et s'arrête avec le décompte au survol. */
    .notification__duree {
      position: absolute;
      left: 0;
      bottom: 0;
      height: 3px;
      width: 100%;
      background: #ffffff;
      opacity: 0.45;
      transform-origin: left;
      animation: notification-duree linear forwards;
    }
    .notification:hover .notification__duree, .notification:focus-within .notification__duree { animation-play-state: paused; }
    @keyframes notification-arrivee { from { opacity: 0; transform: translateX(1rem); } }
    @keyframes notification-duree { to { transform: scaleX(0); } }
    @media (prefers-reduced-motion: reduce) {
      .notification { animation: none; }
      .notification__duree { display: none; }
    }
  `,
})
export class PileNotifications {
  protected readonly notifications = inject(Notifications);
  protected readonly icones = ICONES;
  protected readonly fermer = X;
  /** La même durée que le décompte du service : la barre est vide quand le message disparaît. */
  protected readonly duree = DUREE_NOTIFICATION_MS;
}
