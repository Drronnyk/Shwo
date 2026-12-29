import {
  ChangeDetectionStrategy, Component, DOCUMENT, DestroyRef, ElementRef, Injector, ViewEncapsulation, afterNextRender, inject,
  input, signal,
} from '@angular/core';
import { ChevronDown, EllipsisVertical } from 'lucide';
import { Bouton } from './bouton';
import { Icone } from './icone';

/** Première estimation, avant de mesurer le menu : sous cette hauteur libre, il s'ouvre vers le haut. */
const PLACE_MINIMALE = 200;
/** L'espace gardé entre le menu et le bord de la fenêtre. */
const MARGE = 8;

interface Position {
  haut: number | null;
  bas: number | null;
  droite: number;
  /** La hauteur disponible du côté choisi : au-delà, le menu défile au lieu de sortir de la fenêtre. */
  maxHauteur: number | null;
}

/**
 * Le bouton « ⋮ » d'une ligne de tableau et son menu d'actions :
 *   <shwo-menu-ligne libelle="Actions pour Aïcha Mbarga">
 *     <a role="menuitem" class="menu-ligne__choix" routerLink="…">…</a>
 *     <button role="menuitem" class="menu-ligne__choix menu-ligne__choix--danger" (click)="…">…</button>
 *   </shwo-menu-ligne>
 *
 * En tête d'une page, texte="Actions" remplace « ⋮ » par un bouton principal avec un chevron.
 *
 * Le menu est en position fixe, calculée à l'ouverture : un tableau qui défile (overflow) ne le coupe pas,
 * et il s'ouvre du côté où sa vraie hauteur tient (mesurée une fois affiché) ; si aucun côté ne suffit, il défile. Il se ferme après un choix, au clic ailleurs,
 * sur Échap (le focus revient au bouton), sur Tab et au défilement (il ne suivrait plus sa ligne).
 * Flèches haut et bas, Début et Fin passent d'un choix à l'autre.
 */
@Component({
  selector: 'shwo-menu-ligne',
  changeDetection: ChangeDetectionStrategy.OnPush,
  // Les choix sont fournis par la page : sans encapsulation, les classes menu-ligne__* les atteignent.
  encapsulation: ViewEncapsulation.None,
  imports: [Bouton, Icone],
  host: {
    class: 'menu-ligne',
    '(document:click)': 'clicAilleurs($event)',
    '(window:resize)': 'fermer()',
  },
  template: `
    @if (texte(); as t) {
      <button shwoBouton type="button" class="menu-ligne__principal" aria-haspopup="menu"
              [attr.aria-expanded]="ouvert()" (click)="basculer()">
        {{ t }}
        <shwo-icone class="menu-ligne__chevron" [icone]="iconeChevron" taille="1.1em" />
      </button>
    } @else {
      <button
        type="button"
        class="menu-ligne__bouton"
        aria-haspopup="menu"
        [attr.aria-expanded]="ouvert()"
        [attr.aria-label]="libelle()"
        (click)="basculer()"
      >
        <shwo-icone [icone]="iconeMenu" taille="1.2em" />
      </button>
    }
    @if (ouvert()) {
      @let p = position();
      <div
        class="menu-ligne__panneau"
        role="menu"
        [attr.aria-label]="libelle()"
        [style.top.px]="p.haut"
        [style.bottom.px]="p.bas"
        [style.right.px]="p.droite"
        [style.max-height.px]="p.maxHauteur"
        (keydown)="clavier($event)"
        (click)="choixFait($event)"
      >
        <ng-content />
      </div>
    }
  `,
  styles: `
    .menu-ligne { display: inline-flex; }
    .menu-ligne__bouton {
      display: inline-grid;
      place-items: center;
      width: 2.25rem;
      height: 2.25rem;
      border: 0;
      border-radius: var(--rayon-controle);
      background: transparent;
      color: var(--texte-doux);
      cursor: pointer;
    }
    .menu-ligne__bouton:hover, .menu-ligne__bouton[aria-expanded='true'] { background: var(--lavande); color: var(--amethyste); }
    .menu-ligne__chevron { transition: transform var(--duree); }
    .menu-ligne__principal[aria-expanded='true'] .menu-ligne__chevron { transform: rotate(180deg); }
    .menu-ligne__panneau {
      position: fixed;
      z-index: 40;
      display: flex;
      flex-direction: column;
      min-width: 12rem;
      padding: var(--e1);
      border: 1px solid var(--trait);
      border-radius: var(--rayon-panneau);
      background: var(--surface);
      box-shadow: var(--ombre-flottante);
      overflow-y: auto;
      animation: menu-ligne-apparition 120ms ease-out;
    }
    .menu-ligne__choix {
      display: flex;
      align-items: center;
      gap: var(--e2);
      min-height: 2.5rem;
      padding: 0 var(--e3);
      border: 0;
      border-radius: var(--rayon-controle);
      background: transparent;
      color: var(--encre);
      font: inherit;
      text-align: left;
      text-decoration: none;
      white-space: nowrap;
      cursor: pointer;
    }
    .menu-ligne__choix:hover, .menu-ligne__choix:focus-visible { background: var(--lavande); outline: none; }
    .menu-ligne__choix[disabled] { opacity: 0.6; cursor: not-allowed; }
    .menu-ligne__choix shwo-icone { color: var(--texte-doux); }
    .menu-ligne__choix--danger, .menu-ligne__choix--danger shwo-icone { color: var(--rouge); }
    .menu-ligne__choix--danger:hover, .menu-ligne__choix--danger:focus-visible { background: var(--rouge-fond); }
    .menu-ligne__separateur { height: 1px; margin: var(--e1) 0; background: var(--trait); }
    @keyframes menu-ligne-apparition { from { opacity: 0; transform: translateY(-4px); } }
    @media (prefers-reduced-motion: reduce) { .menu-ligne__panneau { animation: none; } }
  `,
})
export class MenuLigne {
  /** Annoncé par les lecteurs d'écran : « Actions pour Aïcha Mbarga ». */
  readonly libelle = input.required<string>();

