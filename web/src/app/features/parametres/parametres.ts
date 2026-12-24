import { ChangeDetectionStrategy, Component, ElementRef, Injector, OnInit, afterNextRender, inject, viewChild } from '@angular/core';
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
 * La page occupe toute la zone de travail, sans feuille ni marge. Sur grand écran, chaque côté défile seul : la liste reste sous la main quelle que soit la longueur de la section.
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

  private readonly injecteur = inject(Injector);
  private readonly navigation = viewChild.required<ElementRef<HTMLElement>>('navigation');
  private readonly contenu = viewChild.required<ElementRef<HTMLElement>>('contenu');

  ngOnInit(): void {
    void this.etat.charger();
  }

  /** Une nouvelle section commence en haut, et son entrée reste visible dans la liste, même sur téléphone. */
  protected sectionOuverte(): void {
    this.contenu().nativeElement.scrollTop = 0;
    afterNextRender(() => this.montrerEntree(), { injector: this.injecteur });
  }

  /** On déplace la liste seule, sans scrollIntoView, qui ferait aussi défiler la page. */
  private montrerEntree(): void {
    const liste = this.navigation().nativeElement;
    const entree = liste.querySelector<HTMLElement>('[aria-current="page"]');
    if (!entree) {
      return;
    }
    const cadre = liste.getBoundingClientRect();
    const place = entree.getBoundingClientRect();
    if (place.left < cadre.left || place.right > cadre.right) {
      liste.scrollLeft += place.left - cadre.left - (cadre.width - place.width) / 2;
    }
    if (place.top < cadre.top || place.bottom > cadre.bottom) {
      liste.scrollTop += place.top - cadre.top - (cadre.height - place.height) / 2;
    }
  }
}
