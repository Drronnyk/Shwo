import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ArrowLeft, CircleAlert } from 'lucide';
import { ApprenantsApi } from '../../core/api/apprenants-api';
import { lireProbleme } from '../../core/api/problemes';
import { LangueInterface } from '../../core/modeles';
import { Referentiel } from '../../core/referentiel';
import { Session } from '../../core/session';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Icone } from '../../shared/ui/icone';

/** 9 chiffres commençant par 6 ou 2, avec ou sans +237 et espaces : le back fait la vérification finale. */
const TELEPHONE_CAMEROUN = /^(\+?237)?\s*[62](\s*\d){8}$/;

@Component({
  selector: 'shwo-nouvel-apprenant',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, RouterLink, Bouton, Champ, Icone],
  templateUrl: './nouvel-apprenant.html',
  styleUrl: './nouvel-apprenant.scss',
})
export class NouvelApprenant {
  private readonly api = inject(ApprenantsApi);
  private readonly router = inject(Router);
  private readonly session = inject(Session);
  protected readonly referentiel = inject(Referentiel);
  protected readonly icones = { retour: ArrowLeft, alerte: CircleAlert };

  /** Une secrétaire enregistre dans son site, sans choix possible. Le directeur choisit. */
  protected readonly siteImpose = computed(() => this.session.utilisateur()?.siteId ?? null);

  protected readonly formulaire = inject(FormBuilder).nonNullable.group({
    prenom: ['', [Validators.required, Validators.maxLength(100)]],
    nom: ['', [Validators.required, Validators.maxLength(100)]],
    telephone: ['', [Validators.required, Validators.pattern(TELEPHONE_CAMEROUN)]],
    email: ['', [Validators.email]],
    langueInterface: ['Francais' as LangueInterface],
    siteId: [this.session.utilisateur()?.siteId ?? '', Validators.required],
  });

  protected readonly tentee = signal(false);
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);

  constructor() {
    void this.referentiel.charger().catch(() => undefined);
  }

  protected erreurChamp(nom: 'prenom' | 'nom' | 'telephone' | 'email' | 'siteId'): string | null {
    const champ = this.formulaire.controls[nom];
    if (!this.tentee() || champ.valid) {
      return null;
    }
    return {
      prenom: 'Saisissez le prénom.',
      nom: 'Saisissez le nom de famille.',
      telephone: champ.hasError('required')
        ? 'Saisissez un numéro de téléphone.'
        : 'Saisissez un numéro camerounais de 9 chiffres commençant par 6 ou 2, par exemple 6 77 12 34 56.',
      email: 'Cette adresse e-mail n’est pas valide. Laissez le champ vide si l’apprenant n’en a pas.',
      siteId: 'Choisissez le site où l’apprenant suit ses cours.',
    }[nom];
  }

  protected async enregistrer(): Promise<void> {
    this.tentee.set(true);
    this.erreur.set(null);
    if (this.formulaire.invalid) {
      return;
    }

    this.envoi.set(true);
    try {
      const v = this.formulaire.getRawValue();
      const resultat = await this.api.enregistrer({
        prenom: v.prenom.trim(),
        nom: v.nom.trim(),
        telephone: v.telephone,
        email: v.email.trim() || null,
        langueInterface: v.langueInterface,
        siteId: v.siteId,
      });
      await this.router.navigate(['/apprenants', resultat.apprenantId], {
        queryParams: { enregistre: 1, ...(resultat.telephoneDejaConnu ? { memeTelephone: 1 } : {}) },
      });
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }
}
