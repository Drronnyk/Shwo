import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ArrowLeft, CircleAlert } from 'lucide';
import { ApprenantsApi } from '../../core/api/apprenants-api';
import { lireProbleme } from '../../core/api/problemes';
import { LangueInterface } from '../../core/modeles';
import { Referentiel } from '../../core/referentiel';
import { SiteCourant } from '../../core/site-courant';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Icone } from '../../shared/ui/icone';

/** 9 chiffres commençant par 6 ou 2, avec ou sans +237 et espaces : le back fait la vérification finale. */
const TELEPHONE_CAMEROUN = /^(\+?237)?\s*[62](\s*\d){8}$/;

/**
 * La fiche d'un apprenant, en saisie :
 * - /apprenants/nouveau : on l'enregistre dans le site affiché en haut de la page ;
 * - /apprenants/:id/modifier : on la corrige, depuis le crayon du menu de la liste. Le site ne change pas ici.
 */
@Component({
  selector: 'shwo-formulaire-apprenant',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, RouterLink, Bouton, Champ, Icone],
  templateUrl: './formulaire-apprenant.html',
  styleUrl: './formulaire-apprenant.scss',
})
export class FormulaireApprenant implements OnInit {
  /** Lu dans l'adresse (/apprenants/:id/modifier). Absent : c'est un nouvel apprenant. */
  readonly id = input<string>();

  private readonly api = inject(ApprenantsApi);
  private readonly router = inject(Router);
  private readonly siteCourant = inject(SiteCourant);
  protected readonly referentiel = inject(Referentiel);
  protected readonly icones = { retour: ArrowLeft, alerte: CircleAlert };

  protected readonly enModification = computed(() => !!this.id());

  /**
   * Un nouvel apprenant rejoint toujours le site affiché en haut, comme la liste qui ne montre que lui.
   * Le directeur qui veut enregistrer à Bastos passe d'abord sur Bastos : pas de choix dans le formulaire.
   */
  protected readonly siteCourantId = this.siteCourant.id;
  protected readonly peutChangerDeSite = this.siteCourant.peutChanger;

  /** En modification : le site de la fiche, affiché sans pouvoir le changer. */
  protected readonly siteFiche = signal<string | null>(null);

  protected readonly formulaire = inject(FormBuilder).nonNullable.group({
    prenom: ['', [Validators.required, Validators.maxLength(100)]],
    nom: ['', [Validators.required, Validators.maxLength(100)]],
    telephone: ['', [Validators.required, Validators.pattern(TELEPHONE_CAMEROUN)]],
    email: ['', [Validators.email]],
    langueInterface: ['Francais' as LangueInterface],
  });

  /** En modification : la fiche se charge avant de s'afficher, et peut être introuvable. */
  protected readonly chargement = signal(false);
  protected readonly introuvable = signal(false);
  protected readonly nomActuel = signal('');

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
      this.formulaire.setValue({
        prenom: apprenant.prenom,
        nom: apprenant.nom,
        telephone: apprenant.telephone,
        email: apprenant.email ?? '',
        langueInterface: apprenant.langueInterface,
      });
      this.siteFiche.set(apprenant.siteId);
      this.nomActuel.set(`${apprenant.prenom} ${apprenant.nom}`);
    } catch {
      this.introuvable.set(true);
    } finally {
      this.chargement.set(false);
    }
  }

  protected erreurChamp(nom: 'prenom' | 'nom' | 'telephone' | 'email'): string | null {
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
    }[nom];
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
        telephone: v.telephone,
        email: v.email.trim() || null,
        langueInterface: v.langueInterface,
      };

      const id = this.id();
      if (id) {
        await this.api.modifier(id, fiche);
        await this.router.navigate(['/apprenants', id], { queryParams: { modifie: 1 } });
        return;
      }

      const resultat = await this.api.enregistrer({ ...fiche, siteId: siteId! });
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
