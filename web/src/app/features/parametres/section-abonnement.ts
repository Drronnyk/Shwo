import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, resource } from '@angular/core';
import { BadgeCheck, Download } from 'lucide';
import { CentreApi } from '../../core/api/centre-api';
import { FacturesApi } from '../../core/api/factures-api';
import { lireProbleme } from '../../core/api/problemes';
import { enregistrerFichier } from '../../core/enregistrer-fichier';
import { Facture } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { etatFacture } from '../../shared/format/facture';
import { FcfaPipe } from '../../shared/format/pipes';
import { Bouton } from '../../shared/ui/bouton';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { Pastille } from '../../shared/ui/pastille';
import { PanneauSection } from './panneau-section';

/** Paramètres › Abonnement et factures : le forfait du centre, son échéance, et ses factures à télécharger. */
@Component({
  selector: 'shwo-section-abonnement',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Bouton, Chargement, DatePipe, FcfaPipe, Icone, PanneauSection, Pastille],
  template: `
    <shwo-panneau-section cle="abonnement" titre="Abonnement et factures" sousTitre="Votre forfait Shwo, pour tous vos sites." [icone]="icones.section">
      @if (donnees.hasValue()) {
        @let d = donnees.value();
        @if (d.abonnement; as a) {
          <p class="resume">
            Forfait <strong>{{ a.forfait }}</strong>, {{ a.etat === 'Termine' ? 'terminé le' : 'jusqu’au' }}
            <strong>{{ a.fin | date: 'd MMMM y' }}</strong>.
          </p>
        } @else {
          <p class="resume">Votre centre n’a pas de forfait à durée limitée : aucune échéance, aucune facture.</p>
        }
        @if (d.factures.length > 0) {
          <ul class="factures">
            @for (f of d.factures; track f.id) {
              <li class="facture">
                <div>
                  <p class="facture__numero">{{ f.numero }}</p>
                  <p class="facture__detail">
                    {{ f.montantFcfa | fcfa }},
                    @if (f.regleeLe) { réglée le {{ f.regleeLe | date: 'd MMMM y' }} } @else { à régler avant le {{ f.echeance | date: 'd MMMM y' }} }
                  </p>
                </div>
                <shwo-pastille [ton]="etat(f).ton">{{ etat(f).libelle }}</shwo-pastille>
                <button shwoBouton variante="secondaire" type="button" [attr.aria-label]="'Télécharger ' + f.numero" (click)="telecharger(f)">
                  <shwo-icone [icone]="icones.telecharger" taille="1.1em" />
                  Télécharger
                </button>
              </li>
            }
          </ul>
        }
      } @else if (donnees.error()) {
        <p class="etat etat--erreur" role="alert">Votre abonnement n’a pas pu être chargé. Rechargez la page.</p>
      } @else {
        <shwo-chargement libelle="Chargement…" />
      }
    </shwo-panneau-section>
  `,
  styles: `
    .factures { display: grid; gap: var(--e3); margin: var(--e5) 0 0; padding: 0; list-style: none; }
    .facture {
      display: flex; flex-wrap: wrap; align-items: center; gap: var(--e3);
      padding: var(--e3) var(--e4); border: 1px solid var(--trait); border-radius: var(--rayon-panneau);
    }
    .facture > div { flex: 1 1 14rem; }
    .facture__numero { font-weight: 600; color: var(--encre); }
    .facture__detail { font-size: var(--taille-s); color: var(--texte-doux); }
  `,
})
export class SectionAbonnement {
  private readonly centreApi = inject(CentreApi);
  private readonly facturesApi = inject(FacturesApi);
  private readonly notifications = inject(Notifications);
  protected readonly icones = { section: BadgeCheck, telecharger: Download };
  protected readonly etat = etatFacture;

  protected readonly donnees = resource({
    loader: async () => {
      const [abonnement, factures] = await Promise.all([this.centreApi.abonnement(), this.facturesApi.deMonCentre()]);
      return { abonnement, factures };
    },
  });

  protected async telecharger(facture: Facture): Promise<void> {
    try {
      enregistrerFichier(await this.facturesApi.pdfDeMonCentre(facture.id), `${facture.numero}.pdf`);
    } catch (e) {
      this.notifications.afficher(`La facture n’a pas pu être préparée. ${lireProbleme(e).title}`, 'erreur');
    }
  }
}
