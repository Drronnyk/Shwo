import { ChangeDetectionStrategy, Component, ViewEncapsulation } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Logo } from '../../shared/ui/logo';
import { Confiance } from './parties/confiance';
import { Demarrage } from './parties/demarrage';
import { Demo } from './parties/demo';
import { Equipe } from './parties/equipe';
import { Fonctions } from './parties/fonctions';
import { Heros } from './parties/heros';
import { HistoireImpaye } from './parties/histoire-impaye';
import { MotLangue } from './parties/mot-langue';
import { Partout } from './parties/partout';
import { Tarifs } from './parties/tarifs';

/**
 * La page d'accueil publique, vue à l'adresse « / » par qui n'est pas connecté. Chaque partie de la page est un composant.
 * Les styles ne sont pas isolés (ViewEncapsulation.None) : les classes « vit- » servent à toutes les parties,
 * et ne se chargent qu'avec cette page.
 */
@Component({
  selector: 'shwo-vitrine',
  changeDetection: ChangeDetectionStrategy.OnPush,
  encapsulation: ViewEncapsulation.None,
  imports: [
    RouterLink, Logo, Heros, MotLangue, HistoireImpaye, Fonctions, Equipe, Demarrage, Tarifs, Partout, Confiance, Demo,
  ],
  templateUrl: './vitrine.html',
  styleUrl: './vitrine.scss',
})
export class Vitrine {
  protected readonly annee = new Date().getFullYear();
}
