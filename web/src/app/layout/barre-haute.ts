import { ChangeDetectionStrategy, Component, computed, inject, input, output, resource } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink } from '@angular/router';
import { filter, map } from 'rxjs';
import {
  Bell, Building2, Check, ChevronDown, CircleCheck, LockKeyhole, LogOut, MapPin, Menu, Moon, PanelLeftClose, PanelLeftOpen,
  Search, Sun,
} from 'lucide';
import { ImpayesApi } from '../core/api/impayes-api';
import { Role } from '../core/modeles';
import { Referentiel } from '../core/referentiel';
import { Session } from '../core/session';
import { SiteCourant } from '../core/site-courant';
import { Theme } from '../core/theme';
import { prenomDepuisEmail } from '../shared/format/identite';
import { Avatar } from '../shared/ui/avatar';
import { Deroulant } from '../shared/ui/deroulant';
import { Icone } from '../shared/ui/icone';
import { Montant } from '../shared/ui/montant';

const NOMS_DES_ROLES: Record<Role, string> = {
  Directeur: 'Directeur',
  Secretaire: 'Secrétaire',
  Enseignant: 'Enseignant',
};

/**
 * La barre en haut de chaque page, de gauche à droite :
 * le bouton du menu, la recherche d'apprenant (Ctrl K), puis le site courant, le thème,
 * les relances (dossiers en retard de paiement) et le compte, qui porte le verrouillage et la déconnexion.
 */
@Component({
  selector: 'shwo-barre-haute',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, Avatar, Deroulant, Icone, Montant],
  templateUrl: './barre-haute.html',
  styleUrl: './barre-haute.scss',
  host: { '(document:keydown)': 'raccourci($event)' },
})
export class BarreHaute {
  readonly ecranEtroit = input.required<boolean>();
  readonly replie = input.required<boolean>();
  readonly tiroirOuvert = input.required<boolean>();
  readonly basculerMenu = output();

  protected readonly icones = {
    replier: PanelLeftClose, deplier: PanelLeftOpen, menu: Menu, recherche: Search, site: Building2, lieu: MapPin,
    chevron: ChevronDown, coche: Check, lune: Moon, soleil: Sun, cloche: Bell, ok: CircleCheck, deconnexion: LogOut, verrou: LockKeyhole,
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
  /** Le prénom tiré de l'adresse (« Awa »), sinon l'adresse elle-même : jamais deux fois le rôle. */
  protected readonly nomAffiche = computed(() => {
    const email = this.session.utilisateur()?.email ?? '';
    return prenomDepuisEmail(email) ?? email;
  });
  protected readonly nomDuSite = computed(() => {
    const id = this.site.id();
    return id ? this.referentiel.nomSite(id) : 'Chargement…';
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

  protected rechercher(evenement: Event, champ: HTMLInputElement): void {
    evenement.preventDefault();
    const texte = champ.value.trim();
    void this.router.navigate(['/apprenants'], { queryParams: texte ? { q: texte } : {} });
    champ.value = '';
    champ.blur();
  }

  /** Ctrl K (ou Cmd K sur Mac) place le curseur dans la recherche, de n'importe quelle page. */
  protected raccourci(evenement: KeyboardEvent): void {
    if ((evenement.ctrlKey || evenement.metaKey) && evenement.key.toLowerCase() === 'k') {
      evenement.preventDefault();
      document.querySelector<HTMLInputElement>('#recherche-globale')?.focus();
    }
  }
}
