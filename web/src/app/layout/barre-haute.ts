import { ChangeDetectionStrategy, Component, computed, inject, input, output, resource } from '@angular/core';
import { DatePipe } from '@angular/common';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink } from '@angular/router';
import { filter, map } from 'rxjs';
import {
  Bell, Building2, Check, ChevronDown, CircleCheck, LockKeyhole, LogOut, MapPin, Menu, Moon, PanelLeftClose, PanelLeftOpen, Sun, UserRound,
} from 'lucide';
import { CentreApi } from '../core/api/centre-api';
import { ImpayesApi } from '../core/api/impayes-api';
import { Role } from '../core/modeles';
import { Referentiel } from '../core/referentiel';
import { Session } from '../core/session';
import { SiteCourant } from '../core/site-courant';
import { Theme } from '../core/theme';
import { libelleUsage, valeurUsage } from '../shared/format/forfait';
import { prenomASaluer } from '../shared/format/identite';
import { Avatar } from '../shared/ui/avatar';
import { Chargement } from '../shared/ui/chargement';
import { Deroulant } from '../shared/ui/deroulant';
import { DrapeauxLangues } from '../shared/ui/drapeaux-langues';
import { Icone } from '../shared/ui/icone';
import { Montant } from '../shared/ui/montant';

const NOMS_DES_ROLES: Record<Role, string> = {
  Directeur: 'Directeur',
  Secretaire: 'Secrétaire',
  Enseignant: 'Enseignant',
};

/**
 * La barre en haut de chaque page, de gauche à droite :
 * le bouton du menu, les drapeaux des langues enseignées, puis le site courant, le thème,
 * la cloche (échéance et limites du forfait pour le directeur, dossiers en retard de paiement) et le compte, qui porte le verrouillage et la déconnexion.
 */
@Component({
  selector: 'shwo-barre-haute',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Chargement, DatePipe, RouterLink, Avatar, Deroulant, DrapeauxLangues, Icone, Montant],
  templateUrl: './barre-haute.html',
  styleUrl: './barre-haute.scss',
})
export class BarreHaute {
  readonly ecranEtroit = input.required<boolean>();
  readonly replie = input.required<boolean>();
  readonly tiroirOuvert = input.required<boolean>();
  readonly basculerMenu = output();

  protected readonly icones = {
    replier: PanelLeftClose, deplier: PanelLeftOpen, menu: Menu, site: Building2, lieu: MapPin,
    chevron: ChevronDown, coche: Check, lune: Moon, soleil: Sun, cloche: Bell, ok: CircleCheck, deconnexion: LogOut, verrou: LockKeyhole, compte: UserRound,
  };

  protected readonly session = inject(Session);
  protected readonly site = inject(SiteCourant);
  protected readonly theme = inject(Theme);
  protected readonly referentiel = inject(Referentiel);
  private readonly router = inject(Router);
  private readonly impayesApi = inject(ImpayesApi);

  protected readonly nomDuRole = computed(() => {
    const role = this.session.utilisateur()?.role;
    return role ? NOMS_DES_ROLES[role] : '';
  });
  /** Le nom de la personne, sinon le prénom tiré de l'adresse (« Awa »), sinon l'adresse : jamais deux fois le rôle. */
  protected readonly nomAffiche = computed(() => {
    const utilisateur = this.session.utilisateur();
    return utilisateur?.nom || (prenomASaluer(utilisateur) ?? utilisateur?.email ?? '');
  });
  protected readonly nomDuSite = computed(() => {
    const id = this.site.id();
    return id ? this.referentiel.nomSite(id) : this.referentiel.sansSite() ? 'Aucun site' : 'Chargement…';
  });

  // Les relances : combien de dossiers sont en retard sur le site affiché, pour la cloche.
  protected readonly voitLesImpayes = computed(() => this.session.aLeRole('Directeur', 'Secretaire'));
  protected readonly relances = resource({
    params: () => {
      const siteId = this.site.id();
      return this.voitLesImpayes() && siteId ? { siteId } : undefined;
    },
    loader: ({ params }) => this.impayesApi.lister(params.siteId),
  });
  protected readonly nombreDeRelances = computed(() =>
    this.relances.hasValue() ? this.relances.value().dossiers.length : 0,
  );

  // L'abonnement du centre à Shwo : le directeur est prévenu ici dès le septième jour avant l'échéance.
  private readonly centreApi = inject(CentreApi);
  private readonly abonnement = resource({
    params: () => (this.session.aLeRole('Directeur') ? {} : undefined),
    loader: () => this.centreApi.abonnement(),
  });
  /** L'abonnement s'il faut en parler, sinon null. Un échec de lecture se tait : ce n'est qu'un rappel. */
  protected readonly echeance = computed(() => {
    const a = this.abonnement.hasValue() ? this.abonnement.value() : null;
    return a?.etat === 'BientotFini' || a?.etat === 'Termine' ? a : null;
  });

  // Relu à chaque changement de page : un étudiant de plus peut faire passer le seuil.
  private readonly usage = resource({
    params: () => (this.session.aLeRole('Directeur') ? { url: this.url() } : undefined),
    loader: () => this.centreApi.usage(),
  });
  /** Ce qui approche de la limite du forfait. Un échec de lecture se tait, comme pour l'échéance. */
  protected readonly limitesProches = computed(() => (this.usage.hasValue() ? this.usage.value().filter((u) => u.alerte) : []));
  protected readonly libelleUsage = libelleUsage;
  protected readonly valeurUsage = valeurUsage;

  protected readonly nombreDAlertes = computed(
    () => this.nombreDeRelances() + (this.echeance() ? 1 : 0) + (this.limitesProches().length > 0 ? 1 : 0),
  );
  protected readonly libelleCloche = computed(() => {
    const alertes = [
      this.echeance() ? 'abonnement à renouveler' : null,
      this.limitesProches().length > 0 ? 'limite du forfait proche' : null,
      this.nombreDeRelances() > 0 ? `${this.nombreDeRelances()} dossiers en retard` : null,
    ].filter((texte) => texte !== null);
    return ['Notifications', alertes.join(', ')].filter(Boolean).join(' : ');
  });

  private readonly url = toSignal(
    this.router.events.pipe(
      filter((e) => e instanceof NavigationEnd),
      map((e) => e.urlAfterRedirects),
    ),
    { initialValue: this.router.url },
  );

  /** On s'absente : la page reste en mémoire, le mot de passe seul permettra d'y revenir. */
  protected verrouiller(menu: Deroulant): void {
    menu.fermer();
    this.session.verrouiller(this.router.url);
  }

  protected choisirSite(siteId: string, menu: Deroulant): void {
    this.site.choisir(siteId);
    menu.fermer();
    // La page des impayés suit le site choisi : on retire un éventuel ?site=… de l'adresse.
    if (this.url().startsWith('/impayes')) {
      void this.router.navigate(['/impayes']);
    }
  }
}
