import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import type { PieceIdentite, TypePiece } from '../../core/modeles';
import { TYPES_PIECE } from '../format/etat-civil';
import { Champ } from './champ';

/** Les champs de la pièce, à placer dans le formulaire d'une personne. */
export function creerGroupePiece() {
  return new FormGroup({
    type: new FormControl<TypePiece | ''>('', { nonNullable: true, validators: Validators.required }),
    numero: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.pattern(/\S/), Validators.maxLength(50)] }),
    expireLe: new FormControl('', { nonNullable: true }),
  });
}

export type GroupePiece = ReturnType<typeof creerGroupePiece>;

export function remplirPiece(groupe: GroupePiece, piece: PieceIdentite | null | undefined): void {
  groupe.setValue({ type: piece?.type ?? '', numero: piece?.numero ?? '', expireLe: piece?.expireLe ?? '' });
}

/** Ce qu'on envoie à l'API. Un acte de naissance n'expire pas : une date saisie avant de le choisir est oubliée. */
export function lirePiece(groupe: GroupePiece): PieceIdentite {
  const { type, numero, expireLe } = groupe.getRawValue();
  return { type: type as TypePiece, numero: numero.trim(), expireLe: type === 'ActeNaissance' ? null : expireLe || null };
}

/**
 * La pièce d'identité d'une personne : type, numéro et expiration.
 *   <shwo-champs-piece [groupe]="formulaire.controls.piece" [tentee]="tentee()" />
 */
@Component({
  selector: 'shwo-champs-piece',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Champ, ReactiveFormsModule],
  template: `
    <div class="formulaire__colonne" [formGroup]="groupe()">
      <div class="formulaire__ligne">
        <shwo-champ libelle="Type" pour="piece-type" [obligatoire]="true" [erreur]="invalide('type') ? 'Choisissez le type de pièce.' : null">
          <select id="piece-type" formControlName="type" aria-required="true" aria-describedby="piece-type-message">
            <option value="">Choisir…</option>
            @for (t of types; track t.valeur) {
              <option [value]="t.valeur">{{ t.libelle }}</option>
            }
          </select>
        </shwo-champ>
        <shwo-champ libelle="Numéro" pour="piece-numero" [obligatoire]="true" [erreur]="invalide('numero') ? 'Saisissez le numéro de la pièce.' : null">
          <input id="piece-numero" formControlName="numero" autocomplete="off" maxlength="50" aria-required="true" aria-describedby="piece-numero-message" />
        </shwo-champ>
      </div>
      @if (groupe().controls.type.value !== 'ActeNaissance') {
        <div class="formulaire__ligne">
          <shwo-champ libelle="Expire le" pour="piece-expiration">
            <input id="piece-expiration" type="date" formControlName="expireLe" />
          </shwo-champ>
        </div>
      }
    </div>
  `,
})
export class ChampsPiece {
  readonly groupe = input.required<GroupePiece>();
  /** Vrai quand on a essayé d'enregistrer : les erreurs s'affichent même sur les champs pas encore visités. */
  readonly tentee = input(false);
  protected readonly types = TYPES_PIECE;

  protected invalide(nom: 'type' | 'numero'): boolean {
    const champ = this.groupe().controls[nom];
    return champ.invalid && (this.tentee() || champ.touched);
  }
}
