import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, resource, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { CircleAlert, GraduationCap, IdCard, Pencil, Receipt } from 'lucide';
import { ApprenantsApi } from '../../core/api/apprenants-api';
import { InscriptionsApi } from '../../core/api/inscriptions-api';
import { languesPretes, semaines, tarifDe } from '../../core/langues';
import { lireProbleme } from '../../core/api/problemes';
import { FicheOuverte } from '../../core/fiche-ouverte';
import { Niveau } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { Referentiel } from '../../core/referentiel';
import { Session } from '../../core/session';
import { initialesDuNom } from '../../shared/format/identite';
import { libelleStatut, nomComplet, tonStatut } from '../../shared/format/libelles';
import { TelephonePipe } from '../../shared/format/pipes';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Icone } from '../../shared/ui/icone';
import { Montant } from '../../shared/ui/montant';
import { OngletFiche, PanneauFiche } from '../../shared/ui/panneau-fiche';
import { Pastille } from '../../shared/ui/pastille';
import { FormulaireApprenant } from './formulaire-apprenant';
import { OngletPaiements } from './onglet-paiements';

/** La date du jour au format de l'API (« 2027-01-10 »), dans le fuseau du navigateur. */
function aujourdhuiIso(): string {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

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
  imports: [ReactiveFormsModule, RouterLink, DatePipe, TelephonePipe, Bouton, Champ, FormulaireApprenant, Icone, Montant, OngletPaiements, PanneauFiche, Pastille],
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
  private readonly inscriptionsApi = inject(InscriptionsApi);
  private readonly router = inject(Router);
  private readonly notifications = inject(Notifications);
  protected readonly referentiel = inject(Referentiel);
  protected readonly icones = { alerte: CircleAlert, cours: GraduationCap, modifier: Pencil };
  protected readonly nomComplet = nomComplet;
  protected readonly libelleStatut = libelleStatut;
  protected readonly tonStatut = tonStatut;

  protected readonly apprenant = resource({
    params: () => this.id(),
    loader: ({ params }) => this.apprenantsApi.obtenir(params),
  });
  protected readonly dossiers = resource({
    params: () => this.id(),
    loader: ({ params }) => this.apprenantsApi.inscriptions(params),
  });

  /** Inscrire et modifier : le secrétariat. L'enseignant consulte. */
  protected readonly peutInscrire = computed(() => this.session.aLeRole('Directeur', 'Secretaire'));
  protected readonly erreurChargement = computed(() => {
    const erreur = this.apprenant.error() ?? this.dossiers.error();
    return erreur ? lireProbleme(erreur) : null;
  });

  protected readonly semaines = semaines;

  /**
   * Les langues prêtes sur le site de l'apprenant : ouvertes, et un prix pour chacun de leurs niveaux.
   * Une langue « à compléter » n'apparaît pas : on n'inscrit personne sans prix.
   */
  protected readonly languesProposees = computed(() => {
    const siteId = this.apprenant.value()?.siteId;
    return siteId ? languesPretes(this.referentiel.langues(), this.referentiel.tarifs(), siteId) : [];
  });

  protected readonly formulaireOuvert = signal(false);
  protected readonly envoi = signal(false);
  protected readonly tentee = signal(false);
  protected readonly erreurInscription = signal<string | null>(null);
  protected readonly formulaire = inject(FormBuilder).nonNullable.group({
    langueId: ['', Validators.required],
    niveau: ['' as Niveau | '', Validators.required],
    dateDebut: [aujourdhuiIso(), Validators.required],
  });

  // Les choix en cours, en signaux : le résumé (prix, frais, fin du niveau) se met à jour à chaque clic.
  protected readonly langueChoisie = signal<string>('');
  protected readonly niveauChoisi = signal<Niveau | ''>('');
  private readonly debutChoisi = signal(aujourdhuiIso());

  protected readonly langue = computed(() => this.referentiel.langue(this.langueChoisie()));

  /** Ce que coûtera l'inscription, avant de la valider. */
  protected readonly resume = computed(() => {
    const langue = this.langue();
    const niveau = this.niveauChoisi();
    const siteId = this.apprenant.value()?.siteId;
    if (!langue || !niveau || !siteId) {
      return null;
    }
    const tarif = tarifDe(this.referentiel.tarifs(), langue.id, siteId, niveau);
    const duree = langue.niveaux.find((n) => n.niveau === niveau)?.dureeSemaines ?? null;
    if (!tarif) {
      return null;
    }
    return {
      prix: tarif.prix,
      frais: langue.fraisInscription,
      total: tarif.prix + langue.fraisInscription,
      duree,
      fin: duree ? finDuNiveau(this.debutChoisi(), duree) : null,
    };
  });

  constructor() {
    void this.referentiel.charger().catch(() => undefined);
    this.formulaire.controls.dateDebut.valueChanges.subscribe((d) => this.debutChoisi.set(d));
  }

  protected ouvrirFormulaire(): void {
    // Les langues ont pu être complétées depuis l'ouverture de la session : on relit le référentiel.
    void this.referentiel.recharger().catch(() => undefined);
    this.formulaireOuvert.set(true);
  }

  protected choisirLangue(id: string): void {
    this.langueChoisie.set(id);
    this.formulaire.controls.langueId.setValue(id);
    // Le niveau d'une autre langue n'a plus de sens : on garde le même seulement s'il est proposé.
    const niveaux = this.referentiel.langue(id)?.niveaux ?? [];
    const garde = niveaux.some((n) => n.niveau === this.niveauChoisi()) ? this.niveauChoisi() : (niveaux.length === 1 ? niveaux[0].niveau : '');
    this.choisirNiveau(garde);
  }

  protected choisirNiveau(niveau: Niveau | ''): void {
    this.niveauChoisi.set(niveau);
    this.formulaire.controls.niveau.setValue(niveau);
  }

  protected async inscrire(): Promise<void> {
    this.tentee.set(true);
    this.erreurInscription.set(null);
    if (this.formulaire.invalid) {
      return;
    }

    this.envoi.set(true);
    try {
      const { langueId, niveau, dateDebut } = this.formulaire.getRawValue();
      const inscriptionId = await this.inscriptionsApi.inscrire(this.id(), langueId, niveau as Niveau, dateDebut);
      this.notifications.afficher('Inscription enregistrée. Encaissez maintenant les frais d’inscription, et un premier versement si l’apprenant le souhaite.');
      this.fermer();
      await this.router.navigate(['/inscriptions', inscriptionId]);
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreurInscription.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }

  protected fermer(): void {
    this.ficheOuverte.fermer();
  }

  /** Après l'enregistrement : la fiche se recharge, et la liste derrière aussi. */
  protected modificationTerminee(enregistre: boolean): void {
    this.enEdition.set(false);
    if (enregistre) {
      this.apprenant.reload();
      this.ficheOuverte.signalerChangement();
    }
  }
}

/** La date où le niveau se termine (début + durée) : le prix du niveau est dû ce jour-là. Au format « 2027-06-12 ». */
export function finDuNiveau(debutIso: string, semaines: number): string | null {
  const [a, m, j] = debutIso.split('-').map(Number);
  if (!a || !m || !j) {
    return null;
  }
  const fin = new Date(Date.UTC(a, m - 1, j + 7 * semaines));
  return fin.toISOString().slice(0, 10);
}
