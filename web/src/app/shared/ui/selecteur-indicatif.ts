import {
  ChangeDetectionStrategy, Component, ElementRef, Injector, afterNextRender, computed, forwardRef, inject, signal,
} from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { ChevronDown } from 'lucide';
import { INDICATIF_PAR_DEFAUT, PAYS, Pays, chercherPays, paysDeLIndicatif } from '../format/indicatifs';
import { Icone } from './icone';

let compteur = 0;

/**
 * Le choix de l'indicatif du pays, avec son drapeau, devant le numéro de téléphone, comme dans la plupart des applications :
 *   <shwo-selecteur-indicatif formControlName="indicatif" />
 * La valeur est l'indicatif sans le + (« 237 »). Le bouton ouvre la liste des pays, avec une recherche par nom,
 * code ISO ou indicatif. Clavier : flèches, Entrée pour choisir, Échap pour fermer (le focus revient au bouton).
 */
@Component({
  selector: 'shwo-selecteur-indicatif',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icone],
  providers: [{ provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => SelecteurIndicatif), multi: true }],
  host: {
    '(document:click)': 'clicAilleurs($event)',
  },
  template: `
    <button
      type="button"
      class="indicatif__bouton"
      aria-haspopup="listbox"
      [attr.aria-expanded]="ouvert()"
      [attr.aria-label]="'Indicatif du pays : ' + pays().nom + ', +' + pays().indicatif"
      [disabled]="desactive()"
      (click)="basculer()"
      (blur)="toucher()"
    >
      <img class="indicatif__drapeau" [src]="drapeau(pays())" alt="" width="20" height="15" />
      <span>+{{ pays().indicatif }}</span>
      <shwo-icone [icone]="iconeOuvrir" taille="1em" />
    </button>
    @if (ouvert()) {
      <div class="indicatif__panneau">
        <input
          class="indicatif__recherche"
          type="search"
          role="combobox"
          aria-label="Rechercher un pays ou un indicatif"
          aria-autocomplete="list"
          aria-expanded="true"
          placeholder="Pays ou indicatif, ex. Nigeria, +234"
          autocomplete="off"
          spellcheck="false"
          [attr.aria-controls]="idListe"
          [attr.aria-activedescendant]="resultats()[actif()] ? idListe + '-' + resultats()[actif()].iso : null"
          [value]="texte()"
          (input)="chercher($event)"
          (keydown)="clavier($event)"
        />
        <ul class="indicatif__liste" role="listbox" aria-label="Pays" [id]="idListe">
          @for (p of resultats(); track p.iso; let i = $index) {
            <li
              role="option"
              class="indicatif__option"
              [id]="idListe + '-' + p.iso"
              [class.indicatif__option--actif]="i === actif()"
              [class.indicatif__option--fin-frequents]="!texte() && p.frequent && !resultats()[i + 1]?.frequent"
              [attr.aria-selected]="p.iso === pays().iso"
              (click)="choisir(p)"
              (mousemove)="actif.set(i)"
            >
              <img class="indicatif__drapeau" [src]="drapeau(p)" alt="" width="20" height="15" loading="lazy" />
              <span class="indicatif__nom">{{ p.nom }}</span>
              <span class="indicatif__code">+{{ p.indicatif }}</span>
            </li>
          } @empty {
            <li class="indicatif__vide">Aucun pays ne correspond.</li>
          }
        </ul>
      </div>
    }
  `,
  styles: `
    :host { position: relative; display: inline-flex; flex: none; }
    .indicatif__bouton {
      display: inline-flex;
      align-items: center;
      gap: var(--e1);
      height: 100%;
      min-height: var(--hauteur-champ);
      padding: 0 var(--e2) 0 var(--e3);
      border: var(--filet) solid var(--trait);
      border-radius: var(--rayon-controle);
      background: var(--surface);
      font: inherit;
      color: var(--texte);
      cursor: pointer;
      white-space: nowrap;
    }
    .indicatif__bouton:hover:not([disabled]) { border-color: color-mix(in srgb, var(--amethyste) 45%, var(--trait)); }
    .indicatif__bouton:focus-visible, .indicatif__bouton[aria-expanded='true'] { outline: none; border-color: var(--amethyste); box-shadow: var(--focus); }
    /* Un liseré discret : les drapeaux blancs (Japon, Chypre…) restent visibles sur le fond. */
    .indicatif__drapeau { flex: none; width: 1.25rem; height: auto; aspect-ratio: 4 / 3; border-radius: 2px; box-shadow: 0 0 0 1px var(--trait); }
    .indicatif__panneau {
      position: absolute;
      top: calc(100% + var(--e1));
      left: 0;
      z-index: 30;
      width: 20rem;
      max-width: calc(100vw - 2 * var(--e4));
      padding: var(--e2);
      border: 1px solid var(--trait);
      border-radius: var(--rayon-panneau);
      background: var(--surface);
      box-shadow: var(--ombre-flottante);
    }
    .indicatif__liste { max-height: 16rem; margin-top: var(--e2); overflow-y: auto; list-style: none; padding: 0; }
    .indicatif__option {
      display: flex;
      align-items: center;
      gap: var(--e3);
      padding: var(--e2) var(--e3);
      border-radius: var(--rayon-controle);
      cursor: pointer;
    }
    .indicatif__option--actif { background: var(--lavande); }
    .indicatif__option[aria-selected='true'] { font-weight: 600; color: var(--amethyste); }
    .indicatif__option--fin-frequents { margin-bottom: var(--e1); border-bottom: 1px solid var(--trait); border-radius: 0; }
    .indicatif__nom { flex: 1; }
    .indicatif__code { color: var(--texte-doux); font-variant-numeric: tabular-nums; }
    .indicatif__vide { padding: var(--e3); color: var(--texte-doux); }
  `,
})
export class SelecteurIndicatif implements ControlValueAccessor {
  protected readonly iconeOuvrir = ChevronDown;
  protected readonly idListe = `indicatifs-${++compteur}`;

