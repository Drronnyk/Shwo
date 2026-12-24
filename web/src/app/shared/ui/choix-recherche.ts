import {
  ChangeDetectionStrategy, Component, ElementRef, Injector, afterNextRender, computed, inject, input, output, signal,
} from '@angular/core';
import { ChevronDown } from 'lucide';
import { simplifier } from '../format/recherche';
import { Icone } from './icone';

export interface OptionRecherche {
  /** Unique dans la liste. */
  cle: string;
  nom: string;
  /** À droite du nom, pour distinguer deux options du même nom. */
  detail?: string;
  /** L'adresse d'une petite image, comme un drapeau. */
  image?: string;
}

/** Assez pour tous les pays. Au-delà, on affine la recherche : dessiner des milliers de lignes figerait l'écran. */
const MAX_AFFICHEES = 300;

/**
 * Un choix dans une longue liste, avec une recherche sans accents ni majuscules :
 *   <shwo-champ libelle="Ville" pour="ville">
 *     <shwo-choix-recherche pour="ville" libelle="Ville" [options]="villes()" [valeur]="ville()" [libre]="true"
 *                           (choisir)="…" (ecrire)="…" />
 *   </shwo-champ>
 * Avec `libre`, on peut aussi garder le texte tapé quand il n'est pas dans la liste.
 * Clavier : flèches, Entrée pour choisir, Échap pour fermer (le focus revient au bouton).
 */
