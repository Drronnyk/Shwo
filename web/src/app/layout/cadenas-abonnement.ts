import { ChangeDetectionStrategy, Component, ElementRef, computed, effect, inject, resource, viewChild } from '@angular/core';
import { Download, LockKeyhole, LogOut } from 'lucide';
import { FacturesApi } from '../core/api/factures-api';
import { enregistrerFichier } from '../core/enregistrer-fichier';
import { Facture } from '../core/modeles';
import { Notifications } from '../core/notifications';
import { Session } from '../core/session';
import { FcfaPipe } from '../shared/format/pipes';
import { Bouton } from '../shared/ui/bouton';
import { Icone } from '../shared/ui/icone';

/**
 * Le cadenas affiché quand l'abonnement du centre est terminé. Il couvre toute l'application, et le fermer
 * (bouton ou touche Échap) déconnecte aussitôt. Ce n'est que l'explication : le vrai blocage est dans l'API, qui répond 402.
 */
@Component({
  selector: 'shwo-cadenas-abonnement',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Bouton, FcfaPipe, Icone],
  template: `
    <dialog #dialogue class="cadenas" aria-labelledby="cadenas-titre" aria-describedby="cadenas-texte" (close)="session.deconnecter()">
      <span class="cadenas__icone" aria-hidden="true"><shwo-icone [icone]="icones.cadenas" taille="1.75rem" /></span>
      <h2 id="cadenas-titre" class="cadenas__titre">Abonnement terminé</h2>
      <div id="cadenas-texte" class="cadenas__texte">
        <p>{{ session.abonnementTermine() }}</p>
        <p>{{ conseil() }}</p>
        <p>Vos données sont conservées.</p>
      </div>
      <div class="cadenas__actions">
        @if (facture(); as f) {
          <button shwoBouton type="button" (click)="telecharger(f)">
            <shwo-icone [icone]="icones.telecharger" taille="1.1em" />
            Télécharger la facture, {{ f.montantFcfa | fcfa }}
          </button>
        }
        <button shwoBouton [variante]="facture() ? 'secondaire' : 'principal'" type="button" autofocus (click)="dialogue.close()">
          <shwo-icone [icone]="icones.sortir" taille="1.1em" />
          Fermer et se déconnecter
        </button>
      </div>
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
    .cadenas__actions { display: grid; justify-items: center; gap: var(--e3); }
    .cadenas__texte { display: grid; gap: var(--e2); margin-bottom: var(--e5); }
  `,
})
export class CadenasAbonnement {
  protected readonly icones = { cadenas: LockKeyhole, sortir: LogOut, telecharger: Download };
  protected readonly session = inject(Session);
  private readonly dialogue = viewChild.required<ElementRef<HTMLDialogElement>>('dialogue');

  private readonly api = inject(FacturesApi);
  private readonly notifications = inject(Notifications);

  /** La facture à régler, pour le directeur seul : l'API la donne même quand tout le reste est fermé. */
  private readonly factures = resource({
    params: () => (this.session.abonnementTermine() && this.session.aLeRole('Directeur') ? {} : undefined),
    loader: () => this.api.deMonCentre(),
  });
  protected readonly facture = computed(() =>
    this.factures.hasValue() ? (this.factures.value().find((f) => f.statut === 'APayer') ?? null) : null,
  );

  protected readonly conseil = computed(() =>
    this.session.aLeRole('Directeur')
      ? 'Réglez la facture pour le renouveler : l’accès de tous vos sites sera rétabli dès que l’équipe Shwo aura noté votre paiement.'
      : 'Prévenez la direction de votre centre : l’accès sera rétabli dès le renouvellement.',
  );

  protected async telecharger(facture: Facture): Promise<void> {
    try {
      enregistrerFichier(await this.api.pdfDeMonCentre(facture.id), `${facture.numero}.pdf`);
    } catch {
      this.notifications.afficher('La facture n’a pas pu être préparée. Réessayez dans un instant.', 'erreur');
    }
  }

  constructor() {
    effect(() => {
      const dialogue = this.dialogue().nativeElement;
      if (this.session.abonnementTermine() && !dialogue.open) {
        dialogue.showModal();
      }
    });
  }
}
