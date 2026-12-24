import { ChangeDetectionStrategy, Component, computed, inject, input, resource, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ChevronLeft, ChevronRight, CircleAlert, Printer } from 'lucide';
import { EncaissementsApi } from '../../core/api/encaissements-api';
import { lireProbleme } from '../../core/api/problemes';
import { Referentiel } from '../../core/referentiel';
import { libelleMode } from '../../shared/format/libelles';
import { estVente, libelleVente, lienRecu } from '../encaissements/lien-recu';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { Montant } from '../../shared/ui/montant';

/** Une fiche se lit d'un trait : 50 paiements par page, c'est déjà plusieurs années de cours. */
const TAILLE = 50;

/**
 * L'onglet Paiements de la fiche d'un apprenant : tous ses paiements, toutes inscriptions confondues,
 * du plus récent au plus ancien, avec le reçu, le cours et ce qui restait dû après chacun.
 * Un nouvel encaissement y apparaît dès qu'on rouvre la fiche. Les paiements annulés n'y figurent pas.
 */
@Component({
  selector: 'shwo-onglet-paiements',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Chargement, DatePipe, RouterLink, Icone, Montant],
  template: `
    <div aria-live="polite">
      @if (erreur(); as message) {
        <p class="etat etat--erreur" role="alert">
          <shwo-icone [icone]="icones.alerte" taille="1.15em" />
          <span>{{ message }}</span>
        </p>
      } @else if (paiements.hasValue()) {
        @let p = paiements.value();
        @if (p.totalFiltre === 0) {
          <p class="rubrique__aide">Aucun paiement.</p>
        } @else {
          <div class="rubrique__entete total">
            <h3 class="rubrique__titre">{{ p.totalFiltre }} {{ p.totalFiltre > 1 ? 'paiements' : 'paiement' }}</h3>
            <shwo-montant [valeur]="p.montantTotal" />
          </div>
          <ul class="rangees">
            @for (e of p.lignes; track e.paiementId) {
              <li class="rangee">
                <span class="rangee__textes">
                  <span class="rangee__nom">{{ estVente(e) ? libelleVente(e) : referentiel.nomFormation(e) }}</span>
                  <span class="rangee__detail">
                    {{ e.datePaiement | date: 'd MMM y' }} · {{ libelleMode(e.mode) }}{{ e.reference ? ', réf. ' + e.reference : '' }}
                  </span>
                </span>
                <span class="paiement__montant">
                  <shwo-montant [valeur]="e.montant" />
                  <span class="rangee__detail">
                    @if (e.soldeApres === null || e.soldeApres === undefined) {
                      Document
                    } @else if (e.soldeApres > 0) {
                      reste <shwo-montant [valeur]="e.soldeApres" ton="du" />
                    } @else {
                      <span class="paiement__solde">Soldé</span>
                    }
                  </span>
                </span>
                <a class="paiement__recu" [routerLink]="lienRecu(e)">
                  <shwo-icone [icone]="icones.recu" taille="1em" />
                  Reçu {{ e.numeroRecu }}
                </a>
              </li>
            }
          </ul>
          @if (p.nombreDePages > 1) {
            <nav class="pages" aria-label="Pages des paiements">
              <button type="button" class="page-bouton" [disabled]="p.page === 1" (click)="page.set(p.page - 1)" aria-label="Paiements plus récents">
                <shwo-icone [icone]="icones.precedent" taille="1.1em" />
              </button>
              <span>Page {{ p.page }} sur {{ p.nombreDePages }}</span>
              <button type="button" class="page-bouton" [disabled]="p.page === p.nombreDePages" (click)="page.set(p.page + 1)" aria-label="Paiements plus anciens">
                <shwo-icone [icone]="icones.suivant" taille="1.1em" />
              </button>
            </nav>
          }
        }
      } @else {
        <shwo-chargement forme="ligne" libelle="Chargement des paiements…" />
      }
    </div>
  `,
  styles: `
    .total { margin-bottom: var(--e2); }
    .total shwo-montant { font-size: var(--taille-l); }
    .paiement__montant { display: flex; flex-direction: column; align-items: flex-end; }
    .paiement__solde { font-weight: 600; color: var(--vert); }
    .paiement__recu {
      display: inline-flex; align-items: center; gap: var(--e1); min-width: 8.5rem;
      font-size: var(--taille-xs); font-weight: 550; color: var(--amethyste); text-decoration: none;
    }
    .paiement__recu:hover { text-decoration: underline; }
    .pages { display: flex; justify-content: center; align-items: center; gap: var(--e3); margin-top: var(--e4); font-size: var(--taille-s); }
  `,
})
export class OngletPaiements {
  readonly apprenantId = input.required<string>();

  private readonly api = inject(EncaissementsApi);
  protected readonly referentiel = inject(Referentiel);
  protected readonly icones = { alerte: CircleAlert, recu: Printer, precedent: ChevronLeft, suivant: ChevronRight };
  protected readonly libelleMode = libelleMode;
  protected readonly estVente = estVente;
  protected readonly libelleVente = libelleVente;
  protected readonly lienRecu = lienRecu;
  protected readonly page = signal(1);

  protected readonly paiements = resource({
    params: () => ({ apprenantId: this.apprenantId(), page: this.page(), taille: TAILLE }),
    loader: ({ params }) => this.api.lister(params),
  });

  protected readonly erreur = computed(() => {
    const erreur = this.paiements.error();
    return erreur ? lireProbleme(erreur).title : null;
  });
}
