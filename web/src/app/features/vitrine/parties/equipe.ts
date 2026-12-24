import { ChangeDetectionStrategy, Component } from '@angular/core';
import { Logo } from '../../../shared/ui/logo';

/** Les quatre métiers tournent autour de Shwo. Chaque visage tourne à l'envers de l'orbite : il reste droit. */
@Component({
  selector: 'shwo-vitrine-equipe',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Logo],
  template: `
    <div class="vit-cadre vit-section vit-duo">
      <div class="systeme" aria-hidden="true">
        <div class="orbite">
          @for (role of roles; track role.nom) {
            <div class="place">
              <div class="role">
                <img [src]="'/images/vitrine/dessin-' + role.dessin + '.webp'" [style.background]="'var(--' + role.fond + ')'" alt="" width="92" height="92" />
                <span>{{ role.nom }}</span>
              </div>
            </div>
          }
        </div>
        <shwo-logo [avecNom]="false" taille="clamp(5rem, 9vw, 8rem)" />
      </div>
      <div class="vit-texte">
        <h2 class="vit-titre">Chacun sa porte, une seule maison</h2>
        <p>
          La direction voit tous les sites. Le secrétariat tient son guichet. L’enseignant suit ses groupes. L’apprenant
          retrouve ses cours, ses paiements et ses progrès. Personne ne voit ce qui ne le regarde pas.
        </p>
      </div>
    </div>
  `,
  styles: `
    :host { display: block; overflow: clip; background: var(--blanc); }
    .systeme {
      position: relative; display: grid; place-items: center; width: 100%; max-width: 34rem; aspect-ratio: 1; margin-inline: auto;
      background: radial-gradient(circle, var(--violet-200), transparent 68%);
    }
    .orbite { position: absolute; inset: 13%; border: 1.5px dashed var(--violet-300); border-radius: 50%; animation: tour 48s linear infinite; }
    @keyframes tour { to { transform: rotate(1turn); } }
    .place { position: absolute; width: 0; height: 0; animation: tour 48s linear infinite reverse; }
    .place:nth-child(1) { top: 0; left: 50%; }
    .place:nth-child(2) { top: 50%; left: 100%; }
    .place:nth-child(3) { top: 100%; left: 50%; }
    .place:nth-child(4) { top: 50%; left: 0; }
    .role { position: absolute; display: grid; justify-items: center; gap: 0.4rem; transform: translate(-50%, -50%); }
    .role img { width: clamp(4.25rem, 7vw, 5.75rem); height: auto; border-radius: 50% 50% 50% 9%; box-shadow: 0 0 0 6px var(--blanc); }
    .role span {
      padding: 0.3rem 0.9rem; border-radius: 99px; background: var(--blanc); font-size: 0.9375rem; font-weight: 600;
      box-shadow: 0 4px 14px rgb(63 29 130 / 0.14);
    }
    /* Sur téléphone, le texte d'abord, comme dans les autres parties. */
    @media (max-width: 820px) { .systeme { order: 1; } }
  `,
})
export class Equipe {
  protected readonly roles = [
    { nom: 'Direction', dessin: 'rose', fond: 'soleil' },
    { nom: 'Secrétariat', dessin: 'jin', fond: 'prairie' },
    { nom: 'Enseignant', dessin: 'youssef', fond: 'corail' },
    { nom: 'Apprenante', dessin: 'giulia', fond: 'ciel' },
  ];
}
