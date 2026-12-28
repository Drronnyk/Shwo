import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { NavigationEnd, NavigationStart, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FicheOuverte } from '../core/fiche-ouverte';
import { Referentiel } from '../core/referentiel';
import { Session } from '../core/session';
import { Icone } from '../shared/ui/icone';
import { Logo } from '../shared/ui/logo';
import { BarreHaute } from './barre-haute';
import { CadenasAbonnement } from './cadenas-abonnement';
import { HoteFiche } from './hote-fiche';
import { navigationPour, piedPour } from './navigation';

const CLE_REPLIE = 'shwo.menu-replie';
const ECRAN_ETROIT = '(max-width: 900px)';

/**
 * La structure de toutes les pages une fois connecté :
 * - à gauche, la barre latérale sombre, menu groupé en sections, repliable en rail d'icônes ;
 * - en haut, la barre de recherche, de site et de compte (voir BarreHaute) ;
 * - au centre, la page ; par-dessus, la fiche ouverte s'il y en a une (voir HoteFiche).
 * Sur un écran étroit, la barre latérale devient un tiroir qui glisse par-dessus la page.
 */
@Component({
  selector: 'shwo-coque',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, BarreHaute, CadenasAbonnement, HoteFiche, Icone, Logo],
  templateUrl: './coque.html',
  styleUrl: './coque.scss',
})
export class Coque {
  private readonly session = inject(Session);

  protected readonly sections = computed(() => {
    const utilisateur = this.session.utilisateur();
    return utilisateur ? navigationPour(utilisateur.role, utilisateur.estAdministrateurPlateforme === true) : [];
  });

  protected readonly pied = computed(() => {
    const utilisateur = this.session.utilisateur();
    return utilisateur ? piedPour(utilisateur.role) : [];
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
    // Le bouton Retour du navigateur referme la fiche ouverte : elle n'a pas d'adresse à elle,
    // on ne la laisse pas flotter au-dessus d'une autre page.
    const router = inject(Router);
    const fiche = inject(FicheOuverte);
    router.events
      .pipe(
        filter((e) => e instanceof NavigationStart && e.navigationTrigger === 'popstate'),
        takeUntilDestroyed(),
      )
      .subscribe(() => fiche.fermer());
    // Sur un écran étroit, le tiroir se referme dès qu'on a choisi une page.
    router.events.pipe(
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
