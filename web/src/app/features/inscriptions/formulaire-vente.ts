import { ChangeDetectionStrategy, Component, computed, effect, inject, input, output, resource, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { toSignal } from '@angular/core/rxjs-interop';
import { CircleAlert } from 'lucide';
import { DocumentsApi } from '../../core/api/documents-api';
import { InscriptionsApi } from '../../core/api/inscriptions-api';
import { lireProbleme } from '../../core/api/problemes';
import { ModePaiement, Niveau, VenteEnregistree } from '../../core/modeles';
import { Referentiel } from '../../core/referentiel';
import { aVendre, etatStock, exemplaires, rattachement } from '../documents/stock';
import { FcfaPipe } from '../../shared/format/pipes';
import { ActionsPanneau } from '../../shared/ui/actions-panneau';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Icone } from '../../shared/ui/icone';
import { Pastille } from '../../shared/ui/pastille';
import { SuiviSaisie } from '../../shared/ui/saisie-en-cours';
import { MODES } from './formulaire-encaissement';

/** Au-delà, ce n'est plus une vente au guichet (la même limite que le serveur). */
export const QUANTITE_MAX_VENTE = 20;

/**
 * La vente comptant d'un document à l'apprenant d'une inscription : le manuel de son cours est proposé en premier,
 * avec le stock du site. Les exemplaires sortent du stock dès l'enregistrement, et la vente a son propre reçu.
 * Ses boutons se placent dans l'en-tête du panneau, qui prévient aussi avant d'abandonner une saisie.
 * Le même formulaire dans le dossier d'une inscription et à la dernière étape de « Nouvelle inscription ».
 */
