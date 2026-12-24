import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { Session } from '../../core/session';
import { Avatar } from './avatar';
import { PhotoFiche } from './photo-fiche';

/** Ce que chaque liste sait d'une personne : son nom, et la date de sa photo si elle en a une. */
export interface Personne {
  nom: string;
  prenom: string;
  photoModifieeLe?: string | null;
}

/**
 * Le visage d'une personne, le même sur tous les écrans : sa photo, ou le rond à ses initiales.
 *   <shwo-visage [id]="i.apprenantId" [personne]="i" taille="2rem" />
 *   <shwo-visage sujet="personnel" [id]="m.id" [personne]="m" taille="2rem" />
 */
@Component({
  selector: 'shwo-visage',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Avatar, PhotoFiche],
  template: `
    <shwo-photo-fiche [sujet]="sujet()" [id]="id()" [version]="version()" [taille]="taille()">
      <shwo-avatar [nom]="personne().nom" [prenom]="personne().prenom" [taille]="taille()" />
    </shwo-photo-fiche>
  `,
  styles: `
    :host { display: inline-grid; flex: none; }
  `,
})
export class Visage {
  private readonly session = inject(Session);

  readonly sujet = input<'apprenants' | 'personnel'>('apprenants');
  readonly id = input.required<string>();
  readonly personne = input.required<Personne>();
  readonly taille = input('2.5rem');

  /** Les photos du personnel ne sont lisibles que par la direction : pour les autres, inutile d'essuyer un refus. */
  protected readonly version = computed(() =>
    this.sujet() === 'personnel' && !this.session.aLeRole('Directeur') ? null : this.personne().photoModifieeLe,
  );
}
