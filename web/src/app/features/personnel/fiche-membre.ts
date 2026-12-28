import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, resource, signal, viewChild } from '@angular/core';
import { DatePipe } from '@angular/common';
import { CalendarDays, CircleAlert, IdCard, KeyRound, Pencil, UserCog, Wallet } from 'lucide';
import { PersonnelApi } from '../../core/api/personnel-api';
import { lireProbleme } from '../../core/api/problemes';
import { FicheOuverte } from '../../core/fiche-ouverte';
import { MembrePersonnel } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { Referentiel } from '../../core/referentiel';
import { SiteCourant } from '../../core/site-courant';
import { NIVEAUX_ETUDES, SEXES, TYPES_PIECE, adresseDe, ageAu, libelleDe, nomDuPays, pieceExpiree } from '../../shared/format/etat-civil';
import { initialesDuNom } from '../../shared/format/identite';
import { libelleContrat, libelleRole } from '../../shared/format/libelles';
import { TelephonePipe } from '../../shared/format/pipes';
import { Bouton } from '../../shared/ui/bouton';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { Montant } from '../../shared/ui/montant';
import { OngletFiche, PanneauFiche } from '../../shared/ui/panneau-fiche';
import { Pastille } from '../../shared/ui/pastille';
import { JOURS } from '../sites/horaires';
import { BoitePoste } from './boite-poste';
import { FormulaireMembre } from './formulaire-membre';
import { OngletCompte } from './onglet-compte';

const ONGLETS: OngletFiche[] = [
  { cle: 'informations', libelle: 'Informations', icone: IdCard },
  { cle: 'poste', libelle: 'Poste', icone: UserCog },
  { cle: 'paie', libelle: 'Paie', icone: Wallet },
  { cle: 'compte', libelle: 'Compte', icone: KeyRound },
  { cle: 'emploi-du-temps', libelle: 'Emploi du temps', icone: CalendarDays, bientot: true },
];

/**
 * La fiche d'un membre du personnel, en panneau par-dessus la liste : ses informations (modifiables sur place)
 * son poste (rôle, site, langues), que l'on change depuis l'onglet Poste, et son compte de connexion (invitation).
 */