@Component({
  selector: 'shwo-formulaire-vente',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ActionsPanneau, Bouton, Champ, FcfaPipe, Icone, Pastille, ReactiveFormsModule, SuiviSaisie],
  template: `
    <ng-template shwoActionsPanneau>
      <button shwoBouton variante="secondaire" type="button" (click)="annuler.emit()">{{ libelleAnnuler() }}</button>
      @if (proposes().length > 0) {
        <button shwoBouton type="submit" form="formulaire-vente" [chargement]="envoi()" [desactive]="!choisi()">Vendre</button>
      }
    </ng-template>

    <form id="formulaire-vente" class="formulaire vente" [formGroup]="formulaire" [shwoSaisie]="formulaire" (ngSubmit)="vendre()" novalidate>
      @if (erreur(); as message) {
        <p class="etat etat--erreur" role="alert">
          <shwo-icone [icone]="icones.alerte" taille="1.15em" />
          <span>{{ message }}</span>
        </p>
      }

      @if (catalogue.isLoading() && !catalogue.hasValue()) {
        <p class="formulaire__aide">Chargement des documents…</p>
      } @else if (proposes().length === 0) {
        <p class="formulaire__aide">Aucun document au catalogue. Les documents s’ajoutent depuis l’onglet Documents.</p>
      } @else {
        <fieldset class="formulaire__choix">
          <legend>Document</legend>
          <ul class="vente__documents">
            @for (p of affiches(); track p.document.id) {
              <li>
                <label class="document-a-vendre" [class.document-a-vendre--epuise]="p.quantite === 0">
                  @if (p.quantite === 0) {
                    <input type="radio" name="document-epuise" disabled />
                  } @else {
                    <input type="radio" formControlName="documentId" [value]="p.document.id" />
                  }
                  <span class="document-a-vendre__textes">
                    <span class="document-a-vendre__titre">{{ p.document.titre }}</span>
                    <span class="document-a-vendre__detail">
                      {{ rattachement(p.document, referentiel.langues()) }} · {{ p.document.prix | fcfa }} · {{ exemplaires(p.quantite) }}
                    </span>
                  </span>
                  @if (p.quantite === 0) {
                    <shwo-pastille ton="alerte">Épuisé</shwo-pastille>
                  } @else if (p.conseille) {
                    <shwo-pastille ton="actif">Du cours</shwo-pastille>
                  } @else if (etatStock(p.quantite).ton === 'attente') {
                    <shwo-pastille ton="attente">Stock bas</shwo-pastille>
                  }
                </label>
              </li>
            }
          </ul>
          @if (autresCaches() > 0) {
            <button shwoBouton variante="discret" type="button" class="vente__autres" (click)="autresVisibles.set(true)">
              Autres langues ({{ autresCaches() }})
            </button>
          }
        </fieldset>

        <div class="formulaire__ligne">
          <shwo-champ libelle="Quantité" pour="quantite" [aide]="aideQuantite()" [erreur]="erreurQuantite()">
            <input id="quantite" type="number" inputmode="numeric" min="1" step="1" [attr.max]="quantiteMax()"
                   formControlName="quantite" aria-describedby="quantite-message" />
          </shwo-champ>
        </div>

        <fieldset class="formulaire__choix">
          <legend>Mode de paiement</legend>
          <div class="formulaire__options">
            @for (m of modes; track m.valeur) {
              <label class="option">
                <input type="radio" formControlName="mode" [value]="m.valeur" />
                {{ m.libelle }}
              </label>
            }
          </div>
        </fieldset>

        @if (mobileMoney()) {
          <div class="formulaire__ligne">
            <shwo-champ
              libelle="Référence de la transaction"
              pour="reference-vente"
              aide="Elle figure dans le SMS de confirmation."
              [erreur]="erreurReference()"
            >
              <input id="reference-vente" formControlName="reference" autocomplete="off" spellcheck="false"
                     aria-describedby="reference-vente-message" />
            </shwo-champ>
          </div>
        }

        @if (total(); as t) {
          <p class="vente__total">À encaisser : <strong>{{ t | fcfa }}</strong></p>
        }
      }
    </form>
  `,
  styles: `
    .vente__documents {
      display: grid;
      gap: var(--e2);
      margin: var(--e2) 0 0;
      padding: 0;
      list-style: none;
    }

    .document-a-vendre {
      display: flex;
      align-items: center;
      gap: var(--e3);
      min-height: 3rem;
      padding: var(--e2) var(--e3);
      border: var(--filet) solid var(--trait);
      border-radius: var(--rayon-controle);
      background: var(--surface);
      cursor: pointer;
      transition: border-color var(--duree), background-color var(--duree);

      &:hover { border-color: color-mix(in srgb, var(--amethyste) 45%, var(--trait)); }
      &:has(input:checked) { border-color: var(--amethyste); background: var(--lavande); }
      &:has(input:focus-visible) { box-shadow: var(--focus); }

      input { accent-color: var(--amethyste); margin: 0; flex: none; }
    }

    .document-a-vendre--epuise {
      cursor: not-allowed;
      opacity: 0.7;
      &:hover { border-color: var(--trait); }
    }

    .document-a-vendre__textes {
      display: grid;
      flex: 1;
      min-width: 0;
    }

    .document-a-vendre__titre {
      font-weight: 600;
      color: var(--encre);
      overflow-wrap: anywhere;
    }

    .document-a-vendre__detail {
      font-size: var(--taille-s);
      color: var(--texte-doux);
    }

    .vente__total { font-size: var(--taille-m); }
    .vente__autres { justify-self: start; margin-top: var(--e2); }
  `,
})
export class FormulaireVente {
  readonly inscriptionId = input.required<string>();
  /** Le site de l'inscription : c'est son stock qui compte. */
  readonly siteId = input.required<string>();
  readonly langueId = input.required<string>();
  readonly niveau = input.required<Niveau>();
  readonly libelleAnnuler = input('Annuler');
  readonly vendu = output<VenteEnregistree>();
  readonly annuler = output<void>();

  private readonly documentsApi = inject(DocumentsApi);
  private readonly inscriptionsApi = inject(InscriptionsApi);
  protected readonly referentiel = inject(Referentiel);
  protected readonly icones = { alerte: CircleAlert };
  protected readonly modes = MODES;
  protected readonly rattachement = rattachement;
  protected readonly exemplaires = exemplaires;
  protected readonly etatStock = etatStock;

  protected readonly envoi = signal(false);
  protected readonly tentee = signal(false);
  protected readonly erreur = signal<string | null>(null);

