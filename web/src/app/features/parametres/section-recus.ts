import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { CircleAlert, ReceiptText } from 'lucide';
import { lireProbleme } from '../../core/api/problemes';
import { LogoCentre } from '../../core/logo-centre';
import { Notifications } from '../../core/notifications';
import { libelleMentionsLegales } from '../../shared/format/libelles';
import { TelephonePipe } from '../../shared/format/pipes';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Icone } from '../../shared/ui/icone';
import { Logo } from '../../shared/ui/logo';
import { EtatParametres } from './etat-parametres';
import { PanneauSection } from './panneau-section';

/**
 * Paramètres › Reçus : les mentions imprimées en bas de chaque reçu, avec l'aperçu d'un reçu
 * qui suit la saisie avant même l'enregistrement. L'en-tête de l'aperçu reprend l'identité et le logo enregistrés.
 */
@Component({
  selector: 'shwo-section-recus',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, Bouton, Champ, Icone, Logo, PanneauSection, TelephonePipe],
  templateUrl: './section-recus.html',
  styleUrl: './section-recus.scss',
})
export class SectionRecus implements OnInit {
  private readonly etat = inject(EtatParametres);
  private readonly notifications = inject(Notifications);
  protected readonly logo = inject(LogoCentre);
  protected readonly icones = { section: ReceiptText, alerte: CircleAlert };
  protected readonly mentionsMax = 500;
  protected readonly mentionsLegales = libelleMentionsLegales;

  protected readonly formulaire = inject(FormBuilder).nonNullable.group({
    mentionsRecu: ['', [Validators.maxLength(this.mentionsMax)]],
  });
  private readonly saisie = toSignal(this.formulaire.valueChanges, { initialValue: this.formulaire.getRawValue() });

  protected readonly centre = this.etat.centre;
  protected readonly mentions = computed(() => this.saisie().mentionsRecu?.trim() || null);
  protected readonly longueurMentions = computed(() => (this.saisie().mentionsRecu ?? '').length);

  protected readonly tentee = signal(false);
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);

  ngOnInit(): void {
    this.formulaire.setValue({ mentionsRecu: this.centre()?.mentionsRecu ?? '' });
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

    this.envoi.set(true);
    try {
      const centre = await this.etat.modifier({ mentionsRecu: this.formulaire.getRawValue().mentionsRecu.trim() || null });
      this.formulaire.setValue({ mentionsRecu: centre.mentionsRecu ?? '' });
      this.tentee.set(false);
      this.notifications.afficher('Mentions des reçus enregistrées.');
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }
}
