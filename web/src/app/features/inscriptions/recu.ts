import { ChangeDetectionStrategy, Component, computed, effect, inject, input, resource, viewChild } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ArrowLeft, CircleAlert, Download, Printer } from 'lucide';
import { InscriptionsApi } from '../../core/api/inscriptions-api';
import { lireProbleme } from '../../core/api/problemes';
import { Recu } from '../../core/modeles';
import { LogoCentre } from '../../core/logo-centre';
import { Session } from '../../core/session';
import { deLangue, libelleMentionsLegales, libelleMode } from '../../shared/format/libelles';
import { FcfaPipe, TelephonePipe } from '../../shared/format/pipes';
import { Bouton } from '../../shared/ui/bouton';
import { Chargement } from '../../shared/ui/chargement';
import { Confirmation } from '../../shared/ui/confirmation';
import { Icone } from '../../shared/ui/icone';
import { Logo } from '../../shared/ui/logo';
import { Montant } from '../../shared/ui/montant';
import { demandeAnnulationPaiement } from './annulation-paiement';
import { FeuilleRecu } from './feuille-recu';

/**
 * Le reçu remis à l'apprenant. À l'écran, on le voit comme une feuille ; à l'impression,
 * seule la feuille sort, sans le menu ni les boutons. Il porte le nom, les coordonnées, le logo
 * et les mentions du centre (onglet Paramètres) ; sans logo importé, celui de Shwo.
 */
@Component({
  selector: 'shwo-recu',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Chargement, FeuilleRecu, RouterLink, DatePipe, FcfaPipe, TelephonePipe, Bouton, Icone, Logo, Montant],
  templateUrl: './recu.html',
  styleUrl: './recu.scss',
})
export class RecuPaiement {
  readonly id = input.required<string>();
  readonly paiementId = input.required<string>();

  private readonly api = inject(InscriptionsApi);
  private readonly confirmation = inject(Confirmation);
  private readonly session = inject(Session);
  protected readonly peutAnnuler = computed(() => this.session.aLeRole('Directeur', 'Secretaire'));
  protected readonly icones = { retour: ArrowLeft, imprimer: Printer, telecharger: Download, alerte: CircleAlert };
  protected readonly libelleMode = libelleMode;
  protected readonly deLangue = deLangue;
  protected readonly mentionsLegales = libelleMentionsLegales;
  protected readonly lireProbleme = lireProbleme;

  protected readonly recu = resource({
    params: () => ({ id: this.id(), paiementId: this.paiementId() }),
    loader: ({ params }) => this.api.recu(params.id, params.paiementId),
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

  protected async annuler(recu: Recu): Promise<void> {
    await this.confirmation.demander(
      demandeAnnulationPaiement({ ...recu, numeroRecu: recu.numero }, async (motif) => {
        await this.api.annulerPaiement(this.id(), this.paiementId(), motif);
        this.recu.reload();
      }),
    );
  }

  protected imprimer(): void {
    window.print();
  }
}
