import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { CircleAlert, Scale } from 'lucide';
import { lireProbleme } from '../../core/api/problemes';
import { Notifications } from '../../core/notifications';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Icone } from '../../shared/ui/icone';
import { EtatParametres } from './etat-parametres';
import { PanneauSection } from './panneau-section';

/**
 * Paramètres › Mentions légales : les numéros officiels du centre, imprimés en tête des reçus et, plus tard,
 * des attestations. Un champ vide ne s'imprime pas.
 */
@Component({
  selector: 'shwo-section-mentions-legales',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, Bouton, Champ, Icone, PanneauSection],
  template: `
    <shwo-panneau-section cle="mentions-legales" titre="Mentions légales" sousTitre="Imprimées en tête des reçus." [icone]="icones.section">
      <form id="formulaire-mentions-legales" class="formulaire" [formGroup]="formulaire" (ngSubmit)="enregistrer()" novalidate>
        @if (erreur(); as message) {
          <p class="etat etat--erreur" role="alert">
            <shwo-icone [icone]="icones.alerte" taille="1.15em" />
            <span>{{ message }}</span>
          </p>
        }
        <div class="formulaire__ligne">
          <shwo-champ libelle="Numéro d’agrément" pour="numeroAgrement" [erreur]="erreurChamp('numeroAgrement')">
            <input id="numeroAgrement" formControlName="numeroAgrement" autocomplete="off" spellcheck="false" aria-describedby="numeroAgrement-message" />
          </shwo-champ>
          <shwo-champ libelle="Numéro de contribuable" pour="numeroContribuable" [erreur]="erreurChamp('numeroContribuable')">
            <input id="numeroContribuable" formControlName="numeroContribuable" autocomplete="off" spellcheck="false" aria-describedby="numeroContribuable-message" />
          </shwo-champ>
        </div>
      </form>
      <button confirmation shwoBouton type="submit" form="formulaire-mentions-legales" [chargement]="envoi()">Enregistrer</button>
    </shwo-panneau-section>
  `,
})
export class SectionMentionsLegales implements OnInit {
  private readonly etat = inject(EtatParametres);
  private readonly notifications = inject(Notifications);
  protected readonly icones = { section: Scale, alerte: CircleAlert };

  protected readonly formulaire = inject(FormBuilder).nonNullable.group({
    numeroAgrement: ['', Validators.maxLength(50)],
    numeroContribuable: ['', Validators.maxLength(50)],
  });
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);

  ngOnInit(): void {
    this.remplir();
  }

  protected erreurChamp(nom: 'numeroAgrement' | 'numeroContribuable'): string | null {
    return this.formulaire.controls[nom].invalid ? 'Le numéro ne peut pas dépasser 50 caractères.' : null;
  }

  protected async enregistrer(): Promise<void> {
    this.erreur.set(null);
    if (this.formulaire.invalid) {
      return;
    }

    const v = this.formulaire.getRawValue();
    this.envoi.set(true);
    try {
      await this.etat.modifierMentionsLegales({
        numeroAgrement: v.numeroAgrement.trim() || null,
        numeroContribuable: v.numeroContribuable.trim() || null,
      });
      this.remplir();
      this.notifications.afficher('Mentions légales enregistrées.');
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }

  private remplir(): void {
    const centre = this.etat.centre();
    this.formulaire.setValue({
      numeroAgrement: centre?.numeroAgrement ?? '',
      numeroContribuable: centre?.numeroContribuable ?? '',
    });
    this.formulaire.markAsPristine();
  }
}
