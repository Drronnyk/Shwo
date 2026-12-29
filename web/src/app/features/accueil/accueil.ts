import { ChangeDetectionStrategy, Component, computed, inject, resource, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import type { IconNode } from 'lucide';
import { GraduationCap, Search, UserRoundPlus } from 'lucide';
import { CentreApi } from '../../core/api/centre-api';
import { EncaissementsApi } from '../../core/api/encaissements-api';
import { ImpayesApi } from '../../core/api/impayes-api';
import { FicheOuverte } from '../../core/fiche-ouverte';
import { Role } from '../../core/modeles';
import { Referentiel } from '../../core/referentiel';
import { Session } from '../../core/session';
import { SiteCourant } from '../../core/site-courant';
import { prenomASaluer } from '../../shared/format/identite';
import { lienRecu } from '../encaissements/lien-recu';
import { libelleMode } from '../../shared/format/libelles';
import { Bouton } from '../../shared/ui/bouton';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { Montant } from '../../shared/ui/montant';
import { CarrouselFond } from '../../shared/ui/carrousel-fond';
import { Visage } from '../../shared/ui/visage';
import { PHOTOS_ACCUEIL } from '../../shared/photos-fond';
import { libelleRetard } from '../impayes/tri';
import { PremiersPas } from './premiers-pas';

/** Ce qu'on montre de chaque liste : la suite est à un clic. */
const NOMBRE_DE_LIGNES = 5;

/** Le compte qui a masqué le guide sur ce navigateur. */
const CLE_GUIDE_MASQUE = 'shwo.guide-masque';

interface Raccourci {
  titre: string;
  icone: IconNode;
  lien: string;
}

/** L'enseignant ne suit pas les paiements : à leur place, ce qu'il vient consulter. */
const RACCOURCIS_ENSEIGNANT: Raccourci[] = [
  {
    titre: 'Rechercher un apprenant',
    icone: Search,
    lien: '/apprenants',
  },
  {
    titre: 'Consulter les apprenants du site',
    icone: GraduationCap,
    lien: '/apprenants',
  },
];

/**
 * La page d'arrivée : une bannière de bienvenue avec les deux actions du guichet, puis la journée telle qu'elle
 * est : les dossiers à relancer et les derniers encaissements du site. Le site et le rôle sont déjà en haut de page.
 */
@Component({
  selector: 'shwo-accueil',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Chargement, RouterLink, DatePipe, Bouton, CarrouselFond, Icone, Montant, PremiersPas, Visage],
  templateUrl: './accueil.html',
  styleUrl: './accueil.scss',
})
export class Accueil {
  private readonly session = inject(Session);
  private readonly site = inject(SiteCourant);
  private readonly fiche = inject(FicheOuverte);
  private readonly centreApi = inject(CentreApi);
  private readonly impayesApi = inject(ImpayesApi);
  private readonly encaissementsApi = inject(EncaissementsApi);
  protected readonly referentiel = inject(Referentiel);

  protected readonly icones = { nouveau: UserRoundPlus };
  protected readonly libelleMode = libelleMode;
  protected readonly lienRecu = lienRecu;
  protected readonly libelleRetard = libelleRetard;
  protected readonly raccourcis = RACCOURCIS_ENSEIGNANT;
  protected readonly aujourdhui = new Date();
  protected readonly photos = PHOTOS_ACCUEIL;

  private readonly role = computed<Role>(() => this.session.utilisateur()?.role ?? 'Enseignant');

  protected readonly salutation = computed(() => {
    const bonjour = this.aujourdhui.getHours() < 18 ? 'Bonjour' : 'Bonsoir';
    const prenom = prenomASaluer(this.session.utilisateur());
    return prenom ? `${bonjour}, ${prenom}` : bonjour;
  });

  /** Inscrire et encaisser : le secrétariat et la direction. Le back refuse ces listes à un enseignant. */
  protected readonly tientLeGuichet = computed(() => this.role() !== 'Enseignant');
  private readonly siteDuGuichet = computed(() => (this.tientLeGuichet() ? (this.site.id() ?? undefined) : undefined));

  private readonly impayes = resource({
    params: () => this.siteDuGuichet(),
    loader: ({ params }) => this.impayesApi.lister(params),
  });
  private readonly encaissements = resource({
    params: () => this.siteDuGuichet(),
    loader: ({ params }) => this.encaissementsApi.lister({ siteId: params, page: 1, taille: 15 }),
  });

  /** La mise en route du centre, relue à chaque passage sur l'accueil : une étape faite est cochée au retour. */
  protected readonly etapes = resource({
    params: () => (this.role() === 'Directeur' ? true : undefined),
    loader: () => this.centreApi.demarrage(),
  });
  private readonly guideMasque = signal(localStorage.getItem(CLE_GUIDE_MASQUE) === this.session.utilisateur()?.id);
  /** Sans site, toujours : c'est la seule chose à faire. Ensuite, jusqu'à la dernière étape ou jusqu'à « Masquer ». */
  protected readonly guideVisible = computed(
    () =>
      this.referentiel.sansSite() ||
      (!this.guideMasque() && this.etapes.hasValue() && Object.values(this.etapes.value()).some((faite) => !faite)),
  );

  /** Null tant que la liste n'est pas là : l'écran ne dit « aucun impayé » que s'il le sait. */
  protected readonly aRelancer = computed(() =>
    this.impayes.hasValue() ? this.impayes.value().dossiers.slice(0, NOMBRE_DE_LIGNES) : null,
  );
  protected readonly derniersEncaissements = computed(() =>
    this.encaissements.hasValue() ? this.encaissements.value().lignes.slice(0, NOMBRE_DE_LIGNES) : null,
  );
  protected readonly erreurImpayes = computed(() => !!this.impayes.error());
  protected readonly erreurEncaissements = computed(() => !!this.encaissements.error());

  protected creer(): void {
    this.fiche.creer('apprenant');
  }

  protected masquerGuide(): void {
    localStorage.setItem(CLE_GUIDE_MASQUE, this.session.utilisateur()?.id ?? '');
    this.guideMasque.set(true);
  }

  constructor() {
    void this.referentiel.charger().catch(() => undefined);
  }
}
