import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { Hourglass } from 'lucide';
import { TableauDeBord } from '../../core/modeles';
import { Icone } from '../../shared/ui/icone';

/**
 * Où en sont les inscriptions : en cours, finies et suspendues aujourd'hui, arrêtées sur la période,
 * et un rappel des niveaux qui finissent bientôt (le moment de proposer la suite).
 */
@Component({
  selector: 'shwo-statuts-inscriptions',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icone],
  template: `
    <ul class="statuts">
      @for (s of statuts(); track s.cle) {
        <li [class]="'statut statut--' + s.cle">
          <span class="valeur">{{ s.valeur }}</span>
          <span class="nom">{{ s.libelle }}</span>
          <span class="detail">{{ s.detail }}</span>
        </li>
      }
    </ul>
    @if (effectifs().finissentBientot > 0) {
      <p class="rappel">
        <shwo-icone [icone]="icone" taille="1.1em" />
        <span>
          <strong>{{ effectifs().finissentBientot }}
            {{ effectifs().finissentBientot > 1 ? 'niveaux finissent' : 'niveau finit' }}</strong>
          dans les deux semaines.
        </span>
      </p>
    }
  `,
  styles: `
    :host { display: flex; flex-direction: column; gap: var(--e4); }
    .statuts { display: grid; grid-template-columns: repeat(auto-fit, minmax(8.5rem, 1fr)); gap: var(--e3); margin: 0; padding: 0; list-style: none; }
    .statut {
      display: flex; flex-direction: column; gap: 2px; padding: var(--e4);
      border-top: 3px solid var(--texte-doux); border-radius: var(--rayon-controle); background: var(--lavande);
    }
    .statut--actives { border-top-color: var(--vert); }
    .statut--finies { border-top-color: var(--amethyste); }
    .statut--suspendues { border-top-color: var(--ocre); }
    .valeur { font-size: var(--taille-xl); font-weight: 600; line-height: 1.1; color: var(--encre); }
    .nom { font-weight: 600; color: var(--texte); }
    .detail { font-size: var(--taille-xs); color: var(--texte-doux); }
    .rappel {
      display: flex; align-items: flex-start; gap: var(--e2); padding: var(--e3) var(--e4);
      border-radius: var(--rayon-controle); background: var(--ocre-fond); color: var(--texte); font-size: var(--taille-s);
    }
    .rappel shwo-icone { flex: none; margin-top: 2px; color: var(--ocre); }
    @media (max-width: 600px) {
      .statuts { grid-template-columns: minmax(0, 1fr); }
      .statut { flex-direction: row; flex-wrap: wrap; align-items: baseline; gap: 0 var(--e2); }
      .detail { flex-basis: 100%; }
    }
  `,
})
export class StatutsInscriptions {
  readonly effectifs = input.required<TableauDeBord['effectifs']>();

  protected readonly icone = Hourglass;

  protected readonly statuts = computed(() => {
    const e = this.effectifs();
    return [
      { cle: 'actives', libelle: 'En cours', detail: 'cours suivis aujourd’hui', valeur: e.actives },
      { cle: 'finies', libelle: 'Niveau fini', detail: 'à terminer ou à poursuivre', valeur: e.niveauFini },
      { cle: 'suspendues', libelle: 'Suspendues', detail: 'en pause aujourd’hui', valeur: e.suspendues },
      { cle: 'terminees', libelle: 'Terminées', detail: 'arrêtées sur la période', valeur: e.termineesSurLaPeriode },
    ];
  });
}
