import { ChangeDetectionStrategy, Component, computed, inject, input, resource, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ArrowLeft, CircleAlert, GraduationCap } from 'lucide';
import { ApprenantsApi } from '../../core/api/apprenants-api';
import { InscriptionsApi } from '../../core/api/inscriptions-api';
import { LanguesApi } from '../../core/api/langues-api';
import { languesPretes, semaines, tarifDe } from '../../core/langues';
import { lireProbleme } from '../../core/api/problemes';
import { Niveau } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { Referentiel } from '../../core/referentiel';
import { Session } from '../../core/session';
import { libelleStatut, nomComplet, tonStatut } from '../../shared/format/libelles';
import { TelephonePipe } from '../../shared/format/pipes';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Icone } from '../../shared/ui/icone';
import { Montant } from '../../shared/ui/montant';
import { Pastille } from '../../shared/ui/pastille';

/** La date du jour au format de l'API (« 2027-01-10 »), dans le fuseau du navigateur. */
function aujourdhuiIso(): string {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

/**
 * La fiche d'un apprenant : son identité, ses dossiers d'inscription, et l'inscription à un nouveau cours.
 */
@Component({
  selector: 'shwo-fiche-apprenant',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, RouterLink, DatePipe, TelephonePipe, Bouton, Champ, Icone, Montant, Pastille],
  templateUrl: './fiche-apprenant.html',
  styleUrl: './fiche-apprenant.scss',
})
export class FicheApprenant {
  /** Lu dans l'adresse : /apprenants/:id */
  readonly id = input.required<string>();

  private readonly apprenantsApi = inject(ApprenantsApi);
  private readonly inscriptionsApi = inject(InscriptionsApi);
  private readonly router = inject(Router);
  private readonly session = inject(Session);
  private readonly notifications = inject(Notifications);
  protected readonly referentiel = inject(Referentiel);
  protected readonly icones = { retour: ArrowLeft, alerte: CircleAlert, cours: GraduationCap };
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

  protected readonly peutInscrire = computed(() => this.session.aLeRole('Directeur', 'Secretaire'));
  protected readonly erreurChargement = computed(() => {
    const erreur = this.apprenant.error() ?? this.dossiers.error();
    return erreur ? lireProbleme(erreur) : null;
  });

  private readonly languesApi = inject(LanguesApi);
  protected readonly semaines = semaines;

  /**
   * Les langues prêtes sur le site de l'apprenant : ouvertes, et un prix pour chacun de leurs niveaux.
   * Une langue « à compléter » n'apparaît pas : on n'inscrit personne sans prix.
   */
  protected readonly languesProposees = computed(() => {
    const siteId = this.apprenant.value()?.siteId;
    return siteId ? languesPretes(this.referentiel.langues(), this.referentiel.tarifs(), siteId) : [];
  });

  /** Les frais d'inscription du centre, chargés à l'ouverture du formulaire. */
  protected readonly parametres = resource({
    params: () => (this.formulaireOuvert() ? true : undefined),
    loader: () => this.languesApi.parametres(),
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

  // Les choix en cours, en signaux : le résumé (prix, durée, échéances) se met à jour à chaque clic.
  protected readonly langueChoisie = signal<string>('');
  protected readonly niveauChoisi = signal<Niveau | ''>('');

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
    const frais = this.parametres.value()?.fraisInscription ?? null;
    if (!tarif) {
      return null;
    }
    return {
      mensualite: tarif.mensualite,
      echeances: langue.nombreEcheances,
      total: tarif.mensualite * langue.nombreEcheances + (frais ?? 0),
      frais,
      duree,
    };
  });

  constructor() {
    void this.referentiel.charger().catch(() => undefined);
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
      this.notifications.afficher('Inscription enregistrée. Encaissez maintenant les frais d’inscription ou la première mensualité.');
      await this.router.navigate(['/inscriptions', inscriptionId]);
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreurInscription.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }
}
