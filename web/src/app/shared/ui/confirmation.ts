import {
  ChangeDetectionStrategy, Component, ElementRef, Injectable, afterRenderEffect, inject, signal, untracked, viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { CircleAlert } from 'lucide';
import { filter } from 'rxjs';
import { lireProbleme } from '../../core/api/problemes';
import { Bouton } from './bouton';
import { Champ } from './champ';
import { Icone } from './icone';

export interface DemandeConfirmation {
  /** La suite de « Êtes-vous sûr de vouloir… » : un verbe, et la personne ou l'objet concerné (« réactiver Paul Fouda »). */
  operation: string;
  /** Ce que l'action change ou fait perdre, quand la question ne le dit pas déjà. */
  consequence?: string;
  /** Le verbe seul, sur le bouton : « Réactiver ». */
  bouton: string;
  /** Rouge : l'action retire, ferme ou efface. */
  danger?: boolean;
  /** Une valeur à donner pour l'action : la date de fin d'un cours, le motif d'une annulation. */
  saisie?: {
    libelle: string;
    type: 'text' | 'date';
    valeur?: string;
    min?: string;
    exemple?: string;
    /** Le message affiché si rien n'est saisi. Absent : la saisie est facultative. */
    obligatoire?: string;
  };
  /** L'action. Si elle échoue, la boîte reste ouverte et dit pourquoi. */
  faire: (saisie: string) => Promise<unknown>;
}

/**
 * La question posée avant toute action délicate, la même dans toute l'application :
 *   await this.confirmation.demander({ operation: 'réactiver Paul Fouda', bouton: 'Réactiver', faire: () => this.api.reactiver(id) });
 * Rend vrai si l'action est faite, faux si l'on y a renoncé.
 */
@Injectable({ providedIn: 'root' })
export class Confirmation {
  private readonly enAttente = signal<DemandeConfirmation | null>(null);
  private repondre: ((fait: boolean) => void) | null = null;

  readonly demande = this.enAttente.asReadonly();
  readonly envoi = signal(false);
  readonly erreur = signal<string | null>(null);

  demander(demande: DemandeConfirmation): Promise<boolean> {
    this.fermer(false);
    this.enAttente.set(demande);
    return new Promise((repondre) => (this.repondre = repondre));
  }

  async valider(saisie: string): Promise<void> {
    const demande = this.enAttente();
    if (!demande || this.envoi()) {
      return;
    }
    const valeur = saisie.trim();
    if (demande.saisie?.obligatoire && !valeur) {
      this.erreur.set(demande.saisie.obligatoire);
      return;
    }

    this.erreur.set(null);
    this.envoi.set(true);
    try {
      await demande.faire(valeur);
      if (this.enAttente() === demande) {
        this.fermer(true);
      }
    } catch (e) {
      // La boîte a pu être fermée entre-temps par un changement de page : il n'y a plus où l'écrire.
      if (this.enAttente() === demande) {
        const probleme = lireProbleme(e);
        this.erreur.set(probleme.detail ?? probleme.title);
        this.envoi.set(false);
      }
    }
  }

  fermer(fait: boolean): void {
    const repondre = this.repondre;
    this.repondre = null;
    this.enAttente.set(null);
    this.envoi.set(false);
    this.erreur.set(null);
    repondre?.(fait);
  }
}

/** La boîte de Confirmation. Posée une seule fois, dans le composant racine ; elle passe au-dessus des panneaux ouverts. */
@Component({
  selector: 'shwo-boite-confirmation',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Bouton, Champ, Icone],
  template: `
    <dialog #boite class="confirmation" role="alertdialog" aria-labelledby="confirmation-titre"
            [attr.aria-describedby]="confirmation.demande()?.consequence ? 'confirmation-texte' : null"
            (cancel)="echap($event)" (close)="fermee()">
      @if (confirmation.demande(); as d) {
        <form (submit)="$event.preventDefault(); confirmation.valider(champ()?.nativeElement?.value ?? '')" novalidate>
          <h2 id="confirmation-titre" class="confirmation__titre">Êtes-vous sûr de vouloir {{ d.operation }} ?</h2>
          @if (d.consequence) {
            <p id="confirmation-texte" class="confirmation__texte">{{ d.consequence }}</p>
          }
          @if (d.saisie; as s) {
            <shwo-champ [libelle]="s.libelle" pour="confirmation-saisie" [obligatoire]="!!s.obligatoire">
              <input #champ id="confirmation-saisie" [type]="s.type" [value]="s.valeur ?? ''" [attr.min]="s.min ?? null"
                     [attr.maxlength]="s.type === 'text' ? 250 : null" [placeholder]="s.exemple ?? ''" autocomplete="off"
                     [attr.aria-required]="!!s.obligatoire || null" />
            </shwo-champ>
          }
          @if (confirmation.erreur(); as message) {
            <p class="etat etat--erreur confirmation__erreur" role="alert">
              <shwo-icone [icone]="alerte" taille="1.15em" />
              <span>{{ message }}</span>
            </p>
          }
          <div class="confirmation__actions">
            <button #annuler shwoBouton variante="discret" type="button" class="confirmation__annuler" [desactive]="confirmation.envoi()"
                    (click)="confirmation.fermer(false)">Annuler</button>
            <button shwoBouton [variante]="d.danger ? 'danger' : 'principal'" type="submit" class="confirmation__valider"
                    [chargement]="confirmation.envoi()">{{ d.bouton }}</button>
          </div>
        </form>
      }
    </dialog>
  `,
  styles: `
    .confirmation__titre { overflow-wrap: anywhere; }
    .confirmation__erreur { margin-top: var(--e4); }
  `,
})
export class BoiteConfirmation {
  protected readonly confirmation = inject(Confirmation);
  protected readonly alerte = CircleAlert;
  protected readonly champ = viewChild<ElementRef<HTMLInputElement>>('champ');
  private readonly boite = viewChild.required<ElementRef<HTMLDialogElement>>('boite');
  private readonly annuler = viewChild('annuler', { read: ElementRef<HTMLButtonElement> });

  constructor() {
    afterRenderEffect(() => {
      const demande = this.confirmation.demande();
      const boite = this.boite().nativeElement;
      if (demande && !boite.open) {
        boite.showModal();
        // Dans le doute, Entrée ne fait rien de grave : le focus est sur « Annuler », ou sur ce qu'il faut saisir.
        untracked(() => (demande.saisie?.obligatoire ? this.champ() : this.annuler())?.nativeElement.focus());
      } else if (!demande && boite.open) {
        boite.close();
      }
    });

    // Le bouton Précédent ou une déconnexion : la question n'a plus de sens. Un simple filtre (?q=…) ne change pas de page.
    const router = inject(Router);
    let page = this.chemin(router.url);
    router.events.pipe(filter((e) => e instanceof NavigationEnd), takeUntilDestroyed()).subscribe((e) => {
      const avant = page;
      page = this.chemin(e.urlAfterRedirects);
      if (page !== avant) {
        this.confirmation.fermer(false);
      }
    });
  }

  protected echap(evenement: Event): void {
    if (this.confirmation.envoi()) {
      evenement.preventDefault();
    }
  }

  /** Fermée par Échap : on renonce. Pendant l'envoi, elle se rouvre : la réponse du serveur doit se voir. */
  protected fermee(): void {
    if (this.confirmation.envoi()) {
      this.boite().nativeElement.showModal();
    } else if (this.confirmation.demande()) {
      this.confirmation.fermer(false);
    }
  }

  private chemin(url: string): string {
    return url.split(/[?#]/)[0];
  }
}