  /** Le libellé visible du bouton, en tête d'une page. Vide : le « ⋮ » d'une ligne. */
  readonly texte = input('');

  protected readonly iconeChevron = ChevronDown;
  protected readonly iconeMenu = EllipsisVertical;
  protected readonly ouvert = signal(false);
  protected readonly position = signal<Position>({ haut: 0, bas: null, droite: 0, maxHauteur: null });

  private readonly hote = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injecteur = inject(Injector);
  private readonly document = inject(DOCUMENT);

  constructor() {
    // Le défilement ne remonte pas jusqu'au document : on l'écoute en phase de capture, partout.
    // Un défilement dans le menu lui-même (s'il est trop long pour la fenêtre) ne le ferme pas.
    const auDefilement = (evenement: Event): void => {
      if (!this.panneau()?.contains(evenement.target as Node)) {
        this.fermer();
      }
    };
    this.document.addEventListener('scroll', auDefilement, { capture: true, passive: true });
    inject(DestroyRef).onDestroy(() => this.document.removeEventListener('scroll', auDefilement, { capture: true }));
  }

  protected basculer(): void {
    if (this.ouvert()) {
      this.fermer();
      return;
    }

    const bouton = this.bouton().getBoundingClientRect();
    const fenetre = this.document.defaultView!;
    const versLeHaut = fenetre.innerHeight - bouton.bottom < PLACE_MINIMALE && bouton.top > PLACE_MINIMALE;
    this.position.set({
      haut: versLeHaut ? null : bouton.bottom + 4,
      bas: versLeHaut ? fenetre.innerHeight - bouton.top + 4 : null,
      droite: fenetre.innerWidth - bouton.right,
      maxHauteur: null,
    });
    this.ouvert.set(true);
    afterNextRender(() => {
      this.placer();
      // Sans défilement : faire défiler la page pour montrer le choix fermerait le menu aussitôt.
      this.choix()[0]?.focus({ preventScroll: true });
    }, { injector: this.injecteur });
  }

  /**
   * Une fois le menu affiché, on connaît sa vraie hauteur : on l'ouvre du côté où il tient
   * (ou du côté le plus grand), et on le borne à la place disponible pour qu'aucun choix ne sorte de la fenêtre.
   */
  private placer(): void {
    const panneau = this.panneau();
    if (!panneau) {
      return;
    }
    const bouton = this.bouton().getBoundingClientRect();
    const fenetre = this.document.defaultView!;
    const placeEnBas = fenetre.innerHeight - bouton.bottom - 4 - MARGE;
    const placeEnHaut = bouton.top - 4 - MARGE;
    const versLeHaut = panneau.scrollHeight > placeEnBas && placeEnHaut > placeEnBas;
    this.position.set({
      haut: versLeHaut ? null : bouton.bottom + 4,
      bas: versLeHaut ? fenetre.innerHeight - bouton.top + 4 : null,
      droite: fenetre.innerWidth - bouton.right,
      maxHauteur: Math.max(0, versLeHaut ? placeEnHaut : placeEnBas),
    });
  }

  private panneau(): HTMLElement | null {
    return this.hote.nativeElement.querySelector<HTMLElement>('.menu-ligne__panneau');
  }

  fermer(rendreLeFocus = false): void {
    if (!this.ouvert()) {
      return;
    }
    this.ouvert.set(false);
    if (rendreLeFocus) {
      this.bouton().focus();
    }
  }

  protected clicAilleurs(evenement: MouseEvent): void {
    if (!this.hote.nativeElement.contains(evenement.target as Node)) {
      this.fermer();
    }
  }

  /** Un clic sur un choix (lien ou bouton) ferme le menu, après que le choix a fait son travail. */
  protected choixFait(evenement: MouseEvent): void {
    if ((evenement.target as HTMLElement).closest('[role="menuitem"]')) {
      this.fermer();
    }
  }

  protected clavier(evenement: KeyboardEvent): void {
    const choix = this.choix();
    const actuel = choix.indexOf(this.document.activeElement as HTMLElement);
    const aller = (index: number): void => {
      evenement.preventDefault();
      choix[(index + choix.length) % choix.length]?.focus();
    };

    switch (evenement.key) {
      case 'ArrowDown':
        aller(actuel + 1);
        break;
      case 'ArrowUp':
        aller(actuel - 1);
        break;
      case 'Home':
        aller(0);
        break;
      case 'End':
        aller(choix.length - 1);
        break;
      case 'Escape':
        evenement.preventDefault();
        this.fermer(true);
        break;
      case 'Tab':
        this.fermer();
        break;
    }
  }

  private bouton(): HTMLButtonElement {
    return this.hote.nativeElement.querySelector<HTMLButtonElement>('button[aria-haspopup="menu"]')!;
  }

  private choix(): HTMLElement[] {
    return Array.from(this.hote.nativeElement.querySelectorAll<HTMLElement>('[role="menuitem"]:not([disabled])'));
  }
}
