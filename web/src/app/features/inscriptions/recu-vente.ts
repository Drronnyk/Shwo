import { ChangeDetectionStrategy, Component, effect, inject, input, resource, viewChild } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ArrowLeft, CircleAlert, Download, Printer } from 'lucide';
import { InscriptionsApi } from '../../core/api/inscriptions-api';
import { lireProbleme } from '../../core/api/problemes';
import { LogoCentre } from '../../core/logo-centre';
import { libelleMentionsLegales, libelleMode } from '../../shared/format/libelles';
import { FcfaPipe, TelephonePipe } from '../../shared/format/pipes';
import { Bouton } from '../../shared/ui/bouton';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { Logo } from '../../shared/ui/logo';
import { Montant } from '../../shared/ui/montant';
import { FeuilleRecu } from './feuille-recu';

/**
 * Le reçu d'une vente de document, remis à l'apprenant : la même feuille que le reçu d'un paiement
 * (en-tête du centre, numéro du même compteur), avec le document, la quantité et le prix unitaire.
 */
@Component({
  selector: 'shwo-recu-vente',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Chargement, FeuilleRecu, RouterLink, DatePipe, FcfaPipe, TelephonePipe, Bouton, Icone, Logo, Montant],
  templateUrl: './recu-vente.html',
  styleUrl: './recu.scss',
})
export class RecuVente {
  readonly id = input.required<string>();
  readonly venteId = input.required<string>();

  private readonly api = inject(InscriptionsApi);
  protected readonly icones = { retour: ArrowLeft, imprimer: Printer, telecharger: Download, alerte: CircleAlert };
  protected readonly libelleMode = libelleMode;
  protected readonly mentionsLegales = libelleMentionsLegales;
  protected readonly lireProbleme = lireProbleme;

  protected readonly recu = resource({
    params: () => ({ id: this.id(), venteId: this.venteId() }),
    loader: ({ params }) => this.api.recuVente(params.id, params.venteId),
  });

  protected readonly feuille = viewChild(FeuilleRecu);
  protected readonly logo = inject(LogoCentre);

  constructor() {
    effect(() => {
      const centre = this.recu.value()?.centre;
      if (centre) {
        void this.logo.suivre(centre);
      }
    });
  }

  protected imprimer(): void {
    window.print();
  }
}
