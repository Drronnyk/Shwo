import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { LayoutGrid } from 'lucide';
import { Referentiel } from '../core/referentiel';
import { Session } from '../core/session';
import { Icone } from '../shared/ui/icone';
import { Logo } from '../shared/ui/logo';
import { BarreHaute } from './barre-haute';
import { navigationPour } from './navigation';

const CLE_REPLIE = 'shwo.menu-replie';
const ECRAN_ETROIT = '(max-width: 900px)';

/**
 * La structure de toutes les pages une fois connecté :
 * - à gauche, la barre latérale sombre, menu groupé en sections, repliable en rail d'icônes ;
 * - en haut, la barre de recherche, de site et de compte (voir BarreHaute) ;
 * - au centre, la page.
 * Sur un écran étroit, la barre latérale devient un tiroir qui glisse par-dessus la page.
 */
@Component({
  selector: 'shwo-coque',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, BarreHaute, Icone, Logo],
  templateUrl: './coque.html',
  styleUrl: './coque.scss',
})
export class Coque {
  protected readonly icones = { atelier: LayoutGrid };
  private readonly session = inject(Session);

  protected readonly sections = computed(() => {
    const role = this.session.utilisateur()?.role;
    return role ? navigationPour(role) : [];
  });

  private readonly requeteEtroite = matchMedia(ECRAN_ETROIT);
  protected readonly ecranEtroit = signal(this.requeteEtroite.matches);
  protected readonly replie = signal(localStorage.getItem(CLE_REPLIE) === 'oui');
  protected readonly tiroirOuvert = signal(false);
  /** Le rail d'icônes n'existe que sur grand écran : dans le tiroir, on voit toujours les libellés. */
  protected readonly enRail = computed(() => this.replie() && !this.ecranEtroit());

  constructor() {
    // Les noms des sites servent partout : barre du haut, accueil, listes.
    void inject(Referentiel).charger().catch(() => undefined);
    this.requeteEtroite.addEventListener('change', (e) => this.ecranEtroit.set(e.matches));
    // Sur un écran étroit, le tiroir se referme dès qu'on a choisi une page.
    inject(Router)
      .events.pipe(
        filter((e) => e instanceof NavigationEnd),
        takeUntilDestroyed(),
      )
      .subscribe(() => this.tiroirOuvert.set(false));
  }

  protected basculerMenu(): void {
    if (this.ecranEtroit()) {
      this.tiroirOuvert.update((o) => !o);
      return;
    }
    this.replie.update((r) => !r);
    localStorage.setItem(CLE_REPLIE, this.replie() ? 'oui' : 'non');
  }
}
