import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, resource, signal, viewChild } from '@angular/core';
import { DatePipe } from '@angular/common';
import { CalendarDays, CircleAlert, IdCard, KeyRound, Pencil, UserCog } from 'lucide';
import { PersonnelApi } from '../../core/api/personnel-api';
import { lireProbleme } from '../../core/api/problemes';
import { FicheOuverte } from '../../core/fiche-ouverte';
import { MembrePersonnel } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { Referentiel } from '../../core/referentiel';
import { SiteCourant } from '../../core/site-courant';
import { initialesDuNom } from '../../shared/format/identite';
import { libelleRole } from '../../shared/format/libelles';
import { TelephonePipe } from '../../shared/format/pipes';
import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';
import { OngletFiche, PanneauFiche } from '../../shared/ui/panneau-fiche';
import { Pastille } from '../../shared/ui/pastille';
import { BoitePoste } from './boite-poste';
import { FormulaireMembre } from './formulaire-membre';
import { OngletCompte } from './onglet-compte';

const ONGLETS: OngletFiche[] = [
  { cle: 'informations', libelle: 'Informations', icone: IdCard },
  { cle: 'poste', libelle: 'Poste', icone: UserCog },
  { cle: 'compte', libelle: 'Compte de connexion', icone: KeyRound },
  { cle: 'emploi-du-temps', libelle: 'Emploi du temps', icone: CalendarDays, bientot: true },
];

/**
 * La fiche d'un membre du personnel, en panneau par-dessus la liste : ses informations (modifiables sur place)
 * son poste (rôle, site, langues), que l'on change depuis l'onglet Poste, et son compte de connexion (invitation).
 */
@Component({
  selector: 'shwo-fiche-membre',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [DatePipe, TelephonePipe, BoitePoste, Bouton, FormulaireMembre, Icone, OngletCompte, PanneauFiche, Pastille],
  template: `
    <shwo-panneau-fiche
      [titre]="membre.value() ? membre.value()!.prenom + ' ' + membre.value()!.nom : 'Fiche du membre'"
      [sousTitre]="sousTitre()"
      [initiales]="membre.value() ? initialesDuNom(membre.value()!.prenom, membre.value()!.nom) : ''"
      [onglets]="onglets"
      [(onglet)]="onglet"
      (fermer)="fermer()"
    >
      @if (erreur(); as probleme) {
        <p class="etat etat--erreur" role="alert">
          <shwo-icone [icone]="icones.alerte" taille="1.15em" />
          <span>{{ probleme.status === 404 ? "Ce membre du personnel n'existe pas." : probleme.title }}</span>
        </p>
      } @else if (membre.value(); as m) {
        @switch (onglet()) {
          @case ('informations') {
            <div class="fiche-membre__entete">
              <h3 class="fiche-membre__titre">Informations</h3>
              @if (m.actif && !enEdition()) {
                <button shwoBouton variante="secondaire" type="button" (click)="enEdition.set(true)">
                  <shwo-icone [icone]="icones.modifier" taille="1.1em" />
                  Modifier
                </button>
              }
            </div>
            @if (enEdition()) {
              <shwo-formulaire-membre [id]="m.id" [integre]="true" (termine)="modificationTerminee($event)" />
            } @else {
              <section class="feuille" aria-label="Coordonnées">
                <dl class="fiche">
                  <dt>Téléphone</dt>
                  <dd>{{ m.telephone | telephone }}</dd>
                  <dt>E-mail</dt>
                  <dd>{{ m.email ?? 'Non renseigné' }}</dd>
                  <dt>Arrivée</dt>
                  <dd>{{ m.arriveLe | date: 'd MMMM y' }}</dd>
                  <dt>Statut</dt>
                  <dd><shwo-pastille [ton]="m.actif ? 'actif' : 'neutre'">{{ m.actif ? 'Actif' : 'Désactivé' }}</shwo-pastille></dd>
                </dl>
              </section>
            }
          }
          @case ('poste') {
            <div class="fiche-membre__entete">
              <h3 class="fiche-membre__titre">Poste</h3>
              @if (m.actif) {
                <button shwoBouton variante="secondaire" type="button" (click)="changerDePoste(m)">
                  <shwo-icone [icone]="icones.poste" taille="1.1em" />
                  Changer le rôle ou le site
                </button>
              }
            </div>
            <section class="feuille" aria-label="Poste">
              <dl class="fiche">
                <dt>Rôle</dt>
                <dd>{{ libelleRole(m.role) }}</dd>
                <dt>Site</dt>
                <dd>{{ m.siteId ? referentiel.nomSite(m.siteId) : 'Tous les sites' }}</dd>
                @if (m.role === 'Enseignant') {
                  <dt>Langues enseignées</dt>
                  <dd>{{ langues() }}</dd>
                }
              </dl>
            </section>
          }
          @case ('compte') {
            <shwo-onglet-compte [membre]="m" (change)="compteChange()" />
          }
        }
      } @else {
        <p class="etat" role="status">Chargement de la fiche…</p>
      }
    </shwo-panneau-fiche>
    <shwo-boite-poste (change)="posteChange($event)" />
  `,
  styles: `
    .fiche-membre__entete {
      display: flex;
      flex-wrap: wrap;
      justify-content: space-between;
      align-items: center;
      gap: var(--e3);
      margin-bottom: var(--e4);
    }

    .fiche-membre__titre {
      font-size: var(--taille-l);
      color: var(--encre);
    }
  `,
})
export class FicheMembre {
  readonly id = input.required<string>();
  /** Ouvre directement les informations en modification (le « Modifier » du menu ⋮). */
  readonly edition = input(false);

