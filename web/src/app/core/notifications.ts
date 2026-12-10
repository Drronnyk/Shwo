import { Injectable, signal } from '@angular/core';

/** Le temps pendant lequel une notification reste affichée. La barre de durée du popup suit cette valeur. */
export const DUREE_NOTIFICATION_MS = 5_000;

export type TonNotification = 'succes' | 'attention' | 'erreur';

export interface Notification {
  id: number;
  message: string;
  ton: TonNotification;
}

interface Minuterie {
  delai: ReturnType<typeof setTimeout> | undefined;
  /** Le temps qui restait quand le décompte a été suspendu. */
  restant: number;
  fin: number;
}

/**
 * Les messages qui suivent une action (« Apprenant enregistré », « Fiche archivée »…), affichés en haut
 * à droite puis effacés au bout de DUREE_NOTIFICATION_MS (5 secondes).
 *
 * Ils vivent en mémoire et non dans l'adresse : une actualisation ne les fait pas revenir.
 * Le décompte s'arrête tant que la souris est sur le message, le temps de le lire.
 */
@Injectable({ providedIn: 'root' })
export class Notifications {
  private readonly messages = signal<Notification[]>([]);
  private readonly minuteries = new Map<number, Minuterie>();
  private dernierId = 0;

  /** Le plus récent en premier. */
  readonly liste = this.messages.asReadonly();

  afficher(message: string, ton: TonNotification = 'succes'): void {
    const id = ++this.dernierId;
    this.messages.update((liste) => [{ id, message, ton }, ...liste]);
    this.minuteries.set(id, { delai: undefined, restant: DUREE_NOTIFICATION_MS, fin: 0 });
    this.reprendre(id);
  }

  fermer(id: number): void {
    clearTimeout(this.minuteries.get(id)?.delai);
    this.minuteries.delete(id);
    this.messages.update((liste) => liste.filter((n) => n.id !== id));
  }

  suspendre(id: number): void {
    const minuterie = this.minuteries.get(id);
    if (minuterie?.delai !== undefined) {
      clearTimeout(minuterie.delai);
      minuterie.delai = undefined;
      minuterie.restant = Math.max(0, minuterie.fin - Date.now());
    }
  }

  reprendre(id: number): void {
    const minuterie = this.minuteries.get(id);
    if (minuterie && minuterie.delai === undefined) {
      minuterie.fin = Date.now() + minuterie.restant;
      minuterie.delai = setTimeout(() => this.fermer(id), minuterie.restant);
    }
  }
}