  protected readonly catalogue = resource({ loader: () => this.documentsApi.lister() });
  protected readonly proposes = computed(() =>
    this.catalogue.hasValue() ? aVendre(this.catalogue.value(), this.siteId(), this.langueId(), this.niveau()) : [],
  );

  /** Les documents des autres langues n'encombrent pas la liste : on les affiche à la demande. */
  protected readonly autresVisibles = signal(false);
  protected readonly affiches = computed(() => {
    const proposes = this.proposes();
    const duCours = proposes.filter((p) => !p.autreLangue);
    return this.autresVisibles() || duCours.length === 0 ? proposes : duCours;
  });
  protected readonly autresCaches = computed(() => this.proposes().length - this.affiches().length);

  protected readonly formulaire = inject(FormBuilder).nonNullable.group({
    documentId: ['', Validators.required],
    quantite: [1 as number | null, [Validators.required, Validators.min(1)]],
    mode: ['Especes' as ModePaiement],
    reference: ['', Validators.maxLength(50)],
  });
  private readonly valeurs = toSignal(this.formulaire.valueChanges, { initialValue: this.formulaire.getRawValue() });
  protected readonly mobileMoney = computed(() => (this.valeurs().mode ?? 'Especes') !== 'Especes');
  protected readonly choisi = computed(() => this.proposes().find((p) => p.document.id === this.valeurs().documentId) ?? null);
  protected readonly quantiteMax = computed(() => Math.min(this.choisi()?.quantite ?? QUANTITE_MAX_VENTE, QUANTITE_MAX_VENTE));
  protected readonly total = computed(() => {
    const choisi = this.choisi();
    const quantite = this.valeurs().quantite ?? 0;
    return choisi && Number.isInteger(quantite) && quantite > 0 ? choisi.document.prix * quantite : null;
  });

  constructor() {
    void this.referentiel.charger().catch(() => undefined);
    // Le manuel du cours, s'il est en stock, est choisi d'avance : le cas le plus courant se fait en un clic.
    effect(() => {
      const premier = this.affiches().find((p) => p.quantite > 0);
      if (premier && !this.formulaire.controls.documentId.value) {
        this.formulaire.controls.documentId.setValue(premier.document.id);
      }
    });
  }

  protected aideQuantite(): string {
    const choisi = this.choisi();
    return choisi ? `${exemplaires(choisi.quantite)} dans le site.` : 'Choisissez d’abord le document.';
  }

  protected erreurQuantite(): string | null {
    if (!this.tentee()) return null;
    const quantite = this.formulaire.controls.quantite.value;
    if (quantite === null || !Number.isInteger(quantite) || quantite < 1) return 'Saisissez un nombre entier d’exemplaires, au moins 1.';
    if (quantite > this.quantiteMax()) {
      return quantite > QUANTITE_MAX_VENTE
        ? `Au guichet, ${QUANTITE_MAX_VENTE} exemplaires au plus par vente.`
        : `Il n’en reste que ${this.quantiteMax()} dans le site.`;
    }
    return null;
  }

  protected erreurReference(): string | null {
    if (!this.tentee() || !this.mobileMoney()) return null;
    return this.formulaire.controls.reference.value.trim()
      ? null
      : 'Recopiez la référence du SMS de confirmation : elle permet de retrouver la transaction.';
  }

  protected async vendre(): Promise<void> {
    this.tentee.set(true);
    this.erreur.set(null);
    const choisi = this.choisi();
    if (!choisi || this.erreurQuantite() || this.erreurReference()) return;

    const { quantite, mode, reference } = this.formulaire.getRawValue();
    this.envoi.set(true);
    try {
      const resultat = await this.inscriptionsApi.vendre(this.inscriptionId(), {
        documentId: choisi.document.id,
        quantite: quantite!,
        mode,
        reference: mode === 'Especes' ? null : reference.trim(),
      });
      this.vendu.emit(resultat);
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
      // Le stock a pu changer entre-temps (un autre guichet) : on le relit.
      this.catalogue.reload();
    } finally {
      this.envoi.set(false);
    }
  }
}
