import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { Check } from 'lucide';
import { formaterFcfa } from '../../../shared/format/fcfa';
import { Icone } from '../../../shared/ui/icone';
import { Forfaits, lignesForfait } from '../forfaits';

/** Les forfaits, tels que les donne le service Forfaits : la page n'écrit aucun nom ni aucun prix elle-même. */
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
      <div class="forfaits">
        @for (forfait of forfaits(); track forfait.code) {
          <article class="forfait" [class.forfait--avant]="forfait.misEnAvant">
            <h3>{{ forfait.nom }}</h3>
            <p>{{ forfait.pourQui }}</p>
            <div class="prix">
              @if (forfait.prix; as prix) {
                <strong class="vit-chiffre">{{ prix }}</strong> FCFA par mois
              } @else {
                <strong class="vit-chiffre">Prix sur demande</strong>
              }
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
      <p class="note">Vous avez déjà des fichiers&nbsp;? Notre équipe peut importer vos données au démarrage, en option.</p>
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
  private readonly service = inject(Forfaits);
  protected readonly coche = Check;
  protected readonly forfaits = computed(() =>
    this.service.liste().map((forfait) => ({
      ...forfait,
      prix: forfait.prixMensuelFcfa === null ? null : formaterFcfa(forfait.prixMensuelFcfa),
      lignes: lignesForfait(forfait),
    })),
  );
}
