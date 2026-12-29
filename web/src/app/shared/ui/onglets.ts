import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  TemplateRef,
  computed,
  contentChildren,
  input,
  model,
  viewChild,
  viewChildren,
} from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import type { IconNode } from 'lucide';
import { Icone } from './icone';

let prochainId = 0;

/**
 * Un onglet : un titre, une ligne de détail qui résume ce qu'il contient, un compteur et une alerte.
 * La ligne de détail évite d'ouvrir l'onglet pour savoir s'il faut y aller :
 *   <shwo-onglet libelle="Échéances" detail="1 en retard depuis le 28 mars" [compteur]="4" [alerte]="true">…</shwo-onglet>
 */
@Component({
  selector: 'shwo-onglet',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<ng-template #contenu><ng-content /></ng-template>`,
})
export class Onglet {
  readonly libelle = input.required<string>();
  /** Facultative : une icône Lucide devant le libellé, pour reconnaître l'onglet d'un coup d'œil. */
  readonly icone = input<IconNode>();
  readonly detail = input<string>();
  readonly compteur = input<number | null>(null);
  readonly alerte = input(false);
  readonly contenu = viewChild.required<TemplateRef<unknown>>('contenu');
}

/**
 * Le groupe d'onglets, accessible au clavier selon le modèle WAI-ARIA « tabs » :
 * flèches gauche et droite pour passer d'un onglet à l'autre, Début et Fin pour aller aux extrémités.
 * Seul le panneau actif est affiché ; l'onglet actif est lisible et modifiable par le parent : [(actif)].
 */
@Component({
  selector: 'shwo-onglets',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [NgTemplateOutlet, Icone],
  template: `
    <div class="onglets__liste" role="tablist" [attr.aria-label]="titre()">
      @for (onglet of onglets(); track onglet; let i = $index) {
        <button
          #bouton
          type="button"
          role="tab"
          class="onglet"
          [class.onglet--actif]="i === actif()"
          [id]="id + '-onglet-' + i"
          [attr.aria-selected]="i === actif()"
          [attr.aria-controls]="id + '-panneau-' + i"
          [tabIndex]="i === actif() ? 0 : -1"
          (click)="activer(i)"
          (keydown)="clavier($event, i)"
        >
          <span class="onglet__ligne">
            @if (onglet.icone(); as icone) {
              <shwo-icone class="onglet__icone" [icone]="icone" taille="1.1em" />
            }
            <span class="onglet__libelle">{{ onglet.libelle() }}</span>
            @if (onglet.compteur() !== null) {
              <span class="onglet__compteur">{{ onglet.compteur() }}</span>
            }
            @if (onglet.alerte()) {
              <span class="onglet__alerte" aria-hidden="true"></span>
              <span class="visuellement-cache">, demande votre attention</span>
            }
          </span>
          @if (onglet.detail(); as detail) {
            <span class="onglet__detail">{{ detail }}</span>
          }
        </button>
      }
    </div>
    @if (ongletActif(); as onglet) {
      <div
        class="onglets__panneau"
        role="tabpanel"
        tabindex="0"
        [id]="id + '-panneau-' + actif()"
        [attr.aria-labelledby]="id + '-onglet-' + actif()"
      >
        <ng-container [ngTemplateOutlet]="onglet.contenu()" />
      </div>
    }
  `,
  styles: `
    :host { display: block; }
    .onglets__liste {
      display: flex;
      gap: var(--e1);
      border-bottom: var(--filet) solid var(--trait);
      position: relative;
    }
    .onglet {
      position: relative;
      display: flex; flex-direction: column; align-items: flex-start; gap: 2px;
      min-width: 9rem;
      padding: var(--e3) var(--e4) var(--e3);
      border: 0; background: none;
      font: inherit; text-align: left; color: var(--texte-doux);
      cursor: pointer;
      border-radius: var(--rayon-controle) var(--rayon-controle) 0 0;
      transition: background-color var(--duree), color var(--duree);
    }
    .onglet:hover { background: var(--lavande); color: var(--encre); }
    .onglet:focus-visible { outline: none; box-shadow: inset var(--focus); }

    /* L'onglet actif est souligné d'un trait épais qui recouvre la bordure de la liste. */
    .onglet::after {
      content: ''; position: absolute; left: var(--e3); right: var(--e3); bottom: -1.5px;
      height: 3px; border-radius: 3px 3px 0 0; background: transparent;
      transition: background-color var(--duree);
    }
    .onglet--actif { color: var(--encre); }
    .onglet--actif::after { background: var(--amethyste); }

    .onglet__ligne { display: flex; align-items: center; gap: var(--e2); }
    .onglet__icone { color: var(--texte-doux); }
    .onglet--actif .onglet__icone { color: var(--amethyste); }
    .onglet__libelle { font-weight: 600; font-size: var(--taille-m); }
    .onglet__compteur {
      min-width: 1.5rem; padding: 0 6px; border-radius: 999px;
      background: var(--lavande); color: var(--amethyste-fonce);
      font-size: var(--taille-xs); font-weight: 600; text-align: center; line-height: 1.4rem;
    }
    .onglet--actif .onglet__compteur { background: var(--amethyste); color: var(--sur-action); }
    .onglet__alerte { width: 8px; height: 8px; border-radius: 50%; background: var(--rouge); }
    .onglet__detail { font-size: var(--taille-xs); line-height: 1.3; max-width: 16rem; }

    /* Sur téléphone, le détail laisse la place à plus d'onglets. */
    @media (max-width: 640px) {
      .onglet { min-width: 0; flex: none; padding-inline: var(--e3); }
      .onglet__detail { display: none; }
    }

    .onglets__panneau { padding-top: var(--e5); }
    .onglets__panneau:focus-visible { outline: none; box-shadow: var(--focus); border-radius: var(--rayon-controle); }
  `,
})
export class Onglets {
  /** Décrit le groupe pour les lecteurs d'écran, par exemple « Dossier de l'inscription ». */
  readonly titre = input.required<string>();
  readonly actif = model(0);

  protected readonly id = `onglets-${prochainId++}`;
  protected readonly onglets = contentChildren(Onglet);
  protected readonly ongletActif = computed(() => this.onglets()[this.actif()]);
  private readonly boutons = viewChildren<ElementRef<HTMLButtonElement>>('bouton');

  protected activer(index: number): void {
    this.actif.set(index);
    this.boutons()[index]?.nativeElement.focus();
  }

  protected clavier(evenement: KeyboardEvent, index: number): void {
    const dernier = this.onglets().length - 1;
    const cible = {
      ArrowRight: index === dernier ? 0 : index + 1,
      ArrowLeft: index === 0 ? dernier : index - 1,
      Home: 0,
      End: dernier,
    }[evenement.key];

    if (cible !== undefined) {
      evenement.preventDefault();
      this.activer(cible);
    }
  }
}
