import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, resource, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { Router, RouterLink } from '@angular/router';
import { ArrowUpRight, CircleAlert, GraduationCap, IdCard, Pencil, Receipt } from 'lucide';
import { ApprenantsApi } from '../../core/api/apprenants-api';
import { lireProbleme } from '../../core/api/problemes';
import { FicheOuverte } from '../../core/fiche-ouverte';
import { InscriptionResume } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { Referentiel } from '../../core/referentiel';
import { Session } from '../../core/session';
import { initialesDuNom } from '../../shared/format/identite';
import {
  NIVEAUX_ETUDES, SEXES, TYPES_PIECE, adresseDe, ageAu, libelleDe, nomDuPays, pieceExpiree,
} from '../../shared/format/etat-civil';
import { FILIATIONS, OBJECTIFS, libelleStatut, nomComplet, tonStatut } from '../../shared/format/libelles';
import { FcfaPipe, TelephonePipe } from '../../shared/format/pipes';
import { Bouton } from '../../shared/ui/bouton';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { Montant } from '../../shared/ui/montant';
import { OngletFiche, PanneauFiche } from '../../shared/ui/panneau-fiche';
import { Pastille } from '../../shared/ui/pastille';
import { FormulaireApprenant } from './formulaire-apprenant';
import { FormulaireInscription, PassageAuNiveauSuivant } from '../inscriptions/formulaire-inscription';
import { OngletPaiements } from './onglet-paiements';

const ONGLETS: OngletFiche[] = [
  { cle: 'informations', libelle: 'Informations', icone: IdCard },
  { cle: 'inscriptions', libelle: 'Inscriptions', icone: GraduationCap },
];

/** Les paiements touchent à la caisse : le secrétariat seulement, pas l'enseignant. */
const ONGLET_PAIEMENTS: OngletFiche = { cle: 'paiements', libelle: 'Paiements', icone: Receipt };

/**
 * La fiche d'un apprenant, en panneau par-dessus la liste : ses informations (modifiables sur place),
 * ses dossiers d'inscription, l'inscription à un nouveau cours et, pour le secrétariat, ses paiements.
 */
@Component({
  selector: 'shwo-fiche-apprenant',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Chargement, RouterLink, DatePipe, TelephonePipe, FcfaPipe, Bouton, FormulaireApprenant, FormulaireInscription, Icone, Montant, OngletPaiements, PanneauFiche, Pastille],
  templateUrl: './fiche-apprenant.html',
  styleUrl: './fiche-apprenant.scss',
})
export class FicheApprenant {
  readonly id = input.required<string>();
  /** Ouvre directement les informations en modification (le « Modifier » du menu ⋮). */
  readonly edition = input(false);

  private readonly ficheOuverte = inject(FicheOuverte);
  private readonly session = inject(Session);
  protected readonly onglets = computed(() =>
    this.session.aLeRole('Directeur', 'Secretaire') ? [...ONGLETS, ONGLET_PAIEMENTS] : ONGLETS,
  );
  protected readonly onglet = signal('informations');
  /** Les informations en modification : vrai à l'ouverture si on vient de « Modifier ». */
  protected readonly enEdition = linkedSignal(() => this.edition());
  protected readonly initialesDuNom = initialesDuNom;

  private readonly apprenantsApi = inject(ApprenantsApi);
  private readonly router = inject(Router);
  private readonly notifications = inject(Notifications);
  protected readonly referentiel = inject(Referentiel);
  protected readonly icones = { alerte: CircleAlert, cours: GraduationCap, modifier: Pencil, suivant: ArrowUpRight };
  protected readonly nomComplet = nomComplet;
  protected readonly libelleStatut = libelleStatut;
  protected readonly tonStatut = tonStatut;

  protected readonly typesPiece = TYPES_PIECE;
  protected readonly sexes = SEXES;
  protected readonly niveauxEtudes = NIVEAUX_ETUDES;
  protected readonly objectifs = OBJECTIFS;
  protected readonly filiations = FILIATIONS;
  protected readonly libelleDe = libelleDe;
  protected readonly nomDuPays = nomDuPays;
  protected readonly adresseDe = adresseDe;
  protected readonly ageAu = ageAu;
  protected readonly pieceExpiree = pieceExpiree;

  protected readonly apprenant = resource({
    params: () => this.id(),
    loader: ({ params }) => this.apprenantsApi.obtenir(params),
  });
  protected readonly dossiers = resource({
    params: () => this.id(),
    loader: ({ params }) => this.apprenantsApi.inscriptions(params),
  });

  /** Inscrire et modifier : le secrétariat. L'enseignant consulte. */
  protected readonly tientLeGuichet = computed(() => this.session.aLeRole('Directeur', 'Secretaire'));
  /** Un dossier archivé se consulte : pour y toucher, on le remet d'abord dans la liste. */
  protected readonly peutInscrire = computed(
    () => this.tientLeGuichet() && !(this.apprenant.hasValue() && this.apprenant.value().estArchive),
  );
  protected readonly erreurChargement = computed(() => {
    const erreur = this.apprenant.error() ?? this.dossiers.error();
    return erreur ? lireProbleme(erreur) : null;
  });

  /** Le formulaire d'inscription, ouvert ou non ; pour « Débuter le niveau suivant », le cours déjà décidé. */
  protected readonly formulaireOuvert = signal(false);
  protected readonly suivant = signal<PassageAuNiveauSuivant | null>(null);

  /** Un client s'inscrit une fois sa fiche complétée, comme un nouvel apprenant. */
  protected readonly aCompleter = computed(() => {
    const a = this.apprenant.value();
    return !!a?.estClient && !(a.profil.piece && a.profil.etatCivil);
  });

  constructor() {
    void this.referentiel.charger().catch(() => undefined);
  }

  protected ouvrirFormulaire(suivant: PassageAuNiveauSuivant | null = null): void {
    // Les langues ont pu être complétées depuis l'ouverture de la session : on relit le référentiel.
    void this.referentiel.recharger().catch(() => undefined);
    this.suivant.set(suivant);
    this.formulaireOuvert.set(true);
  }

  protected debuterNiveauSuivant(d: InscriptionResume): void {
    if (d.niveauSuivant) {
      this.ouvrirFormulaire({ inscriptionId: d.id, langueId: d.langueId, niveau: d.niveauSuivant, avance: d.avance });
    }
  }

  /** Ce qui manque pour passer au niveau suivant : « reste » (à payer), « date » (pas encore fini), ou rien. */
  protected attenteNiveauSuivant(d: InscriptionResume): 'reste' | 'date' | null {
    if (d.statut !== 'Active' || !d.niveauSuivant || d.pretePourNiveauSuivant) {
      return null;
    }
    return d.resteAPayer > 0 ? 'reste' : 'date';
  }

  protected async inscriptionFaite(id: string): Promise<void> {
    const suivant = this.suivant();
    this.notifications.afficher(
      suivant
        ? `Niveau ${suivant.niveau} débuté. Le niveau précédent est terminé.`
        : 'Inscription enregistrée. Encaissez maintenant les frais d’inscription, et un premier versement si l’apprenant le souhaite.',
    );
    this.ficheOuverte.signalerChangement();
    this.fermer();
    await this.router.navigate(['/inscriptions', id]);
  }

  protected fermer(): void {
    this.ficheOuverte.fermer();
  }

  /** Après l'enregistrement : la fiche se recharge, et la liste derrière aussi. */
  protected modificationEnregistree(): void {
    this.enEdition.set(false);
    this.apprenant.reload();
    this.ficheOuverte.signalerChangement();
  }
}
