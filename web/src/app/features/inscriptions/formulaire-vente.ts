import { ChangeDetectionStrategy, Component, DestroyRef, computed, effect, inject, input, output, resource, signal, untracked } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { toSignal } from '@angular/core/rxjs-interop';
import { CircleAlert } from 'lucide';
import { DocumentsApi } from '../../core/api/documents-api';
import { InscriptionsApi } from '../../core/api/inscriptions-api';
import { lireProbleme } from '../../core/api/problemes';
import { EnvoiPerdu, EnvoiVerifie } from '../../core/envoi-verifie';
import { Niveau, NouvelleVente, Paiement, VenteEnregistree } from '../../core/modeles';
import { MoyensPaiement, demandeReference, erreurDeReference, exempleReference } from '../../core/moyens-paiement';
import { Notifications } from '../../core/notifications';
import { surveillerReferencePartagee } from '../../core/reference-partagee';
import { Referentiel } from '../../core/referentiel';
import { QUANTITE_MAX_VENTE, aVendre, erreurDeQuantite, etatStock, exemplaires, rattachement } from '../documents/stock';
import { libelleMode } from '../../shared/format/libelles';
import { FcfaPipe } from '../../shared/format/pipes';
import { ActionsPanneau } from '../../shared/ui/actions-panneau';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { Pastille } from '../../shared/ui/pastille';
import { SuiviSaisie } from '../../shared/ui/saisie-en-cours';

/**
 * La vente comptant d'un document à l'apprenant d'une inscription : le manuel de son cours est proposé en premier,
 * avec le stock du site. Les exemplaires sortent du stock dès l'enregistrement, et la vente a son propre reçu.
 * Ses boutons se placent dans l'en-tête du panneau, qui prévient aussi avant d'abandonner une saisie.
 * Le même formulaire dans le dossier d'une inscription et à la dernière étape de « Nouvelle inscription ».
 */
