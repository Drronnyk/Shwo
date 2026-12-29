import { Injectable, computed, inject, signal } from '@angular/core';
import { DonneesReferentiel, ReferentielApi } from './api/referentiel-api';
import { Langue, UtilisateurConnecte } from './modeles';
import { Session } from './session';

const VIDE: DonneesReferentiel = { sites: [], langues: [], tarifs: [] };

/** Une lecture, et la connexion pour laquelle elle a été faite. Données null : la réponse n'est pas encore là. */
interface Lecture {
  pour: UtilisateurConnecte | null;
  donnees: DonneesReferentiel | null;
}

/**
 * Sites, langues et tarifs, chargés une seule fois par connexion puis gardés en mémoire.
 * Les écrans s'en servent pour afficher « Anglais » ou « Akwa » à la place d'un identifiant.
 *
 * Ce service vit aussi longtemps que l'onglet : il survit à la déconnexion. Chaque lecture retient donc pour
 * qui elle a été faite, et n'est jamais montrée au compte suivant, qui peut être d'un autre centre.
 */
@Injectable({ providedIn: 'root' })
export class Referentiel {
  private readonly api = inject(ReferentielApi);
  private readonly session = inject(Session);
  private readonly lecture = signal<Lecture | null>(null);
  private chargement: { pour: UtilisateurConnecte | null; fin: Promise<void> } | null = null;

  /** La lecture faite pour la personne connectée maintenant, sinon null. */
  private readonly actuelle = computed(() => {
    const lecture = this.lecture();
    return lecture?.pour === this.session.utilisateur() ? lecture : null;
  });
  private readonly donnees = computed(() => this.actuelle()?.donnees ?? VIDE);

  readonly sites = computed(() => this.donnees().sites);
  readonly langues = computed(() => this.donnees().langues);
  readonly tarifs = computed(() => this.donnees().tarifs);

  /** Vrai pendant la première lecture : une liste vide ne veut alors pas dire « aucun site ». */
  readonly enChargement = computed(() => this.actuelle()?.donnees === null);

  /** Vrai seulement quand on le sait : la liste est lue, et le centre n'a encore aucun site. */
  readonly sansSite = computed(() => !!this.actuelle()?.donnees && this.sites().length === 0);

  /** Sans effet si c'est déjà fait pour cette connexion. En cas d'échec, le prochain appel réessaie. */
  charger(): Promise<void> {
    const pour = this.session.utilisateur();
    if (this.chargement?.pour !== pour) {
      this.lecture.set({ pour, donnees: null });
      const chargement = {
        pour,
        fin: this.lire(pour).catch((erreur: unknown) => {
          if (this.chargement === chargement) {
            this.chargement = null;
            this.lecture.set(null);
          }
          throw erreur;
        }),
      };
      this.chargement = chargement;
    }
    return this.chargement!.fin;
  }

  /** Relit tout depuis l'API, après une modification du référentiel (langue, niveaux, prix…). */
  async recharger(): Promise<void> {
    const pour = this.session.utilisateur();
    await this.lire(pour);
    if (this.session.utilisateur() === pour) {
      this.chargement = { pour, fin: Promise.resolve() };
    }
  }

  /** La réponse d'un compte qui s'est déconnecté entre-temps est jetée. */
  private async lire(pour: UtilisateurConnecte | null): Promise<void> {
    const donnees = await this.api.charger();
    if (this.session.utilisateur() === pour) {
      this.lecture.set({ pour, donnees });
    }
  }

  langue(id: string): Langue | undefined {
    return this.langues().find((l) => l.id === id);
  }

  nomLangue(id: string): string {
    return this.langues().find((l) => l.id === id)?.nom ?? 'Langue inconnue';
  }

  /** « Allemand B1 », ou le nom de l'examen pour une préparation : « Goethe-Zertifikat B1 ». */
  nomFormation(formation: { langueId: string | null; niveau: string | null; examen?: string | null }): string {
    if (!formation.langueId) return '';
    return formation.examen ?? `${this.nomLangue(formation.langueId)} ${formation.niveau}`;
  }

  nomSite(id: string): string {
    return this.sites().find((s) => s.id === id)?.nom ?? 'Site inconnu';
  }
}
