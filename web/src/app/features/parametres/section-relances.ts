import { ChangeDetectionStrategy, Component, ElementRef, OnInit, computed, inject, signal, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { BellRing, CircleAlert } from 'lucide';
import { lireProbleme } from '../../core/api/problemes';
import { Notifications } from '../../core/notifications';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Confirmation } from '../../shared/ui/confirmation';
import { Icone } from '../../shared/ui/icone';
import { EtatParametres } from './etat-parametres';
import { PanneauSection } from './panneau-section';

export const LONGUEUR_MAX_RELANCE = 1000;

/** Les mots que le serveur remplace à chaque relance, avec l'exemple montré dans l'aperçu. */
const MOTS: { mot: string; libelle: string; exemple: string }[] = [
  { mot: '{prénom}', libelle: 'Prénom', exemple: 'Aïcha' },
  { mot: '{montant}', libelle: 'Montant', exemple: '35 000 FCFA' },
  { mot: '{motif}', libelle: 'Motif', exemple: 'solde du niveau' },
];

/** Paramètres › Relances : le texte proposé quand on relance un impayé par e-mail, avec son aperçu. */
@Component({
  selector: 'shwo-section-relances',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, Bouton, Champ, Icone, PanneauSection],
  template: `
    <shwo-panneau-section cle="relances" titre="Relances" [icone]="icones.section">
      <div class="relances">
        <form id="formulaire-relances" class="formulaire" [formGroup]="formulaire" (ngSubmit)="enregistrer()" novalidate>
          @if (erreur(); as message) {
            <p class="etat etat--erreur" role="alert">
              <shwo-icone [icone]="icones.alerte" taille="1.15em" />
              <span>{{ message }}</span>
            </p>
          }
          <div class="mots" role="group" aria-label="Insérer dans le message">
            <span class="mots__titre" aria-hidden="true">Insérer</span>
            @for (m of mots(); track m.mot) {
              <button type="button" class="mot" (click)="inserer(m.mot)">{{ m.libelle }}</button>
            }
          </div>
          <shwo-champ libelle="Message" pour="messageRelance" [aide]="texte().length + ' / ' + max + ' caractères'" [erreur]="erreurTexte()">
            <textarea #zone id="messageRelance" formControlName="message" rows="14" aria-describedby="messageRelance-message"></textarea>
          </shwo-champ>
        </form>

        <div>
          <p class="relances__legende">Aperçu</p>
          <div class="apercu">{{ apercu() }}</div>
        </div>
      </div>
      <button confirmation shwoBouton variante="secondaire" type="button" [desactive]="envoi()" (click)="retablir()">Texte de Shwo</button>
      <button confirmation shwoBouton type="submit" form="formulaire-relances" [chargement]="envoi()">Enregistrer</button>
    </shwo-panneau-section>
  `,
  styles: `
    :host { display: block; container-type: inline-size; }
    .relances { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: var(--e6); align-items: start; }
    @container (max-width: 56rem) { .relances { grid-template-columns: minmax(0, 1fr); } }
    .mots { display: flex; flex-wrap: wrap; align-items: center; gap: var(--e2); }
    .mots__titre { font-size: var(--taille-s); color: var(--texte-doux); }
    .mot {
      min-height: 2rem;
      padding: 0 var(--e3);
      border: 1px solid var(--trait);
      border-radius: var(--rayon-controle);
      background: var(--surface);
      font: inherit;
      font-size: var(--taille-s);
      font-weight: 500;
      color: var(--amethyste);
      cursor: pointer;
    }
    .mot:hover { background: var(--lavande); }
    .mot:focus-visible { outline: none; box-shadow: var(--focus); }
    @media (pointer: coarse) { .mot { min-height: 2.75rem; } }
    .relances__legende { margin-bottom: var(--e2); font-size: var(--taille-s); font-weight: 600; color: var(--encre); }
    .apercu {
      padding: var(--e5);
      border-radius: var(--rayon-panneau);
      background: var(--lavande);
      color: var(--encre);
      line-height: 1.6;
      white-space: pre-wrap;
      overflow-wrap: anywhere;
    }
  `,
})
export class SectionRelances implements OnInit {
  private readonly etat = inject(EtatParametres);
  private readonly notifications = inject(Notifications);
  private readonly confirmation = inject(Confirmation);
  private readonly zone = viewChild.required<ElementRef<HTMLTextAreaElement>>('zone');
  protected readonly icones = { section: BellRing, alerte: CircleAlert };
  protected readonly max = LONGUEUR_MAX_RELANCE;

  protected readonly mots = computed(() => [...MOTS, { mot: '{centre}', libelle: 'Centre', exemple: this.etat.centre()?.nom ?? '' }]);
  protected readonly formulaire = inject(FormBuilder).nonNullable.group({
    message: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(LONGUEUR_MAX_RELANCE)]],
  });
  protected readonly texte = toSignal(this.formulaire.controls.message.valueChanges, { initialValue: '' });
  protected readonly apercu = computed(() => this.mots().reduce((t, m) => t.replaceAll(m.mot, m.exemple), this.texte()));
  protected readonly erreurTexte = computed(() => {
    if (this.texte().length > this.max) return `Le message ne peut pas dépasser ${this.max} caractères.`;
    return this.texte().trim() ? null : 'Écrivez le message.';
  });
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);

  ngOnInit(): void {
    this.remplir();
  }

  /** Pose le mot là où se trouve le curseur, et y laisse le curseur pour continuer à écrire. */
  protected inserer(mot: string): void {
    const zone = this.zone().nativeElement;
    const debut = zone.selectionStart;
    const texte = zone.value;
    this.formulaire.controls.message.setValue(texte.slice(0, debut) + mot + texte.slice(zone.selectionEnd));
    zone.focus();
    zone.setSelectionRange(debut + mot.length, debut + mot.length);
  }

  protected async enregistrer(): Promise<void> {
    if (this.formulaire.valid) {
      await this.envoyer(this.formulaire.getRawValue().message.trim(), 'Message de relance enregistré.');
    }
  }

  protected async retablir(): Promise<void> {
    this.erreur.set(null);
    await this.confirmation.demander({
      operation: 'revenir au texte de Shwo',
      consequence: 'Votre message sera perdu.',
      bouton: 'Remplacer mon message',
      danger: true,
      faire: () => this.appliquer(null, 'Le texte de Shwo est rétabli.'),
    });
  }

  private async envoyer(message: string, succes: string): Promise<void> {
    this.erreur.set(null);
    this.envoi.set(true);
    try {
      await this.appliquer(message, succes);
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }

  private async appliquer(message: string | null, succes: string): Promise<void> {
    await this.etat.modifierMessageRelance(message);
    this.remplir();
    this.notifications.afficher(succes);
  }

  private remplir(): void {
    this.formulaire.setValue({ message: this.etat.centre()?.messageRelance ?? '' });
    this.formulaire.markAsPristine();
  }
}
