import {
  ChangeDetectionStrategy, Component, DestroyRef, Directive, ElementRef, Injectable, effect, inject, input, signal, viewChild,
} from '@angular/core';
import type { AbstractControl } from '@angular/forms';
import { Bouton } from './bouton';

/**
 * Ce qu'on est en train de saisir dans un panneau ou une boîte. Chaque panneau a le sien (il le fournit) :
 * ses formulaires s'y déclarent avec shwoSaisie, et il demande ici avant de se fermer.
 */
@Injectable()
export class SaisieEnCours {
  private readonly saisies = new Set<() => boolean>();
  private suite: (() => void) | null = null;

  /** Vrai pendant qu'on demande s'il faut abandonner la saisie. */
  readonly question = signal(false);

  /** Renvoie de quoi se désinscrire, quand le formulaire disparaît. */
  suivre(modifiee: () => boolean): () => void {
    this.saisies.add(modifiee);
    return () => this.saisies.delete(modifiee);
  }

  modifiee(): boolean {
    return Array.from(this.saisies).some((s) => s());
  }

  /** Continue tout de suite s'il n'y a rien à perdre ; sinon, pose d'abord la question. */
  quitter(suite: () => void): void {
    if (!this.modifiee()) {
      suite();
      return;
    }
    this.suite = suite;
    this.question.set(true);
  }

  continuer(): void {
    this.suite = null;
    this.question.set(false);
  }

  abandonner(): void {
    const suite = this.suite;
    this.continuer();
    suite?.();
  }
}

/**
 * Déclare une saisie au panneau qui l'entoure ; sans panneau autour, ne fait rien.
 *   <form [formGroup]="formulaire" [shwoSaisie]="formulaire">   → modifiée dès que l'utilisateur touche un champ
 *   <ul [shwoSaisie]="modifie()">                               → modifiée quand on le dit
 */
@Directive({ selector: '[shwoSaisie]' })
export class SuiviSaisie {
  readonly saisie = input.required<AbstractControl | boolean>({ alias: 'shwoSaisie' });

  constructor() {
    const oublier = inject(SaisieEnCours, { optional: true })?.suivre(() => {
      const saisie = this.saisie();
      return typeof saisie === 'boolean' ? saisie : saisie.dirty;
    });
    if (oublier) {
      inject(DestroyRef).onDestroy(oublier);
    }
  }
}

/**
 * L'alerte « Modifications non enregistrées », par-dessus le panneau. Échap revient à la saisie :
 * dans le doute, on ne perd rien.
 */
@Component({
  selector: 'shwo-alerte-saisie',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Bouton],
  template: `
    <dialog #boite class="confirmation alerte-saisie" role="alertdialog" aria-labelledby="alerte-saisie-titre"
            aria-describedby="alerte-saisie-texte" (close)="fermee()">
      <h2 id="alerte-saisie-titre" class="confirmation__titre">Modifications non enregistrées</h2>
      <p id="alerte-saisie-texte" class="confirmation__texte">
        Vos modifications n’ont pas été enregistrées. Si vous quittez maintenant, elles seront perdues.
      </p>
      <div class="confirmation__actions">
        <button shwoBouton variante="danger" type="button" class="alerte-saisie__abandonner" (click)="saisie.abandonner()">
          Abandonner
        </button>
        <button shwoBouton type="button" class="alerte-saisie__continuer" autofocus (click)="saisie.continuer()">
          Continuer la saisie
        </button>
      </div>
    </dialog>
  `,
})
export class AlerteSaisie {
  protected readonly saisie = inject(SaisieEnCours);
  private readonly boite = viewChild.required<ElementRef<HTMLDialogElement>>('boite');

  constructor() {
    effect(() => {
      const boite = this.boite().nativeElement;
      if (this.saisie.question()) {
        boite.showModal();
      } else if (boite.open) {
        boite.close();
      }
    });
  }

  /** Fermée par Échap : on continue. Après un choix, la question est déjà retirée. */
  protected fermee(): void {
    if (this.saisie.question()) {
      this.saisie.continuer();
    }
  }
}