  /** Le drapeau du pays, copié depuis le paquet flag-icons au build (angular.json) : drapeaux/cm.svg. */
  protected drapeau(pays: Pays): string {
    return `drapeaux/${pays.iso.toLowerCase()}.svg`;
  }

  /** Le pays choisi : le +1 est partagé, on garde donc le pays et pas seulement l'indicatif. */
  protected readonly pays = signal<Pays>(paysDeLIndicatif(INDICATIF_PAR_DEFAUT) ?? PAYS[0]);
  protected readonly ouvert = signal(false);
  protected readonly desactive = signal(false);
  protected readonly texte = signal('');
  protected readonly actif = signal(0);
  protected readonly resultats = computed(() => chercherPays(this.texte()));

  private readonly hote = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injecteur = inject(Injector);
  private auChangement: (indicatif: string) => void = () => undefined;
  private auToucher: () => void = () => undefined;

  writeValue(indicatif: string | null): void {
    const pays = paysDeLIndicatif(indicatif || INDICATIF_PAR_DEFAUT);
    if (pays && pays.indicatif !== this.pays().indicatif) {
      this.pays.set(pays);
    }
  }

  registerOnChange(fn: (indicatif: string) => void): void {
    this.auChangement = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.auToucher = fn;
  }

  setDisabledState(desactive: boolean): void {
    this.desactive.set(desactive);
  }

  protected basculer(): void {
    if (this.ouvert()) {
      this.fermer();
      return;
    }
    this.texte.set('');
    this.actif.set(Math.max(0, this.resultats().findIndex((p) => p.iso === this.pays().iso)));
    this.ouvert.set(true);
    afterNextRender(
      () => {
        this.hote.nativeElement.querySelector<HTMLInputElement>('.indicatif__recherche')?.focus();
        this.montrerLActif();
      },
      { injector: this.injecteur },
    );
  }

  protected chercher(evenement: Event): void {
    this.texte.set((evenement.target as HTMLInputElement).value);
    this.actif.set(0);
  }

  protected choisir(pays: Pays): void {
    this.pays.set(pays);
    this.auChangement(pays.indicatif);
    this.fermer(true);
  }

  protected clavier(evenement: KeyboardEvent): void {
    const nombre = this.resultats().length;
    switch (evenement.key) {
      case 'ArrowDown':
      case 'ArrowUp':
        evenement.preventDefault();
        if (nombre > 0) {
          this.actif.update((i) => (i + (evenement.key === 'ArrowDown' ? 1 : -1) + nombre) % nombre);
          afterNextRender(() => this.montrerLActif(), { injector: this.injecteur });
        }
        break;
      case 'Enter': {
        evenement.preventDefault();
        const pays = this.resultats()[this.actif()];
        if (pays) {
          this.choisir(pays);
        }
        break;
      }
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

  protected toucher(): void {
    this.auToucher();
  }

  protected clicAilleurs(evenement: MouseEvent): void {
    if (this.ouvert() && !this.hote.nativeElement.contains(evenement.target as Node)) {
      this.fermer();
    }
  }

  private fermer(rendreLeFocus = false): void {
    this.ouvert.set(false);
    if (rendreLeFocus) {
      this.hote.nativeElement.querySelector<HTMLButtonElement>('.indicatif__bouton')?.focus();
    }
  }

  /** Garde l'option active visible quand on descend dans la liste au clavier. */
  private montrerLActif(): void {
    this.hote.nativeElement.querySelector('.indicatif__option--actif')?.scrollIntoView?.({ block: 'nearest' });
  }
}
