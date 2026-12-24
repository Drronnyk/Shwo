import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Building2 } from 'lucide';
import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';

/**
 * Ce que voit le directeur d'un centre qui n'a encore aucun site. Tout dans Shwo se range par site : le premier
 * est donc la seule chose à faire maintenant, et les deux suivantes disent où l'on va.
 */
@Component({
  selector: 'shwo-premiers-pas',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Bouton, Icone, RouterLink],
  template: `
    <section class="feuille" aria-labelledby="titre-premiers-pas">
      <h2 id="titre-premiers-pas">Commencez par votre premier site</h2>
      <ol class="etapes">
        <li class="etape etape--maintenant" aria-current="step">
          <strong>Créez votre premier site</strong>
        </li>
        <li class="etape">
          <strong>Ouvrez vos langues</strong>
        </li>
        <li class="etape">
          <strong>Invitez votre équipe</strong>
        </li>
      </ol>
      <a shwoBouton class="bouton" routerLink="/sites" [queryParams]="{ nouveau: 1 }">
        <shwo-icone [icone]="site" taille="1.1em" />
        Créer mon premier site
      </a>
    </section>
  `,
  styles: `
    .feuille { padding: var(--e5); }
    .etapes {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(min(100%, 15rem), 1fr));
      gap: var(--e4);
      margin: var(--e5) 0;
      padding: 0;
      list-style: none;
      counter-reset: etape;
    }
    .etape {
      position: relative;
      display: flex;
      align-items: center;
      min-height: 2rem;
      padding-left: 2.75rem;
      color: var(--texte-doux);
      counter-increment: etape;
    }
    .etape strong { font-size: 0.9375rem; color: var(--encre); }
    .etape::before {
      content: counter(etape);
      position: absolute;
      top: 0;
      left: 0;
      display: grid;
      place-items: center;
      width: 2rem;
      height: 2rem;
      border: 1px solid var(--trait);
      border-radius: 50%;
      font-weight: 600;
    }
    .etape--maintenant::before { border-color: var(--amethyste); background: var(--amethyste); color: var(--blanc); }
  `,
})
export class PremiersPas {
  protected readonly site = Building2;
}
