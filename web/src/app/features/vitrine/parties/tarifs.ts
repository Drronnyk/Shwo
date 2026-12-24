import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Check } from 'lucide';
import { ForfaitsApi } from '../../../core/api/forfaits-api';
import { Forfait } from '../../../core/modeles';
import { lignesForfait, prixForfait } from '../../../shared/format/forfait';
import { Icone } from '../../../shared/ui/icone';

/**
 * Les forfaits publiés par l'administration : la page n'écrit aucun nom ni aucun prix elle-même.
 * S'ils ne se chargent pas, elle propose la démo plutôt qu'un prix peut-être périmé.
 */
@Component({
  selector: 'shwo-vitrine-tarifs',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icone],
  template: `
    <div class="vit-cadre vit-section ensemble">
      <div class="entete">
        <h2 class="vit-titre">Un forfait à la taille de votre centre</h2>
        <p>Choisissez selon votre nombre d’étudiants, et changez de forfait quand votre centre grandit.</p>
      </div>
      @if (forfaits() === null) {
        <p class="note" role="status">Chargement des forfaits…</p>
      }
      <div class="forfaits">
        @for (forfait of forfaits(); track forfait.id) {
          <article class="forfait" [class.forfait--avant]="forfait.misEnAvant">
            <h3>{{ forfait.nom }}</h3>
            <p>{{ forfait.pourQui }}</p>
            <div class="prix">
              <strong class="vit-chiffre">{{ forfait.prix.montant }}</strong> {{ forfait.prix.suite }}
            </div>
            <ul>
              @for (ligne of forfait.lignes; track ligne) {
                <li><shwo-icone [icone]="coche" />{{ ligne }}</li>
              }
            </ul>
            <a class="vit-bouton" [class]="forfait.misEnAvant ? 'vit-bouton--lilas' : 'vit-bouton--contour'" href="#demo">Demander une démo</a>
          </article>
        }
      </div>
      @if (forfaits()?.length === 0) {
        <p class="note">Nous vous présentons nos tarifs pendant la démo. <a href="#demo">Demander une démo</a></p>
      }
      <p class="note">Vous avez déjà des fichiers&nbsp;? Notre équipe peut les importer au démarrage.</p>
    </div>
  `,
  styles: `
    :host { display: block; background: var(--blanc); }
    .ensemble { display: grid; gap: 2.75rem; }
    .entete { display: grid; justify-items: center; gap: 1rem; text-align: center; }
    .entete p { font-size: 1.0625rem; text-wrap: balance; }
    .forfaits { display: grid; grid-template-columns: repeat(auto-fit, minmax(min(100%, 18rem), 1fr)); gap: 1.25rem; }
    .forfait { display: flex; flex-direction: column; padding: 2rem 1.75rem; border-radius: 24px; box-shadow: inset 0 0 0 1px var(--violet-200); }
    .forfait h3 { font-size: 1.25rem; color: inherit; }
    .prix { margin-block: 1.4rem; }
    .prix strong { font-size: clamp(1.6rem, 2.2vw, 2rem); }
    ul { display: grid; gap: 0.8rem; margin: 0 0 1.75rem; padding: 0; list-style: none; }
    li { display: flex; gap: 0.7rem; }
    li shwo-icone { margin-top: 0.15em; color: var(--amethyste); }
    .vit-bouton { margin-top: auto; }
    .forfait--avant { background: var(--violet-900); color: var(--blanc); box-shadow: 0 30px 60px rgb(63 29 130 / 0.3); }
    .forfait--avant p { color: var(--nuit-texte); }
    .forfait--avant li shwo-icone { color: var(--lilas); }
    .note { max-width: none; text-align: center; }
  `,
})
export class Tarifs {
  protected readonly coche = Check;
  /** Null pendant le chargement. */
  private readonly liste = signal<Forfait[] | null>(null);
  protected readonly forfaits = computed(
    () => this.liste()?.map((forfait) => ({ ...forfait, prix: prixForfait(forfait), lignes: lignesForfait(forfait) })) ?? null,
  );

  constructor() {
    inject(ForfaitsApi)
      .publies()
      .then((liste) => this.liste.set(liste))
      .catch(() => this.liste.set([]));
  }
}
