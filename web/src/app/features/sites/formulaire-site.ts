import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { AbstractControl, FormArray, FormBuilder, FormGroup, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { CircleAlert, Copy } from 'lucide';
import { lireProbleme } from '../../core/api/problemes';
import { SitesApi } from '../../core/api/sites-api';
import { HoraireSite, MembrePersonnel, SaisieSite, Site } from '../../core/modeles';
import { Referentiel } from '../../core/referentiel';
import { INDICATIF_PAR_DEFAUT, decouperTelephone, numeroValide } from '../../shared/format/indicatifs';
import { ActionsPanneau } from '../../shared/ui/actions-panneau';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Icone } from '../../shared/ui/icone';
import { SuiviSaisie } from '../../shared/ui/saisie-en-cours';
import { SelecteurIndicatif } from '../../shared/ui/selecteur-indicatif';
import { ChoixLieu } from './choix-lieu';
import { JOURS } from './horaires';
import { Lieu, PAYS_PAR_DEFAUT } from './localisation';

/** Le téléphone est facultatif ; s'il est saisi, il doit être valide pour l'indicatif choisi. */
function telephoneValide(groupe: AbstractControl): ValidationErrors | null {
  const { indicatif, telephone } = groupe.value as { indicatif: string; telephone: string };
  return !telephone || numeroValide(indicatif, telephone) ? null : { telephone: true };
}

/** Un jour coché doit fermer après avoir ouvert. */
function heuresValides(jour: AbstractControl): ValidationErrors | null {
  const { ouvert, ouverture, fermeture } = jour.value as { ouvert: boolean; ouverture: string; fermeture: string };
  if (!ouvert) {
    return null;
  }
  if (!ouverture || !fermeture) {
    return { heures: 'Saisissez l’heure d’ouverture et de fermeture.' };
  }
  return fermeture > ouverture ? null : { heures: 'La fermeture doit suivre l’ouverture.' };
}

/** « 08:00:00 » (API) ↔ « 08:00 » (champ heure du navigateur). */
const versChamp = (heure: string): string => heure.slice(0, 5);
const versApi = (heure: string): string => (heure.length === 5 ? `${heure}:00` : heure);

/**
 * Le formulaire d'un site, pour le créer ou le modifier : nom, pays et ville (à la création), adresse, téléphone,
 * responsable (à la modification, parmi le personnel du site) et horaires, jour par jour.
 */
@Component({
  selector: 'shwo-formulaire-site',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ActionsPanneau, Bouton, Champ, ChoixLieu, Icone, ReactiveFormsModule, SuiviSaisie, SelecteurIndicatif],
  templateUrl: './formulaire-site.html',
  styleUrl: './formulaire-site.scss',
})
export class FormulaireSite implements OnInit {
  /** Le site à modifier ; null pour en créer un. */
  readonly site = input<Site | null>(null);
  /** Le personnel actif du site (et les directeurs) : les responsables possibles. Vide à la création. */
  readonly personnel = input<MembrePersonnel[]>([]);
  readonly libelleAnnuler = input('Annuler');
  /** L'identifiant du site enregistré. */
  readonly enregistre = output<string>();
  readonly annuler = output<void>();

  private readonly api = inject(SitesApi);
  private readonly referentiel = inject(Referentiel);
  private readonly fb = inject(FormBuilder).nonNullable;
  protected readonly icones = { alerte: CircleAlert, copier: Copy };
  protected readonly jours = JOURS;

  protected readonly formulaire = this.fb.group(
    {
      nom: ['', [Validators.required, Validators.maxLength(100)]],
      ville: ['', [Validators.required, Validators.maxLength(100)]],
      adresse: ['', [Validators.maxLength(200)]],
      indicatif: [INDICATIF_PAR_DEFAUT],
      telephone: [''],
      responsableId: [''],
      horaires: this.fb.array(
        JOURS.map((j) => this.fb.group(
          { ouvert: [false], ouverture: ['08:00'], fermeture: [j.cle === 'Saturday' ? '13:00' : '18:00'] },
          { validators: [heuresValides] },
        )),
      ),
    },
    { validators: [telephoneValide] },
  );

