import { ChangeDetectionStrategy, Component, OnInit, inject, input, output, signal } from '@angular/core';
import { FormBuilder, FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { CircleAlert } from 'lucide';
import { ForfaitsApi } from '../../core/api/forfaits-api';
import { lireProbleme } from '../../core/api/problemes';
import { Forfait, LimitesForfait, SaisieForfait } from '../../core/modeles';
import { ActionsPanneau } from '../../shared/ui/actions-panneau';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Icone } from '../../shared/ui/icone';
import { SuiviSaisie } from '../../shared/ui/saisie-en-cours';

interface CritereForfait {
  cle: keyof LimitesForfait;
  libelle: string;
  minimum: 0 | 1;
  aide?: string;
}

/** Les critères d'un forfait. En ajouter un ici ajoute sa ligne au formulaire. */
const CRITERES: CritereForfait[] = [
  { cle: 'etudiants', libelle: 'Étudiants', minimum: 1 },
  { cle: 'comptes', libelle: 'Comptes utilisateurs', minimum: 1 },
  { cle: 'emplacements', libelle: 'Emplacements', minimum: 1 },
  { cle: 'emailsParMois', libelle: 'E-mails par mois', minimum: 0, aide: '0 : non compris, la ligne ne s’affiche pas.' },
  { cle: 'smsParMois', libelle: 'SMS par mois', minimum: 0, aide: 'Shwo n’en envoie pas encore. 0 : non compris, la ligne ne s’affiche pas.' },
];

type Limite = FormGroup<{ nombre: FormControl<number | null>; illimite: FormControl<boolean> }>;

/** Au-delà, c'est sûrement un zéro de trop : la même règle que le serveur. */
const PRIX_MAX = 100_000_000;
const ENTIER = Validators.pattern(/^\d+$/);

/** Créer ou modifier un forfait, dans un panneau. Renvoie la liste à jour. */
@Component({
  selector: 'shwo-formulaire-forfait',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ActionsPanneau, Bouton, Champ, Icone, ReactiveFormsModule, SuiviSaisie],
  template: `
    <ng-template shwoActionsPanneau>
      <button shwoBouton variante="secondaire" type="button" (click)="annuler.emit()">Annuler</button>
      <button shwoBouton type="submit" form="formulaire-forfait" [chargement]="envoi()">Enregistrer</button>
    </ng-template>

    <form id="formulaire-forfait" class="formulaire" [formGroup]="formulaire" [shwoSaisie]="formulaire" (ngSubmit)="enregistrer()" novalidate>
      @if (erreur(); as message) {
        <p class="etat etat--erreur" role="alert"><shwo-icone [icone]="alerte" taille="1.15em" /><span>{{ message }}</span></p>
      }

      <section class="rubrique">
        <h3 class="rubrique__titre">Présentation</h3>
        <shwo-champ libelle="Nom" pour="forfait-nom" [obligatoire]="true" [erreur]="manque('nom', 'Donnez un nom au forfait.')">
          <input id="forfait-nom" formControlName="nom" maxlength="40" autocomplete="off" aria-required="true" aria-describedby="forfait-nom-message" />
        </shwo-champ>
        <shwo-champ libelle="Pour qui ?" pour="forfait-pour-qui" [obligatoire]="true" [erreur]="manque('pourQui', 'Dites en une phrase à quel centre il s’adresse.')">
          <input id="forfait-pour-qui" formControlName="pourQui" maxlength="120" autocomplete="off" placeholder="Ex. Pour un centre qui démarre" aria-required="true" aria-describedby="forfait-pour-qui-message" />
        </shwo-champ>
        <shwo-champ libelle="Support" pour="forfait-support" [obligatoire]="true" [erreur]="manque('support', 'Indiquez le support proposé.')">
          <input id="forfait-support" formControlName="support" maxlength="80" autocomplete="off" placeholder="Ex. Support par e-mail" aria-required="true" aria-describedby="forfait-support-message" />
        </shwo-champ>
      </section>

      <section class="rubrique">
        <h3 class="rubrique__titre">Prix en FCFA</h3>
        <div class="formulaire__ligne">
          <shwo-champ libelle="Prix par mois" pour="forfait-prix" aide="Vide : « Prix sur demande »." [erreur]="erreurPrix('prixMensuelFcfa')">
            <input id="forfait-prix" type="number" inputmode="numeric" min="0" step="1" formControlName="prixMensuelFcfa" aria-describedby="forfait-prix-message" />
          </shwo-champ>
          <shwo-champ libelle="Import des données, payé une fois" pour="forfait-import" aide="0 : offert. Vide : la ligne ne s’affiche pas." [erreur]="erreurPrix('prixImportFcfa')">
            <input id="forfait-import" type="number" inputmode="numeric" min="0" step="1" formControlName="prixImportFcfa" aria-describedby="forfait-import-message" />
          </shwo-champ>
        </div>
      </section>

      <section class="rubrique" formGroupName="limites">
        <h3 class="rubrique__titre">Limites</h3>
        @for (c of criteres; track c.cle) {
          <div class="limite" [formGroupName]="c.cle">
            <shwo-champ [libelle]="c.libelle" [pour]="'limite-' + c.cle" [aide]="c.aide" [erreur]="erreurLimite(c)">
              <input [id]="'limite-' + c.cle" type="number" inputmode="numeric" [min]="c.minimum" step="1" formControlName="nombre" [attr.aria-describedby]="'limite-' + c.cle + '-message'" />
            </shwo-champ>
            <label class="option">
              <input type="checkbox" formControlName="illimite" [attr.aria-label]="c.libelle + ' : illimité'" (change)="basculer(c.cle)" />
              Illimité
            </label>
          </div>
        }
      </section>

      <section class="rubrique">
        <h3 class="rubrique__titre">Affichage</h3>
        <div class="formulaire__options">
          <label class="option"><input id="forfait-publie" type="checkbox" formControlName="publie" /> Visible sur la page d’accueil</label>
          <label class="option"><input id="forfait-avant" type="checkbox" formControlName="misEnAvant" /> Mis en avant</label>
        </div>
        <p class="formulaire__aide">Un seul forfait est mis en avant : celui-ci prendrait la place de l’actuel.</p>
      </section>
    </form>
  `,
  styles: `
    .limite { display: grid; grid-template-columns: minmax(0, 1fr) auto; gap: var(--e3); align-items: start; }
    /* Aligne la case sur le champ, sous la hauteur de son libellé. */
    .limite .option { margin-top: calc(var(--taille-s) * 1.5 + var(--e1)); }
  `,
})
export class FormulaireForfait implements OnInit {
  /** Null : un nouveau forfait. */
  readonly forfait = input<Forfait | null>(null);
  readonly enregistre = output<Forfait[]>();
  readonly annuler = output<void>();

