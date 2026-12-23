import { ChangeDetectionStrategy, Component, computed, inject, input, resource, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ChevronLeft, ChevronRight, CircleAlert, Printer } from 'lucide';
import { EncaissementsApi } from '../../core/api/encaissements-api';
import { lireProbleme } from '../../core/api/problemes';
import { Referentiel } from '../../core/referentiel';
import { libelleMode } from '../../shared/format/libelles';
import { estVente, libelleVente, lienRecu } from '../encaissements/lien-recu';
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
  imports: [DatePipe, RouterLink, Icone, Montant],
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
          <p class="vide">Aucun paiement encaissé pour le moment.</p>
        } @else {
          <p class="total">
            <span>{{ p.totalFiltre }} {{ p.totalFiltre > 1 ? 'paiements' : 'paiement' }}, en tout</span>
            <shwo-montant [valeur]="p.montantTotal" />
          </p>
          <ul class="paiements">
            @for (e of p.lignes; track e.paiementId) {
              <li class="paiement">
                <div class="paiement__haut">
                  <span class="paiement__date">{{ e.datePaiement | date: 'd MMMM y' }}</span>
                  <shwo-montant [valeur]="e.montant" />
                </div>
                <div class="paiement__bas">
                  <span>
                    {{ estVente(e) ? libelleVente(e) : nomLangue(e.langueId) + ' ' + e.niveau }} · {{ libelleMode(e.mode) }}{{ e.reference ? ', réf. ' + e.reference : '' }}
                  </span>
                  <span>
                    @if (e.soldeApres === null || e.soldeApres === undefined) {
                      <span class="solde">Document</span>
                    } @else if (e.soldeApres > 0) {
                      reste <shwo-montant [valeur]="e.soldeApres" ton="du" />
                    } @else {
                      <span class="solde">Soldé</span>
                    }
                  </span>
                </div>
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
        <p class="vide">Chargement des paiements…</p>
      }
    </div>
  `,
  styles: `
    .vide { color: var(--texte-doux); }
    .total {
      display: flex; flex-wrap: wrap; justify-content: space-between; align-items: baseline; gap: var(--e2);
      margin-bottom: var(--e4); padding: var(--e3) var(--e4); border-radius: var(--rayon-controle);
      background: var(--lavande); color: var(--texte-doux); font-size: var(--taille-s);
    }
    .total shwo-montant { font-size: var(--taille-l); }
    .paiements { display: flex; flex-direction: column; gap: var(--e2); margin: 0; padding: 0; list-style: none; }
    .paiement {
      display: flex; flex-direction: column; gap: var(--e1); padding: var(--e3) var(--e4);
      border: var(--filet) solid var(--trait); border-radius: var(--rayon-controle); background: var(--surface);
    }
    .paiement__haut, .paiement__bas {
      display: flex; flex-wrap: wrap; justify-content: space-between; align-items: baseline; gap: var(--e1) var(--e3);
    }
    .paiement__date { font-weight: 600; color: var(--encre); }
    .paiement__bas { font-size: var(--taille-s); color: var(--texte-doux); }
    .solde { font-weight: 600; color: var(--vert); }
    .paiement__recu {
      display: inline-flex; align-items: center; gap: var(--e1); width: fit-content;
      font-size: var(--taille-xs); font-weight: 600; color: var(--amethyste);
    }
    .pages { display: flex; justify-content: center; align-items: center; gap: var(--e3); margin-top: var(--e4); font-size: var(--taille-s); }
  `,
})
export class OngletPaiements {
  readonly apprenantId = input.required<string>();

  private readonly api = inject(EncaissementsApi);
  private readonly referentiel = inject(Referentiel);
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

  protected nomLangue(id: string): string {
    return this.referentiel.nomLangue(id);
  }
}
