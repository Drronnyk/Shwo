import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { FicheOuverte } from '../core/fiche-ouverte';
import { FicheApprenant } from '../features/apprenants/fiche-apprenant';
import { FicheMembre } from '../features/personnel/fiche-membre';

/**
 * Affiche la fiche demandée, en panneau par-dessus la page. Posé une seule fois, dans la coque.
 * Le @for sur l'Id recrée la fiche quand on en ouvre une autre : elle repart de son premier onglet.
 */
@Component({
  selector: 'shwo-hote-fiche',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FicheApprenant, FicheMembre],
  template: `
    @if (fiche.demande(); as d) {
      @for (cle of [d.type + d.id]; track cle) {
        @switch (d.type) {
          @case ('apprenant') {
            <shwo-fiche-apprenant [id]="d.id" [edition]="d.edition" />
          }
          @case ('membre') {
            <shwo-fiche-membre [id]="d.id" [edition]="d.edition" />
          }
        }
      }
    }
  `,
})
export class HoteFiche {
  protected readonly fiche = inject(FicheOuverte);
}