  private readonly api = inject(ForfaitsApi);
  private readonly fb = inject(FormBuilder);
  protected readonly alerte = CircleAlert;
  protected readonly criteres = CRITERES;
  protected readonly envoi = signal(false);
  protected readonly tentee = signal(false);
  protected readonly erreur = signal<string | null>(null);

  protected readonly formulaire = this.fb.group({
    nom: this.fb.nonNullable.control('', Validators.required),
    pourQui: this.fb.nonNullable.control('', Validators.required),
    support: this.fb.nonNullable.control('', Validators.required),
    prixMensuelFcfa: this.fb.control<number | null>(null, [ENTIER, Validators.max(PRIX_MAX)]),
    prixImportFcfa: this.fb.control<number | null>(null, [ENTIER, Validators.max(PRIX_MAX)]),
    limites: this.fb.group(
      Object.fromEntries(
        CRITERES.map((c) => [
          c.cle,
          this.fb.group({
            nombre: this.fb.control<number | null>(null, [Validators.required, ENTIER, Validators.min(c.minimum)]),
            illimite: this.fb.nonNullable.control(false),
          }),
        ]),
      ) as Record<keyof LimitesForfait, Limite>,
    ),
    misEnAvant: this.fb.nonNullable.control(false),
    publie: this.fb.nonNullable.control(false),
  });

  ngOnInit(): void {
    const f = this.forfait();
    if (!f) {
      return;
    }
    this.formulaire.patchValue({ ...f, limites: {} });
    for (const { cle } of CRITERES) {
      this.limite(cle).setValue({ nombre: f.limites[cle], illimite: f.limites[cle] === null });
      this.basculer(cle);
    }
  }

  /** Illimité : le nombre est grisé, et n'est plus vérifié. */
  protected basculer(cle: keyof LimitesForfait): void {
    const { nombre, illimite } = this.limite(cle).controls;
    if (illimite.value) {
      nombre.reset();
      nombre.disable();
    } else {
      nombre.enable();
    }
  }

  protected manque(nom: 'nom' | 'pourQui' | 'support', message: string): string | null {
    const champ = this.formulaire.controls[nom];
    return (this.tentee() || champ.touched) && !champ.value.trim() ? message : null;
  }

  protected erreurPrix(nom: 'prixMensuelFcfa' | 'prixImportFcfa'): string | null {
    const champ = this.formulaire.controls[nom];
    if (champ.valid || !(this.tentee() || champ.touched)) {
      return null;
    }
    return champ.hasError('max') ? 'Ce prix est trop élevé : vérifiez le nombre de zéros.' : 'Saisissez un nombre entier, sans centimes.';
  }

  protected erreurLimite({ cle, minimum }: CritereForfait): string | null {
    const { nombre } = this.limite(cle).controls;
    return nombre.invalid && (this.tentee() || nombre.touched)
      ? `Saisissez un nombre entier d’au moins ${minimum}, ou cochez « Illimité ».`
      : null;
  }

  protected async enregistrer(): Promise<void> {
    this.tentee.set(true);
    this.erreur.set(null);
    const v = this.formulaire.getRawValue();
    if (this.formulaire.invalid || !v.nom.trim() || !v.pourQui.trim() || !v.support.trim()) {
      return;
    }

    const limites = Object.fromEntries(CRITERES.map(({ cle }) => [cle, v.limites[cle].nombre])) as unknown as LimitesForfait;
    const saisie: SaisieForfait = { ...v, nom: v.nom.trim(), pourQui: v.pourQui.trim(), support: v.support.trim(), limites };
    const id = this.forfait()?.id;
    this.envoi.set(true);
    try {
      this.enregistre.emit(await (id ? this.api.modifier(id, saisie) : this.api.creer(saisie)));
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }

  private limite(cle: keyof LimitesForfait): Limite {
    return this.formulaire.controls.limites.controls[cle];
  }
}
