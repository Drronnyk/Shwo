import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, effect, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { CircleAlert, ReceiptText } from 'lucide';
import { CentreApi } from '../../core/api/centre-api';
import { lireProbleme } from '../../core/api/problemes';
import { StyleRecu } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { EtatParametres } from './etat-parametres';
import { PanneauSection } from './panneau-section';

/** Les styles que le serveur sait dessiner. En ajouter un, c'est une ligne ici et une classe côté serveur. */
const STYLES: readonly { valeur: StyleRecu; nom: string; detail: string }[] = [
  { valeur: 'FactureA5', nom: 'Facture A5', detail: 'Détaillée, feuille A5' },
  { valeur: 'FactureA4', nom: 'Facture A4', detail: 'Détaillée, feuille A4' },
  { valeur: 'Classique', nom: 'Classique', detail: 'Sobre, feuille A5' },
  { valeur: 'Moderne', nom: 'Moderne', detail: 'En couleur, feuille A5' },
  { valeur: 'Compact', nom: 'Compact', detail: 'Court, économise le papier' },
];

/** On attend la fin de la frappe avant de redemander les aperçus au serveur. */
const PAUSE_SAISIE = 400;

/**
 * Paramètres › Reçus : le style des reçus et les mentions imprimées en bas. Les aperçus sont de vrais reçus
 * d'exemple, dessinés par le serveur comme le PDF ; ils suivent la saisie avant même l'enregistrement.
 */
@Component({
  selector: 'shwo-section-recus',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, Bouton, Champ, Chargement, Icone, PanneauSection],
  templateUrl: './section-recus.html',
  styleUrl: './section-recus.scss',
})
export class SectionRecus implements OnInit {
  private readonly etat = inject(EtatParametres);
  private readonly api = inject(CentreApi);
  private readonly notifications = inject(Notifications);
  protected readonly icones = { section: ReceiptText, alerte: CircleAlert };
  protected readonly styles = STYLES;
  protected readonly mentionsMax = 500;

  protected readonly formulaire = inject(FormBuilder).nonNullable.group({
    style: ['FactureA5' as StyleRecu],
    mentionsRecu: ['', [Validators.maxLength(this.mentionsMax)]],
  });
  private readonly saisie = toSignal(this.formulaire.valueChanges, { initialValue: this.formulaire.getRawValue() });

  protected readonly style = computed(() => this.saisie().style ?? 'FactureA5');
  private readonly mentions = computed(() => this.saisie().mentionsRecu?.trim() || null);
  protected readonly longueurMentions = computed(() => (this.saisie().mentionsRecu ?? '').length);

  /** L'adresse locale (blob:) de l'aperçu de chaque style. */
  protected readonly apercus = signal<Record<StyleRecu, string> | null>(null);
  protected readonly apercuEnEchec = signal(false);

  protected readonly tentee = signal(false);
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);

  constructor() {
    let premier = true;
    effect((nettoyer) => {
      const mentions = this.mentions();
      if ((mentions?.length ?? 0) > this.mentionsMax) return;
      let abandonne = false;
      const attente = setTimeout(() => void this.dessiner(mentions, () => abandonne), premier ? 0 : PAUSE_SAISIE);
      premier = false;
      nettoyer(() => {
        abandonne = true;
        clearTimeout(attente);
      });
    });
    inject(DestroyRef).onDestroy(() => this.remplacerApercus(null));
  }

  ngOnInit(): void {
    this.remplir();
  }

  protected erreurMentions(): string | null {
    const champ = this.formulaire.controls.mentionsRecu;
    return (this.tentee() || champ.touched) && champ.invalid
      ? `Les mentions ne peuvent pas dépasser ${this.mentionsMax} caractères.`
      : null;
  }

  protected async enregistrer(): Promise<void> {
    this.tentee.set(true);
    this.erreur.set(null);
    if (this.formulaire.invalid) {
      return;
    }

    const { style, mentionsRecu } = this.formulaire.getRawValue();
    this.envoi.set(true);
    try {
      await this.etat.modifier({ mentionsRecu: mentionsRecu.trim() || null });
      if (style !== this.etat.centre()?.styleRecu) {
        await this.etat.choisirStyleRecu(style);
      }
      this.remplir();
      this.tentee.set(false);
      this.notifications.afficher('Reçus enregistrés.');
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }

  private remplir(): void {
    const centre = this.etat.centre();
    this.formulaire.setValue({ style: centre?.styleRecu ?? 'FactureA5', mentionsRecu: centre?.mentionsRecu ?? '' });
  }

  private async dessiner(mentions: string | null, abandonne: () => boolean): Promise<void> {
    try {
      const images = await Promise.all(STYLES.map((s) => this.api.apercuRecu(s.valeur, mentions)));
      if (!abandonne()) {
        const adresses = STYLES.map((s, i) => [s.valeur, URL.createObjectURL(images[i])]);
        this.remplacerApercus(Object.fromEntries(adresses) as Record<StyleRecu, string>);
        this.apercuEnEchec.set(false);
      }
    } catch {
      if (!abandonne()) this.apercuEnEchec.set(true);
    }
  }

  private remplacerApercus(nouveaux: Record<StyleRecu, string> | null): void {
    Object.values(this.apercus() ?? {}).forEach((url) => URL.revokeObjectURL(url));
    this.apercus.set(nouveaux);
  }
}
