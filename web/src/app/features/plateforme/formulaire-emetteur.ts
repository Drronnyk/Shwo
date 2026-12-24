import { ChangeDetectionStrategy, Component, OnInit, inject, input, output, signal } from '@angular/core';
import { FormBuilder, FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { CircleAlert } from 'lucide';
import { FacturesApi } from '../../core/api/factures-api';
import { lireProbleme } from '../../core/api/problemes';
import { EmetteurFactures } from '../../core/modeles';
import { ActionsPanneau } from '../../shared/ui/actions-panneau';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Icone } from '../../shared/ui/icone';
import { SuiviSaisie } from '../../shared/ui/saisie-en-cours';

/** Ce qui s'imprime en tête des factures, la TVA et la façon de payer. Un champ vide ne s'imprime pas. */
@Component({
  selector: 'shwo-formulaire-emetteur',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ActionsPanneau, Bouton, Champ, Icone, ReactiveFormsModule, SuiviSaisie],
  template: `
    <ng-template shwoActionsPanneau>
      <button shwoBouton variante="secondaire" type="button" (click)="annuler.emit()">Annuler</button>
      <button shwoBouton type="submit" form="formulaire-emetteur" [chargement]="envoi()">Enregistrer</button>
    </ng-template>

    <form id="formulaire-emetteur" class="formulaire" [formGroup]="formulaire" [shwoSaisie]="formulaire" (ngSubmit)="enregistrer()" novalidate>
      @if (erreur(); as message) {
        <p class="etat etat--erreur" role="alert"><shwo-icone [icone]="alerte" taille="1.15em" /><span>{{ message }}</span></p>
      }
      <shwo-champ libelle="Nom ou raison sociale" pour="emetteur-nom" [obligatoire]="true" [erreur]="formulaire.controls.nom.invalid ? 'Indiquez qui émet la facture.' : null">
        <input id="emetteur-nom" formControlName="nom" maxlength="100" autocomplete="off" aria-required="true" aria-describedby="emetteur-nom-message" />
      </shwo-champ>
      <shwo-champ libelle="Adresse" pour="emetteur-adresse">
        <input id="emetteur-adresse" formControlName="adresse" maxlength="200" autocomplete="off" />
      </shwo-champ>
      <div class="formulaire__ligne">
        <shwo-champ libelle="Téléphone" pour="emetteur-telephone">
          <input id="emetteur-telephone" type="tel" formControlName="telephone" maxlength="200" autocomplete="off" />
        </shwo-champ>
        <shwo-champ libelle="E-mail" pour="emetteur-email" [erreur]="formulaire.controls.email.invalid ? 'Cette adresse e-mail n’est pas valide.' : null">
          <input id="emetteur-email" type="email" formControlName="email" maxlength="200" autocomplete="off" aria-describedby="emetteur-email-message" />
        </shwo-champ>
      </div>
      <div class="formulaire__ligne">
        <shwo-champ libelle="Numéro de contribuable" pour="emetteur-contribuable">
          <input id="emetteur-contribuable" formControlName="numeroContribuable" maxlength="200" autocomplete="off" />
        </shwo-champ>
        <shwo-champ
          libelle="TVA comprise, en %"
          pour="emetteur-tva"
          [erreur]="formulaire.controls.tauxTva.invalid ? 'Un taux entre 0 et 100, ou rien.' : null"
        >
          <input id="emetteur-tva" type="number" inputmode="decimal" min="0.01" max="99.99" step="0.01" formControlName="tauxTva" aria-describedby="emetteur-tva-message" />
        </shwo-champ>
      </div>
      <shwo-champ libelle="Comment régler" pour="emetteur-consignes">
        <textarea id="emetteur-consignes" rows="3" formControlName="consignesPaiement" maxlength="500" placeholder="Ex. Orange Money au 6 99 00 00 00, au nom de…" aria-describedby="emetteur-consignes-message"></textarea>
      </shwo-champ>
    </form>
  `,
})
export class FormulaireEmetteur implements OnInit {
  readonly emetteur = input.required<EmetteurFactures>();
  readonly enregistre = output<EmetteurFactures>();
  readonly annuler = output();

  private readonly api = inject(FacturesApi);
  protected readonly alerte = CircleAlert;
  protected readonly formulaire = inject(FormBuilder).nonNullable.group({
    nom: ['', Validators.required],
    adresse: '',
    telephone: '',
    email: ['', Validators.email],
    numeroContribuable: '',
    tauxTva: new FormControl<number | null>(null, [Validators.min(0.01), Validators.max(99.99)]),
    consignesPaiement: '',
  });
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);

  ngOnInit(): void {
    const e = this.emetteur();
    this.formulaire.setValue({
      nom: e.nom, adresse: e.adresse ?? '', telephone: e.telephone ?? '', email: e.email ?? '',
      numeroContribuable: e.numeroContribuable ?? '', tauxTva: e.tauxTva, consignesPaiement: e.consignesPaiement ?? '',
    });
  }

  protected async enregistrer(): Promise<void> {
    this.erreur.set(null);
    if (this.formulaire.invalid) {
      return;
    }
    const v = this.formulaire.getRawValue();
    this.envoi.set(true);
    try {
      this.enregistre.emit(await this.api.modifierEmetteur({
        nom: v.nom.trim(), adresse: v.adresse.trim() || null, telephone: v.telephone.trim() || null, email: v.email.trim() || null,
        numeroContribuable: v.numeroContribuable.trim() || null, tauxTva: v.tauxTva, consignesPaiement: v.consignesPaiement.trim() || null,
      }));
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }
}
