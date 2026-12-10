import { ChangeDetectionStrategy, Component, ElementRef, computed, inject, output, signal, viewChild } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { CircleAlert, Languages } from 'lucide';
import { LanguesApi } from '../../core/api/langues-api';
import { lireProbleme } from '../../core/api/problemes';
import { NIVEAUX } from '../../core/langues';
import { Langue } from '../../core/modeles';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Icone } from '../../shared/ui/icone';

/** Les drapeaux proposés d'un clic. Tout autre pays se tape en deux lettres. */
const DRAPEAUX = ['gb', 'us', 'fr', 'de', 'es', 'it', 'pt', 'nl', 'cn', 'jp', 'sa', 'ru'] as const;

/**
 * Des couleurs franches et distinctes, assez foncées pour porter un texte blanc et se lire sur la brume.
 * La langue garde sa couleur partout : carte, fiche, statistiques.
 */
export const COULEURS = ['#6439d2', '#1d4ed8', '#0f766e', '#b45309', '#be123c', '#7c3aed', '#047857', '#9d174d'] as const;

/**
 * La boîte « Ajouter une langue » ou « Modifier la langue » : nom, code, drapeau, couleur, description
 * et nombre d'échéances. À la création, les six niveaux du CECRL sont proposés à 12 semaines chacun :
 * on les ajuste ensuite dans l'onglet Niveaux.
 */
@Component({
  selector: 'shwo-boite-langue',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, Bouton, Champ, Icone],
  template: `
    <dialog #boite class="confirmation boite-langue" aria-labelledby="boite-langue-titre" (close)="fermee()">
      <form class="formulaire" [formGroup]="formulaire" (ngSubmit)="enregistrer()" novalidate>
        <h2 id="boite-langue-titre" class="confirmation__titre">
          {{ langue() ? 'Modifier ' + langue()!.nom : 'Ajouter une langue' }}
        </h2>

        @if (erreur(); as message) {
          <p class="etat etat--erreur" role="alert">
            <shwo-icone [icone]="icones.alerte" taille="1.15em" />
            <span>{{ message }}</span>
          </p>
        }

        <div class="formulaire__ligne">
          <shwo-champ libelle="Nom" pour="langue-nom" [obligatoire]="true"
            [erreur]="tentee() && formulaire.controls.nom.invalid ? 'Le nom est obligatoire.' : null">
            <input id="langue-nom" formControlName="nom" maxlength="50" autocomplete="off" placeholder="Anglais" />
          </shwo-champ>
          <shwo-champ libelle="Code" pour="langue-code" [obligatoire]="!langue()"
            [aide]="langue() ? 'Le code ne change pas.' : 'Deux lettres, ex. EN, DE'"
            [erreur]="tentee() && formulaire.controls.code.invalid ? 'Deux lettres, ex. EN.' : null">
            <input id="langue-code" formControlName="code" maxlength="2" autocomplete="off" class="boite-langue__code" />
          </shwo-champ>
        </div>

        <fieldset class="formulaire__choix">
          <legend>Drapeau</legend>
          <div class="boite-langue__drapeaux">
            @for (d of drapeaux; track d) {
              <button type="button" class="boite-langue__drapeau" [class.boite-langue__drapeau--choisi]="drapeau() === d"
                [attr.aria-pressed]="drapeau() === d" [attr.aria-label]="'Drapeau ' + d.toUpperCase()" (click)="choisirDrapeau(d)">
                <img [src]="'drapeaux/' + d + '.svg'" alt="" width="28" height="21" />
              </button>
            }
            <label class="boite-langue__autre">
              <span class="visuellement-cache">Autre pays, en deux lettres</span>
              <input class="saisie-compacte" formControlName="drapeau" maxlength="2" placeholder="Autre" autocomplete="off" />
            </label>
          </div>
        </fieldset>

        <fieldset class="formulaire__choix">
          <legend>Couleur</legend>
          <div class="boite-langue__couleurs">
            @for (c of couleurs; track c) {
              <button type="button" class="boite-langue__couleur" [style.background]="c"
                [class.boite-langue__couleur--choisie]="couleur() === c" [attr.aria-pressed]="couleur() === c"
                [attr.aria-label]="'Couleur ' + c" (click)="formulaire.controls.couleur.setValue(c)"></button>
            }
            <label class="boite-langue__perso">
              <span class="visuellement-cache">Autre couleur</span>
              <input type="color" formControlName="couleur" />
            </label>
          </div>
        </fieldset>

        <shwo-champ libelle="Description" pour="langue-description" [facultatif]="true" aide="Ce que l'on y apprend, pour qui.">
          <textarea id="langue-description" formControlName="description" rows="2" maxlength="500"></textarea>
        </shwo-champ>

        <shwo-champ libelle="Nombre d'échéances par niveau" pour="langue-echeances" [obligatoire]="true"
          aide="Combien de mensualités un apprenant paie pour un niveau. Les inscriptions déjà faites ne changent pas."
          [erreur]="tentee() && formulaire.controls.nombreEcheances.invalid ? 'Entre 1 et 24.' : null">
          <input id="langue-echeances" type="number" min="1" max="24" formControlName="nombreEcheances" />
        </shwo-champ>

        <div class="confirmation__actions">
          <button shwoBouton variante="discret" type="button" (click)="fermer()">Annuler</button>
          <button shwoBouton type="submit" [chargement]="envoi()">
            <shwo-icone [icone]="icones.langue" taille="1.1em" />
            {{ langue() ? 'Enregistrer' : 'Ajouter la langue' }}
          </button>
        </div>
      </form>
    </dialog>
  `,
  styles: `
    .boite-langue { width: min(36rem, calc(100vw - 2 * var(--e4))); max-height: calc(100vh - 2 * var(--e5)); overflow: auto; }
    .boite-langue__code { text-transform: uppercase; }
    .boite-langue__drapeaux, .boite-langue__couleurs { display: flex; flex-wrap: wrap; align-items: center; gap: var(--e2); }
    .boite-langue__drapeau {
      display: grid; place-items: center; padding: 6px; border: 1.5px solid var(--trait);
      border-radius: var(--rayon-controle); background: var(--surface); cursor: pointer;
    }
    .boite-langue__drapeau img { display: block; border-radius: 2px; }
    .boite-langue__drapeau--choisi { border-color: var(--amethyste); box-shadow: inset 0 0 0 1px var(--amethyste); background: var(--lavande); }
    .boite-langue__autre input { width: 5rem; text-transform: lowercase; }
    .boite-langue__couleur {
      width: 2rem; height: 2rem; border: 2px solid var(--surface); border-radius: 50%;
      box-shadow: 0 0 0 1.5px var(--trait); cursor: pointer;
    }
    .boite-langue__couleur--choisie { box-shadow: 0 0 0 2.5px var(--encre); }
    .boite-langue__perso input { width: 2.5rem; height: 2rem; padding: 0; border: 0; background: none; cursor: pointer; }
    button:focus-visible { outline: none; box-shadow: var(--focus); }
  `,
})
export class BoiteLangue {
  /** Après l'enregistrement : l'Id de la langue créée ou modifiée. */
  readonly enregistree = output<string>();

