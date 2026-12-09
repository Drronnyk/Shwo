import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { HandCoins, Search } from 'lucide';
import { Session } from '../../core/session';
import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';

@Component({
  selector: 'shwo-accueil',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, Bouton, Icone],
  template: `
    <h1>{{ salutation() }}</h1>
    <p class="accueil__texte">{{ mission() }}</p>
    <div class="accueil__actions">
      <a shwoBouton routerLink="/apprenants">
        <shwo-icone [icone]="icones.recherche" taille="1.1em" />
        Rechercher un apprenant
      </a>
      @if (voitLesImpayes()) {
        <a shwoBouton variante="secondaire" routerLink="/impayes">
          <shwo-icone [icone]="icones.impayes" taille="1.1em" />
          Voir les impayés
        </a>
      }
    </div>
  `,
  styles: `
    :host { display: flex; flex-direction: column; gap: var(--e4); }
    .accueil__actions { display: flex; flex-wrap: wrap; gap: var(--e3); }
    .accueil__texte { font-size: var(--taille-l); color: var(--texte-doux); }
  `,
})
export class Accueil {
  private readonly session = inject(Session);
  protected readonly icones = { recherche: Search, impayes: HandCoins };
  protected readonly voitLesImpayes = computed(() => this.session.aLeRole('Directeur', 'Secretaire'));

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
