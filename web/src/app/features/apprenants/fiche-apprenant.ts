import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, resource, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { CircleAlert, GraduationCap, IdCard, Pencil } from 'lucide';
import { ApprenantsApi } from '../../core/api/apprenants-api';
import { InscriptionsApi } from '../../core/api/inscriptions-api';
import { lireProbleme } from '../../core/api/problemes';
import { FicheOuverte } from '../../core/fiche-ouverte';
import { Tarif } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { Referentiel } from '../../core/referentiel';
import { Session } from '../../core/session';
import { formaterFcfa } from '../../shared/format/fcfa';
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

/** La date du jour au format de l'API (« 2027-01-10 »), dans le fuseau du navigateur. */
function aujourdhuiIso(): string {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

const ONGLETS: OngletFiche[] = [
  { cle: 'informations', libelle: 'Informations', icone: IdCard },
  { cle: 'inscriptions', libelle: 'Inscriptions', icone: GraduationCap },
];

/**
 * La fiche d'un apprenant, en panneau par-dessus la liste : ses informations (modifiables sur place),
 * ses dossiers d'inscription, et l'inscription à un nouveau cours.
 */
@Component({
  selector: 'shwo-fiche-apprenant',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, RouterLink, DatePipe, TelephonePipe, Bouton, Champ, FormulaireApprenant, Icone, Montant, PanneauFiche, Pastille],
  templateUrl: './fiche-apprenant.html',
  styleUrl: './fiche-apprenant.scss',
})
export class FicheApprenant {
  readonly id = input.required<string>();
  /** Ouvre directement les informations en modification (le « Modifier » du menu ⋮). */
  readonly edition = input(false);

  private readonly ficheOuverte = inject(FicheOuverte);
  protected readonly onglets = ONGLETS;
  protected readonly onglet = signal('informations');
  /** Les informations en modification : vrai à l'ouverture si on vient de « Modifier ». */
  protected readonly enEdition = linkedSignal(() => this.edition());
  protected readonly initialesDuNom = initialesDuNom;

  private readonly apprenantsApi = inject(ApprenantsApi);
  private readonly inscriptionsApi = inject(InscriptionsApi);
  private readonly router = inject(Router);
  private readonly session = inject(Session);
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
      this.notifications.afficher('Inscription enregistrée. Encaissez maintenant les frais d’inscription ou la première mensualité.');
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