  private readonly api = inject(PersonnelApi);
  private readonly ficheOuverte = inject(FicheOuverte);
  private readonly notifications = inject(Notifications);
  private readonly siteCourant = inject(SiteCourant);
  protected readonly referentiel = inject(Referentiel);
  protected readonly icones = { alerte: CircleAlert, modifier: Pencil, poste: UserCog };
  protected readonly onglets = ONGLETS;
  protected readonly onglet = signal('informations');
  protected readonly enEdition = linkedSignal(() => this.edition());
  protected readonly libelleRole = libelleRole;
  protected readonly initialesDuNom = initialesDuNom;

  private readonly boitePoste = viewChild.required(BoitePoste);

  protected readonly membre = resource({
    params: () => this.id(),
    loader: ({ params }) => this.api.obtenir(params),
  });

  protected readonly erreur = computed(() => {
    const erreur = this.membre.error();
    return erreur ? lireProbleme(erreur) : null;
  });

  protected readonly sousTitre = computed(() => {
    const m = this.membre.value();
    if (!m) {
      return '';
    }
    const ou = m.siteId ? `site ${this.referentiel.nomSite(m.siteId)}` : 'tous les sites';
    return `${libelleRole(m.role)}, ${ou}${m.actif ? '' : ' · désactivé'}`;
  });

  protected readonly langues = computed(() =>
    (this.membre.value()?.languesEnseignees ?? []).map((l) => this.referentiel.nomLangue(l)).join(', '),
  );

  constructor() {
    void this.referentiel.charger().catch(() => undefined);
  }

  protected fermer(): void {
    this.ficheOuverte.fermer();
  }

  protected modificationTerminee(enregistre: boolean): void {
    this.enEdition.set(false);
    if (enregistre) {
      this.membre.reload();
      this.ficheOuverte.signalerChangement();
    }
  }

  /** L'invitation a pu changer l'adresse de la fiche : on la relit, et la liste aussi. */
  protected compteChange(): void {
    this.membre.reload();
    this.ficheOuverte.signalerChangement();
  }

  protected changerDePoste(membre: MembrePersonnel): void {
    this.boitePoste().ouvrir(membre, this.siteCourant.id());
  }

  protected posteChange(membre: MembrePersonnel): void {
    const ou = membre.siteId ? `site ${this.referentiel.nomSite(membre.siteId)}` : 'tous les sites';
    this.notifications.afficher(`${membre.prenom} ${membre.nom} est maintenant ${libelleRole(membre.role).toLowerCase()}, ${ou}.`);
    this.membre.reload();
    this.ficheOuverte.signalerChangement();
  }
}
