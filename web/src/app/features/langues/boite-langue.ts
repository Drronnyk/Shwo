import { ChangeDetectionStrategy, Component, ElementRef, computed, inject, output, signal, viewChild } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { CircleAlert, Languages, Plus, Search } from 'lucide';
import { LanguesApi } from '../../core/api/langues-api';
import { lireProbleme } from '../../core/api/problemes';
import { CATALOGUE_LANGUES, LangueCatalogue, codeDepuisNom, drapeauxRestants } from '../../core/catalogue-langues';
import { NIVEAUX } from '../../core/langues';
import { Langue } from '../../core/modeles';
import { Referentiel } from '../../core/referentiel';
import { SiteCourant } from '../../core/site-courant';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Icone } from '../../shared/ui/icone';

/**
 * Des couleurs franches et distinctes, assez foncées pour porter un texte blanc et se lire sur la brume.
 * La langue garde sa couleur partout : carte, fiche, statistiques.
 */
export const COULEURS = ['#6439d2', '#1d4ed8', '#0f766e', '#b45309', '#be123c', '#7c3aed', '#047857', '#9d174d'] as const;

/** « autre » : une langue hors du catalogue, dont on tape le nom et choisit le drapeau. */
type Choix = LangueCatalogue | 'autre' | null;

/**
 * La boîte « Ajouter une langue » ou « Modifier la langue ».
 * À la création, on choisit la langue dans le catalogue : le drapeau, le nom et le code vont ensemble.
 * « Autre langue » laisse taper le nom et choisir le drapeau parmi les pays restants.
 * Puis les frais d'inscription, la couleur et la description. La langue est ouverte sur le site où l'on travaille,
 * avec les six niveaux du CECRL à 12 semaines : on les ajuste ensuite dans la fiche.
 * À la modification, la langue (nom, code, drapeau) ne change pas : seulement ses frais, sa couleur et sa description.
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

        @if (langue(); as l) {
          <p class="boite-langue__identite">
            <img [src]="'drapeaux/' + l.drapeau + '.svg'" alt="" width="32" height="24" />
            <strong>{{ l.nom }}</strong>
            <span class="boite-langue__code">{{ l.code.toUpperCase() }}</span>
          </p>
        } @else {
          <fieldset class="formulaire__choix">
            <legend>Langue</legend>
            <div class="boite-langue__catalogue">
              @for (c of catalogue; track c.code) {
                <button type="button" class="boite-langue__langue" [class.boite-langue__langue--choisie]="choix() === c"
                  [attr.aria-pressed]="choix() === c" [disabled]="dejaCreee(c.code)" (click)="choisir(c)">
                  <img [src]="'drapeaux/' + c.drapeau + '.svg'" alt="" width="28" height="21" />
                  <span>{{ c.nom }}</span>
                  @if (dejaCreee(c.code)) {
                    <span class="boite-langue__deja">déjà ajoutée</span>
                  }
                </button>
              }
              <button type="button" class="boite-langue__langue" [class.boite-langue__langue--choisie]="choix() === 'autre'"
                [attr.aria-pressed]="choix() === 'autre'" (click)="choisir('autre')">
                <shwo-icone [icone]="icones.ajouter" taille="1.2em" />
                <span>Autre langue</span>
              </button>
            </div>
            @if (tentee() && !choix()) {
              <p class="choix__erreur" role="alert">Choisissez la langue à ajouter.</p>
            }
          </fieldset>

          @if (choix() === 'autre') {
            <div class="formulaire__ligne">
              <shwo-champ libelle="Nom de la langue" pour="langue-nom" [obligatoire]="true"
                [erreur]="tentee() && formulaire.controls.nom.invalid ? 'Le nom est obligatoire.' : null">
                <input id="langue-nom" formControlName="nom" maxlength="50" autocomplete="off" placeholder="Swahili"
                  (input)="nomTape()" />
              </shwo-champ>
              <shwo-champ libelle="Code" pour="langue-code" [obligatoire]="true" aide="Deux lettres, tirées du nom."
                [erreur]="tentee() && formulaire.controls.code.invalid ? 'Deux lettres, ex. SW.' : null">
                <input id="langue-code" formControlName="code" maxlength="2" autocomplete="off" class="boite-langue__code-saisie" />
              </shwo-champ>
            </div>

            <fieldset class="formulaire__choix">
              <legend>Drapeau</legend>
              <label class="boite-langue__recherche">
                <shwo-icone [icone]="icones.chercher" taille="1.05em" />
                <span class="visuellement-cache">Chercher un pays</span>
                <input type="search" placeholder="Chercher un pays" [value]="recherche()"
                  (input)="recherche.set($any($event.target).value)" />
              </label>
              <div class="boite-langue__drapeaux">
                @for (p of paysProposes(); track p.code) {
                  <button type="button" class="boite-langue__drapeau" [class.boite-langue__drapeau--choisi]="drapeau() === p.code"
                    [attr.aria-pressed]="drapeau() === p.code" [title]="p.nom" (click)="formulaire.controls.drapeau.setValue(p.code)">
                    <img [src]="'drapeaux/' + p.code + '.svg'" alt="" width="28" height="21" />
                    <span class="visuellement-cache">{{ p.nom }}</span>
                  </button>
                } @empty {
                  <p class="formulaire__aide">Aucun pays ne correspond.</p>
                }
              </div>
              @if (tentee() && !drapeau()) {
                <p class="choix__erreur" role="alert">Choisissez le drapeau de la langue.</p>
              }
            </fieldset>
          }
        }

        <shwo-champ libelle="Frais d'inscription" pour="langue-frais" [obligatoire]="true"
          aide="En FCFA, payés une seule fois au début de chaque inscription. 0 : aucuns."
          [erreur]="tentee() && formulaire.controls.frais.invalid ? 'Un montant entier, 0 ou plus.' : null">
          <input id="langue-frais" type="number" min="0" step="500" inputmode="numeric" formControlName="frais" />
        </shwo-champ>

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

        @if (!langue() && nomSite(); as site) {
          <p class="formulaire__aide">
            Elle sera ouverte sur le site {{ site }}, avec les niveaux A1 à C2 en 12 semaines.
            Vous les ajusterez, ainsi que les autres sites, dans sa fiche.
          </p>
        }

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
    .boite-langue { width: min(38rem, calc(100vw - 2 * var(--e4))); max-height: calc(100dvh - 2 * var(--e5)); overflow: auto; }
    .boite-langue__identite { display: flex; align-items: center; gap: var(--e3); font-size: var(--taille-l); color: var(--encre); }
    .boite-langue__identite img { border-radius: 3px; box-shadow: 0 0 0 1px var(--trait); }
    .boite-langue__code {
      padding: 1px var(--e2); border-radius: 6px; background: var(--lavande);
      font-size: var(--taille-s); font-weight: 700; letter-spacing: 0.05em; color: var(--amethyste-fonce);
    }
    .boite-langue__catalogue { display: grid; grid-template-columns: repeat(auto-fill, minmax(9.5rem, 1fr)); gap: var(--e2); }
    .boite-langue__langue {
      display: flex; align-items: center; gap: var(--e2); min-width: 0; padding: var(--e2) var(--e3);
      border: 1.5px solid var(--trait); border-radius: var(--rayon-controle); background: var(--surface);
      font: inherit; font-weight: 600; color: var(--encre); text-align: left; cursor: pointer;
    }
    .boite-langue__langue img { flex: none; border-radius: 2px; box-shadow: 0 0 0 1px var(--trait); }
    .boite-langue__langue span { min-width: 0; overflow-wrap: anywhere; }
    .boite-langue__langue:hover:not(:disabled) { border-color: var(--amethyste); }
    .boite-langue__langue--choisie { border-color: var(--amethyste); box-shadow: inset 0 0 0 1px var(--amethyste); background: var(--lavande); }
    .boite-langue__langue:disabled { cursor: not-allowed; opacity: 0.55; flex-wrap: wrap; }
    .boite-langue__deja { width: 100%; font-size: var(--taille-xs); font-weight: 500; color: var(--texte-doux); }
    .boite-langue__code-saisie { text-transform: uppercase; }
    .boite-langue__recherche {
      display: flex; align-items: center; gap: var(--e2); margin-bottom: var(--e2); padding: 0 var(--e3);
      border: 1.5px solid var(--trait); border-radius: var(--rayon-controle); background: var(--surface); color: var(--texte-doux);
    }
    .boite-langue__recherche input { flex: 1; min-width: 0; border: 0; outline: none; background: none; padding: var(--e2) 0; }
    .boite-langue__drapeaux {
      display: flex; flex-wrap: wrap; gap: var(--e2); max-height: 9.5rem; overflow-y: auto; padding: 2px;
    }
    .boite-langue__drapeau {
      display: grid; place-items: center; padding: 6px; border: 1.5px solid var(--trait);
      border-radius: var(--rayon-controle); background: var(--surface); cursor: pointer;
    }
    .boite-langue__drapeau img { display: block; border-radius: 2px; }
    .boite-langue__drapeau--choisi { border-color: var(--amethyste); box-shadow: inset 0 0 0 1px var(--amethyste); background: var(--lavande); }
    .boite-langue__couleurs { display: flex; flex-wrap: wrap; align-items: center; gap: var(--e2); }
    .boite-langue__couleur {
      width: 2rem; height: 2rem; border: 2px solid var(--surface); border-radius: 50%;
      box-shadow: 0 0 0 1.5px var(--trait); cursor: pointer;
    }
    .boite-langue__couleur--choisie { box-shadow: 0 0 0 2.5px var(--encre); }
    .boite-langue__perso input { width: 2.5rem; height: 2rem; padding: 0; border: 0; background: none; cursor: pointer; }
    .choix__erreur { margin-top: var(--e2); font-size: var(--taille-s); font-weight: 600; color: var(--rouge); }
    button:focus-visible { outline: none; box-shadow: var(--focus); }
  `,
})
export class BoiteLangue {
  /** Après l'enregistrement : l'Id de la langue créée ou modifiée. */
  readonly enregistree = output<string>();

  private readonly api = inject(LanguesApi);
  private readonly referentiel = inject(Referentiel);
  private readonly siteCourant = inject(SiteCourant);
  private readonly boite = viewChild.required<ElementRef<HTMLDialogElement>>('boite');
  protected readonly icones = { alerte: CircleAlert, langue: Languages, ajouter: Plus, chercher: Search };
  protected readonly catalogue = CATALOGUE_LANGUES;
  protected readonly couleurs = COULEURS;

  protected readonly langue = signal<Langue | null>(null);
  protected readonly choix = signal<Choix>(null);
  protected readonly recherche = signal('');
  protected readonly tentee = signal(false);
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);

  protected readonly formulaire = inject(FormBuilder).nonNullable.group({
    nom: ['', [Validators.required, Validators.maxLength(50)]],
    code: ['', [Validators.required, Validators.pattern(/^\s*[A-Za-z]{2}\s*$/)]],
    drapeau: ['', Validators.required],
    frais: [0, [Validators.required, Validators.min(0), Validators.pattern(/^\d+$/)]],
    couleur: [COULEURS[0] as string],
    description: [''],
  });

  // Les valeurs suivies en signaux, pour l'état « choisi » des boutons.
  private readonly valeurs = signal(this.formulaire.getRawValue());
  protected readonly drapeau = computed(() => this.valeurs().drapeau);
  protected readonly couleur = computed(() => this.valeurs().couleur.toLowerCase());

  protected readonly nomSite = computed(() => {
    const id = this.siteCourant.id();
    return id ? this.referentiel.nomSite(id) : null;
  });

  /** Les pays libres pour une autre langue, filtrés par la recherche. */
  protected readonly paysProposes = computed(() => {
    const pris = this.referentiel.langues().map((l) => l.drapeau);
    const texte = sansAccents(this.recherche().trim());
    return drapeauxRestants(pris).filter((p) => !texte || sansAccents(p.nom).includes(texte));
  });

  constructor() {
    this.formulaire.valueChanges.subscribe(() => this.valeurs.set(this.formulaire.getRawValue()));
  }

  /** Sans langue : création. Avec : modification (nom, code et drapeau sont alors figés). */
  ouvrir(langue: Langue | null = null): void {
    this.langue.set(langue);
    this.choix.set(null);
    this.recherche.set('');
    this.tentee.set(false);
    this.erreur.set(null);
    this.formulaire.reset({
      nom: langue?.nom ?? '',
      code: langue?.code.toUpperCase() ?? '',
      drapeau: langue?.drapeau ?? '',
      frais: langue?.fraisInscription ?? 0,
      couleur: langue?.couleur ?? COULEURS[0],
      description: langue?.description ?? '',
    });
    this.boite().nativeElement.showModal();
  }

  fermer(): void {
    this.boite().nativeElement.close();
  }

  protected fermee(): void {
    this.envoi.set(false);
  }

  protected dejaCreee(code: string): boolean {
    return this.referentiel.langues().some((l) => l.code === code);
  }

  /** Une langue du catalogue remplit nom, code et drapeau ; « autre » les vide pour les saisir. */
  protected choisir(choix: Choix): void {
    this.choix.set(choix);
    if (choix && choix !== 'autre') {
      this.formulaire.patchValue({ nom: choix.nom, code: choix.code.toUpperCase(), drapeau: choix.drapeau });
    } else {
      this.formulaire.patchValue({ nom: '', code: '', drapeau: '' });
    }
  }

  /** Le code suit le nom tant que le directeur ne l'a pas corrigé lui-même. */
  protected nomTape(): void {
    const code = this.formulaire.controls.code;
    if (!code.dirty) {
      code.setValue(codeDepuisNom(this.formulaire.controls.nom.value).toUpperCase());
    }
  }

  protected async enregistrer(): Promise<void> {
    this.tentee.set(true);
    this.erreur.set(null);
    const existante = this.langue();
    if (!existante && !this.choix()) {
      return;
    }
    if (this.formulaire.invalid) {
      return;
    }

    const v = this.formulaire.getRawValue();
    const commun = {
      couleur: v.couleur || null,
      description: v.description.trim() || null,
      fraisInscription: Number(v.frais),
    };

    this.envoi.set(true);
    try {
      let id: string;
      if (existante) {
        id = (await this.api.modifier(existante.id, { ...commun, nom: existante.nom, drapeau: existante.drapeau })).id;
      } else {
        const site = this.siteCourant.id();
        id = await this.api.creer({
          ...commun,
          nom: v.nom.trim(),
          code: v.code.trim().toLowerCase(),
          drapeau: v.drapeau,
          niveaux: NIVEAUX.map((niveau) => ({ niveau, dureeSemaines: 12 })),
          sites: site ? [site] : [],
        });
      }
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

function sansAccents(texte: string): string {
  return texte.normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase();
}
