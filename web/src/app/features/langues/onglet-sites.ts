import { ChangeDetectionStrategy, Component, computed, inject, input, output, signal } from '@angular/core';
import { CircleAlert } from 'lucide';
import { LanguesApi } from '../../core/api/langues-api';
import { lireProbleme } from '../../core/api/problemes';
import { cequiManque, preparation } from '../../core/langues';
import { Langue, Site, Tarif } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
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

    <ul class="sites" [style.--couleur-langue]="langue().couleur">
      @for (s of etats(); track s.site.id) {
        <li class="site" [class.site--ouvert]="s.ouverte">
          <div class="site__textes">
            <span class="site__nom">{{ s.site.nom }}</span>
            <span class="site__ville">{{ s.site.ville }}</span>
          </div>
          <span class="site__etat" [class.site__etat--prete]="s.prete">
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
            <span class="site__lecture">{{ s.ouverte ? 'Autorisée' : 'Non autorisée' }}</span>
          }
        </li>
      }
    </ul>
    <p class="formulaire__aide sites__aide">
      Fermer une langue sur un site empêche les nouvelles inscriptions ; celles en cours continuent.
    </p>
  `,
  styles: `
    .sites { display: flex; flex-direction: column; gap: var(--e2); margin: 0; padding: 0; list-style: none; }
    .site {
      display: flex; flex-wrap: wrap; align-items: center; gap: var(--e2) var(--e4);
      padding: var(--e3) var(--e4); border: 1.5px dashed var(--trait); border-radius: var(--rayon-controle);
      background: var(--surface);
    }
    .site--ouvert {
      border-style: solid;
      border-color: color-mix(in srgb, var(--couleur-langue) 40%, var(--trait));
      background: color-mix(in srgb, var(--couleur-langue) 5%, var(--surface));
    }
    .site__textes { display: flex; flex-direction: column; flex: 1 1 10rem; min-width: 0; }
    .site__nom { font-weight: 650; color: var(--encre); }
    .site__ville { font-size: var(--taille-s); color: var(--texte-doux); }
    .site__etat { font-size: var(--taille-s); font-weight: 600; color: var(--ocre); }
    .site__etat--prete { color: var(--vert); }
    .site__lecture { font-size: var(--taille-s); font-weight: 600; color: var(--texte-doux); }
    .sites__aide { margin-top: var(--e4); }

    /* L'interrupteur : une case à cocher native, dessinée en bascule. */
    .interrupteur { position: relative; display: inline-flex; flex: none; cursor: pointer; }
    .interrupteur input { position: absolute; inset: 0; margin: 0; opacity: 0; cursor: inherit; }
    .interrupteur__piste {
      position: relative; width: 2.75rem; height: 1.5rem; border-radius: 999px;
      background: var(--trait); transition: background-color var(--duree);
    }
    .interrupteur__piste::after {
      content: ''; position: absolute; top: 3px; left: 3px; width: calc(1.5rem - 6px); height: calc(1.5rem - 6px);
      border-radius: 50%; background: var(--blanc); box-shadow: 0 1px 2px rgb(0 0 0 / 0.25);
      transition: transform var(--duree);
    }
    .interrupteur input:checked + .interrupteur__piste { background: var(--couleur-langue, var(--amethyste)); }
    .interrupteur input:checked + .interrupteur__piste::after { transform: translateX(1.25rem); }
    .interrupteur input:focus-visible + .interrupteur__piste { box-shadow: var(--focus); }
    .interrupteur input:disabled + .interrupteur__piste { opacity: 0.6; }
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
    const langue = this.langue();
    this.erreur.set(null);
    this.envoi.set(site.id);
    try {
      await this.api.changerOuverture(langue.id, site.id, ouverte);
      this.notifications.afficher(`${langue.nom} est ${ouverte ? 'autorisée' : 'fermée'} sur le site ${site.nom}.`);
      this.change.emit();
    } catch (e) {
      // L'interrupteur revient à sa place : rien n'a changé.
      (evenement.target as HTMLInputElement).checked = !ouverte;
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(null);
    }
  }
}
