import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, output, resource, signal } from '@angular/core';
import { Building2, ChartBar, CircleAlert, Languages, MapPin, Pencil, Power, UsersRound } from 'lucide';
import { LanguesApi } from '../../core/api/langues-api';
import { PersonnelApi } from '../../core/api/personnel-api';
import { lireProbleme } from '../../core/api/problemes';
import { SitesApi } from '../../core/api/sites-api';
import { FicheOuverte } from '../../core/fiche-ouverte';
import { cequiManque, preparation } from '../../core/langues';
import { ApercuSite, Langue, Site } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { Referentiel } from '../../core/referentiel';
import { TelephonePipe } from '../../shared/format/pipes';
import { Bouton } from '../../shared/ui/bouton';
import { Chargement } from '../../shared/ui/chargement';
import { Confirmation } from '../../shared/ui/confirmation';
import { Icone } from '../../shared/ui/icone';
import { OngletFiche, PanneauFiche } from '../../shared/ui/panneau-fiche';
import { Pastille } from '../../shared/ui/pastille';
import { Visage } from '../../shared/ui/visage';
import { FormulaireSite } from './formulaire-site';
import { JOURS, enHeure } from './horaires';
import { nomDuLieu } from './localisation';
import { LocalisationSite } from './localisation-site';

/**
 * La fiche d'un site, dans le volet de droite : ses informations (modifiables), son point exact sur la carte, les langues qu'il propose
 * (un interrupteur par langue), son personnel et ses chiffres. On le ferme ou le rouvre depuis l'en-tête.
 */
@Component({
  selector: 'shwo-fiche-site',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Chargement, TelephonePipe, Bouton, Icone, PanneauFiche, Pastille, FormulaireSite, LocalisationSite, Visage],
  templateUrl: './fiche-site.html',
  styleUrl: './fiche-site.scss',
})
export class FicheSite {
  readonly site = input.required<Site>();
  readonly apercu = input<ApercuSite | undefined>(undefined);
  /** Ouvrir directement en modification (menu ⋮ du tableau). */
  readonly edition = input(false);
  readonly fermer = output<void>();
  /** Le site a changé (informations, état, langues) : la liste derrière se met à jour. */
  readonly change = output<void>();

  private readonly sitesApi = inject(SitesApi);
  private readonly languesApi = inject(LanguesApi);
  private readonly personnelApi = inject(PersonnelApi);
  private readonly notifications = inject(Notifications);
  private readonly confirmation = inject(Confirmation);
  private readonly fiche = inject(FicheOuverte);
  protected readonly referentiel = inject(Referentiel);
  protected readonly nomDuLieu = nomDuLieu;
  protected readonly icones = { alerte: CircleAlert, modifier: Pencil, etat: Power };
  protected readonly jours = JOURS;
  protected readonly enHeure = enHeure;

  protected readonly onglet = signal('informations');
  protected readonly enEdition = linkedSignal(() => this.edition());
  protected readonly envoi = signal<string | null>(null);
  protected readonly erreur = signal<string | null>(null);

  protected readonly onglets = computed<OngletFiche[]>(() => [
    { cle: 'informations', libelle: 'Informations', icone: Building2 },
    { cle: 'localisation', libelle: 'Localisation', icone: MapPin },
    { cle: 'langues', libelle: 'Langues', icone: Languages, compteur: this.langues().filter((l) => l.ouverte).length },
    { cle: 'personnel', libelle: 'Personnel', icone: UsersRound, compteur: this.personnelDuSite().length },
    { cle: 'chiffres', libelle: 'Chiffres', icone: ChartBar },
  ]);

