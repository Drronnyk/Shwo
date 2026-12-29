import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, output, resource, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { CircleAlert } from 'lucide';
import { CreneauxApi } from '../../core/api/creneaux-api';
import { ExamensApi } from '../../core/api/examens-api';
import { LanguesApi } from '../../core/api/langues-api';
import { lireProbleme } from '../../core/api/problemes';
import { SessionsApi } from '../../core/api/sessions-api';
import { languesPretes, niveauxProposes, tarifDe } from '../../core/langues';
import { JourSemaine, Niveau, NiveauLangue, ReglagesSession, SessionFormation, TypeSession } from '../../core/modeles';
import { Referentiel } from '../../core/referentiel';
import { Session } from '../../core/session';
import { FcfaPipe } from '../../shared/format/pipes';
import { ActionsPanneau } from '../../shared/ui/actions-panneau';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Icone } from '../../shared/ui/icone';
import { SuiviSaisie } from '../../shared/ui/saisie-en-cours';
import { JOURS } from '../sites/horaires';
import { finDuNiveau, heuresCreneau } from './affichage';

const PLACES_MAX = 500;

/** La fin vient après le début : comparer des dates « 2027-01-06 » revient à comparer des textes. */
function finApresDebut(groupe: AbstractControl): ValidationErrors | null {
  const { dateDebut, dateFin } = groupe.value as { dateDebut: string; dateFin: string };
  return dateDebut && dateFin && dateFin <= dateDebut ? { ordre: true } : null;
}

/**
 * Le formulaire d'une session, pour l'ouvrir ou la régler. Un cours prend une langue et un niveau ; une préparation,
 * un examen du catalogue : cela ne change plus ensuite. Le délai des retardataires et le prix d'une préparation
 * sont au directeur : la secrétaire les lit sans pouvoir les saisir.
 */
@Component({
  selector: 'shwo-formulaire-session',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ActionsPanneau, Bouton, Champ, FcfaPipe, Icone, ReactiveFormsModule, RouterLink, SuiviSaisie],
  templateUrl: './formulaire-session.html',
})
export class FormulaireSession implements OnInit {
  readonly siteId = input.required<string>();
  /** La session à régler ; null pour en ouvrir une. */
  readonly session = input<SessionFormation | null>(null);
  /** Ouvert depuis la fiche d'un examen : la préparation est déjà choisie. */
  readonly examenId = input<string | null>(null);
  readonly enregistree = output<SessionFormation>();
  readonly annuler = output<void>();

  private readonly api = inject(SessionsApi);
  private readonly examensApi = inject(ExamensApi);
  private readonly creneauxApi = inject(CreneauxApi);
  private readonly languesApi = inject(LanguesApi);
  private readonly connexion = inject(Session);
  protected readonly referentiel = inject(Referentiel);
  private readonly fb = inject(FormBuilder).nonNullable;
  protected readonly icones = { alerte: CircleAlert };
  protected readonly jours = JOURS;
  protected readonly heures = heuresCreneau;
  protected readonly placesMax = PLACES_MAX;

  protected readonly estDirecteur = computed(() => this.connexion.utilisateur()?.role === 'Directeur');

  protected readonly formulaire = this.fb.group(
    {
      langueId: [''],
      niveau: ['' as Niveau | ''],
      examenId: [''],
      dateDebut: ['', Validators.required],
      dateFin: ['', Validators.required],
      joursRetardAdmis: [0 as number | null, [Validators.required, Validators.min(0), Validators.pattern(/^\d+$/)]],
      places: [null as number | null, [Validators.min(1), Validators.max(PLACES_MAX), Validators.pattern(/^\d+$/)]],
      prix: [null as number | null, [Validators.min(1), Validators.max(10_000_000), Validators.pattern(/^\d+$/)]],
      enseignantId: [''],
      creneauId: [''],
    },
    { validators: [finApresDebut] },
  );
  private readonly valeurs = toSignal(this.formulaire.valueChanges, { initialValue: this.formulaire.value });