@Component({
  selector: 'shwo-choix-recherche',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icone],
  host: {
    '(document:click)': 'clicAilleurs($event)',
  },
  template: `
    <button
      type="button"
      class="choix-recherche__bouton"
      aria-haspopup="listbox"
      [id]="pour()"
      [attr.aria-expanded]="ouvert()"
      [attr.aria-label]="libelle() + ' : ' + (valeur() || 'à choisir')"
      [attr.aria-describedby]="pour() + '-message'"
      [class.choix-recherche__bouton--erreur]="enErreur()"
      (click)="basculer()"
    >
      @if (image(); as adresse) {
        <img class="choix-recherche__image" [src]="adresse" alt="" width="20" height="15" />
      }
      <span class="choix-recherche__nom" [class.choix-recherche__nom--vide]="!valeur()">{{ valeur() || indication() }}</span>
      <shwo-icone [icone]="iconeOuvrir" taille="1em" />
    </button>
    @if (ouvert()) {
      <div class="choix-recherche__panneau">
        <input
          class="choix-recherche__recherche"
          type="search"
          role="combobox"
          aria-autocomplete="list"
          aria-expanded="true"
          placeholder="Rechercher"
          autocomplete="off"
          spellcheck="false"
          [attr.aria-label]="'Rechercher : ' + libelle()"
          [attr.aria-controls]="idListe()"
          [attr.aria-activedescendant]="actif() < nombre() ? idListe() + '-' + actif() : null"
          [value]="texte()"
          (input)="chercher($event)"
          (keydown)="clavier($event)"
        />
        <ul class="choix-recherche__liste" role="listbox" [attr.aria-label]="libelle()" [id]="idListe()">
          @for (o of affichees(); track o.cle; let i = $index) {
            <li
              role="option"
              class="choix-recherche__option"
              [id]="idListe() + '-' + i"
              [class.choix-recherche__option--actif]="i === actif()"
              [attr.aria-selected]="o.nom === valeur()"
              (click)="prendre(i)"
              (mousemove)="actif.set(i)"
            >
              @if (o.image) {
                <img class="choix-recherche__image" [src]="o.image" alt="" width="20" height="15" loading="lazy" />
              }
              <span class="choix-recherche__nom">{{ o.nom }}</span>
              @if (o.detail) {
                <span class="choix-recherche__detail">{{ o.detail }}</span>
              }
            </li>
          }
          @if (texteLibre(); as texte) {
            <li
              role="option"
              class="choix-recherche__option"
              aria-selected="false"
              [id]="idListe() + '-' + affichees().length"
              [class.choix-recherche__option--actif]="actif() === affichees().length"
              (click)="prendre(affichees().length)"
              (mousemove)="actif.set(affichees().length)"
            >
              <span class="choix-recherche__nom">Utiliser « {{ texte }} »</span>
            </li>
          }
        </ul>
        @if (chargement()) {
          <p class="choix-recherche__note" role="status">Chargement de la liste…</p>
        } @else if (nombre() === 0) {
          <p class="choix-recherche__note" role="status">{{ libre() ? 'Écrivez le nom.' : 'Aucun résultat.' }}</p>
        } @else if (trouvees().length > affichees().length) {
          <p class="choix-recherche__note">Tapez les premières lettres pour voir les autres.</p>
        }
      </div>
    }
  `,
  styles: `
    :host { position: relative; display: block; }
    .choix-recherche__bouton {
      display: flex;
      align-items: center;
      gap: var(--e2);
      width: 100%;
      min-height: var(--hauteur-champ);
      padding: var(--e2) var(--e3);
      border: var(--filet) solid var(--trait);
      border-radius: var(--rayon-controle);
      background: var(--surface);
      font: inherit;
      color: var(--texte);
      text-align: left;
      cursor: pointer;
    }
    .choix-recherche__bouton:hover { border-color: color-mix(in srgb, var(--amethyste) 45%, var(--trait)); }
    .choix-recherche__bouton--erreur { border-color: var(--rouge); }
    .choix-recherche__bouton:focus-visible, .choix-recherche__bouton[aria-expanded='true'] { outline: none; border-color: var(--amethyste); box-shadow: var(--focus); }
    .choix-recherche__image { flex: none; width: 1.25rem; height: auto; aspect-ratio: 4 / 3; border-radius: 2px; box-shadow: 0 0 0 1px var(--trait); }
    .choix-recherche__nom { flex: 1; min-width: 0; overflow-wrap: anywhere; }
    .choix-recherche__nom--vide { color: var(--texte-doux); }
    .choix-recherche__panneau {
      position: absolute;
      top: calc(100% + var(--e1));
      left: 0;
      z-index: 30;
      width: 100%;
      padding: var(--e2);
      border: 1px solid var(--trait);
      border-radius: var(--rayon-panneau);
      background: var(--surface);
      box-shadow: var(--ombre-flottante);
    }
    .choix-recherche__liste { max-height: 16rem; margin: var(--e2) 0 0; overflow-y: auto; list-style: none; padding: 0; }
    .choix-recherche__option {
      display: flex;
      align-items: center;
      gap: var(--e3);
      padding: var(--e2) var(--e3);
      border-radius: var(--rayon-controle);
      cursor: pointer;
    }
    .choix-recherche__option--actif { background: var(--lavande); }
    .choix-recherche__option[aria-selected='true'] { font-weight: 600; color: var(--amethyste); }
    .choix-recherche__detail { color: var(--texte-doux); font-size: var(--taille-s); text-align: right; }
    .choix-recherche__note { padding: var(--e2) var(--e3); color: var(--texte-doux); font-size: var(--taille-s); }
  `,
})
export class ChoixRecherche {
  /** L'identifiant du bouton : celui que le libellé du champ désigne. */
  readonly pour = input.required<string>();
  readonly libelle = input.required<string>();
  readonly options = input.required<readonly OptionRecherche[]>();
  /** Le nom affiché. Il peut ne pas être dans la liste (texte libre). */
  readonly valeur = input<string>('');
  /** L'image affichée devant la valeur. */
  readonly image = input<string>();
  /** Ce qu'on lit tant que rien n'est choisi. */
  readonly indication = input('Choisir');
  readonly libre = input(false);
  readonly chargement = input(false);
  readonly enErreur = input(false);
  readonly choisir = output<OptionRecherche>();
  readonly ecrire = output<string>();

