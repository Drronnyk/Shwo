import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Session } from '../../core/session';

@Component({
  selector: 'shwo-accueil',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink],
  template: `
    <h1>{{ salutation() }}</h1>
    <p class="accueil__texte">{{ mission() }}</p>
    <p class="accueil__texte">
      Les écrans du guichet arrivent dans la prochaine version : rechercher un apprenant, l'inscrire,
      encaisser et imprimer le reçu. En attendant, l'<a routerLink="/atelier">atelier des composants</a>
      montre les briques avec lesquelles ils seront construits.
    </p>
  `,
  styles: `
    :host { display: flex; flex-direction: column; gap: var(--e4); }
    .accueil__texte { font-size: var(--taille-l); color: var(--texte-doux); }
  `,
})
export class Accueil {
  private readonly session = inject(Session);

  protected readonly salutation = computed(() => (new Date().getHours() < 18 ? 'Bonjour' : 'Bonsoir'));
  protected readonly mission = computed(
    () =>
      ({
        Directeur: 'Vous gérez tous les sites : référentiel, comptes du personnel et finances.',
        Secretaire: 'Vous accueillez les apprenants de votre site, les inscrivez et encaissez leurs paiements.',
        Enseignant: 'Vous consultez les apprenants et les inscriptions de votre site.',
      })[this.session.utilisateur()?.role ?? 'Enseignant'],
  );
}
