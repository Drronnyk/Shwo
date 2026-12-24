import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, output, signal, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { CircleAlert } from 'lucide';
import { ApprenantsApi } from '../../core/api/apprenants-api';
import { lireProbleme } from '../../core/api/problemes';
import { Filiation, LangueInterface, NiveauEtudes, Objectif, ProfilApprenant, Responsable } from '../../core/modeles';
import { Referentiel } from '../../core/referentiel';
import { SiteCourant } from '../../core/site-courant';
import { ActionsPanneau } from '../../shared/ui/actions-panneau';
import { Bouton } from '../../shared/ui/bouton';
import { INDICATIF_PAR_DEFAUT, decouperTelephone, numeroValide } from '../../shared/format/indicatifs';
import { Notifications } from '../../core/notifications';
import { NIVEAUX_ETUDES, estMineur } from '../../shared/format/etat-civil';
import { FILIATIONS, OBJECTIFS } from '../../shared/format/libelles';
import { Champ } from '../../shared/ui/champ';
import { ChampPhoto } from '../../shared/ui/champ-photo';
import { ChampsNaissance, creerGroupeEtatCivil, lireEtatCivil, remplirEtatCivil } from '../../shared/ui/champs-naissance';
import { ChampsPiece, creerGroupePiece, lirePiece, remplirPiece } from '../../shared/ui/champs-piece';
import { ChampsResidence } from '../../shared/ui/champs-residence';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { SuiviSaisie } from '../../shared/ui/saisie-en-cours';
import { SelecteurIndicatif } from '../../shared/ui/selecteur-indicatif';

/** Le numéro tapé, vérifié selon l'indicatif choisi : même règle que le serveur, qui fait la vérification finale. */
function telephoneValide(groupe: AbstractControl): ValidationErrors | null {
  const { indicatif, telephone } = groupe.value as { indicatif: string; telephone: string };
  return !telephone || numeroValide(indicatif, telephone) ? null : { telephone: true };
}

interface SaisieResponsable {
  nom: string;
  filiation: Filiation | '';
  indicatif: string;
  telephone: string;
}

const telephoneInternational = (indicatif: string, national: string): string => `+${indicatif}${national.replace(/\D/g, '')}`;

/** Un parent ou tuteur commencé doit être fini ; vide, il ne passe que pour un majeur. */
const responsableCommence = (r: Partial<SaisieResponsable>): boolean => !!(r.nom?.trim() || r.filiation || r.telephone?.trim());

const responsableDemande = (dateNaissance: string | undefined, r: Partial<SaisieResponsable>): boolean =>
  responsableCommence(r) || (!!dateNaissance && estMineur(dateNaissance));

/** Les champs du parent ou tuteur à corriger, rangés dans l'erreur « responsable » du formulaire. */
function responsableComplet(formulaire: AbstractControl): ValidationErrors | null {
  const { etatCivil, responsable: r } = formulaire.value as { etatCivil: { dateNaissance: string }; responsable: SaisieResponsable };
  if (!responsableDemande(etatCivil.dateNaissance, r)) {
    return null;
  }
  const erreurs = {
    ...(!r.nom.trim() && { nom: true }),
    ...(!r.filiation && { filiation: true }),
    ...(!numeroValide(r.indicatif, r.telephone) && { telephone: true }),
  };
  return Object.keys(erreurs).length ? { responsable: erreurs } : null;
}

/**
 * La fiche d'un apprenant, en saisie :
 * - sans identifiant : un nouvel apprenant, enregistré dans le site affiché en haut de la page ;
 * - avec : on corrige sa fiche sur place. Le site ne change pas ici.
 * Toujours dans un panneau, qui reçoit ses boutons en bas à droite et prévient si l'on part sans enregistrer.
 */
@Component({
  selector: 'shwo-formulaire-apprenant',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ActionsPanneau, Bouton, Champ, ChampPhoto, ChampsNaissance, ChampsPiece, ChampsResidence, Chargement, Icone, ReactiveFormsModule, SuiviSaisie, SelecteurIndicatif],
  templateUrl: './formulaire-apprenant.html',
})
export class FormulaireApprenant implements OnInit {
  /** L'apprenant à corriger. Absent : c'est un nouvel apprenant. */
  readonly id = input<string>();
  /** L'identifiant de la fiche enregistrée. */
  readonly enregistre = output<string>();
  readonly annuler = output<void>();

