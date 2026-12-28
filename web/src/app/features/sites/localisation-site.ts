import {
  ChangeDetectionStrategy, Component, ElementRef, computed, inject, input, linkedSignal, resource, signal, viewChild,
} from '@angular/core';
import { CircleAlert, LocateFixed } from 'lucide';
import { lireProbleme } from '../../core/api/problemes';
import { SitesApi } from '../../core/api/sites-api';
import { LocalisationSaisie, PositionSite, Site } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { Referentiel } from '../../core/referentiel';
import { Villes } from '../../core/villes';
import { ActionsPanneau } from '../../shared/ui/actions-panneau';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Confirmation } from '../../shared/ui/confirmation';
import { Icone } from '../../shared/ui/icone';
import { SuiviSaisie } from '../../shared/ui/saisie-en-cours';
import { CartePosition } from './carte-position';
import { ChoixLieu } from './choix-lieu';
import {
  Lieu, VueCarte, enCoordonnees, estLienCourt, lieuDuSite, lirePosition, versPosition, vueDuLieu,
} from './localisation';

/**
 * L'onglet Localisation d'un site, du plus large au plus précis : le pays, la ville, puis le point exact, posé d'un clic
 * sur la carte, avec le GPS de l'appareil ou en collant des coordonnées. Rien n'est enregistré avant « Enregistrer ».
 */
@Component({
  selector: 'shwo-localisation-site',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ActionsPanneau, Bouton, CartePosition, Champ, ChoixLieu, Icone, SuiviSaisie],
  templateUrl: './localisation-site.html',
  styleUrl: './localisation-site.scss',
})
export class LocalisationSite {
  readonly site = input.required<Site>();

  private readonly api = inject(SitesApi);
  private readonly referentiel = inject(Referentiel);
  private readonly notifications = inject(Notifications);
  private readonly confirmation = inject(Confirmation);
  private readonly villes = inject(Villes);
  private readonly champ = viewChild.required<ElementRef<HTMLInputElement>>('champ');
  protected readonly icones = { alerte: CircleAlert, ici: LocateFixed };

  protected readonly lieu = linkedSignal<Lieu>(() => lieuDuSite(this.site()));
  /** Le point affiché : celui du site, puis celui qu'on est en train de choisir. */
  protected readonly brouillon = linkedSignal<PositionSite | null>(() => this.site().position ?? null);
  protected readonly coordonnees = computed(() => {
    const position = this.brouillon();
    return position ? enCoordonnees(position) : '';
  });
  protected readonly modifiee = computed(() => {
    const [avant, apres] = [this.site().position, this.brouillon()];
    const [ancien, nouveau] = [lieuDuSite(this.site()), this.lieu()];
    return (
      ancien.pays !== nouveau.pays || ancien.ville !== nouveau.ville ||
      avant?.latitude !== apres?.latitude || avant?.longitude !== apres?.longitude
    );
  });

  private readonly pays = computed(() => this.lieu().pays);
  private readonly villesDuPays = resource({ params: () => this.pays(), loader: ({ params }) => this.villes.duPays(params) });
  /**
   * Ce que montre la carte sans repère. Pendant qu'une liste de villes arrive, on garde la vue d'avant :
   * retirer la carte puis la remettre compterait un chargement de plus chez Google.
   */
  protected readonly depart = linkedSignal<VueCarte | null, VueCarte | null>({
    source: () =>
      this.villesDuPays.isLoading() ? null : vueDuLieu(this.lieu(), this.villesDuPays.hasValue() ? this.villesDuPays.value() : []),
    computation: (vue, avant) => vue ?? avant?.value ?? null,
  });

  protected readonly envoi = signal(false);
  protected readonly recherche = signal(false);
  /** La marge d'erreur annoncée par l'appareil, en mètres. */
  protected readonly precision = signal<number | null>(null);
  protected readonly erreur = signal<string | null>(null);
  protected readonly erreurSaisie = signal<string | null>(null);
  protected readonly erreurVille = signal<string | null>(null);

