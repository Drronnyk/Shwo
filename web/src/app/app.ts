import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { Session } from './core/session';
import { VeilleAcces } from './core/veille-acces';
import { BandeauConnexion } from './layout/bandeau-connexion';
import { CadenasAcces } from './layout/cadenas-acces';
import { ChargementPage } from './layout/chargement-page';
import { BoiteConfirmation } from './shared/ui/confirmation';
import { PileNotifications } from './shared/ui/pile-notifications';

@Component({
  selector: 'app-root',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterOutlet, BoiteConfirmation, BandeauConnexion, CadenasAcces, ChargementPage, PileNotifications],
  template: `
    <router-outlet /><shwo-chargement-page /><shwo-boite-confirmation /><shwo-pile-notifications /><shwo-bandeau-connexion />
    @defer (when session.blocage(); prefetch on idle) { <shwo-cadenas-acces /> }
  `,
})
export class App {
  protected readonly session = inject(Session);

  constructor() {
    inject(VeilleAcces);
  }
}
