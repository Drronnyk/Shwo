import { ChangeDetectionStrategy, Component, computed, inject, input, output, signal } from '@angular/core';
import { CircleAlert } from 'lucide';
import { LanguesApi } from '../../core/api/langues-api';
import { lireProbleme } from '../../core/api/problemes';
import { cequiManque, preparation } from '../../core/langues';
import { Langue, Site, Tarif } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { Confirmation } from '../../shared/ui/confirmation';
import { Icone } from '../../shared/ui/icone';

/**
 * L'onglet Sites autorisés : un interrupteur par site. Ouverte sur un site, la langue y est proposée
 * à l'inscription dès que chacun de ses niveaux y a un prix. Fermée, plus personne ne s'y inscrit,
 * mais les inscriptions en cours continuent. Le directeur bascule ; la secrétaire lit.
 */
@Component({
  selector: 'shwo-onglet-sites',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icone],
  template: `
    @if (erreur(); as message) {
      <p class="etat etat--erreur" role="alert">
        <shwo-icone [icone]="icones.alerte" taille="1.15em" />
        <span>{{ message }}</span>
      </p>
    }

    <ul class="rangees" [style.--couleur-langue]="langue().couleur">
      @for (s of etats(); track s.site.id) {
        <li class="rangee">
          <span class="rangee__textes">
            <span class="rangee__nom">{{ s.site.nom }}</span>
            <span class="rangee__detail">{{ s.site.ville }}</span>
          </span>
          <span class="rangee__detail" [class.rangee__detail--pret]="s.prete" [class.rangee__detail--manque]="!s.prete">
            {{ s.prete ? 'Proposée à l’inscription' : s.manque }}
          </span>
          @if (peutModifier()) {
            <label class="interrupteur">
              <span class="visuellement-cache">Autoriser {{ langue().nom }} sur le site {{ s.site.nom }}</span>
              <input type="checkbox" role="switch" [checked]="s.ouverte" [disabled]="envoi() !== null"
                (change)="basculer(s.site, $any($event.target).checked, $event)" />
              <span class="interrupteur__piste" aria-hidden="true"></span>
            </label>
          } @else {
            <span class="rangee__detail">{{ s.ouverte ? 'Autorisée' : 'Non autorisée' }}</span>
          }
        </li>
      }
    </ul>
  `,
})
export class OngletSites {
  readonly langue = input.required<Langue>();
  readonly sites = input.required<Site[]>();
  readonly tarifs = input.required<Tarif[]>();
  readonly peutModifier = input(false);
  /** La langue a été ouverte ou fermée quelque part : la fiche relit le référentiel. */
  readonly change = output<void>();

  private readonly api = inject(LanguesApi);
  private readonly notifications = inject(Notifications);
  private readonly confirmation = inject(Confirmation);
  protected readonly icones = { alerte: CircleAlert };

  protected readonly envoi = signal<string | null>(null);
  protected readonly erreur = signal<string | null>(null);

  protected readonly etats = computed(() =>
    this.sites().map((site) => {
      const p = preparation(this.langue(), this.tarifs(), site.id);
      return { site, ouverte: p.ouverte, prete: p.prete, manque: cequiManque(p) };
    }),
  );

  protected async basculer(site: Site, ouverte: boolean, evenement: Event): Promise<void> {
    const interrupteur = evenement.target as HTMLInputElement;
    this.erreur.set(null);
    if (!ouverte) {
      const fait = await this.confirmation.demander({
        operation: `fermer ${this.langue().nom} sur le site ${site.nom}`,
        consequence: 'Plus de nouvelles inscriptions ; les cours en cours se poursuivent.',
        bouton: 'Fermer',
        danger: true,
        faire: () => this.changerOuverture(site, false),
      });
      interrupteur.checked = !fait;
      return;
    }

    this.envoi.set(site.id);
    try {
      await this.changerOuverture(site, true);
    } catch (e) {
      // L'interrupteur revient à sa place : rien n'a changé.
      interrupteur.checked = false;
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(null);
    }
  }

  private async changerOuverture(site: Site, ouverte: boolean): Promise<void> {
    const langue = this.langue();
    await this.api.changerOuverture(langue.id, site.id, ouverte);
    this.notifications.afficher(`${langue.nom} est ${ouverte ? 'autorisée' : 'fermée'} sur le site ${site.nom}.`);
    this.change.emit();
  }
}