  /** Un site qui change de ville n'est plus à son ancien point. Un point posé avant de choisir la ville, lui, reste. */
  protected changerLieu(lieu: Lieu): void {
    const avant = this.lieu();
    this.lieu.set(lieu);
    this.erreurVille.set(null);
    if (lieu.pays !== avant.pays || (avant.ville && lieu.ville !== avant.ville)) {
      this.choisir(null);
    }
  }

  protected choisir(position: PositionSite | null, precision: number | null = null): void {
    this.brouillon.set(position);
    this.precision.set(precision);
    this.erreur.set(null);
    this.erreurSaisie.set(null);
    // Le texte du champ peut différer de la position alors qu'elle n'a pas changé (saisie abandonnée) : on le réaligne.
    this.champ().nativeElement.value = this.coordonnees();
  }

  protected annuler(): void {
    this.lieu.set(lieuDuSite(this.site()));
    this.erreurVille.set(null);
    this.choisir(this.site().position ?? null);
  }

  protected placerDepuisLaSaisie(evenement: Event): void {
    evenement.preventDefault();
    const saisie = this.champ().nativeElement.value;
    const position = lirePosition(saisie);
    if (position) {
      this.choisir(position);
      return;
    }
    this.erreurSaisie.set(
      estLienCourt(saisie)
        ? 'Ce lien court ne contient pas la position : ouvrez-le, puis copiez les coordonnées du lieu.'
        : 'Collez deux nombres, comme 4.0511, 9.7021, ou le lien complet d’un lieu Google Maps.',
    );
  }

  /** Demande la position de l'appareil. Précise avec le GPS d'un téléphone, bien moins sur un ordinateur. */
  protected meLocaliser(): void {
    if (!navigator.geolocation) {
      this.erreur.set('Cet appareil ne donne pas sa position : placez le site d’un clic sur la carte.');
      return;
    }
    this.erreur.set(null);
    this.recherche.set(true);
    navigator.geolocation.getCurrentPosition(
      ({ coords }) => {
        this.recherche.set(false);
        this.choisir(versPosition(coords.latitude, coords.longitude), Math.max(1, Math.round(coords.accuracy)));
      },
      (echec) => {
        this.recherche.set(false);
        this.erreur.set(
          echec.code === echec.PERMISSION_DENIED
            ? 'Le navigateur bloque la position : autorisez-la pour Shwo, ou placez le site d’un clic sur la carte.'
            : 'Position introuvable pour le moment : réessayez dehors, ou placez le site d’un clic sur la carte.',
        );
      },
      { enableHighAccuracy: true, timeout: 15_000, maximumAge: 0 },
    );
  }

  protected async enregistrer(): Promise<void> {
    const { pays, ville } = this.lieu();
    if (!ville) {
      this.erreurVille.set('Choisissez la ville du site.');
      return;
    }
    await this.envoyer({ pays, ville, position: this.brouillon() }, `Localisation du site ${this.site().nom} enregistrée.`);
  }

  protected async retirer(): Promise<void> {
    const { pays, ville } = this.lieu();
    await this.confirmation.demander({
      operation: `retirer le site ${this.site().nom} de la carte`,
      bouton: 'Retirer',
      danger: true,
      faire: () => this.localiser({ pays, ville, position: null }, `Le site ${this.site().nom} n’est plus sur la carte.`),
    });
  }

  private async envoyer(localisation: LocalisationSaisie, succes: string): Promise<void> {
    this.envoi.set(true);
    this.erreur.set(null);
    try {
      await this.localiser(localisation, succes);
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }

  private async localiser(localisation: LocalisationSaisie, succes: string): Promise<void> {
    await this.api.localiser(this.site().id, localisation);
    await this.referentiel.recharger();
    this.precision.set(null);
    this.notifications.afficher(succes);
  }
}
