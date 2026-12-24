import { ChangeDetectionStrategy, Component, computed, inject, input, output, resource, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { CircleAlert } from 'lucide';
import { InscriptionsApi } from '../../core/api/inscriptions-api';
import { lireProbleme } from '../../core/api/problemes';
import { SessionsApi } from '../../core/api/sessions-api';
import { Niveau, SessionFormation } from '../../core/modeles';
import { Referentiel } from '../../core/referentiel';
import { ActionsPanneau } from '../../shared/ui/actions-panneau';
import { Bouton } from '../../shared/ui/bouton';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { Montant } from '../../shared/ui/montant';
import { SuiviSaisie } from '../../shared/ui/saisie-en-cours';
import { ChoixSession } from '../sessions/choix-session';

/** Le niveau suivant à ouvrir : la langue et le niveau sont déjà choisis. */
export interface PassageAuNiveauSuivant {
  /** Le niveau fini et soldé, qui se terminera. */
  inscriptionId: string;
  langueId: string;
  niveau: Niveau;
}

/** La date du jour au format de l'API (« 2027-01-10 »), dans le fuseau du navigateur. */
export function aujourdhuiIso(): string {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

/**
 * Le formulaire d'inscription, le même partout : la fiche d'un apprenant, l'assistant « Nouvelle inscription »
 * de l'onglet Inscriptions, et « Débuter le niveau suivant ».
 * On choisit une session du site : elle fixe le cours, les dates et le prix, résumés avant de valider.
 * Pour le niveau suivant, seules les sessions de ce niveau sont proposées et les frais ne sont pas redemandés.
 */
@Component({
  selector: 'shwo-formulaire-inscription',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ActionsPanneau, Bouton, Chargement, ChoixSession, DatePipe, FormsModule, Icone, Montant, RouterLink, SuiviSaisie],
  templateUrl: './formulaire-inscription.html',
  styleUrl: './formulaire-inscription.scss',
})
export class FormulaireInscription {
  readonly apprenantId = input.required<string>();
  /** Le site de l'apprenant : ses sessions. */
  readonly siteId = input.required<string>();
  readonly suivant = input<PassageAuNiveauSuivant | null>(null);
  readonly titre = input<string | null>('Nouvelle inscription');
  readonly libelleAnnuler = input('Annuler');
  /** L'identifiant de la nouvelle inscription. */
  readonly inscrite = output<string>();
  readonly annuler = output<void>();

  private readonly api = inject(InscriptionsApi);
  private readonly sessionsApi = inject(SessionsApi);
  protected readonly referentiel = inject(Referentiel);
  protected readonly icones = { alerte: CircleAlert };

  protected readonly envoi = signal(false);
  protected readonly tentee = signal(false);
  private readonly echec = signal<string | null>(null);

  /** Les sessions à venir et en cours du site. */
  protected readonly sessions = resource({
    params: () => this.siteId(),
    loader: ({ params }) => this.sessionsApi.lister(params),
  });
  protected readonly erreur = computed(() => {
    const chargement = this.sessions.error();
    return this.echec() ?? (chargement ? lireProbleme(chargement).title : null);
  });

  /** Les langues de ces sessions, pour réduire la liste d'un clic. */
  protected readonly langueId = signal('');
  protected readonly langues = computed(() =>
    [...new Set(this.toutes().map((s) => s.langueId))]
      .map((id) => ({ id, nom: this.referentiel.nomLangue(id) }))
      .sort((a, b) => a.nom.localeCompare(b.nom, 'fr')),
  );

  /** Celles où l'on peut s'inscrire d'abord, puis les autres avec leur raison ; par date de début. */
  protected readonly proposees = computed(() =>
    this.toutes()
      .filter((s) => !this.langueId() || s.langueId === this.langueId())
      .sort((a, b) => Number(a.refus !== null) - Number(b.refus !== null) || a.dateDebut.localeCompare(b.dateDebut)),
  );

  protected readonly choisie = signal<string | null>(null);
  protected readonly session = computed(() => this.proposees().find((s) => s.id === this.choisie() && s.refus === null) ?? null);

  /** Ce que coûtera l'inscription, avant de la valider. */
  protected readonly resume = computed(() => {
    const session = this.session();
    if (!session || session.prix === null) {
      return null;
    }
    // Pas de frais pour une préparation ; et le niveau suivant ne les redemande pas.
    const frais = this.suivant() || session.type === 'Preparation' ? 0 : (this.referentiel.langue(session.langueId)?.fraisInscription ?? 0);
    return {
      session,
      prix: session.prix,
      frais,
      libelleFrais: this.suivant() ? 'Déjà payés' : session.type === 'Preparation' ? 'Aucuns pour une préparation' : 'Aucuns',
      total: session.prix + frais,
      commencee: session.dateDebut < aujourdhuiIso(),
    };
  });

  private readonly toutes = computed<SessionFormation[]>(() => {
    const suivant = this.suivant();
    const liste = this.sessions.hasValue() ? this.sessions.value() : [];
    return suivant
      ? liste.filter((s) => s.type === 'Cours' && s.langueId === suivant.langueId && s.niveau === suivant.niveau)
      : liste;
  });

  constructor() {
    // Les frais viennent de la langue : sans le référentiel, le total serait faux.
    void this.referentiel.charger().catch(() => undefined);
  }

  protected async inscrire(): Promise<void> {
    this.tentee.set(true);
    this.echec.set(null);
    const session = this.session();
    if (!session) {
      return;
    }

    this.envoi.set(true);
    try {
      const suivant = this.suivant();
      this.inscrite.emit(
        await (suivant ? this.api.niveauSuivant(suivant.inscriptionId, session.id) : this.api.inscrire(this.apprenantId(), session.id)),
      );
    } catch (e) {
      const probleme = lireProbleme(e);
      this.echec.set(probleme.detail ?? probleme.title);
      this.sessions.reload(); // la dernière place a pu partir entre-temps
    } finally {
      this.envoi.set(false);
    }
  }
}
