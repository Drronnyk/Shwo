import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { FicheOuverte, TypeFiche } from '../core/fiche-ouverte';
import { Referentiel } from '../core/referentiel';
import { SiteCourant } from '../core/site-courant';
import { FicheApprenant } from '../features/apprenants/fiche-apprenant';
import { FormulaireApprenant } from '../features/apprenants/formulaire-apprenant';
import { FicheMembre } from '../features/personnel/fiche-membre';
import { FormulaireMembre } from '../features/personnel/formulaire-membre';
import { PanneauFiche } from '../shared/ui/panneau-fiche';

/**
 * Affiche la fiche demandée (ou le formulaire d'une nouvelle), en panneau par-dessus la page. Posé une seule fois, dans la coque.
 * Le @for sur l'Id recrée la fiche quand on en ouvre une autre : elle repart de son premier onglet.
 */
@Component({
  selector: 'shwo-hote-fiche',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FicheApprenant, FicheMembre, FormulaireApprenant, FormulaireMembre, PanneauFiche],
  template: `
    @if (fiche.demande(); as d) {
      @for (cle of [d.type + (d.id ?? '')]; track cle) {
        @switch (d.type) {
          @case ('apprenant') {
            @if (d.id; as id) {
              <shwo-fiche-apprenant [id]="id" [edition]="d.edition" />
            } @else {
              <shwo-panneau-fiche titre="Nouvel apprenant" [sousTitre]="nomDuSite()" initiales="+" (fermer)="fiche.fermer()">
                <shwo-formulaire-apprenant (enregistre)="creee('apprenant', $event)" (annuler)="fiche.fermer()" />
              </shwo-panneau-fiche>
            }
          }
          @case ('membre') {
            @if (d.id; as id) {
              <shwo-fiche-membre [id]="id" [edition]="d.edition" />
            } @else {
              <shwo-panneau-fiche titre="Nouveau membre" [sousTitre]="nomDuSite()" initiales="+" (fermer)="fiche.fermer()">
                <shwo-formulaire-membre (enregistre)="creee('membre', $event)" (annuler)="fiche.fermer()" />
              </shwo-panneau-fiche>
            }
          }
        }
      }
    }
  `,
})
export class HoteFiche {
  protected readonly fiche = inject(FicheOuverte);
  private readonly referentiel = inject(Referentiel);
  private readonly site = inject(SiteCourant);
  protected readonly nomDuSite = computed(() => {
    const id = this.site.id();
    return id ? `Site ${this.referentiel.nomSite(id)}` : '';
  });

  /** La nouvelle fiche prend la place du formulaire, et la liste derrière se recharge. */
  protected creee(type: TypeFiche, id: string): void {
    this.fiche.ouvrir(type, id);
    this.fiche.signalerChangement();
  }
}