  private readonly api = inject(LanguesApi);
  private readonly boite = viewChild.required<ElementRef<HTMLDialogElement>>('boite');
  protected readonly icones = { alerte: CircleAlert, langue: Languages };
  protected readonly drapeaux = DRAPEAUX;
  protected readonly couleurs = COULEURS;

  protected readonly langue = signal<Langue | null>(null);
  protected readonly tentee = signal(false);
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);

  protected readonly formulaire = inject(FormBuilder).nonNullable.group({
    nom: ['', [Validators.required, Validators.maxLength(50)]],
    code: ['', [Validators.required, Validators.pattern(/^\s*[A-Za-z]{2}\s*$/)]],
    drapeau: [''],
    couleur: [COULEURS[0] as string],
    description: [''],
    nombreEcheances: [3, [Validators.required, Validators.min(1), Validators.max(24)]],
  });

  // Les valeurs suivies en signaux, pour l'état « choisi » des boutons.
  private readonly valeurs = signal(this.formulaire.getRawValue());
  protected readonly drapeau = computed(() => this.valeurs().drapeau.trim().toLowerCase());
  protected readonly couleur = computed(() => this.valeurs().couleur.toLowerCase());

  constructor() {
    this.formulaire.valueChanges.subscribe(() => this.valeurs.set(this.formulaire.getRawValue()));
  }

  /** Sans langue : création. Avec : modification (le code est alors figé). */
  ouvrir(langue: Langue | null = null): void {
    this.langue.set(langue);
    this.tentee.set(false);
    this.erreur.set(null);
    this.formulaire.reset({
      nom: langue?.nom ?? '',
      code: langue?.code.toUpperCase() ?? '',
      drapeau: langue?.drapeau ?? '',
      couleur: langue?.couleur ?? COULEURS[0],
      description: langue?.description ?? '',
      nombreEcheances: langue?.nombreEcheances ?? 3,
    });
    if (langue) {
      this.formulaire.controls.code.disable();
    } else {
      this.formulaire.controls.code.enable();
    }
    this.boite().nativeElement.showModal();
  }

  fermer(): void {
    this.boite().nativeElement.close();
  }

  protected fermee(): void {
    this.envoi.set(false);
  }

  protected choisirDrapeau(code: string): void {
    this.formulaire.controls.drapeau.setValue(code);
  }

  protected async enregistrer(): Promise<void> {
    this.tentee.set(true);
    this.erreur.set(null);
    if (this.formulaire.invalid) {
      return;
    }

    const v = this.formulaire.getRawValue();
    const saisie = {
      nom: v.nom.trim(),
      code: v.code.trim().toLowerCase(),
      drapeau: v.drapeau.trim().toLowerCase() || null,
      couleur: v.couleur || null,
      description: v.description.trim() || null,
      nombreEcheances: Number(v.nombreEcheances),
    };

    this.envoi.set(true);
    try {
      const existante = this.langue();
      const id = existante
        ? (await this.api.modifier(existante.id, saisie)).id
        : await this.api.creer({ ...saisie, niveaux: NIVEAUX.map((niveau) => ({ niveau, dureeSemaines: 12 })) });
      this.fermer();
      this.enregistree.emit(id);
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }
}