  private readonly api = inject(ApprenantsApi);
  private readonly notifications = inject(Notifications);
  private readonly siteCourant = inject(SiteCourant);
  protected readonly referentiel = inject(Referentiel);
  protected readonly icones = { alerte: CircleAlert };

  protected readonly enModification = computed(() => !!this.id());

  /**
   * Un nouvel apprenant rejoint toujours le site affiché en haut, comme la liste qui ne montre que lui.
   * Le directeur qui veut enregistrer à Bastos passe d'abord sur Bastos : pas de choix dans le formulaire.
   */
  protected readonly siteCourantId = this.siteCourant.id;

  /** En modification : le site de la fiche, affiché sans pouvoir le changer. */
  protected readonly siteFiche = signal<string | null>(null);

  protected readonly formulaire = inject(FormBuilder).nonNullable.group(
    {
      prenom: ['', [Validators.required, Validators.maxLength(100)]],
      nom: ['', [Validators.required, Validators.maxLength(100)]],
      /** L'indicatif du pays, sans le + : le Cameroun par défaut. */
      indicatif: [INDICATIF_PAR_DEFAUT],
      /** Le numéro sans l'indicatif. */
      telephone: ['', [Validators.required]],
      email: ['', [Validators.email]],
      langueInterface: ['Francais' as LangueInterface],
      etatCivil: creerGroupeEtatCivil(),
      piece: creerGroupePiece(),
      responsable: new FormGroup({
        nom: new FormControl('', { nonNullable: true, validators: Validators.maxLength(150) }),
        filiation: new FormControl<Filiation | ''>('', { nonNullable: true }),
        indicatif: new FormControl(INDICATIF_PAR_DEFAUT, { nonNullable: true }),
        telephone: new FormControl('', { nonNullable: true }),
      }),
      niveauEtudes: ['' as NiveauEtudes | ''],
      profession: ['', Validators.maxLength(100)],
      objectif: ['' as Objectif | ''],
    },
    { validators: [telephoneValide, responsableComplet] },
  );

  protected readonly niveauxEtudes = NIVEAUX_ETUDES;
  protected readonly objectifs = OBJECTIFS;
  protected readonly filiations = FILIATIONS;

  private readonly saisie = toSignal(this.formulaire.valueChanges, { initialValue: this.formulaire.value });
  /** Un mineur doit avoir un parent ou tuteur ; un adulte peut en donner un, mais alors en entier. */
  protected readonly responsableExige = computed(() =>
    responsableDemande(this.saisie().etatCivil?.dateNaissance, this.saisie().responsable ?? {}),
  );

  /** L'exemple du champ téléphone suit le pays : un numéro camerounais, ou une consigne pour les autres. */
  private readonly indicatif = toSignal(this.formulaire.controls.indicatif.valueChanges, {
    initialValue: INDICATIF_PAR_DEFAUT,
  });
  protected readonly exempleTelephone = computed(() =>
    this.indicatif() === INDICATIF_PAR_DEFAUT ? '6 77 12 34 56' : 'Numéro sans l’indicatif',
  );

  /** En modification : la fiche se charge avant de s'afficher, et peut être introuvable. */
  protected readonly chargement = signal(false);
  protected readonly introuvable = signal(false);

  /** La photo de la fiche corrigée. Elle s'enregistre après la fiche, par le champ lui-même. */
  protected readonly photoModifieeLe = signal<string | null>(null);
  private readonly photo = viewChild(ChampPhoto);

