import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CircleAlert, GraduationCap } from 'lucide';
import { lireProbleme } from '../../core/api/problemes';
import { Notifications } from '../../core/notifications';
import { Referentiel } from '../../core/referentiel';
import { PiedPanneau } from '../../shared/ui/actions-panneau';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { AlerteSaisie, SaisieEnCours } from '../../shared/ui/saisie-en-cours';
import { OngletNiveaux } from '../langues/onglet-niveaux';
import { OngletTarifs } from '../langues/onglet-tarifs';
import { PanneauSection } from './panneau-section';

/**
 * Paramètres › Langues et niveaux : pour chaque langue, les niveaux A1 à C2 proposés, leur durée, leur contenu et leur prix.
 * Les mêmes blocs que la fiche d'une langue, rassemblés : une seule règle de saisie, à deux endroits.
 */
@Component({
  selector: 'shwo-section-niveaux',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AlerteSaisie, Chargement, Icone, NgTemplateOutlet, OngletNiveaux, OngletTarifs, PanneauSection, RouterLink],
  providers: [PiedPanneau, SaisieEnCours],
  template: `
    <shwo-panneau-section cle="niveaux" titre="Langues et niveaux" sousTitre="Les niveaux proposés, leur durée et leur prix." [icone]="icones.section">
      @if (erreur(); as message) {
        <p class="etat etat--erreur" role="alert">
          <shwo-icone [icone]="icones.alerte" taille="1.15em" />
          <span>{{ message }}</span>
        </p>
      }

      @if (langue(); as l) {
        @if (referentiel.langues().length > 1) {
          <div class="bascule-vue langues" role="group" aria-label="Langue">
            @for (autre of referentiel.langues(); track autre.id) {
              <button type="button" [attr.aria-pressed]="autre.id === l.id" (click)="choisir(autre.id)">{{ autre.nom }}</button>
            }
          </div>
        } @else {
          <h3 class="langues">{{ l.nom }}</h3>
        }

        <shwo-onglet-niveaux [langue]="l" [peutModifier]="true" (change)="niveauxChanges(l.nom)" />
        <div class="confirmer"><ng-container [ngTemplateOutlet]="pied.actions()" /></div>

        <div class="prix">
          <shwo-onglet-tarifs [langue]="l" [sites]="referentiel.sites()" [tarifs]="referentiel.tarifs()" [peutModifier]="true" (change)="relire()" />
        </div>
      } @else if (referentiel.enChargement()) {
        <shwo-chargement libelle="Chargement des niveaux…" />
      } @else if (!erreur()) {
        <p class="etat">Aucune langue. <a routerLink="/langues">Ajouter une langue</a></p>
      }
    </shwo-panneau-section>
    <shwo-alerte-saisie />
  `,
  styles: `
    .langues { flex-wrap: wrap; margin-bottom: var(--e4); }
    .confirmer { display: flex; justify-content: flex-end; margin-top: var(--e4); }
    .prix { margin-top: var(--e5); padding-top: var(--e5); border-top: 1px solid var(--trait); }
  `,
})
export class SectionNiveaux {
  private readonly notifications = inject(Notifications);
  private readonly saisie = inject(SaisieEnCours);
  protected readonly pied = inject(PiedPanneau);
  protected readonly referentiel = inject(Referentiel);
  protected readonly icones = { section: GraduationCap, alerte: CircleAlert };

  private readonly choisie = signal<string | null>(null);
  /** La langue choisie ; au départ, la première. */
  protected readonly langue = computed(
    () => this.referentiel.langues().find((l) => l.id === this.choisie()) ?? this.referentiel.langues()[0],
  );
  protected readonly erreur = signal<string | null>(null);

  constructor() {
    void this.essayer(() => this.referentiel.charger());
  }

  /** Une saisie non enregistrée : on demande avant de passer à une autre langue. */
  protected choisir(id: string): void {
    if (id !== this.langue()?.id) {
      this.saisie.quitter(() => this.choisie.set(id));
    }
  }

  protected niveauxChanges(nom: string): Promise<void> {
    this.notifications.afficher(`Niveaux enregistrés : ${nom}.`);
    return this.relire();
  }

  protected relire(): Promise<void> {
    return this.essayer(() => this.referentiel.recharger());
  }

  private async essayer(lecture: () => Promise<void>): Promise<void> {
    this.erreur.set(null);
    try {
      await lecture();
    } catch (e) {
      this.erreur.set(lireProbleme(e).title);
    }
  }
}
