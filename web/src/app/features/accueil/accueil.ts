import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import type { IconNode } from 'lucide';
import { BadgeCheck, Building2, ChevronRight, HandCoins, Search, UserRoundPlus } from 'lucide';
import { Role } from '../../core/modeles';
import { Referentiel } from '../../core/referentiel';
import { Session } from '../../core/session';
import { SiteCourant } from '../../core/site-courant';
import { prenomDepuisEmail } from '../../shared/format/identite';
import { Icone } from '../../shared/ui/icone';
import { MotifNdop } from '../../shared/ui/motif-ndop';
import { CarrouselFond } from '../../shared/ui/carrousel-fond';
import { PHOTOS_ACCUEIL } from '../../shared/photos-fond';

interface Raccourci {
  titre: string;
  description: string;
  icone: IconNode;
  lien: string;
  roles: readonly Role[];
}

const RACCOURCIS: Raccourci[] = [
  {
    titre: 'Rechercher un apprenant',
    description: 'Par son nom, son prénom ou son téléphone. Depuis n’importe quelle page : Ctrl K.',
    icone: Search,
    lien: '/apprenants',
    roles: ['Directeur', 'Secretaire', 'Enseignant'],
  },
  {
    titre: 'Inscrire un nouvel apprenant',
    description: 'Enregistrer ses coordonnées, puis l’inscrire à une langue et un niveau.',
    icone: UserRoundPlus,
    lien: '/apprenants/nouveau',
    roles: ['Directeur', 'Secretaire'],
  },
  {
    titre: 'Relancer les impayés',
    description: 'Les dossiers dont une échéance attend depuis plus de 7 jours, du plus ancien au plus récent.',
    icone: HandCoins,
    lien: '/impayes',
    roles: ['Directeur', 'Secretaire'],
  },
];

const MISSIONS: Record<Role, string> = {
  Directeur: 'Vous pilotez tous les sites : référentiel, comptes du personnel et finances.',
  Secretaire: 'Vous accueillez les apprenants de votre site, les inscrivez et encaissez leurs paiements.',
  Enseignant: 'Vous consultez les apprenants et les inscriptions de votre site.',
};

const NOMS_DES_ROLES: Record<Role, string> = { Directeur: 'Directeur', Secretaire: 'Secrétaire', Enseignant: 'Enseignant' };

/**
 * La page d'arrivée : une bannière de bienvenue qui dit où l'on est (site, rôle, date),
 * puis les deux ou trois choses qu'on vient faire, selon son rôle.
 */
@Component({
  selector: 'shwo-accueil',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, DatePipe, CarrouselFond, Icone, MotifNdop],
  templateUrl: './accueil.html',
  styleUrl: './accueil.scss',
})
export class Accueil {
  private readonly session = inject(Session);
  private readonly site = inject(SiteCourant);
  private readonly referentiel = inject(Referentiel);

  protected readonly icones = { site: Building2, role: BadgeCheck, ouvrir: ChevronRight };
  protected readonly aujourdhui = new Date();
  protected readonly photos = PHOTOS_ACCUEIL;

  private readonly role = computed<Role>(() => this.session.utilisateur()?.role ?? 'Enseignant');

  protected readonly salutation = computed(() => {
    const bonjour = this.aujourdhui.getHours() < 18 ? 'Bonjour' : 'Bonsoir';
    const prenom = prenomDepuisEmail(this.session.utilisateur()?.email ?? '');
    return prenom ? `${bonjour}, ${prenom}` : bonjour;
  });
  protected readonly mission = computed(() => MISSIONS[this.role()]);
  protected readonly nomDuRole = computed(() => NOMS_DES_ROLES[this.role()]);
  protected readonly raccourcis = computed(() => RACCOURCIS.filter((r) => r.roles.includes(this.role())));

  protected readonly lieu = computed(() => {
    const id = this.site.id();
    if (id === null) {
      const nombre = this.referentiel.sites().length;
      return { nom: 'Tous les sites', detail: nombre > 0 ? `${nombre} sites` : null };
    }
    const site = this.referentiel.sites().find((s) => s.id === id);
    return { nom: site?.nom ?? 'Votre site', detail: site?.ville ?? null };
  });
}