@Component({
  selector: 'shwo-fiche-membre',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Chargement, DatePipe, TelephonePipe, BoitePoste, Bouton, FormulaireMembre, Icone, Montant, OngletCompte, PanneauFiche, Pastille],
  template: `
    <shwo-panneau-fiche
      [titre]="membre.value() ? membre.value()!.prenom + ' ' + membre.value()!.nom : 'Fiche du membre'"
      [sousTitre]="sousTitre()"
      [initiales]="membre.value() ? initialesDuNom(membre.value()!.prenom, membre.value()!.nom) : ''"
      [photo]="{ sujet: 'personnel', id: id(), version: membre.value()?.photoModifieeLe }"
      [onglets]="onglets"
      [(onglet)]="onglet"
      (fermer)="fermer()"
    >
      <!-- En haut à droite, l'action de l'onglet ouvert. -->
      @if (membre.value()?.actif && (onglet() === 'informations' || onglet() === 'paie') && !enEdition()) {
        <button panneauAction shwoBouton variante="secondaire" type="button" (click)="modifier()">
          <shwo-icone [icone]="icones.modifier" taille="1.1em" />
          Modifier
        </button>
      }
      @if (membre.value()?.actif && onglet() === 'poste') {
        <button panneauAction shwoBouton variante="secondaire" type="button" (click)="changerDePoste(membre.value()!)">
          <shwo-icone [icone]="icones.poste" taille="1.1em" />
          Changer le rôle ou le site
        </button>
      }

      @if (erreur(); as probleme) {
        <p class="etat etat--erreur" role="alert">
          <shwo-icone [icone]="icones.alerte" taille="1.15em" />
          <span>{{ probleme.status === 404 ? "Ce membre du personnel n'existe pas." : probleme.title }}</span>
        </p>
      } @else if (membre.value(); as m) {
        @switch (onglet()) {
          @case ('informations') {
            @if (enEdition()) {
              <shwo-formulaire-membre [id]="m.id" (enregistre)="modificationEnregistree()" (annuler)="enEdition.set(false)" />
            } @else {
              @let etatCivil = m.dossier?.etatCivil;
              <dl class="fiche">
                <dt>Pièce d’identité</dt>
                <dd>
                  @if (m.dossier?.piece; as piece) {
                    {{ libelleDe(typesPiece, piece.type) }} n° {{ piece.numero }}
                    @if (piece.expireLe) {
                      <br />
                      @if (pieceExpiree(piece)) {
                        <shwo-pastille ton="alerte">Expirée le {{ piece.expireLe | date: 'd MMMM y' }}</shwo-pastille>
                      } @else {
                        Expire le {{ piece.expireLe | date: 'd MMMM y' }}
                      }
                    }
                  } @else {
                    <shwo-pastille ton="attente">À compléter</shwo-pastille>
                  }
                </dd>
                @if (etatCivil?.dateNaissance; as date) {
                  <dt>Date de naissance</dt>
                  <dd>{{ date | date: 'd MMMM y' }} ({{ ageAu(date) }} ans)</dd>
                }
                @if (etatCivil?.lieuNaissance; as lieu) {
                  <dt>Lieu de naissance</dt>
                  <dd>{{ lieu }}</dd>
                }
                @if (etatCivil?.sexe; as sexe) {
                  <dt>Sexe</dt>
                  <dd>{{ libelleDe(sexes, sexe) }}</dd>
                }
                @if (etatCivil?.nationalite; as nationalite) {
                  <dt>Nationalité</dt>
                  <dd>{{ nomDuPays(nationalite) }}</dd>
                }
                <dt>Téléphone</dt>
                <dd>{{ m.telephone | telephone }}</dd>
                <dt>E-mail</dt>
                <dd>{{ m.email ?? 'Non renseigné' }}</dd>
                @if (etatCivil && adresseDe(etatCivil); as adresse) {
                  <dt>Adresse</dt>
                  <dd>{{ adresse }}</dd>
                }
                @if (m.dossier?.urgence; as u) {
                  <dt>Personne à prévenir</dt>
                  <dd>{{ u.nom }}{{ u.lien ? ' (' + u.lien + ')' : '' }}<br />{{ u.telephone | telephone }}</dd>
                }
                <dt>Arrivée</dt>
                <dd>{{ m.arriveLe | date: 'd MMMM y' }}</dd>
                <dt>Statut</dt>
                <dd><shwo-pastille [ton]="m.actif ? 'actif' : 'neutre'">{{ m.actif ? 'Actif' : 'Désactivé' }}</shwo-pastille></dd>
              </dl>
            }
          }
          @case ('poste') {
            <dl class="fiche">
              <dt>Rôle</dt>
              <dd>{{ libelleRole(m.role) }}</dd>
              <dt>Site</dt>
              <dd>{{ m.siteId ? referentiel.nomSite(m.siteId) : 'Tous les sites' }}</dd>
              @if (m.role === 'Enseignant') {
                <dt>Langues enseignées</dt>
                <dd>{{ langues() }}</dd>
                @if (m.dossier?.certifications; as certifications) {
                  <dt>Certifications</dt>
                  <dd>{{ certifications }}</dd>
                }
                @if (jours(); as jours) {
                  <dt>Disponibilité</dt>
                  <dd>{{ jours }}</dd>
                }
              }
              <dt>Contrat</dt>
              <dd>
                @if (m.dossier?.contrat; as contrat) {
                  {{ libelleContrat(contrat.type) }}
                } @else {
                  <shwo-pastille ton="attente">À compléter</shwo-pastille>
                }
              </dd>
              @if (m.dossier?.contrat?.debut; as debut) {
                <dt>Début du contrat</dt>
                <dd>{{ debut | date: 'd MMMM y' }}</dd>
              }
              @if (m.dossier?.contrat?.fin; as fin) {
                <dt>Fin du contrat</dt>
                <dd>{{ fin | date: 'd MMMM y' }}</dd>
              }
              @if (m.dossier?.niveauEtudes; as niveau) {
                <dt>Dernier diplôme</dt>
                <dd>{{ libelleDe(niveauxEtudes, niveau) }}</dd>
              }
              @if (experience(); as experience) {
                <dt>Expérience</dt>
                <dd>{{ experience }}</dd>
              }
            </dl>
          }
          @case ('paie') {
            <dl class="fiche">
              <dt>{{ m.dossier?.paie?.mode === 'Horaire' ? 'Taux horaire' : 'Salaire mensuel' }}</dt>
              <dd>
                @if (m.dossier?.paie?.remuneration; as montant) {
                  <shwo-montant [valeur]="montant" />
                } @else {
                  Non renseigné
                }
              </dd>
              <dt>Numéro CNPS</dt>
              <dd>{{ m.dossier?.paie?.numeroCnps ?? 'Non renseigné' }}</dd>
              <dt>Mobile Money</dt>
              <dd>{{ m.dossier?.paie?.mobileMoney ? (m.dossier!.paie!.mobileMoney! | telephone) : 'Non renseigné' }}</dd>
              <dt>Compte bancaire</dt>
              <dd>{{ m.dossier?.paie?.compteBancaire ?? 'Non renseigné' }}</dd>
            </dl>
          }
          @case ('compte') {
            <shwo-onglet-compte [membre]="m" (change)="compteChange()" />
          }
        }
      } @else {
        <shwo-chargement libelle="Chargement de la fiche…" />
      }
    </shwo-panneau-fiche>
    <shwo-boite-poste (posteChange)="posteChange($event)" />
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
  protected readonly libelleContrat = libelleContrat;
  protected readonly libelleDe = libelleDe;
  protected readonly typesPiece = TYPES_PIECE;
  protected readonly sexes = SEXES;
  protected readonly niveauxEtudes = NIVEAUX_ETUDES;
  protected readonly nomDuPays = nomDuPays;
  protected readonly adresseDe = adresseDe;
  protected readonly ageAu = ageAu;
  protected readonly pieceExpiree = pieceExpiree;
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

  /** « Anglais (B1, B2), Allemand (tous les niveaux) » */
  protected readonly langues = computed(() => {
    const m = this.membre.value();
    return (m?.languesEnseignees ?? [])
      .map((l) => {
        const niveaux = m?.niveauxEnseignes?.find((n) => n.langueId === l)?.niveaux.join(', ');
        return `${this.referentiel.nomLangue(l)} (${niveaux ?? 'tous les niveaux'})`;
      })
      .join(', ');
  });

  protected readonly jours = computed(() => {
    const jours = this.membre.value()?.dossier?.joursDisponibles ?? [];
    return JOURS.filter((j) => jours.includes(j.cle)).map((j) => j.nom).join(', ');
  });

  protected readonly experience = computed(() => {
    const annees = this.membre.value()?.dossier?.anneesExperience;
    return annees == null ? '' : annees > 1 ? `${annees} ans` : `${annees} an`;
  });

  constructor() {
    void this.referentiel.charger().catch(() => undefined);
  }

  /** Le formulaire couvre toute la fiche : on l'ouvre dans les informations, d'où qu'on vienne. */
  protected modifier(): void {
    this.onglet.set('informations');
    this.enEdition.set(true);
  }

  protected fermer(): void {
    this.ficheOuverte.fermer();
  }

  protected modificationEnregistree(): void {
    this.enEdition.set(false);
    this.membre.reload();
    this.ficheOuverte.signalerChangement();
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
