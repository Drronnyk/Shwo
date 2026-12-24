import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { BandeauConnexion } from './layout/bandeau-connexion';
import { ChargementPage } from './layout/chargement-page';
import { PileNotifications } from './shared/ui/pile-notifications';

@Component({
  selector: 'app-root',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterOutlet, BandeauConnexion, ChargementPage, PileNotifications],
  template: '<router-outlet /><shwo-chargement-page /><shwo-pile-notifications /><shwo-bandeau-connexion />',
})
export class App {}
