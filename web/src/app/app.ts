import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { ChargementPage } from './layout/chargement-page';
import { PileNotifications } from './shared/ui/pile-notifications';

@Component({
  selector: 'app-root',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterOutlet, ChargementPage, PileNotifications],
  template: '<router-outlet /><shwo-chargement-page /><shwo-pile-notifications />',
})
export class App {}
