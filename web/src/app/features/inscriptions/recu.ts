import { ChangeDetectionStrategy, Component, inject, input, resource } from '@angular/core';
import { DatePipe, LowerCasePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ArrowLeft, CircleAlert, Printer } from 'lucide';
import { InscriptionsApi } from '../../core/api/inscriptions-api';
import { lireProbleme } from '../../core/api/problemes';
import { libelleMode } from '../../shared/format/libelles';
import { FcfaPipe, TelephonePipe } from '../../shared/format/pipes';
import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';
import { Logo } from '../../shared/ui/logo';
import { Montant } from '../../shared/ui/montant';

/**
 * Le reçu remis à l'apprenant. À l'écran, on le voit comme une feuille ; à l'impression,
 * seule la feuille sort, sans le menu ni les boutons.
 */
@Component({
  selector: 'shwo-recu',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, DatePipe, LowerCasePipe, FcfaPipe, TelephonePipe, Bouton, Icone, Logo, Montant],
  templateUrl: './recu.html',
  styleUrl: './recu.scss',
})
export class RecuPaiement {
  readonly id = input.required<string>();
  readonly paiementId = input.required<string>();

  private readonly api = inject(InscriptionsApi);
  protected readonly icones = { retour: ArrowLeft, imprimer: Printer, alerte: CircleAlert };
  protected readonly libelleMode = libelleMode;
  protected readonly lireProbleme = lireProbleme;

  protected readonly recu = resource({
    params: () => ({ id: this.id(), paiementId: this.paiementId() }),
    loader: ({ params }) => this.api.recu(params.id, params.paiementId),
  });

  protected imprimer(): void {
    window.print();
  }
}
