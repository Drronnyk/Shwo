import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { Session } from '../core/session';
import { Role } from '../core/modeles';
import { Bouton } from '../shared/ui/bouton';
import { Icone } from '../shared/ui/icone';
import { HandCoins, House, LayoutGrid, LogOut, UsersRound } from 'lucide';

const NOMS_DES_ROLES: Record<Role, string> = {
  Directeur: 'Directeur',
  Secretaire: 'Secrétaire',
  Enseignant: 'Enseignant',
};

/** La structure de toutes les pages une fois connecté : le menu à gauche, la page à droite. */
@Component({
  selector: 'shwo-coque',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, Bouton, Icone],
  templateUrl: './coque.html',
  styleUrl: './coque.scss',
})
export class Coque {
  protected readonly icones = { accueil: House, apprenants: UsersRound, impayes: HandCoins, atelier: LayoutGrid, deconnexion: LogOut };
  protected readonly session = inject(Session);
  protected readonly nomDuRole = computed(() => {
    const role = this.session.utilisateur()?.role;
    return role ? NOMS_DES_ROLES[role] : '';
  });
  /** Les enseignants n'ont pas accès aux finances : l'entrée n'apparaît pas pour eux. */
  protected readonly voitLesImpayes = computed(() => this.session.aLeRole('Directeur', 'Secretaire'));
  protected readonly perimetre = computed(() =>
    this.session.utilisateur()?.siteId ? 'Votre site' : 'Tous les sites',
  );
}
