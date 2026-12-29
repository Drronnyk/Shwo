import { ChangeDetectionStrategy, Component, computed, inject, input, output, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { CircleAlert } from 'lucide';
import { lireProbleme } from '../../core/api/problemes';
import { VentesApi } from '../../core/api/ventes-api';
import { Acheteur } from '../../core/modeles';
import {
  INDICATIF_PAR_DEFAUT, erreurDeTelephone, exempleTelephone, telephoneInternational, telephoneValide,
} from '../../shared/format/indicatifs';
import { ActionsPanneau } from '../../shared/ui/actions-panneau';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Icone } from '../../shared/ui/icone';
import { SuiviSaisie } from '../../shared/ui/saisie-en-cours';
import { SelecteurIndicatif } from '../../shared/ui/selecteur-indicatif';

/**
 * Le formulaire réduit d'une personne venue acheter un livre sans suivre de cours : de quoi la nommer sur le reçu
 * et la retrouver. Elle n'est pas comptée parmi les apprenants.
 */
@Component({
  selector: 'shwo-formulaire-client',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ActionsPanneau, Bouton, Champ, Icone, ReactiveFormsModule, SelecteurIndicatif, SuiviSaisie],
  template: `
    <ng-template shwoActionsPanneau>
      <button shwoBouton variante="secondaire" type="button" (click)="annuler.emit()">Annuler</button>
      <button shwoBouton type="submit" form="formulaire-client" [chargement]="envoi()">Créer et continuer</button>
    </ng-template>

    <form id="formulaire-client" class="formulaire" [formGroup]="formulaire" [shwoSaisie]="formulaire" (ngSubmit)="enregistrer()" novalidate>
      @if (erreur(); as message) {
        <p class="etat etat--erreur" role="alert">
          <shwo-icone [icone]="icones.alerte" taille="1.15em" />
          <span>{{ message }}</span>
        </p>
      }
      <div class="formulaire__ligne">
        <shwo-champ libelle="Prénom" pour="client-prenom" [obligatoire]="true" [erreur]="erreurChamp('prenom')">
          <input id="client-prenom" formControlName="prenom" autocomplete="off" maxlength="100" aria-required="true" aria-describedby="client-prenom-message" />
        </shwo-champ>
        <shwo-champ libelle="Nom" pour="client-nom" [obligatoire]="true" [erreur]="erreurChamp('nom')">
          <input id="client-nom" formControlName="nom" autocomplete="off" maxlength="100" aria-required="true" aria-describedby="client-nom-message" />
        </shwo-champ>
      </div>
      <shwo-champ libelle="Téléphone" pour="client-telephone" [obligatoire]="true" [erreur]="erreurTelephone()">
        <div class="telephone">
          <shwo-selecteur-indicatif formControlName="indicatif" />
          <input id="client-telephone" type="tel" inputmode="tel" formControlName="telephone" autocomplete="off"
                 [placeholder]="exemple()" aria-required="true" aria-describedby="client-telephone-message" />
        </div>
      </shwo-champ>
    </form>
  `,
})
export class FormulaireClient {
  readonly siteId = input.required<string>();
  readonly cree = output<Acheteur>();
  readonly annuler = output<void>();

  private readonly api = inject(VentesApi);
  protected readonly icones = { alerte: CircleAlert };
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);
  private readonly tentee = signal(false);

  protected readonly formulaire = inject(FormBuilder).nonNullable.group(
    {
      prenom: ['', [Validators.required, Validators.pattern(/\S/)]],
      nom: ['', [Validators.required, Validators.pattern(/\S/)]],
      indicatif: [INDICATIF_PAR_DEFAUT],
      telephone: ['', Validators.required],
    },
    { validators: telephoneValide },
  );
  private readonly valeurs = toSignal(this.formulaire.valueChanges, { initialValue: this.formulaire.getRawValue() });
  protected readonly exemple = computed(() => exempleTelephone(this.valeurs().indicatif ?? INDICATIF_PAR_DEFAUT));

  protected erreurChamp(nom: 'prenom' | 'nom'): string | null {
    return this.tentee() && this.formulaire.controls[nom].invalid
      ? { prenom: 'Saisissez le prénom.', nom: 'Saisissez le nom de famille.' }[nom]
      : null;
  }

  protected erreurTelephone(): string | null {
    const { indicatif, telephone } = this.formulaire.controls;
    return this.tentee() && (telephone.invalid || this.formulaire.hasError('telephone'))
      ? erreurDeTelephone(indicatif.value, telephone.value)
      : null;
  }

  protected async enregistrer(): Promise<void> {
    this.tentee.set(true);
    this.erreur.set(null);
    if (this.formulaire.invalid || this.envoi()) return;

    const { prenom, nom, indicatif, telephone } = this.formulaire.getRawValue();
    this.envoi.set(true);
    try {
      this.cree.emit(await this.api.enregistrerClient({
        prenom: prenom.trim(), nom: nom.trim(), telephone: telephoneInternational(indicatif, telephone), siteId: this.siteId(),
      }));
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }
}
