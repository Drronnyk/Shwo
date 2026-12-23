import { Injectable, signal } from '@angular/core';

export type TypeFiche = 'apprenant' | 'membre';

export interface DemandeFiche {
  type: TypeFiche;
  /** Null : un nouvel apprenant, un nouveau membre. Le panneau s'ouvre sur un formulaire vide. */
  id: string | null;
  /** Ouvre directement l'onglet Informations en modification (le « Modifier » du menu ⋮). */
  edition: boolean;
}

/**
 * La fiche ouverte en panneau par-dessus la page : un apprenant, un membre du personnel…
 * Elle n'a pas d'adresse à elle : la page derrière garde la sienne, et la fiche se ferme
 * par la croix, Échap ou un clic à côté.
 */
@Injectable({ providedIn: 'root' })
export class FicheOuverte {
  readonly demande = signal<DemandeFiche | null>(null);

  /**
   * Augmente à chaque modification faite depuis une fiche : les listes l'écoutent pour se recharger,
   * et la ligne modifiée est à jour dès qu'on referme le panneau.
   */
  readonly version = signal(0);

  ouvrir(type: TypeFiche, id: string, { edition = false } = {}): void {
    this.demande.set({ type, id, edition });
  }

  creer(type: TypeFiche): void {
    this.demande.set({ type, id: null, edition: false });
  }

  fermer(): void {
    this.demande.set(null);
  }

  signalerChangement(): void {
    this.version.update((v) => v + 1);
  }
}