  protected readonly type = signal<TypeSession>('Cours');
  protected readonly joursChoisis = signal<ReadonlySet<JourSemaine>>(new Set());

  protected readonly examens = resource({ loader: () => this.examensApi.lister() });
  protected readonly creneaux = resource({ loader: () => this.creneauxApi.lister() });

  protected readonly examensProposes = computed(() => (this.examens.hasValue() ? this.examens.value().filter((e) => e.actif) : []));
  /** Les créneaux à choisir, et celui de la session même s'il a été retiré depuis. */
  protected readonly creneauxProposes = computed(() =>
    this.creneaux.hasValue() ? this.creneaux.value().filter((c) => c.actif || c.id === this.session()?.creneau?.id) : [],
  );
  /** Les langues proposées sur ce site : ouvertes, avec au moins un prix. */
  protected readonly languesProposees = computed(() =>
    languesPretes(this.referentiel.langues(), this.referentiel.tarifs(), this.siteId()),
  );
  /** Les niveaux qui ont un prix sur ce site : les autres n'y sont pas proposés. */
  protected readonly niveaux = computed(() => this.niveauxDe(this.valeurs().langueId ?? ''));

  /** Le cours suivi, d'où qu'il vienne : la session réglée, l'examen choisi, ou la langue et le niveau. */
  protected readonly cours = computed<{ langueId: string; niveau: Niveau } | null>(() => {
    const session = this.session();
    if (session) {
      return session;
    }
    const v = this.valeurs();
    if (this.type() === 'Preparation') {
      return this.examensProposes().find((e) => e.id === v.examenId) ?? null;
    }
    return v.langueId && v.niveau ? { langueId: v.langueId, niveau: v.niveau } : null;
  });

  /** Le prix du niveau dans ce site : il vient de la grille, on ne le saisit pas ici. */
  protected readonly prixDuNiveau = computed(() => {
    const cours = this.cours();
    return cours ? tarifDe(this.referentiel.tarifs(), cours.langueId, this.siteId(), cours.niveau)?.prix ?? null : null;
  });

  private readonly enseignants = resource({
    params: () => this.cours()?.langueId,
    loader: ({ params }) => this.languesApi.enseignants(params),
  });
  /** Ceux qui enseignent cette langue à ce niveau, dans ce site ; et celui de la session, quoi qu'il en soit. */
  protected readonly enseignantsProposes = computed(() => {
    const niveau = this.cours()?.niveau;
    if (!niveau || !this.enseignants.hasValue()) {
      return [];
    }
    return this.enseignants.value().filter(
      (e) =>
        e.membreId === this.session()?.enseignantId ||
        (e.actif && (e.siteId === null || e.siteId === this.siteId()) && (e.niveaux.length === 0 || e.niveaux.includes(niveau))),
    );
  });

