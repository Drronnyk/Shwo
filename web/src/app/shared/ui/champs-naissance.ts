import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import type { EtatCivil, Sexe } from '../../core/modeles';
import { aujourdhuiIso } from '../format/dates';
import { SEXES, ageAu, nomDuPays } from '../format/etat-civil';
import { PAYS } from '../format/indicatifs';
import { Champ } from './champ';
import { ChoixRecherche, OptionRecherche } from './choix-recherche';

/** Même règle que le serveur : ni aujourd'hui, ni demain, ni il y a plus de 120 ans. */
function naissancePlausible(champ: AbstractControl<string>): ValidationErrors | null {
  return !champ.value || (champ.value < aujourdhuiIso() && ageAu(champ.value) < 120) ? null : { naissance: true };
}

const texte = () => new FormControl('', { nonNullable: true, validators: Validators.maxLength(100) });

/**
 * L'état civil : la naissance (shwo-champs-naissance) et le lieu de vie (shwo-champs-residence).
 * La date de naissance est obligatoire, sauf si la fiche dit le contraire.
 */
export function creerGroupeEtatCivil({ dateObligatoire = true } = {}) {
  return new FormGroup({
    dateNaissance: new FormControl('', { nonNullable: true, validators: dateObligatoire ? [Validators.required, naissancePlausible] : naissancePlausible }),
    lieuNaissance: texte(),
    sexe: new FormControl<Sexe | ''>('', { nonNullable: true }),
    nationalite: new FormControl('', { nonNullable: true }),
    ville: texte(),
    quartier: texte(),
  });
}

export type GroupeEtatCivil = ReturnType<typeof creerGroupeEtatCivil>;

export function remplirEtatCivil(groupe: GroupeEtatCivil, e: EtatCivil | null | undefined): void {
  groupe.setValue({
    dateNaissance: e?.dateNaissance ?? '',
    lieuNaissance: e?.lieuNaissance ?? '',
    sexe: e?.sexe ?? '',
    nationalite: e?.nationalite ?? '',
    ville: e?.ville ?? '',
    quartier: e?.quartier ?? '',
  });
}

export function lireEtatCivil(groupe: GroupeEtatCivil): EtatCivil {
  const v = groupe.getRawValue();
  return {
    dateNaissance: v.dateNaissance || null,
    lieuNaissance: v.lieuNaissance.trim() || null,
    sexe: v.sexe || null,
    nationalite: v.nationalite || null,
    ville: v.ville.trim() || null,
    quartier: v.quartier.trim() || null,
  };
}

const drapeau = (iso: string): string => `drapeaux/${iso.toLowerCase()}.svg`;

/**
 * Sexe, nationalité, date et lieu de naissance d'une personne.
 *   <shwo-champs-naissance [groupe]="formulaire.controls.etatCivil" [tentee]="tentee()" />
 */
@Component({
  selector: 'shwo-champs-naissance',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Champ, ChoixRecherche, ReactiveFormsModule],
  template: `
    <div class="formulaire__colonne" [formGroup]="groupe()">
      <div class="formulaire__ligne">
        <shwo-champ libelle="Date de naissance" pour="date-naissance" [obligatoire]="dateObligatoire()" [erreur]="erreurDate()">
          <input id="date-naissance" type="date" formControlName="dateNaissance" [max]="aujourdHui" [attr.aria-required]="dateObligatoire()" aria-describedby="date-naissance-message" />
        </shwo-champ>
        <shwo-champ libelle="Lieu de naissance" pour="lieu-naissance">
          <input id="lieu-naissance" formControlName="lieuNaissance" autocomplete="off" maxlength="100" />
        </shwo-champ>
      </div>
      <div class="formulaire__ligne">
        <shwo-champ libelle="Sexe" pour="sexe">
          <select id="sexe" formControlName="sexe">
            <option value="">Choisir…</option>
            @for (s of sexes; track s.valeur) {
              <option [value]="s.valeur">{{ s.libelle }}</option>
            }
          </select>
        </shwo-champ>
        <shwo-champ libelle="Nationalité" pour="nationalite">
          <shwo-choix-recherche
            pour="nationalite" libelle="Nationalité" indication="Choisir…" [options]="pays"
            [valeur]="nomDuPays(groupe().controls.nationalite.value)"
            [image]="groupe().controls.nationalite.value ? drapeau(groupe().controls.nationalite.value) : undefined"
            (choisir)="choisirPays($event)"
          />
        </shwo-champ>
      </div>
    </div>
  `,
})
export class ChampsNaissance {
  readonly groupe = input.required<GroupeEtatCivil>();
  readonly tentee = input(false);

  protected readonly dateObligatoire = computed(() => this.groupe().controls.dateNaissance.hasValidator(Validators.required));
  protected readonly aujourdHui = aujourdhuiIso();
  protected readonly sexes = SEXES;
  protected readonly pays: OptionRecherche[] = PAYS.map((p) => ({ cle: p.iso, nom: p.nom, image: drapeau(p.iso) }));
  protected readonly nomDuPays = nomDuPays;
  protected readonly drapeau = drapeau;

  protected erreurDate(): string | null {
    const champ = this.groupe().controls.dateNaissance;
    if (champ.valid || !(this.tentee() || champ.touched)) {
      return null;
    }
    return champ.hasError('required') ? 'Saisissez la date de naissance.' : 'Vérifiez la date de naissance.';
  }

  protected choisirPays(pays: OptionRecherche): void {
    const champ = this.groupe().controls.nationalite;
    champ.setValue(pays.cle);
    champ.markAsDirty();
  }
}
