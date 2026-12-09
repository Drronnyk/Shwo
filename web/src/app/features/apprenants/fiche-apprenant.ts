import { ChangeDetectionStrategy, Component, computed, inject, input, resource, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ArrowLeft, CircleAlert, CircleCheck, GraduationCap, TriangleAlert } from 'lucide';
import { ApprenantsApi } from '../../core/api/apprenants-api';
import { InscriptionsApi } from '../../core/api/inscriptions-api';
import { lireProbleme } from '../../core/api/problemes';
import { Tarif } from '../../core/modeles';
import { Referentiel } from '../../core/referentiel';
import { Session } from '../../core/session';
import { formaterFcfa } from '../../shared/format/fcfa';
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
  /** Lu dans l'adresse : /apprenants/:id?enregistre=1&memeTelephone=1 */
  readonly id = input.required<string>();
  readonly enregistre = input<string>();
  /** Lu dans l'adresse au retour du formulaire de modification : /apprenants/:id?modifie=1 */
  readonly modifie = input<string>();
  readonly memeTelephone = input<string>();

  private readonly apprenantsApi = inject(ApprenantsApi);
  private readonly inscriptionsApi = inject(InscriptionsApi);
  private readonly router = inject(Router);
  private readonly session = inject(Session);
  protected readonly referentiel = inject(Referentiel);
  protected readonly icones = { retour: ArrowLeft, alerte: CircleAlert, ok: CircleCheck, attention: TriangleAlert, cours: GraduationCap };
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

  /** Les tarifs, groupés par langue pour la liste de choix. */
  protected readonly tarifsParLangue = computed(() =>
    this.referentiel
      .langues()
      .map((langue) => ({ langue, tarifs: this.referentiel.tarifs().filter((t) => t.langueId === langue.id) }))
      .filter((groupe) => groupe.tarifs.length > 0),
  );

  protected readonly formulaireOuvert = signal(false);
  protected readonly envoi = signal(false);
  protected readonly tentee = signal(false);
  protected readonly erreurInscription = signal<string | null>(null);
  protected readonly formulaire = inject(FormBuilder).nonNullable.group({
    tarifId: ['', Validators.required],
    dateDebut: [aujourdhuiIso(), Validators.required],
  });

  constructor() {
    void this.referentiel.charger().catch(() => undefined);
  }

  protected libelleTarif(tarif: Tarif): string {
    const frais = tarif.fraisInscription > 0 ? `, frais d’inscription ${formaterFcfa(tarif.fraisInscription)} FCFA` : '';
    return `${tarif.niveau}, ${formaterFcfa(tarif.mensualite)} FCFA par mois${frais}`;
  }

  protected async inscrire(): Promise<void> {
    this.tentee.set(true);
    this.erreurInscription.set(null);
    if (this.formulaire.invalid) {
      return;
    }

    this.envoi.set(true);
    try {
      const { tarifId, dateDebut } = this.formulaire.getRawValue();
      const inscriptionId = await this.inscriptionsApi.inscrire(this.id(), tarifId, dateDebut);
      await this.router.navigate(['/inscriptions', inscriptionId], { queryParams: { nouvelle: 1 } });
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreurInscription.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }
}
