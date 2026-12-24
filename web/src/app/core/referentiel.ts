import { Injectable, computed, inject, signal } from '@angular/core';
import { DonneesReferentiel, ReferentielApi } from './api/referentiel-api';
import { Langue } from './modeles';

/**
 * Sites, langues et tarifs, chargés une seule fois par session puis gardés en mémoire.
 * Les écrans s'en servent pour afficher « Anglais » ou « Akwa » à la place d'un identifiant.
 */
@Injectable({ providedIn: 'root' })
export class Referentiel {
  private readonly api = inject(ReferentielApi);
  private readonly donnees = signal<DonneesReferentiel>({ sites: [], langues: [], tarifs: [] });
  private chargement: Promise<void> | null = null;
  private readonly attente = signal(false);

  readonly sites = computed(() => this.donnees().sites);
  readonly langues = computed(() => this.donnees().langues);
  readonly tarifs = computed(() => this.donnees().tarifs);

  /** Vrai pendant la première lecture : une liste vide ne veut alors pas dire « aucun site ». */
  readonly enChargement = this.attente.asReadonly();

  /** Sans effet si c'est déjà fait. En cas d'échec, le prochain appel réessaie. */
  charger(): Promise<void> {
    if (!this.chargement) {
      this.attente.set(true);
      this.chargement = this.api.charger().then(
        (donnees) => {
          this.donnees.set(donnees);
          this.attente.set(false);
        },
        (erreur: unknown) => {
          this.chargement = null;
          this.attente.set(false);
          throw erreur;
        },
      );
    }
    return this.chargement;
  }

  /** Relit tout depuis l'API, après une modification du référentiel (langue, niveaux, prix…). */
  async recharger(): Promise<void> {
    this.donnees.set(await this.api.charger());
    this.chargement = Promise.resolve();
  }

  langue(id: string): Langue | undefined {
    return this.langues().find((l) => l.id === id);
  }

  nomLangue(id: string): string {
    return this.langues().find((l) => l.id === id)?.nom ?? 'Langue inconnue';
  }

  /** « Allemand B1 », ou le nom de l'examen pour une préparation : « Goethe-Zertifikat B1 ». */
  nomFormation(formation: { langueId: string; niveau: string; examen?: string | null }): string {
    return formation.examen ?? `${this.nomLangue(formation.langueId)} ${formation.niveau}`;
  }

  nomSite(id: string): string {
    return this.sites().find((s) => s.id === id)?.nom ?? 'Site inconnu';
  }
}
