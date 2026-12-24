import { ChangeDetectionStrategy, Component, OnInit, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { ArrowUpRight, CircleAlert, Settings } from 'lucide';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { EtatParametres } from './etat-parametres';
import { GROUPES_PARAMETRES } from './sections';

/**
 * L'onglet Paramètres du directeur : à gauche, les réglages rangés par groupes (Organisation, Guichet…) ;
 * à droite, la section choisie et son bouton « Enregistrer ». Chaque section a sa propre adresse
 * (/parametres/centre, /parametres/recus…) : on peut y revenir, la partager, et le bouton Précédent marche.
 * La page grandira par l'ajout d'entrées dans sections.ts, sans retoucher cette mise en page.
 */
@Component({
  selector: 'shwo-parametres',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Chargement, RouterLink, RouterLinkActive, RouterOutlet, Icone],
  providers: [EtatParametres],
  templateUrl: './parametres.html',
  styleUrl: './parametres.scss',
})
export class Parametres implements OnInit {
  protected readonly etat = inject(EtatParametres);
  protected readonly groupes = GROUPES_PARAMETRES;
  protected readonly icones = { page: Settings, ailleurs: ArrowUpRight, alerte: CircleAlert };

  ngOnInit(): void {
    void this.etat.charger();
  }
}
