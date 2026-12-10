import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { PileNotifications } from './shared/ui/pile-notifications';

@Component({
  selector: 'app-root',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterOutlet, PileNotifications],
  template: '<router-outlet /><shwo-pile-notifications />',
})
export class App {}
