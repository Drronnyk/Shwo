import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import type { IconNode } from 'lucide';
import { Icone } from '../../shared/ui/icone';

/**
 * Le cadre d'une section des Paramètres, à droite : l'icône, le titre, les actions en haut à droite
 * (« Nouveau créneau »), le contenu sous un trait, puis en bas à droite ce qui confirme la saisie (« Enregistrer »).
 * Le sous-titre est réservé à ce qu'on ne peut pas deviner : il n'explique pas le titre.
 *   <shwo-panneau-section titre="Identité du centre" [icone]="Landmark">
 *     <form id="formulaire-centre">…</form>
 *     <button confirmation shwoBouton type="submit" form="formulaire-centre">Enregistrer</button>
 *   </shwo-panneau-section>
 */
@Component({
  selector: 'shwo-panneau-section',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icone],
  template: `
    <section class="section" [attr.aria-labelledby]="'titre-' + cle()">
      <header class="section__entete">
        <span class="section__pastille" aria-hidden="true"><shwo-icone [icone]="icone()" taille="1.4rem" /></span>
        <div class="section__titres">
          <h2 [id]="'titre-' + cle()">{{ titre() }}</h2>
          @if (sousTitre(); as phrase) {
            <p>{{ phrase }}</p>
          }
        </div>
        <div class="section__actions"><ng-content select="[actions]" /></div>
      </header>
      <div class="section__corps"><ng-content /></div>
      <footer class="section__pied"><ng-content select="[confirmation]" /></footer>
    </section>
  `,
  styles: `
    :host { display: block; min-width: 0; }
    .section__entete {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: var(--e4);
      padding-bottom: var(--e5);
      border-bottom: var(--filet) solid var(--trait);
    }
    .section__pastille {
      display: grid;
      place-items: center;
      flex: none;
      width: 3rem;
      height: 3rem;
      border-radius: var(--rayon-panneau);
      background: var(--lavande);
      color: var(--amethyste);
    }
    .section__titres { flex: 1 1 14rem; min-width: 0; }
    h2 { font-size: var(--taille-xl); line-height: 1.2; }
    p { margin-top: var(--e1); color: var(--texte-doux); }
    .section__actions { display: flex; flex-wrap: wrap; gap: var(--e2); }
    .section__actions:empty { display: none; }
    .section__corps { padding-top: var(--e5); }
    .section__pied {
      display: flex;
      justify-content: flex-end;
      margin-top: var(--e5);
      padding-top: var(--e4);
      border-top: 1px solid var(--trait);
    }
    .section__pied:empty { display: none; }
  `,
})
export class PanneauSection {
  readonly cle = input.required<string>();
  readonly titre = input.required<string>();
  readonly sousTitre = input<string>();
  readonly icone = input.required<IconNode>();
}