  protected readonly tentee = signal(false);
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);

  constructor() {
    void this.referentiel.charger().catch(() => undefined);
  }

  async ngOnInit(): Promise<void> {
    const id = this.id();
    if (!id) {
      return;
    }

    this.chargement.set(true);
    try {
      const apprenant = await this.api.obtenir(id);
      const { indicatif, national } = decouperTelephone(apprenant.telephone);
      this.photoModifieeLe.set(apprenant.photoModifieeLe ?? null);
      const { piece, etatCivil, niveauEtudes, profession, objectif, responsable } = apprenant.profil;
      remplirPiece(this.formulaire.controls.piece, piece);
      remplirEtatCivil(this.formulaire.controls.etatCivil, etatCivil);
      const joindre = decouperTelephone(responsable?.telephone ?? '');
      this.formulaire.patchValue({
        niveauEtudes: niveauEtudes ?? '',
        profession: profession ?? '',
        objectif: objectif ?? '',
        responsable: {
          nom: responsable?.nom ?? '',
          filiation: responsable?.filiation ?? '',
          indicatif: joindre.indicatif,
          telephone: joindre.national,
        },
        prenom: apprenant.prenom,
        nom: apprenant.nom,
        indicatif,
        telephone: national,
        email: apprenant.email ?? '',
        langueInterface: apprenant.langueInterface,
      });
      this.siteFiche.set(apprenant.siteId);
    } catch {
      this.introuvable.set(true);
    } finally {
      this.chargement.set(false);
    }
  }

  protected erreurChamp(nom: 'prenom' | 'nom' | 'telephone' | 'email'): string | null {
    const champ = this.formulaire.controls[nom];
    const telephoneRefuse = nom === 'telephone' && this.formulaire.hasError('telephone');
    // Le bouton reste grisé tant que la saisie n'est pas complète : on explique pourquoi dès qu'on quitte le champ.
    if (!(this.tentee() || champ.touched) || (champ.valid && !telephoneRefuse)) {
      return null;
    }
    return {
      prenom: 'Saisissez le prénom.',
      nom: 'Saisissez le nom de famille.',
      telephone: champ.hasError('required')
        ? 'Saisissez un numéro de téléphone.'
        : this.formulaire.controls.indicatif.value === INDICATIF_PAR_DEFAUT
          ? 'Saisissez un numéro camerounais de 9 chiffres commençant par 6 ou 2, par exemple 6 77 12 34 56.'
          : 'Ce numéro est trop court ou trop long pour un numéro international : vérifiez-le.',
      email: 'Cette adresse e-mail n’est pas valide. Laissez le champ vide si l’apprenant n’en a pas.',
    }[nom];
  }

  protected erreurResponsable(nom: 'nom' | 'filiation' | 'telephone'): string | null {
    const champ = this.formulaire.controls.responsable.controls[nom];
    if (!(this.tentee() || champ.touched) || !this.formulaire.getError('responsable')?.[nom]) {
      return null;
    }
    return {
      nom: 'Saisissez le nom du parent ou tuteur.',
      filiation: 'Choisissez la filiation.',
      telephone: champ.value ? 'Ce numéro n’est pas valide : vérifiez-le.' : 'Saisissez un numéro de téléphone.',
    }[nom];
  }

  private lireProfil(): ProfilApprenant {
    const v = this.formulaire.getRawValue();
    const r = v.responsable;
    const responsable: Responsable | null = responsableCommence(r)
      ? { nom: r.nom.trim(), filiation: r.filiation as Filiation, telephone: telephoneInternational(r.indicatif, r.telephone) }
      : null;
    return {
      piece: lirePiece(this.formulaire.controls.piece),
      etatCivil: lireEtatCivil(this.formulaire.controls.etatCivil),
      niveauEtudes: v.niveauEtudes || null,
      profession: v.profession.trim() || null,
      objectif: v.objectif || null,
      responsable,
    };
  }

  protected async enregistrer(): Promise<void> {
    this.tentee.set(true);
    this.erreur.set(null);
    const siteId = this.siteCourantId();
    if (this.formulaire.invalid || (!this.id() && !siteId)) {
      return;
    }

    this.envoi.set(true);
    try {
      const v = this.formulaire.getRawValue();
      const fiche = {
        prenom: v.prenom.trim(),
        nom: v.nom.trim(),
        // Le serveur reçoit le numéro complet, au format international : +237677123456.
        telephone: telephoneInternational(v.indicatif, v.telephone),
        email: v.email.trim() || null,
        langueInterface: v.langueInterface,
        profil: this.lireProfil(),
      };

      const id = this.id();
      if (id) {
        await this.api.modifier(id, fiche);
        await this.photo()?.enregistrer(id);
        this.notifications.afficher(`Fiche de ${fiche.prenom} ${fiche.nom} mise à jour.`);
        this.enregistre.emit(id);
        return;
      }

      const resultat = await this.api.enregistrer({ ...fiche, siteId: siteId! });
      await this.photo()?.enregistrer(resultat.apprenantId);
      this.notifications.afficher(
        `Fiche de ${fiche.prenom} ${fiche.nom} enregistrée. Vous pouvez maintenant l’inscrire à un cours.`,
      );
      if (resultat.telephoneDejaConnu) {
        this.notifications.afficher(
          'Un autre apprenant a déjà ce numéro. C’est possible au sein d’une même famille ; sinon, vérifiez le numéro.',
          'attention',
        );
      }
      this.enregistre.emit(resultat.apprenantId);
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }
}