  protected readonly iconeOuvrir = ChevronDown;
  protected readonly idListe = computed(() => `${this.pour()}-liste`);
  protected readonly ouvert = signal(false);
  protected readonly texte = signal('');
  protected readonly actif = signal(0);

  /** Les noms sans accents sont calculés une fois par liste, pas à chaque lettre tapée. */
  private readonly index = computed(() => this.options().map((option) => ({ option, nom: simplifier(option.nom) })));
  /** Les noms qui commencent par le texte d'abord, puis ceux qui le contiennent. */
  protected readonly trouvees = computed(() => {
    const cherche = simplifier(this.texte().trim());
    if (!cherche) {
      return this.options();
    }
    const debut: OptionRecherche[] = [];
    const milieu: OptionRecherche[] = [];
    for (const { option, nom } of this.index()) {
      if (nom.startsWith(cherche)) {
        debut.push(option);
      } else if (nom.includes(cherche)) {
        milieu.push(option);
      }
    }
    return [...debut, ...milieu];
  });
  protected readonly affichees = computed(() => this.trouvees().slice(0, MAX_AFFICHEES));
  protected readonly texteLibre = computed(() => {
    const texte = this.texte().trim();
    const connu = this.index().some(({ nom }) => nom === simplifier(texte));
    return this.libre() && texte && !connu ? texte : null;
  });
  protected readonly nombre = computed(() => this.affichees().length + (this.texteLibre() ? 1 : 0));

  private readonly hote = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injecteur = inject(Injector);

  protected basculer(): void {
    if (this.ouvert()) {
      this.fermer();
      return;
    }
    this.texte.set('');
    this.actif.set(Math.max(0, this.affichees().findIndex((o) => o.nom === this.valeur())));
    this.ouvert.set(true);
    this.apresAffichage(() => {
      this.hote.nativeElement.querySelector<HTMLInputElement>('.choix-recherche__recherche')?.focus();
      this.montrerLActif();
    });
  }

  protected chercher(evenement: Event): void {
    this.texte.set((evenement.target as HTMLInputElement).value);
    this.actif.set(0);
  }

  protected prendre(rang: number): void {
    const option = this.affichees()[rang];
    const texte = this.texteLibre();
    if (option) {
      this.choisir.emit(option);
    } else if (texte) {
      this.ecrire.emit(texte);
    } else {
      return;
    }
    this.fermer(true);
  }

  protected clavier(evenement: KeyboardEvent): void {
    const nombre = this.nombre();
    switch (evenement.key) {
      case 'ArrowDown':
      case 'ArrowUp':
        evenement.preventDefault();
        if (nombre > 0) {
          this.actif.update((i) => (i + (evenement.key === 'ArrowDown' ? 1 : -1) + nombre) % nombre);
          this.apresAffichage(() => this.montrerLActif());
        }
        break;
      case 'Enter':
        evenement.preventDefault();
        this.prendre(this.actif());
        break;
      case 'Escape':
        evenement.preventDefault();
        evenement.stopPropagation();
        this.fermer(true);
        break;
      case 'Tab':
        this.fermer();
        break;
    }
  }

  protected clicAilleurs(evenement: MouseEvent): void {
    if (this.ouvert() && !this.hote.nativeElement.contains(evenement.target as Node)) {
      this.fermer();
    }
  }

  private fermer(rendreLeFocus = false): void {
    this.ouvert.set(false);
    if (rendreLeFocus) {
      this.hote.nativeElement.querySelector<HTMLButtonElement>('.choix-recherche__bouton')?.focus();
    }
  }

  private apresAffichage(faire: () => void): void {
    afterNextRender(faire, { injector: this.injecteur });
  }

  /** Garde l'option active visible quand on descend dans la liste au clavier. */
  private montrerLActif(): void {
    this.hote.nativeElement.querySelector('.choix-recherche__option--actif')?.scrollIntoView?.({ block: 'nearest' });
  }
}