@Component({
  selector: 'shwo-formulaire-vente',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ActionsPanneau, Bouton, Champ, Chargement, FcfaPipe, Icone, Pastille, ReactiveFormsModule, SuiviSaisie],
  template: `
    <ng-template shwoActionsPanneau>
      <button shwoBouton variante="secondaire" type="button" (click)="annuler.emit()">{{ libelleAnnuler() }}</button>
      @if (proposes().length > 0) {
        <button shwoBouton type="submit" form="formulaire-vente" [chargement]="envoi()" [desactive]="!choisi()">
          {{ partagee.avertissement() ? 'Vendre quand même' : 'Vendre' }}
        </button>
      }
    </ng-template>

    <form id="formulaire-vente" class="formulaire vente" [formGroup]="formulaire" [shwoSaisie]="formulaire" (ngSubmit)="vendre()" novalidate>
      @if (erreur(); as message) {
        <p class="etat etat--erreur" role="alert">
          <shwo-icone [icone]="icones.alerte" taille="1.15em" />
          <span>{{ message }}</span>
        </p>
      }

      @if (partagee.avertissement(); as message) {
        <p class="etat etat--attention" role="alert">
          <shwo-icone [icone]="icones.alerte" taille="1.15em" />
          <span>{{ message }}</span>
        </p>
      }

      @if (catalogue.isLoading() && !catalogue.hasValue()) {
        <shwo-chargement forme="ligne" libelle="Chargement des documents…" />
      } @else if (proposes().length === 0) {
        <p class="formulaire__aide">Aucun document au catalogue.</p>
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
                  } @else if (compris().includes(p.document.id)) {
                    <shwo-pastille ton="neutre">Compris dans les frais</shwo-pastille>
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
            @for (m of modes(); track m) {
              <label class="option">
                <input type="radio" formControlName="mode" [value]="m" />
                {{ libelleMode(m) }}
              </label>
            }
          </div>
        </fieldset>

        @if (avecReference()) {
          <div class="formulaire__ligne">
            <shwo-champ
              libelle="Référence"
              pour="reference-vente"
              [erreur]="erreurReference()"
            >
              <input id="reference-vente" [placeholder]="exempleReference()" formControlName="reference" autocomplete="off" spellcheck="false"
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
  /** Le paiement de cours fait juste avant : la vente reprend son règlement et rejoint sa facture. */
  readonly paiement = input<Paiement | null>(null);
  /** Les documents déjà compris dans les frais : on peut les vendre (un livre perdu), mais on ne les propose pas d'avance. */
  readonly compris = input<readonly string[]>([]);
  readonly libelleAnnuler = input('Annuler');
  readonly vendu = output<VenteEnregistree>();
  readonly annuler = output<void>();

  private readonly documentsApi = inject(DocumentsApi);
  private readonly inscriptionsApi = inject(InscriptionsApi);
  private readonly envoiVerifie = inject(EnvoiVerifie);
  private readonly notifications = inject(Notifications);
  protected readonly referentiel = inject(Referentiel);
  protected readonly icones = { alerte: CircleAlert };
  private readonly moyens = inject(MoyensPaiement);
  protected readonly modes = this.moyens.acceptes;
  protected readonly libelleMode = libelleMode;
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
    mode: [this.modes()[0]],
    reference: [''],
  });
  protected readonly partagee = surveillerReferencePartagee(this.formulaire.controls);
  private readonly valeurs = toSignal(this.formulaire.valueChanges, { initialValue: this.formulaire.getRawValue() });
  private readonly mode = computed(() => this.valeurs().mode ?? this.modes()[0]);
  protected readonly avecReference = computed(() => demandeReference(this.mode()));
  protected readonly exempleReference = computed(() => exempleReference(this.mode()));
  protected readonly choisi = computed(() => this.proposes().find((p) => p.document.id === this.valeurs().documentId) ?? null);
  protected readonly quantiteMax = computed(() => Math.min(this.choisi()?.quantite ?? QUANTITE_MAX_VENTE, QUANTITE_MAX_VENTE));
  protected readonly total = computed(() => {
    const choisi = this.choisi();
    const quantite = this.valeurs().quantite ?? 0;
    return choisi && Number.isInteger(quantite) && quantite > 0 ? choisi.document.prix * quantite : null;
  });

  /** Le panneau a pu être fermé pendant qu'on attendait le retour de la connexion. */
  private quitte = false;

  constructor() {
    inject(DestroyRef).onDestroy(() => (this.quitte = true));
    void this.referentiel.charger().catch(() => undefined);
    void this.moyens.actualiser();
    // Le mode choisi vient d'être désactivé : on passe au premier qui reste.
    effect(() => {
      if (!this.modes().includes(this.mode())) {
        this.formulaire.controls.mode.setValue(this.modes()[0]);
      }
    });
    // Le cours vient d'être payé : le plus souvent, le manuel est dans la même somme.
    effect(() => {
      const paiement = this.paiement();
      if (paiement) {
        untracked(() => this.formulaire.patchValue({ mode: paiement.mode, reference: paiement.reference ?? '' }));
      }
    });
    // Le manuel du cours, s'il est en stock, est choisi d'avance : le cas le plus courant se fait en un clic.
    effect(() => {
      const premier = this.affiches().find((p) => p.quantite > 0 && !this.compris().includes(p.document.id));
      if (premier && !this.formulaire.controls.documentId.value) {
        this.formulaire.controls.documentId.setValue(premier.document.id);
      }
    });
  }

  protected aideQuantite(): string {
    const choisi = this.choisi();
    return choisi ? `Stock : ${choisi.quantite}` : '';
  }

  protected erreurQuantite(): string | null {
    return this.tentee() ? erreurDeQuantite(this.formulaire.controls.quantite.value, this.choisi()?.quantite ?? QUANTITE_MAX_VENTE) : null;
  }

  protected erreurReference(): string | null {
    return this.tentee() ? erreurDeReference(this.mode(), this.formulaire.controls.reference.value) : null;
  }

  protected async vendre(): Promise<void> {
    this.tentee.set(true);
    this.erreur.set(null);
    const choisi = this.choisi();
    if (!choisi || this.erreurQuantite() || this.erreurReference()) return;

    const { quantite, mode, reference } = this.formulaire.getRawValue();
    const paiement = this.paiement();
    this.envoi.set(true);
    try {
      const resultat = await this.enregistrer({
        documentId: choisi.document.id,
        quantite: quantite!,
        mode,
        reference: demandeReference(mode) ? reference.trim() : null,
        ...(paiement && { paiementId: paiement.id }),
        ...(this.partagee.avertissement() && { referencePartagee: true }),
      });
      if (this.quitte) {
        this.notifications.afficher(`Vente enregistrée. Reçu ${resultat.numeroRecu}.`);
      } else {
        this.vendu.emit(resultat);
      }
    } catch (e) {
      if (e instanceof EnvoiPerdu) {
        const message = 'La vente n’a pas été enregistrée à cause de la coupure. Vous pouvez la refaire.';
        this.erreur.set(message);
        if (this.quitte) this.notifications.afficher(message, 'erreur');
        return;
      }
      const probleme = lireProbleme(e);
      if (this.partagee.aConfirmer(probleme)) return;
      this.erreur.set(probleme.detail ?? probleme.title);
      // Le stock a pu changer entre-temps (un autre guichet) : on le relit.
      this.catalogue.reload();
    } finally {
      this.envoi.set(false);
    }
  }

  /** Comme pour un paiement : après une coupure, on cherche la vente dans le dossier avant de laisser recommencer. */
  private enregistrer(vente: NouvelleVente): Promise<VenteEnregistree> {
    const id = this.inscriptionId();
    return this.envoiVerifie.executer({
      lire: async (attendreLeRetour) => (await this.inscriptionsApi.obtenir(id, { attendreLeRetour })).ventes,
      envoyer: () => this.inscriptionsApi.vendre(id, vente),
      estLeMeme: (v) =>
        !v.estAnnulee && v.documentId === vente.documentId && v.quantite === vente.quantite && v.mode === vente.mode &&
        (v.reference ?? null) === vente.reference,
      retrouver: async (v) => {
        const document = (await this.documentsApi.lister()).find((d) => d.id === v.documentId);
        const stockRestant = document?.stocks.find((s) => s.siteId === this.siteId())?.quantite ?? 0;
        return { venteId: v.id, numeroRecu: v.numeroRecu, montant: v.montant, stockRestant };
      },
      interrompu: () =>
        this.erreur.set('Connexion coupée pendant la vente. Ne la refaites pas : Shwo vérifie dès le retour si elle est passée.'),
    });
  }
}