  /** Le personnel actif rattaché au site, et les directeurs (responsables possibles). */
  protected readonly personnel = resource({
    params: () => this.site().id,
    loader: ({ params }) => this.personnelApi.lister({ siteId: params, statut: 'Actif', page: 1, taille: 50 }),
  });
  protected readonly responsablesPossibles = computed(() => (this.personnel.hasValue() ? this.personnel.value().membres : []));
  protected readonly personnelDuSite = computed(() => this.responsablesPossibles().filter((m) => m.siteId === this.site().id));
  protected readonly responsable = computed(() =>
    this.responsablesPossibles().find((m) => m.id === this.site().responsableId) ?? null,
  );

  /** Chaque langue du centre et son état sur ce site : ouverte et prête, ouverte mais incomplète, ou fermée. */
  protected readonly langues = computed(() =>
    this.referentiel.langues().map((langue) => {
      const p = preparation(langue, this.referentiel.tarifs(), this.site().id);
      return { langue, ouverte: p.ouverte, prete: p.prete, manque: cequiManque(p) };
    }),
  );

  protected readonly horaires = computed(() =>
    JOURS.map((j) => ({ jour: j, horaire: this.site().horaires?.find((h) => h.jour === j.cle) ?? null })),
  );

  protected modifier(): void {
    this.onglet.set('informations');
    this.enEdition.set(true);
  }

  protected modifie(): void {
    this.enEdition.set(false);
    this.notifications.afficher(`Site ${this.site().nom} enregistré.`);
    this.change.emit();
  }

  protected async changerEtat(): Promise<void> {
    const site = this.site();
    const rouvrir = site.actif === false;
    await this.confirmation.demander({
      operation: `${rouvrir ? 'rouvrir' : 'fermer'} le site ${site.nom}`,
      consequence: rouvrir
        ? 'Il acceptera de nouveau inscriptions et comptes.'
        : 'Plus de nouvelles inscriptions ; les cours en cours se poursuivent.',
      bouton: rouvrir ? 'Rouvrir le site' : 'Fermer le site',
      danger: !rouvrir,
      faire: async () => {
        await (rouvrir ? this.sitesApi.rouvrir(site.id) : this.sitesApi.fermer(site.id));
        this.notifications.afficher(
          rouvrir
            ? `Le site ${site.nom} est rouvert : il accepte de nouveau inscriptions et comptes.`
            : `Le site ${site.nom} est fermé. Ses dossiers restent consultables.`,
        );
        await this.referentiel.recharger();
        this.change.emit();
      },
    });
  }

  protected async basculerLangue(langue: Langue, ouverte: boolean, evenement: Event): Promise<void> {
    const interrupteur = evenement.target as HTMLInputElement;
    if (!ouverte) {
      const fait = await this.confirmation.demander({
        operation: `fermer ${langue.nom} sur le site ${this.site().nom}`,
        consequence: 'Plus de nouvelles inscriptions ; les cours en cours se poursuivent.',
        bouton: 'Fermer',
        danger: true,
        faire: () => this.changerOuverture(langue, false),
      });
      interrupteur.checked = !fait;
      return;
    }

    this.envoi.set(langue.id);
    this.erreur.set(null);
    try {
      await this.changerOuverture(langue, true);
    } catch (e) {
      // L'interrupteur revient à sa place : rien n'a changé.
      interrupteur.checked = false;
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(null);
    }
  }

  private async changerOuverture(langue: Langue, ouverte: boolean): Promise<void> {
    await this.languesApi.changerOuverture(langue.id, this.site().id, ouverte);
    await this.referentiel.recharger();
    this.notifications.afficher(`${langue.nom} est ${ouverte ? 'proposée' : 'fermée'} sur le site ${this.site().nom}.`);
    this.change.emit();
  }

  /** Ouvre la fiche du membre : la fiche du site se ferme d'abord, une seule fiche à la fois. */
  protected voirMembre(id: string): void {
    this.fermer.emit();
    this.fiche.ouvrir('membre', id);
  }

  protected libelleRole(role: string): string {
    return role === 'Directeur' ? 'Directeur' : role === 'Secretaire' ? 'Secrétaire' : 'Enseignant';
  }
}
