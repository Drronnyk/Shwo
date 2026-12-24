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
      <p class="intro">Apprenants, inscriptions et paiements se rangent par site. Un seul suffit pour démarrer.</p>
      <ol class="etapes">
        <li class="etape etape--maintenant" aria-current="step">
          <strong>Créez votre premier site</strong>
          <span>Son nom, sa ville et ses coordonnées.</span>
        </li>
        <li class="etape">
          <strong>Ouvrez vos langues</strong>
          <span>Les langues enseignées sur ce site, leurs niveaux et leurs tarifs.</span>
        </li>
        <li class="etape">
          <strong>Invitez votre équipe</strong>
          <span>Secrétaires et enseignants reçoivent un lien par e-mail.</span>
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
    .intro { margin-top: var(--e2); color: var(--texte-doux); }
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
      flex-direction: column;
      gap: var(--e1);
      padding-left: 2.75rem;
      font-size: var(--taille-s);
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
