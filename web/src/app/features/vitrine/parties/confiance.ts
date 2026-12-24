import { ChangeDetectionStrategy, Component } from '@angular/core';
import { ChevronDown } from 'lucide';
import { Icone } from '../../../shared/ui/icone';
import { GARANTIES, QUESTIONS } from '../contenu';

/** Ce qui rassure avant de se lancer : la protection des données, puis les questions fréquentes. */
@Component({
  selector: 'shwo-vitrine-confiance',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icone],
  template: `
    <section class="donnees">
      <div class="vit-cadre vit-section duo">
        <h2 class="vit-titre">Vos données restent les vôtres</h2>
        <ul>
          @for (g of garanties; track g.titre) {
            <li><shwo-icone [icone]="g.icone" taille="1.9rem" /><div><h3>{{ g.titre }}</h3><p>{{ g.detail }}</p></div></li>
          }
        </ul>
      </div>
    </section>
    <section id="questions" class="questions">
      <div class="vit-cadre vit-section duo">
        <h2 class="vit-titre">Vos questions, nos réponses</h2>
        <div>
          @for (q of questions; track q.question) {
            <details [open]="$first">
              <summary>{{ q.question }}<shwo-icone [icone]="chevron" /></summary>
              <p>{{ q.reponse }}</p>
            </details>
          }
        </div>
      </div>
    </section>
  `,
  styles: `
    :host { display: block; }
    .donnees { background: var(--blanc); }
    .questions { background: var(--brume); }
    .duo { display: grid; grid-template-columns: 1fr 1.35fr; gap: 2.5rem 4.5rem; }
    h2 { font-size: clamp(2.9rem, 5.4vw, 5rem); }
    ul { display: grid; gap: 1.9rem; margin: 0; padding: 0; list-style: none; }
    li { display: flex; gap: 1.1rem; }
    li shwo-icone { color: var(--amethyste); }
    h3 { margin-bottom: 0.25rem; font-size: 1.3125rem; }
    details { border-bottom: 1px solid var(--violet-200); }
    summary {
      display: flex; align-items: center; justify-content: space-between; gap: 1rem; padding-block: 1.25rem; color: var(--encre);
      font-size: 1.125rem; font-weight: 600; list-style: none; cursor: pointer;
    }
    summary::-webkit-details-marker { display: none; }
    summary shwo-icone { color: var(--amethyste); transition: transform var(--duree); }
    details[open] summary shwo-icone { transform: rotate(180deg); }
    details p { padding-bottom: 1.4rem; }
    @media (max-width: 820px) { .duo { grid-template-columns: minmax(0, 1fr); } }
  `,
})
export class Confiance {
  protected readonly garanties = GARANTIES;
  protected readonly questions = QUESTIONS;
  protected readonly chevron = ChevronDown;
}
