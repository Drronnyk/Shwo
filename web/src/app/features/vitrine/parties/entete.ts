import {
  afterNextRender, ChangeDetectionStrategy, Component, DestroyRef, ElementRef, inject, signal, viewChild,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { ChevronDown, LayoutGrid, LogIn, Menu, MessageCircleQuestionMark, Rocket, Tag, X } from 'lucide';
import { Icone } from '../../../shared/ui/icone';
import { Logo } from '../../../shared/ui/logo';
import { FAMILLES } from '../contenu';

/**
 * La barre du haut reste à l'écran et dit où l'on est dans la page. « Fonctions » ouvre un panneau avec les familles de
 * fonctions ; sur petit écran, le même panneau porte tout le menu.
 */
@Component({
  selector: 'shwo-vitrine-entete',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icone, Logo, RouterLink],
  host: { '(document:click)': 'fermerSiDehors($event)', '(keydown.escape)': 'fermerAuClavier()' },
  templateUrl: './entete.html',
  styleUrl: './entete.scss',
})
export class Entete {
  private readonly hote: HTMLElement = inject(ElementRef).nativeElement;
  private readonly bouton = viewChild.required<ElementRef<HTMLButtonElement>>('bouton');

  protected readonly familles = FAMILLES;
  protected readonly icones = { fonctions: LayoutGrid, chevron: ChevronDown, menu: Menu, fermer: X, connexion: LogIn };
  protected readonly liens = [
    { ancre: 'demarrage', nom: 'Démarrage', icone: Rocket },
    { ancre: 'tarifs', nom: 'Tarifs', icone: Tag },
    { ancre: 'questions', nom: 'Questions', icone: MessageCircleQuestionMark },
  ];

  protected readonly ouvert = signal(false);
  /** L'ancre de la partie au milieu de l'écran, ou null entre deux parties du menu. */
  protected readonly active = signal<string | null>(null);

  constructor() {
    const destruction = inject(DestroyRef);
    afterNextRender(() => {
      if (typeof IntersectionObserver === 'undefined') {
        return;
      }
      // La partie active est celle qui croise une ligne au milieu de l'écran.
      const observateur = new IntersectionObserver(
        (entrees) => {
          for (const { target, isIntersecting } of entrees) {
            if (isIntersecting) {
              this.active.set(target.id);
            } else if (this.active() === target.id) {
              this.active.set(null);
            }
          }
        },
        { rootMargin: '-50% 0px -50% 0px' },
      );
      for (const ancre of ['fonctions', ...this.liens.map((lien) => lien.ancre)]) {
        const partie = document.getElementById(ancre);
        if (partie) {
          observateur.observe(partie);
        }
      }
      destruction.onDestroy(() => observateur.disconnect());
    });
  }

  protected fermerSiDehors(evenement: Event): void {
    if (!this.hote.contains(evenement.target as Node)) {
      this.ouvert.set(false);
    }
  }

  protected fermerAuClavier(): void {
    if (this.ouvert()) {
      this.ouvert.set(false);
      this.bouton().nativeElement.focus();
    }
  }
}