  protected readonly tentee = signal(false);
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);

  constructor() {
    const c = this.formulaire.controls;
    c.langueId.valueChanges.subscribe((langueId) => {
      if (!this.niveauxDe(langueId).some((n) => n.niveau === c.niveau.value)) {
        c.niveau.setValue('');
      }
    });
    // Tant qu'on ne l'a pas corrigée à la main, la fin d'un cours suit le début et la durée du niveau.
    c.niveau.valueChanges.subscribe(() => this.proposerLaFin());
    c.dateDebut.valueChanges.subscribe(() => this.proposerLaFin());
  }

  ngOnInit(): void {
    const s = this.session();
    if (s) {
      this.type.set(s.type);
      this.joursChoisis.set(new Set(s.jours));
      this.formulaire.controls.dateFin.markAsTouched();
      this.formulaire.patchValue({
        langueId: s.langueId,
        niveau: s.niveau,
        examenId: s.examenId ?? '',
        dateDebut: s.dateDebut,
        dateFin: s.dateFin,
        joursRetardAdmis: s.joursRetardAdmis,
        places: s.places,
        prix: s.type === 'Preparation' ? s.prix : null,
        enseignantId: s.enseignantId ?? '',
        creneauId: s.creneau?.id ?? '',
      });
    } else if (this.examenId()) {
      this.type.set('Preparation');
      this.formulaire.controls.examenId.setValue(this.examenId()!);
    }
  }

  protected choisirType(type: TypeSession): void {
    this.type.set(type);
    this.formulaire.controls.enseignantId.setValue('');
    this.formulaire.markAsDirty();
  }

  protected basculerJour(jour: JourSemaine): void {
    this.joursChoisis.update((actuels) => {
      const suivants = new Set(actuels);
      if (!suivants.delete(jour)) {
        suivants.add(jour);
      }
      return suivants;
    });
    this.formulaire.markAsDirty();
  }

  /** « Choisissez l'examen… » : ce qui manque pour savoir quel cours ouvrir. */
  protected readonly erreurCours = computed(() => {
    if (!this.tentee() || this.cours()) {
      return null;
    }
    return this.type() === 'Preparation' ? 'Choisissez l’examen préparé.' : 'Choisissez la langue et le niveau.';
  });

  protected erreurChamp(nom: 'dateDebut' | 'dateFin' | 'joursRetardAdmis' | 'places' | 'prix'): string | null {
    const champ = this.formulaire.controls[nom];
    const ordre = nom === 'dateFin' && this.formulaire.hasError('ordre');
    if (!(this.tentee() || champ.touched) || (champ.valid && !ordre)) {
      return null;
    }
    return {
      dateDebut: 'Choisissez le premier jour de cours.',
      dateFin: ordre ? 'La session doit finir après avoir commencé.' : 'Choisissez le dernier jour.',
      joursRetardAdmis: 'Saisissez un nombre de jours, 0 pour n’admettre aucun retardataire.',
      places: `Saisissez un nombre de places de 1 à ${PLACES_MAX}, ou laissez vide pour ne pas limiter.`,
      prix: 'Saisissez un prix en francs, sans centimes, d’au moins 1 FCFA.',
    }[nom];
  }

  protected async enregistrer(): Promise<void> {
    this.tentee.set(true);
    this.erreur.set(null);
    if (this.formulaire.invalid || !this.cours()) {
      return;
    }

    const v = this.formulaire.getRawValue();
    const directeur = this.estDirecteur();
    const reglages: ReglagesSession = {
      dateDebut: v.dateDebut,
      dateFin: v.dateFin,
      places: v.places ? Number(v.places) : null,
      joursRetardAdmis: directeur ? Number(v.joursRetardAdmis) : null,
      prix: directeur && this.type() === 'Preparation' && v.prix ? Number(v.prix) : null,
      enseignantId: v.enseignantId || null,
      creneauId: v.creneauId || null,
      jours: JOURS.map((j) => j.cle).filter((j) => this.joursChoisis().has(j)),
    };

    this.envoi.set(true);
    try {
      const session = this.session();
      const preparation = this.type() === 'Preparation';
      this.enregistree.emit(
        session
          ? await this.api.modifier(session.id, reglages)
          : await this.api.creer({
              siteId: this.siteId(),
              examenId: preparation ? v.examenId : null,
              langueId: preparation ? null : v.langueId,
              niveau: preparation ? null : (v.niveau as Niveau),
              reglages,
            }),
      );
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }

  private niveauxDe(langueId: string): NiveauLangue[] {
    const langue = this.referentiel.langue(langueId);
    return langue ? niveauxProposes(langue, this.referentiel.tarifs(), this.siteId()) : [];
  }

  private proposerLaFin(): void {
    const { niveau, dateDebut, dateFin } = this.formulaire.controls;
    const duree = this.referentiel.langue(this.formulaire.controls.langueId.value)?.niveaux.find((n) => n.niveau === niveau.value);
    if (this.type() !== 'Cours' || !duree || dateFin.touched || dateFin.dirty) {
      return;
    }
    dateFin.setValue(finDuNiveau(dateDebut.value, duree.dureeSemaines) ?? '');
  }
}
