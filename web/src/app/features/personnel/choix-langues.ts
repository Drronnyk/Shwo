import { ChangeDetectionStrategy, Component, forwardRef, inject, input, signal } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { Referentiel } from '../../core/referentiel';

/**
 * Les langues qu'enseigne un enseignant, en cases à cocher : <shwo-choix-langues formControlName="langues" />.
 * La valeur est la liste des Id cochés, dans l'ordre du référentiel.
 */
@Component({
  selector: 'shwo-choix-langues',
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [{ provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => ChoixLangues), multi: true }],
  template: `
    <fieldset class="choix-langues" [attr.aria-describedby]="erreur() ? identifiant() + '-message' : null">
      <legend class="choix-langues__legende">{{ legende() }} <span class="choix-langues__asterisque" aria-hidden="true">*</span></legend>
      <div class="choix-langues__options">
        @for (l of referentiel.langues(); track l.id) {
          <label class="option">
            <input
              type="checkbox"
              [value]="l.id"
              [checked]="cochees().includes(l.id)"
              [disabled]="desactive()"
              (change)="basculer(l.id, $event)"
              (blur)="touche()"
            />
            {{ l.nom }}
          </label>
        } @empty {
          <p class="choix-langues__vide">Aucune langue n'est encore enregistrée dans le référentiel.</p>
        }
      </div>
      @if (erreur(); as message) {
        <p class="choix-langues__erreur" [id]="identifiant() + '-message'" role="alert">{{ message }}</p>
      }
    </fieldset>
  `,
  styles: `
    .choix-langues {
      margin: 0;
      padding: 0;
      border: 0;
    }

    .choix-langues__legende {
      margin-bottom: var(--e2);
      padding: 0;
      font-size: var(--taille-s);
      font-weight: 600;
      color: var(--encre);
    }

    .choix-langues__asterisque {
      color: var(--rouge);
      font-weight: 700;
    }

    .choix-langues__options {
      display: flex;
      flex-wrap: wrap;
      gap: var(--e2) var(--e4);
    }

    .choix-langues__erreur {
      margin-top: var(--e1);
      font-size: var(--taille-s);
      font-weight: 600;
      color: var(--rouge);
    }

    .choix-langues__vide {
      color: var(--texte-doux);
    }
  `,
})
export class ChoixLangues implements ControlValueAccessor {
  readonly legende = input('Langues enseignées');
  /** Le message affiché sous les cases, et annoncé par les lecteurs d'écran. */
  readonly erreur = input<string | null>();
  /** Sert à construire l'Id du message d'erreur. */
  readonly identifiant = input('langues');

  protected readonly referentiel = inject(Referentiel);
  protected readonly cochees = signal<string[]>([]);
  protected readonly desactive = signal(false);

  private surChangement: (valeur: string[]) => void = () => undefined;
  private surContact: () => void = () => undefined;

  writeValue(valeur: string[] | null): void {
    this.cochees.set(valeur ?? []);
  }

  registerOnChange(fn: (valeur: string[]) => void): void {
    this.surChangement = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.surContact = fn;
  }

  setDisabledState(desactive: boolean): void {
    this.desactive.set(desactive);
  }

  protected basculer(id: string, evenement: Event): void {
    const coche = (evenement.target as HTMLInputElement).checked;
    const ensemble = new Set(this.cochees());
    if (coche) {
      ensemble.add(id);
    } else {
      ensemble.delete(id);
    }
    // L'ordre du référentiel, quel que soit l'ordre des clics : la valeur reste stable.
    const valeur = this.referentiel.langues().map((l) => l.id).filter((l) => ensemble.has(l));
    this.cochees.set(valeur);
    this.surChangement(valeur);
    this.surContact();
  }

  protected touche(): void {
    this.surContact();
  }
}