  /** Le lieu d'un nouveau site ; sa ville est recopiée dans le formulaire, qui la valide. */
  protected readonly lieu = signal<Lieu>({ pays: PAYS_PAR_DEFAUT, ville: '' });
  protected readonly tentee = signal(false);
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);
  protected readonly modification = computed(() => this.site() !== null);

  protected get horaires(): FormArray<FormGroup> {
    return this.formulaire.controls.horaires as unknown as FormArray<FormGroup>;
  }

  ngOnInit(): void {
    const site = this.site();
    if (!site) {
      return;
    }
    const { indicatif, national } = site.telephone ? decouperTelephone(site.telephone) : { indicatif: INDICATIF_PAR_DEFAUT, national: '' };
    this.formulaire.patchValue({
      nom: site.nom,
      ville: site.ville,
      adresse: site.adresse ?? '',
      indicatif,
      telephone: national,
      responsableId: site.responsableId ?? '',
    });
    JOURS.forEach((j, i) => {
      const horaire = site.horaires?.find((h) => h.jour === j.cle);
      if (horaire) {
        this.horaires.at(i).setValue({ ouvert: true, ouverture: versChamp(horaire.ouverture), fermeture: versChamp(horaire.fermeture) });
      }
    });
  }

  protected changerLieu(lieu: Lieu): void {
    this.lieu.set(lieu);
    this.formulaire.controls.ville.setValue(lieu.ville);
    this.formulaire.markAsDirty();
  }

  protected erreurChamp(nom: 'nom' | 'ville' | 'adresse' | 'telephone'): string | null {
    const champ = this.formulaire.controls[nom];
    const refuse = champ.invalid || (nom === 'telephone' && this.formulaire.hasError('telephone'));
    if (!(this.tentee() || champ.touched) || !refuse) {
      return null;
    }
    return {
      nom: champ.hasError('required') ? 'Saisissez le nom du site.' : 'Le nom ne peut pas dépasser 100 caractères.',
      ville: champ.hasError('required') ? 'Choisissez la ville du site.' : 'La ville ne peut pas dépasser 100 caractères.',
      adresse: 'L’adresse ne peut pas dépasser 200 caractères.',
      telephone:
        this.formulaire.controls.indicatif.value === INDICATIF_PAR_DEFAUT
          ? 'Saisissez un numéro camerounais de 9 chiffres commençant par 6 ou 2, ou laissez le champ vide.'
          : 'Ce numéro est trop court ou trop long pour un numéro international : vérifiez-le.',
    }[nom];
  }

  protected erreurJour(index: number): string | null {
    const jour = this.horaires.at(index);
    return (this.tentee() || jour.touched) && jour.errors ? (jour.errors['heures'] as string) : null;
  }

  /** Recopie les heures du premier jour coché sur tous les autres jours cochés. */
  protected recopierHeures(): void {
    const modele = this.horaires.controls.find((j) => j.value.ouvert);
    if (!modele) {
      return;
    }
    this.horaires.controls
      .filter((j) => j.value.ouvert && j !== modele)
      .forEach((j) => j.patchValue({ ouverture: modele.value.ouverture, fermeture: modele.value.fermeture }));
  }

  protected joursCoches(): number {
    return this.horaires.controls.filter((j) => j.value.ouvert).length;
  }

  protected async enregistrer(): Promise<void> {
    this.tentee.set(true);
    this.erreur.set(null);
    if (this.formulaire.invalid) {
      return;
    }

    const v = this.formulaire.getRawValue();
    const chiffres = v.telephone.replace(/\D/g, '');
    const horaires: HoraireSite[] = JOURS.flatMap((j, i) => {
      const jour = v.horaires[i];
      return jour.ouvert ? [{ jour: j.cle, ouverture: versApi(jour.ouverture), fermeture: versApi(jour.fermeture) }] : [];
    });
    const saisie: SaisieSite = {
      nom: v.nom.trim(),
      ville: v.ville.trim(),
      adresse: v.adresse.trim() || null,
      telephone: chiffres ? `+${v.indicatif}${chiffres}` : null,
      responsableId: v.responsableId || null,
      horaires,
    };

    this.envoi.set(true);
    try {
      const site = this.site();
      const id = site ? (await this.api.modifier(site.id, saisie)).id : await this.api.creer({ ...saisie, pays: this.lieu().pays });
      // Le site sert partout (choix du site, filtres) : le référentiel en a besoin tout de suite.
      await this.referentiel.recharger();
      this.enregistre.emit(id);
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }
}
