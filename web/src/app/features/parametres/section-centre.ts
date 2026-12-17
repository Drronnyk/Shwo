import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { CircleAlert, Landmark } from 'lucide';
import { lireProbleme } from '../../core/api/problemes';
import { Notifications } from '../../core/notifications';
import { INDICATIF_PAR_DEFAUT, decouperTelephone, numeroValide } from '../../shared/format/indicatifs';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Icone } from '../../shared/ui/icone';
import { SelecteurIndicatif } from '../../shared/ui/selecteur-indicatif';
import { EtatParametres } from './etat-parametres';
import { PanneauSection } from './panneau-section';

/** Le téléphone est facultatif ; s'il est saisi, il doit être valide pour l'indicatif choisi. */
function telephoneValide(groupe: AbstractControl): ValidationErrors | null {
  const { indicatif, telephone } = groupe.value as { indicatif: string; telephone: string };
  return !telephone || numeroValide(indicatif, telephone) ? null : { telephone: true };
}

/** Paramètres › Identité du centre : le nom et les coordonnées imprimés en tête des reçus. */
@Component({
  selector: 'shwo-section-centre',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, Bouton, Champ, Icone, PanneauSection, SelecteurIndicatif],
  templateUrl: './section-centre.html',
})
export class SectionCentre implements OnInit {
  private readonly etat = inject(EtatParametres);
  private readonly notifications = inject(Notifications);
  protected readonly icones = { section: Landmark, alerte: CircleAlert };

  protected readonly formulaire = inject(FormBuilder).nonNullable.group(
    {
      nom: ['', [Validators.required, Validators.maxLength(100)]],
      adresse: ['', [Validators.maxLength(200)]],
      indicatif: [INDICATIF_PAR_DEFAUT],
      telephone: [''],
      email: ['', [Validators.email, Validators.maxLength(254)]],
    },
    { validators: [telephoneValide] },
  );

  protected readonly tentee = signal(false);
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);

  ngOnInit(): void {
    this.remplir();
  }

  protected erreurChamp(nom: 'nom' | 'adresse' | 'telephone' | 'email'): string | null {
    const champ = this.formulaire.controls[nom];
    const refuse = champ.invalid || (nom === 'telephone' && this.formulaire.hasError('telephone'));
    if (!(this.tentee() || champ.touched) || !refuse) {
      return null;
    }
    return {
      nom: champ.hasError('required') ? 'Saisissez le nom du centre.' : 'Le nom ne peut pas dépasser 100 caractères.',
      adresse: 'L’adresse ne peut pas dépasser 200 caractères.',
      telephone:
        this.formulaire.controls.indicatif.value === INDICATIF_PAR_DEFAUT
          ? 'Saisissez un numéro camerounais de 9 chiffres commençant par 6 ou 2, ou laissez le champ vide.'
          : 'Ce numéro est trop court ou trop long pour un numéro international : vérifiez-le.',
      email: 'Cette adresse e-mail n’est pas valide. Laissez le champ vide si le centre n’en a pas.',
    }[nom];
  }

  protected async enregistrer(): Promise<void> {
    this.tentee.set(true);
    this.erreur.set(null);
    if (this.formulaire.invalid) {
      return;
    }

    const v = this.formulaire.getRawValue();
    const chiffres = v.telephone.replace(/\D/g, '');
    this.envoi.set(true);
    try {
      await this.etat.modifier({
        nom: v.nom.trim(),
        adresse: v.adresse.trim() || null,
        telephone: chiffres ? `+${v.indicatif}${chiffres}` : null,
        email: v.email.trim() || null,
      });
      this.remplir();
      this.notifications.afficher('Identité du centre enregistrée.');
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }

  /** Recopie dans le formulaire le centre enregistré : à l'ouverture et après chaque enregistrement. */
  private remplir(): void {
    const centre = this.etat.centre();
    if (!centre) {
      return;
    }
    const { indicatif, national } = centre.telephone
      ? decouperTelephone(centre.telephone)
      : { indicatif: INDICATIF_PAR_DEFAUT, national: '' };
    this.formulaire.setValue({
      nom: centre.nom,
      adresse: centre.adresse ?? '',
      indicatif,
      telephone: national,
      email: centre.email ?? '',
    });
    this.formulaire.markAsPristine();
    this.tentee.set(false);
  }
}
