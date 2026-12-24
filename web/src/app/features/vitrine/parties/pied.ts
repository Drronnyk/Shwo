import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ArrowUp } from 'lucide';
import { Icone } from '../../../shared/ui/icone';
import { Logo } from '../../../shared/ui/logo';
import { FAMILLES } from '../contenu';

/** Le pied de page : la marque, puis les liens rangés par besoin, puis la mention de KR Mind. */
@Component({
  selector: 'shwo-vitrine-pied',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icone, Logo, RouterLink],
  template: `
    <footer>
      <div class="vit-cadre">
        <div class="haut">
          <div class="marque">
            <shwo-logo [sousTitre]="null" taille="2.25rem" />
            <p>La gestion des centres de langues, de la première inscription au dernier bulletin.</p>
            <a class="vit-bouton vit-bouton--lilas" href="#demo">Demander une démo</a>
          </div>
          <nav aria-label="Pied de page">
            <div>
              <h2>Fonctions</h2>
              <ul>
                @for (famille of familles; track famille.ancre) {
                  <li><a [href]="'#' + famille.ancre">{{ famille.titre }}</a></li>
                }
              </ul>
            </div>
            <div>
              <h2>Découvrir</h2>
              <ul>
                <li><a href="#demarrage">Démarrage</a></li>
                <li><a href="#tarifs">Tarifs</a></li>
                <li><a href="#questions">Questions</a></li>
              </ul>
            </div>
            <div>
              <h2>Votre espace</h2>
              <ul>
                <li><a routerLink="/connexion">Se connecter</a></li>
                <li><a routerLink="/mot-de-passe-oublie">Mot de passe oublié</a></li>
              </ul>
            </div>
          </nav>
        </div>
        <div class="bas">
          <span>© {{ annee }} KR Mind. Tous droits réservés.</span>
          <a href="#haut"><shwo-icone [icone]="fleche" />Retour en haut</a>
        </div>
      </div>
    </footer>
  `,
  styles: `
    footer { background: var(--violet-950); color: var(--nuit-texte); font-size: 0.9375rem; }
    .vit-cadre { padding-block: 4rem 1.25rem; }
    .haut { display: grid; grid-template-columns: minmax(0, 1fr) minmax(0, 1.7fr); gap: 3rem 5rem; }
    .marque { display: grid; align-content: start; justify-items: start; gap: 1.25rem; }
    .marque p { max-width: 34ch; }
    shwo-logo, h2 { color: var(--blanc); }
    nav { display: grid; grid-template-columns: repeat(auto-fit, minmax(9.5rem, 1fr)); gap: 2rem; }
    h2 { margin-bottom: 0.6rem; font-size: 0.9375rem; font-weight: 700; letter-spacing: 0; }
    ul { margin: 0; padding: 0; list-style: none; }
    li a, .bas a { display: inline-flex; align-items: center; gap: 0.5rem; min-height: 2.5rem; color: inherit; text-decoration: none; }
    li a:hover, .bas a:hover { color: var(--blanc); text-decoration: underline; text-underline-offset: 0.3em; }
    .bas {
      display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between; gap: 0.25rem 2rem; margin-top: 3rem;
      padding-top: 1.25rem; border-top: 1px solid var(--violet-800);
    }
    @media (max-width: 820px) { .haut { grid-template-columns: minmax(0, 1fr); } }
  `,
})
export class Pied {
  protected readonly familles = FAMILLES;
  protected readonly fleche = ArrowUp;
  protected readonly annee = new Date().getFullYear();
}
