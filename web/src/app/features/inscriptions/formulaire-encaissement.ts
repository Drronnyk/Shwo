import { ChangeDetectionStrategy, Component, OnInit, computed, effect, inject, input, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { CircleAlert } from 'lucide';
import { InscriptionsApi } from '../../core/api/inscriptions-api';
import { lireProbleme } from '../../core/api/problemes';
import { ModePaiement, PaiementEnregistre } from '../../core/modeles';
import { MoyensPaiement, demandeReference, erreurDeReference, exempleReference } from '../../core/moyens-paiement';
import { libelleMode } from '../../shared/format/libelles';
import { FcfaPipe } from '../../shared/format/pipes';
import { ActionsPanneau } from '../../shared/ui/actions-panneau';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Icone } from '../../shared/ui/icone';
import { SuiviSaisie } from '../../shared/ui/saisie-en-cours';

/**
 * Le formulaire d'encaissement d'une inscription : le mode, le montant reçu et, sauf pour les espèces,
 * la référence de la transaction ou du virement. Le même partout où l'on encaisse : le dossier d'une inscription et l'assistant
 * « Faire un encaissement » de l'onglet Encaissements.
 * Le montant est prérempli avec ce qui reste dû ; un montant plus élevé devient une avance.
 */
@Component({
  selector: 'shwo-formulaire-encaissement',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ActionsPanneau, Bouton, Champ, FcfaPipe, Icone, ReactiveFormsModule, SuiviSaisie],
  template: `
    <ng-template shwoActionsPanneau>
      <button shwoBouton variante="secondaire" type="button" (click)="annuler.emit()">{{ libelleAnnuler() }}</button>
      <button shwoBouton type="submit" form="formulaire-encaissement" [chargement]="envoi()">Encaisser</button>
    </ng-template>

    <form id="formulaire-encaissement" class="formulaire" [formGroup]="formulaire" [shwoSaisie]="formulaire" (ngSubmit)="encaisser()" novalidate>
      @if (titre()) {
        <h2>{{ titre() }}</h2>
      }
      @if (erreur(); as message) {
        <p class="etat etat--erreur" role="alert">
          <shwo-icone [icone]="icones.alerte" taille="1.15em" />
          <span>{{ message }}</span>
        </p>
      }

      <fieldset class="formulaire__choix">
        <legend>Mode de paiement</legend>
        <div class="formulaire__options">
          @for (m of modes(); track m) {
            <label class="option">
              <input type="radio" formControlName="mode" [value]="m" />
              {{ libelleMode(m) }}
            </label>
          }
        </div>
      </fieldset>

      <div class="formulaire__ligne">
        <shwo-champ
          libelle="Montant (FCFA)"
          pour="montant"
          [aide]="resteAPayer() > 0 ? 'Reste à payer : ' + (resteAPayer() | fcfa) : 'À jour : ce paiement sera une avance.'"
          [erreur]="erreurMontant()"
        >
          <input id="montant" type="number" inputmode="numeric" min="1" step="1" formControlName="montant" aria-describedby="montant-message" />
        </shwo-champ>
        @if (avecReference()) {
          <shwo-champ
            libelle="Référence"
            pour="reference"
            [erreur]="erreurReference()"
          >
            <input id="reference" [placeholder]="exempleReference()" formControlName="reference" autocomplete="off" spellcheck="false" aria-describedby="reference-message" />
          </shwo-champ>
        }
      </div>
    </form>
  `,
  styles: `
    h2 { font-size: var(--taille-l); }
  `,
})
export class FormulaireEncaissement implements OnInit {
  readonly inscriptionId = input.required<string>();
  /** Ce qui reste dû : prérempli dans le montant, et rappelé sous le champ. */
  readonly resteAPayer = input.required<number>();
  readonly titre = input<string | null>(null);
  readonly libelleAnnuler = input('Annuler');
  readonly encaisse = output<PaiementEnregistre>();
  readonly annuler = output<void>();

  private readonly api = inject(InscriptionsApi);
  protected readonly icones = { alerte: CircleAlert };
  private readonly moyens = inject(MoyensPaiement);
  protected readonly modes = this.moyens.acceptes;
  protected readonly libelleMode = libelleMode;

  protected readonly envoi = signal(false);
  protected readonly tentee = signal(false);
  protected readonly erreur = signal<string | null>(null);

  protected readonly formulaire = inject(FormBuilder).nonNullable.group({
    montant: [null as number | null, [Validators.required, Validators.min(1)]],
    mode: ['Especes' as ModePaiement],
    reference: [''],
  });
  private readonly mode = signal<ModePaiement>('Especes');
  protected readonly avecReference = computed(() => demandeReference(this.mode()));
  protected readonly exempleReference = computed(() => exempleReference(this.mode()));

  constructor() {
    this.formulaire.controls.mode.valueChanges.subscribe((m) => this.mode.set(m));
    void this.moyens.actualiser();
    // Le mode choisi vient d'être désactivé : on passe au premier qui reste.
    effect(() => {
      if (!this.modes().includes(this.mode())) {
        this.formulaire.controls.mode.setValue(this.modes()[0]);
      }
    });
  }

  ngOnInit(): void {
    this.formulaire.reset({ montant: this.resteAPayer() || null, mode: this.modes()[0], reference: '' });
  }

  protected erreurMontant(): string | null {
    const champ = this.formulaire.controls.montant;
    if (!this.tentee() || champ.valid) return null;
    return champ.hasError('required') ? 'Saisissez le montant reçu.' : 'Le montant doit être supérieur à zéro.';
  }

  protected erreurReference(): string | null {
    return this.tentee() ? erreurDeReference(this.mode(), this.formulaire.controls.reference.value) : null;
  }

  protected async encaisser(): Promise<void> {
    this.tentee.set(true);
    this.erreur.set(null);
    if (this.formulaire.invalid || this.erreurReference()) return;

    const { montant, mode, reference } = this.formulaire.getRawValue();
    if (montant === null) return;
    if (!Number.isInteger(montant)) {
      this.erreur.set('Le FCFA n’a pas de centimes : saisissez un nombre entier.');
      return;
    }

    this.envoi.set(true);
    try {
      const resultat = await this.api.encaisser(this.inscriptionId(), {
        montant,
        mode,
        reference: demandeReference(mode) ? reference.trim() : null,
      });
      this.encaisse.emit(resultat);
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }
}
