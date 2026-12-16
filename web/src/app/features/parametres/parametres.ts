import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { CircleAlert, ImageUp, Trash2 } from 'lucide';
import { CentreApi } from '../../core/api/centre-api';
import { lireProbleme } from '../../core/api/problemes';
import { LogoCentre } from '../../core/logo-centre';
import { ParametresCentre } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { INDICATIF_PAR_DEFAUT, decouperTelephone, numeroValide } from '../../shared/format/indicatifs';
import { TelephonePipe } from '../../shared/format/pipes';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Icone } from '../../shared/ui/icone';
import { Logo } from '../../shared/ui/logo';
import { SelecteurIndicatif } from '../../shared/ui/selecteur-indicatif';

/** Les mêmes règles que le serveur, qui fait la vérification finale. */
export const TAILLE_MAX_LOGO = 1024 * 1024;
export const TYPES_LOGO = ['image/png', 'image/jpeg', 'image/webp'];

/** Le téléphone est facultatif ; s'il est saisi, il doit être valide pour l'indicatif choisi. */
function telephoneValide(groupe: AbstractControl): ValidationErrors | null {
  const { indicatif, telephone } = groupe.value as { indicatif: string; telephone: string };
  return !telephone || numeroValide(indicatif, telephone) ? null : { telephone: true };
}

/** Pourquoi ce fichier ne peut pas servir de logo, ou null s'il convient. */
export function refusLogo(fichier: File): string | null {
  if (!TYPES_LOGO.includes(fichier.type)) {
    return 'Choisissez une image PNG, JPEG ou WebP.';
  }
  if (fichier.size > TAILLE_MAX_LOGO) {
    return 'Ce fichier dépasse 1 Mo : réduisez l’image puis réessayez.';
  }
  return null;
}

/**
 * L'onglet Paramètres du directeur : le nom, les coordonnées, les mentions et le logo de son centre.
 * Tout ce qui est réglé ici s'imprime en tête et en pied des reçus ; l'aperçu le montre avant d'enregistrer.
 */
@Component({
  selector: 'shwo-parametres',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, Bouton, Champ, Icone, Logo, SelecteurIndicatif, TelephonePipe],
  templateUrl: './parametres.html',
  styleUrl: './parametres.scss',
})
export class Parametres implements OnInit {
  private readonly api = inject(CentreApi);
  private readonly notifications = inject(Notifications);
  protected readonly logo = inject(LogoCentre);
  protected readonly icones = { alerte: CircleAlert, importer: ImageUp, retirer: Trash2 };
  protected readonly mentionsMax = 500;

  protected readonly centre = signal<ParametresCentre | null>(null);
  protected readonly chargement = signal(true);
  protected readonly echecChargement = signal<string | null>(null);

  protected readonly formulaire = inject(FormBuilder).nonNullable.group(
    {
      nom: ['', [Validators.required, Validators.maxLength(100)]],
      adresse: ['', [Validators.maxLength(200)]],
      indicatif: [INDICATIF_PAR_DEFAUT],
      telephone: [''],
      email: ['', [Validators.email, Validators.maxLength(254)]],
      mentionsRecu: ['', [Validators.maxLength(this.mentionsMax)]],
    },
    { validators: [telephoneValide] },
  );

  /** L'aperçu suit la saisie, avant même l'enregistrement. */
  private readonly saisie = toSignal(this.formulaire.valueChanges, { initialValue: this.formulaire.getRawValue() });
  protected readonly apercu = computed(() => {
    const v = { ...this.formulaire.getRawValue(), ...this.saisie() };
    const chiffres = (v.telephone ?? '').replace(/\D/g, '');
    return {
      nom: v.nom?.trim() || 'Nom du centre',
      adresse: v.adresse?.trim() || null,
      telephone: chiffres ? `+${v.indicatif}${chiffres}` : null,
      email: v.email?.trim() || null,
      mentions: v.mentionsRecu?.trim() || null,
    };
  });
  protected readonly longueurMentions = computed(() => (this.saisie().mentionsRecu ?? '').length);

  protected readonly tentee = signal(false);
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);
  protected readonly envoiLogo = signal(false);
  protected readonly erreurLogo = signal<string | null>(null);

  async ngOnInit(): Promise<void> {
    try {
      this.remplir(await this.api.obtenir());
    } catch (e) {
      this.echecChargement.set(lireProbleme(e).title);
    } finally {
      this.chargement.set(false);
    }
  }

  protected erreurChamp(nom: 'nom' | 'adresse' | 'telephone' | 'email' | 'mentionsRecu'): string | null {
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
      mentionsRecu: `Les mentions ne peuvent pas dépasser ${this.mentionsMax} caractères.`,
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
      const centre = await this.api.modifier({
        nom: v.nom.trim(),
        adresse: v.adresse.trim() || null,
        telephone: chiffres ? `+${v.indicatif}${chiffres}` : null,
        email: v.email.trim() || null,
        mentionsRecu: v.mentionsRecu.trim() || null,
      });
      this.remplir(centre);
      this.notifications.afficher('Paramètres du centre enregistrés.');
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }

  protected async importerLogo(evenement: Event): Promise<void> {
    const champ = evenement.target as HTMLInputElement;
    const fichier = champ.files?.[0];
    champ.value = ''; // Choisir de nouveau le même fichier doit relancer l'import.
    if (!fichier) {
      return;
    }

    this.erreurLogo.set(refusLogo(fichier));
    if (this.erreurLogo()) {
      return;
    }

    this.envoiLogo.set(true);
    try {
      this.remplir(await this.api.importerLogo(fichier), false);
      this.notifications.afficher('Logo importé : il figure désormais sur les reçus.');
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreurLogo.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoiLogo.set(false);
    }
  }

  protected async retirerLogo(): Promise<void> {
    this.erreurLogo.set(null);
    this.envoiLogo.set(true);
    try {
      this.remplir(await this.api.retirerLogo(), false);
      this.notifications.afficher('Logo retiré : les reçus portent de nouveau celui de Shwo.');
    } catch (e) {
      this.erreurLogo.set(lireProbleme(e).title);
    } finally {
      this.envoiLogo.set(false);
    }
  }

  /** Met à jour la page avec le centre renvoyé par le serveur. Le formulaire n'est réécrit qu'au chargement et à l'enregistrement. */
  private remplir(centre: ParametresCentre, formulaireAussi = true): void {
    this.centre.set(centre);
    void this.logo.suivre(centre);
    if (!formulaireAussi) {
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
      mentionsRecu: centre.mentionsRecu ?? '',
    });
    this.formulaire.markAsPristine();
    this.tentee.set(false);
  }
}
