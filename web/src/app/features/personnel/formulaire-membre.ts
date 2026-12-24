import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, output, signal, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, FormGroup, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { CircleAlert } from 'lucide';
import { PersonnelApi } from '../../core/api/personnel-api';
import { lireProbleme } from '../../core/api/problemes';
import { Role } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { Referentiel } from '../../core/referentiel';
import { SiteCourant } from '../../core/site-courant';
import { INDICATIF_PAR_DEFAUT, decouperTelephone, numeroValide } from '../../shared/format/indicatifs';
import { libelleRole } from '../../shared/format/libelles';
import { ActionsPanneau } from '../../shared/ui/actions-panneau';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { ChampPhoto } from '../../shared/ui/champ-photo';
import { ChampsNaissance } from '../../shared/ui/champs-naissance';
import { ChampsPiece } from '../../shared/ui/champs-piece';
import { ChampsResidence } from '../../shared/ui/champs-residence';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { SuiviSaisie } from '../../shared/ui/saisie-en-cours';
import { SelecteurIndicatif } from '../../shared/ui/selecteur-indicatif';
import { ChampsDossier } from './champs-dossier';
import { ChoixLangues } from './choix-langues';
import { creerGroupeDossier, lireDossier, remplirDossier } from './dossier-membre';

export const ROLES: Role[] = ['Directeur', 'Secretaire', 'Enseignant'];

/** Le numéro tapé, vérifié selon l'indicatif choisi : même règle que le serveur, qui fait la vérification finale. */
function telephoneValide(groupe: AbstractControl): ValidationErrors | null {
  const { indicatif, telephone } = groupe.value as { indicatif: string; telephone: string };
  return !telephone || numeroValide(indicatif, telephone) ? null : { telephone: true };
}

/**
 * Un enseignant enseigne au moins une langue. Les autres postes n'en ont pas.
 * getRawValue : en modification, le poste est désactivé, et value ne contient pas les champs désactivés.
 */
function languesValides(groupe: AbstractControl): ValidationErrors | null {
  const { role, langues } = (groupe as FormGroup).getRawValue() as { role: Role | ''; langues: string[] };
  return role === 'Enseignant' && langues.length === 0 ? { langues: true } : null;
}

/**
 * La fiche d'un membre du personnel, en saisie, sur le modèle de celle d'un apprenant :
 * - sans identifiant : on choisit son poste ; il rejoint le site affiché en haut (un directeur, tous les sites) ;
 * - avec : on corrige tout sauf le poste et le site, qui se changent depuis le menu de la liste
 *   (« Changer le rôle ou le site ») : c'est une décision, pas une correction.
 */
@Component({
  selector: 'shwo-formulaire-membre',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ActionsPanneau, Bouton, Champ, ChampPhoto, ChampsDossier, ChampsNaissance, ChampsPiece, ChampsResidence, Chargement, ChoixLangues, Icone, ReactiveFormsModule, SuiviSaisie, SelecteurIndicatif],
  templateUrl: './formulaire-membre.html',
})
export class FormulaireMembre implements OnInit {
  /** Le membre à corriger. Absent : c'est un nouveau membre. */
  readonly id = input<string>();
  /** L'identifiant de la fiche enregistrée. */
  readonly enregistre = output<string>();
  readonly annuler = output<void>();

  private readonly api = inject(PersonnelApi);
  private readonly notifications = inject(Notifications);
  protected readonly referentiel = inject(Referentiel);
  protected readonly icones = { alerte: CircleAlert };
  protected readonly roles = ROLES;
  protected readonly libelleRole = libelleRole;

  protected readonly enModification = computed(() => !!this.id());
  protected readonly siteCourantId = inject(SiteCourant).id;

  protected readonly formulaire = inject(FormBuilder).nonNullable.group(
    {
      prenom: ['', [Validators.required, Validators.maxLength(100)]],
      nom: ['', [Validators.required, Validators.maxLength(100)]],
      indicatif: [INDICATIF_PAR_DEFAUT],
      telephone: ['', [Validators.required]],
      email: ['', [Validators.email]],
      /** Vide tant qu'on n'a pas choisi : aucun poste n'est pré-coché par erreur. */
      role: ['' as Role | '', [Validators.required]],
      langues: [[] as string[]],
      dossier: creerGroupeDossier(inject(FormBuilder)),
    },
    { validators: [telephoneValide, languesValides] },
  );

