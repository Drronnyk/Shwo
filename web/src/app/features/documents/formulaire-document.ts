import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, output, signal, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { CircleAlert } from 'lucide';
import { DocumentsApi } from '../../core/api/documents-api';
import { lireProbleme } from '../../core/api/problemes';
import { DocumentVendu, Niveau, SaisieDocument } from '../../core/modeles';
import { Referentiel } from '../../core/referentiel';
import { ActionsPanneau } from '../../shared/ui/actions-panneau';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { ChampPhoto } from '../../shared/ui/champ-photo';
import { Icone } from '../../shared/ui/icone';
import { SuiviSaisie } from '../../shared/ui/saisie-en-cours';

/**
 * Le formulaire d'un document du catalogue, pour le créer ou le corriger : titre, prix,
 * et facultativement la langue et le niveau (le niveau se choisit parmi ceux de la langue).
 */
@Component({
  selector: 'shwo-formulaire-document',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ActionsPanneau, Bouton, Champ, ChampPhoto, Icone, ReactiveFormsModule, SuiviSaisie],
  template: `
    <ng-template shwoActionsPanneau>
      <button shwoBouton variante="secondaire" type="button" (click)="annuler.emit()">Annuler</button>
      <button shwoBouton type="submit" form="formulaire-document" [chargement]="envoi()">{{ document() ? 'Enregistrer' : 'Ajouter au catalogue' }}</button>
    </ng-template>

    <form id="formulaire-document" [formGroup]="formulaire" [shwoSaisie]="formulaire" (ngSubmit)="enregistrer()" novalidate>
      @if (erreur(); as message) {
        <p class="etat etat--erreur formulaire__erreur" role="alert">
          <shwo-icone [icone]="icones.alerte" taille="1.15em" />
          <span>{{ message }}</span>
        </p>
      }

      <p class="formulaire__legende"><span aria-hidden="true">*</span> Champ obligatoire</p>

      <section class="chapitre" aria-labelledby="chapitre-document">
        <h3 id="chapitre-document" class="chapitre__titre">Document</h3>
        <div class="formulaire__colonne">
          <shwo-champ-photo sujet="documents" [id]="document()?.id" [version]="document()?.photoModifieeLe" />
          <shwo-champ libelle="Titre" pour="document-titre" [obligatoire]="true" [erreur]="erreurChamp('titre')">
            <input id="document-titre" formControlName="titre" placeholder="Ex. Menschen A1" aria-required="true" aria-describedby="document-titre-message" />
          </shwo-champ>
          <shwo-champ libelle="Prix (FCFA)" pour="document-prix" [obligatoire]="true" [erreur]="erreurChamp('prix')">
            <input id="document-prix" type="number" inputmode="numeric" min="1" step="1" formControlName="prix"
                   placeholder="Ex. 15000" aria-required="true" aria-describedby="document-prix-message" />
          </shwo-champ>
        </div>
      </section>

      <section class="chapitre" aria-labelledby="chapitre-cours">
        <h3 id="chapitre-cours" class="chapitre__titre">Cours</h3>
        <div class="formulaire__ligne">
          <shwo-champ libelle="Langue" pour="document-langue">
            <select id="document-langue" formControlName="langueId">
              <option value="">Toutes</option>
              @for (l of referentiel.langues(); track l.id) {
                <option [value]="l.id">{{ l.nom }}</option>
              }
            </select>
          </shwo-champ>
          <shwo-champ libelle="Niveau" pour="document-niveau">
            <select id="document-niveau" formControlName="niveau">
              <option value="">Tous</option>
              @for (n of niveaux(); track n) {
                <option [value]="n">{{ n }}</option>
              }
            </select>
          </shwo-champ>
        </div>
      </section>
    </form>
  `,
})
export class FormulaireDocument implements OnInit {
  /** Le document à corriger ; null pour en créer un. */
  readonly document = input<DocumentVendu | null>(null);
  readonly enregistre = output<DocumentVendu>();
  readonly annuler = output<void>();

  private readonly api = inject(DocumentsApi);
  protected readonly referentiel = inject(Referentiel);
  private readonly fb = inject(FormBuilder).nonNullable;
  protected readonly icones = { alerte: CircleAlert };

  protected readonly formulaire = this.fb.group({
    titre: ['', [Validators.required, Validators.maxLength(150)]],
    prix: [null as number | null, [Validators.required, Validators.min(1), Validators.max(10_000_000), Validators.pattern(/^\d+$/)]],
    langueId: [''],
    niveau: [{ value: '', disabled: true }],
  });

  private readonly langueId = toSignal(this.formulaire.controls.langueId.valueChanges, { initialValue: '' });
  protected readonly langueChoisie = computed(() => this.referentiel.langues().find((l) => l.id === this.langueId()) ?? null);
  /** Les niveaux que la langue choisie propose. */
  protected readonly niveaux = computed<Niveau[]>(() => this.langueChoisie()?.niveaux.map((n) => n.niveau) ?? []);

  private readonly photo = viewChild.required(ChampPhoto);
  protected readonly tentee = signal(false);
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);

  constructor() {
    // Sans langue, pas de niveau ; changer de langue efface un niveau qu'elle ne propose pas.
    this.formulaire.controls.langueId.valueChanges.subscribe((langueId) => {
      const niveau = this.formulaire.controls.niveau;
      if (!langueId) {
        niveau.setValue('');
        niveau.disable();
        return;
      }
      niveau.enable();
      const proposes = this.referentiel.langues().find((l) => l.id === langueId)?.niveaux.map((n) => n.niveau) ?? [];
      if (niveau.value && !proposes.includes(niveau.value as Niveau)) {
        niveau.setValue('');
      }
    });
  }

  ngOnInit(): void {
    const document = this.document();
    if (document) {
      this.formulaire.patchValue({ titre: document.titre, prix: document.prix, langueId: document.langueId ?? '' });
      this.formulaire.controls.niveau.setValue(document.niveau ?? '');
    }
  }

  protected erreurChamp(nom: 'titre' | 'prix'): string | null {
    const champ = this.formulaire.controls[nom];
    if (!(this.tentee() || champ.touched) || champ.valid) {
      return null;
    }
    if (nom === 'titre') {
      return champ.hasError('required') ? 'Saisissez le titre du document.' : 'Le titre ne peut pas dépasser 150 caractères.';
    }
    return champ.hasError('required') ? 'Saisissez le prix d’un exemplaire.' : 'Saisissez un prix en francs, sans centimes, d’au moins 1 FCFA.';
  }

  protected async enregistrer(): Promise<void> {
    this.tentee.set(true);
    this.erreur.set(null);
    if (this.formulaire.invalid) {
      return;
    }

    const v = this.formulaire.getRawValue();
    const saisie: SaisieDocument = {
      titre: v.titre.trim(),
      prix: Number(v.prix),
      langueId: v.langueId || null,
      niveau: v.langueId && v.niveau ? (v.niveau as Niveau) : null,
    };

    this.envoi.set(true);
    try {
      const document = this.document();
      const apres = document ? await this.api.modifier(document.id, saisie) : await this.api.creer(saisie);
      this.enregistre.emit({ ...apres, photoModifieeLe: await this.photo().enregistrer(apres.id) });
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }
}
