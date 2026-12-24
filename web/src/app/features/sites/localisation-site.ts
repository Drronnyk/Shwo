import {
  ChangeDetectionStrategy, Component, ElementRef, computed, inject, input, linkedSignal, signal, viewChild,
} from '@angular/core';
import { CircleAlert, LocateFixed, MapPin, Route, Satellite } from 'lucide';
import { lireProbleme } from '../../core/api/problemes';
import { SitesApi } from '../../core/api/sites-api';
import { PositionSite, Site } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { Referentiel } from '../../core/referentiel';
import { ActionsPanneau } from '../../shared/ui/actions-panneau';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Icone } from '../../shared/ui/icone';
import { SuiviSaisie } from '../../shared/ui/saisie-en-cours';
import { CartePosition } from './carte-position';
import { enCoordonnees, estLienCourt, liensGoogleMaps, lirePosition, versPosition, vueDeDepart } from './localisation';

/**
 * L'onglet Localisation d'un site : son point exact, posé d'un clic sur la carte, avec le GPS de l'appareil
 * ou en collant des coordonnées. Rien n'est enregistré avant « Enregistrer la position ».
 * L'itinéraire et la vue satellite s'ouvrent dans Google Maps.
 */
@Component({
  selector: 'shwo-localisation-site',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ActionsPanneau, Bouton, CartePosition, Champ, Icone, SuiviSaisie],
  templateUrl: './localisation-site.html',
  styleUrl: './localisation-site.scss',
})
export class LocalisationSite {
  readonly site = input.required<Site>();

  private readonly api = inject(SitesApi);
  private readonly referentiel = inject(Referentiel);
  private readonly notifications = inject(Notifications);
  private readonly champ = viewChild.required<ElementRef<HTMLInputElement>>('champ');
  protected readonly icones = { alerte: CircleAlert, ici: LocateFixed, itineraire: Route, lieu: MapPin, satellite: Satellite };

  /** Le point affiché : celui du site, puis celui qu'on est en train de choisir. */
  protected readonly brouillon = linkedSignal<PositionSite | null>(() => this.site().position ?? null);
  protected readonly coordonnees = computed(() => {
    const position = this.brouillon();
    return position ? enCoordonnees(position) : '';
  });
  protected readonly modifiee = computed(() => {
    const [avant, apres] = [this.site().position, this.brouillon()];
    return avant?.latitude !== apres?.latitude || avant?.longitude !== apres?.longitude;
  });
  protected readonly depart = computed(() => vueDeDepart(this.site().ville));
  protected readonly liens = computed(() => {
    const position = this.brouillon();
    return position ? liensGoogleMaps(position) : null;
  });

  protected readonly envoi = signal(false);
  protected readonly recherche = signal(false);
  protected readonly confirmerRetrait = signal(false);
  /** La marge d'erreur annoncée par l'appareil, en mètres. */
  protected readonly precision = signal<number | null>(null);
  protected readonly erreur = signal<string | null>(null);
  protected readonly erreurSaisie = signal<string | null>(null);

  protected choisir(position: PositionSite | null, precision: number | null = null): void {
    this.brouillon.set(position);
    this.precision.set(precision);
    this.erreur.set(null);
    this.erreurSaisie.set(null);
    this.confirmerRetrait.set(false);
    // Le texte du champ peut différer de la position alors qu'elle n'a pas changé (saisie abandonnée) : on le réaligne.
    this.champ().nativeElement.value = this.coordonnees();
  }

  protected annuler(): void {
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
    const position = this.brouillon();
    if (position) {
      await this.envoyer(() => this.api.placer(this.site().id, position), `Position du site ${this.site().nom} enregistrée.`);
    }
  }

  protected async retirer(): Promise<void> {
    if (!this.confirmerRetrait()) {
      this.confirmerRetrait.set(true);
      return;
    }
    await this.envoyer(() => this.api.retirerDeLaCarte(this.site().id), `Le site ${this.site().nom} n’est plus sur la carte.`);
  }

  private async envoyer(appel: () => Promise<Site>, succes: string): Promise<void> {
    this.envoi.set(true);
    this.erreur.set(null);
    try {
      await appel();
      await this.referentiel.recharger();
      this.precision.set(null);
      this.confirmerRetrait.set(false);
      this.notifications.afficher(succes);
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }
}