  private readonly indicatif = toSignal(this.formulaire.controls.indicatif.valueChanges, {
    initialValue: INDICATIF_PAR_DEFAUT,
  });
  protected readonly exempleTelephone = computed(() =>
    this.indicatif() === INDICATIF_PAR_DEFAUT ? '6 77 12 34 56' : 'Numéro sans l’indicatif',
  );

  /** Les langues n'apparaissent que pour un enseignant. */
  protected readonly role = toSignal(this.formulaire.controls.role.valueChanges, { initialValue: '' as Role | '' });

  protected readonly chargement = signal(false);
  protected readonly introuvable = signal(false);
  /** En modification : le site de la fiche, affiché sans pouvoir le changer. Null pour un directeur. */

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
      const membre = await this.api.obtenir(id);
      const { indicatif, national } = decouperTelephone(membre.telephone);
      this.photoModifieeLe.set(membre.photoModifieeLe ?? null);
      this.formulaire.patchValue({
        prenom: membre.prenom,
        nom: membre.nom,
        indicatif,
        telephone: national,
        email: membre.email ?? '',
        role: membre.role,
        langues: membre.languesEnseignees,
      });
      remplirDossier(this.formulaire.controls.dossier, membre.dossier);
      if (!membre.dossier?.piece) {
        // Une fiche ancienne : les champs à compléter se montrent tout de suite, sinon le bouton reste gris sans raison visible.
        this.tentee.set(true);
      }
      // Le poste se change ailleurs : ici il sert seulement à afficher ou non les langues.
      this.formulaire.controls.role.disable();
    } catch {
      this.introuvable.set(true);
    } finally {
      this.chargement.set(false);
    }
  }

  protected erreurChamp(nom: 'prenom' | 'nom' | 'telephone' | 'email' | 'role' | 'langues'): string | null {
    const champ = this.formulaire.controls[nom];
    const refuseParLeGroupe =
      (nom === 'telephone' && this.formulaire.hasError('telephone')) ||
      (nom === 'langues' && this.formulaire.hasError('langues'));
    if (!(this.tentee() || champ.touched) || (champ.valid && !refuseParLeGroupe)) {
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
      email: 'Cette adresse e-mail n’est pas valide. Laissez le champ vide si la personne n’en a pas.',
      role: 'Choisissez le poste.',
      langues: 'Cochez au moins une langue enseignée.',
    }[nom];
  }

  protected async enregistrer(): Promise<void> {
    this.tentee.set(true);
    this.erreur.set(null);
    const v = this.formulaire.getRawValue();
    const siteId = v.role === 'Directeur' ? null : this.siteCourantId();
    if (this.formulaire.invalid || !v.role || (!this.id() && v.role !== 'Directeur' && !siteId)) {
      return;
    }

    this.envoi.set(true);
    try {
      const fiche = {
        prenom: v.prenom.trim(),
        nom: v.nom.trim(),
        telephone: `+${v.indicatif}${v.telephone.replace(/\D/g, '')}`,
        email: v.email.trim() || null,
        languesEnseignees: v.role === 'Enseignant' ? v.langues : [],
        dossier: lireDossier(this.formulaire.controls.dossier, v.role === 'Enseignant'),
      };

      const id = this.id();
      if (id) {
        await this.api.modifier(id, fiche);
        await this.photo()?.enregistrer(id);
        this.notifications.afficher(`Fiche de ${fiche.prenom} ${fiche.nom} mise à jour.`);
        this.enregistre.emit(id);
        return;
      }

      const membre = await this.api.enregistrer({ ...fiche, role: v.role, siteId });
      await this.photo()?.enregistrer(membre.id);
      this.notifications.afficher(`${fiche.prenom} ${fiche.nom} fait maintenant partie du personnel (${libelleRole(v.role).toLowerCase()}).`);
      this.enregistre.emit(membre.id);
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }
}
