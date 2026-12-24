import { ChangeDetectionStrategy, Component, inject, input, resource, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CircleAlert } from 'lucide';
import { LanguesApi } from '../../core/api/langues-api';
import { lireProbleme } from '../../core/api/problemes';
import { EnseignantLangue, Langue, Niveau } from '../../core/modeles';
import { Referentiel } from '../../core/referentiel';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { Pastille } from '../../shared/ui/pastille';
import { Visage } from '../../shared/ui/visage';

/**
 * L'onglet Enseignants : qui enseigne la langue, sur quel site, et à quels niveaux.
 * Le directeur précise les niveaux d'un clic (enregistré aussitôt) ; aucun niveau coché : tous les niveaux.
 * On rattache un enseignant à une langue depuis sa fiche, dans l'onglet Personnel.
 */
@Component({
  selector: 'shwo-onglet-enseignants',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Chargement, RouterLink, Icone, Pastille, Visage],
  template: `
    @if (erreur(); as message) {
      <p class="etat etat--erreur" role="alert">
        <shwo-icone [icone]="icones.alerte" taille="1.15em" />
        <span>{{ message }}</span>
      </p>
    }

    @if (enseignants.error()) {
      <p class="etat etat--erreur" role="alert">Impossible de charger les enseignants.</p>
    } @else if (enseignants.hasValue()) {
      <ul class="rangees" [style.--couleur-langue]="langue().couleur">
        @for (e of enseignants.value(); track e.membreId) {
          <li class="rangee enseignant" [class.enseignant--inactif]="!e.actif">
            <div class="personne">
              <shwo-visage sujet="personnel" [id]="e.membreId" [personne]="e" taille="2.25rem" />
              <div class="personne__textes">
                @if (peutModifier()) {
                  <a class="personne__nom" [routerLink]="['/personnel', e.membreId]">{{ e.prenom }} {{ e.nom }}</a>
                } @else {
                  <span class="personne__nom">{{ e.prenom }} {{ e.nom }}</span>
                }
                <span class="personne__email">
                  {{ e.siteId ? referentiel.nomSite(e.siteId) : 'Tous les sites' }}
                  @if (!e.actif) {
                    <shwo-pastille>Désactivé</shwo-pastille>
                  }
                </span>
              </div>
            </div>
            <div class="enseignant__niveaux" role="group" [attr.aria-label]="'Niveaux de ' + e.prenom + ' ' + e.nom">
              @for (n of langue().niveaux; track n.niveau) {
                @if (peutModifier() && e.actif) {
                  <button type="button" class="puce" [class.puce--choisie]="e.niveaux.includes(n.niveau)"
                    [attr.aria-pressed]="e.niveaux.includes(n.niveau)" [disabled]="envoi() === e.membreId"
                    (click)="basculer(e, n.niveau)">{{ n.niveau }}</button>
                } @else if (e.niveaux.length === 0 || e.niveaux.includes(n.niveau)) {
                  <span class="puce puce--choisie">{{ n.niveau }}</span>
                }
              }
              <span class="enseignant__tous">{{ e.niveaux.length === 0 ? 'Tous les niveaux' : '' }}</span>
            </div>
          </li>
        } @empty {
          <li class="rubrique__aide">
            Aucun enseignant.
            @if (peutModifier()) {
              Ajoutez-en dans l'onglet <a routerLink="/personnel">Personnel</a>.
            }
          </li>
        }
      </ul>
    } @else {
      <shwo-chargement libelle="Chargement des enseignants…" />
    }
  `,
  styles: `
    .enseignant { justify-content: space-between; }
    .enseignant--inactif { opacity: 0.65; }
    .enseignant__niveaux { display: flex; flex-wrap: wrap; align-items: center; gap: var(--e1); }
    .enseignant__tous { font-size: var(--taille-xs); color: var(--texte-doux); }
    .puce {
      min-width: 2.4rem; padding: 3px var(--e2); border: var(--filet) solid var(--trait); border-radius: 999px;
      background: var(--surface); font: inherit; font-size: var(--taille-s); font-weight: 600; color: var(--texte-doux); text-align: center;
    }
    button.puce { cursor: pointer; }
    button.puce:focus-visible { outline: none; box-shadow: var(--focus); }
    .puce--choisie { border-color: var(--couleur-langue); background: color-mix(in srgb, var(--couleur-langue) 14%, var(--surface)); color: var(--encre); }
  `,
})
export class OngletEnseignants {
  readonly langue = input.required<Langue>();
  readonly peutModifier = input(false);

  private readonly api = inject(LanguesApi);
  protected readonly referentiel = inject(Referentiel);
  protected readonly icones = { alerte: CircleAlert };
  protected readonly envoi = signal<string | null>(null);
  protected readonly erreur = signal<string | null>(null);

  protected readonly enseignants = resource({
    params: () => this.langue().id,
    loader: ({ params }) => this.api.enseignants(params),
  });

  protected async basculer(enseignant: EnseignantLangue, niveau: Niveau): Promise<void> {
    const ensemble = new Set(enseignant.niveaux);
    if (ensemble.has(niveau)) {
      ensemble.delete(niveau);
    } else {
      ensemble.add(niveau);
    }
    const niveaux = this.langue().niveaux.map((n) => n.niveau).filter((n) => ensemble.has(n));

    this.erreur.set(null);
    this.envoi.set(enseignant.membreId);
    try {
      const modifie = await this.api.definirNiveauxEnseignant(this.langue().id, enseignant.membreId, niveaux);
      this.enseignants.update((liste) => liste?.map((e) => (e.membreId === modifie.membreId ? modifie : e)));
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(null);
    }
  }
}
