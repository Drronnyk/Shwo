import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ArrowLeft, CircleAlert } from 'lucide';
import { ApprenantsApi } from '../../core/api/apprenants-api';
import { lireProbleme } from '../../core/api/problemes';
import { LangueInterface } from '../../core/modeles';
import { Referentiel } from '../../core/referentiel';
import { SiteCourant } from '../../core/site-courant';
import { Bouton } from '../../shared/ui/bouton';
import { INDICATIF_PAR_DEFAUT, decouperTelephone, numeroValide } from '../../shared/format/indicatifs';
import { Notifications } from '../../core/notifications';
import { Champ } from '../../shared/ui/champ';
import { Icone } from '../../shared/ui/icone';
import { SelecteurIndicatif } from '../../shared/ui/selecteur-indicatif';

/** Le numéro tapé, vérifié selon l'indicatif choisi : même règle que le serveur, qui fait la vérification finale. */
function telephoneValide(groupe: AbstractControl): ValidationErrors | null {
  const { indicatif, telephone } = groupe.value as { indicatif: string; telephone: string };
  return !telephone || numeroValide(indicatif, telephone) ? null : { telephone: true };
}

/**
 * La fiche d'un apprenant, en saisie :
 * - /apprenants/nouveau : on l'enregistre dans le site affiché en haut de la page ;
 * - dans le panneau de la fiche (integre) : on la corrige sur place. Le site ne change pas ici.
 */
@Component({
  selector: 'shwo-formulaire-apprenant',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, RouterLink, Bouton, Champ, Icone, SelecteurIndicatif],
  templateUrl: './formulaire-apprenant.html',
  styleUrl: './formulaire-apprenant.scss',
})
export class FormulaireApprenant implements OnInit {
  /** L'apprenant à corriger. Absent : c'est un nouvel apprenant. */
  readonly id = input<string>();
  /** Dans le panneau de la fiche : ni titre de page, ni navigation, on prévient la fiche à la place. */
  readonly integre = input(false);
  /** En mode intégré : true après l'enregistrement, false si l'on annule. */
  readonly termine = output<boolean>();

  private readonly api = inject(ApprenantsApi);
  private readonly router = inject(Router);
  private readonly notifications = inject(Notifications);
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
    },
    { validators: telephoneValide },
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
      const { indicatif, national } = decouperTelephone(apprenant.telephone);
      this.formulaire.setValue({
        prenom: apprenant.prenom,
        nom: apprenant.nom,
        indicatif,
        telephone: national,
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
        telephone: `+${v.indicatif}${v.telephone.replace(/\D/g, '')}`,
        email: v.email.trim() || null,
        langueInterface: v.langueInterface,
      };

      const id = this.id();
      if (id) {
        await this.api.modifier(id, fiche);
        this.notifications.afficher(`Fiche de ${fiche.prenom} ${fiche.nom} mise à jour.`);
        if (this.integre()) {
          this.termine.emit(true);
        } else {
          await this.router.navigate(['/apprenants', id]);
        }
        return;
      }

      const resultat = await this.api.enregistrer({ ...fiche, siteId: siteId! });
      this.notifications.afficher(
        `Fiche de ${fiche.prenom} ${fiche.nom} enregistrée. Vous pouvez maintenant l’inscrire à un cours.`,
      );
      if (resultat.telephoneDejaConnu) {
        this.notifications.afficher(
          'Un autre apprenant a déjà ce numéro. C’est normal pour des frères et sœurs ou un parent ; sinon, vérifiez le numéro.',
          'attention',
        );
      }
      await this.router.navigate(['/apprenants', resultat.apprenantId]);
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }
}
