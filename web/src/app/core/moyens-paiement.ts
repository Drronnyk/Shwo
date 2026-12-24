import { Injectable, inject, signal } from '@angular/core';
import { CentreApi } from './api/centre-api';
import { ModePaiement } from './modeles';

/** Tous les moyens que Shwo connaît, dans l'ordre où ils s'affichent. */
export const TOUS_LES_MODES: readonly ModePaiement[] = ['Especes', 'OrangeMoney', 'MtnMobileMoney', 'VirementBancaire'];

/** La même limite que le serveur. */
export const LONGUEUR_MAX_REFERENCE = 50;

export const demandeReference = (mode: ModePaiement): boolean => mode !== 'Especes';

export const exempleReference = (mode: ModePaiement): string => (mode === 'VirementBancaire' ? 'Ex. VIR-2027-00123' : 'Ex. MP250108.1234.A56789');

/** Ce qui manque à la référence saisie, ou null si elle convient (les espèces n'en ont pas). */
export function erreurDeReference(mode: ModePaiement, reference: string): string | null {
  if (!demandeReference(mode)) return null;
  const saisie = reference.trim();
  if (!saisie) {
    return mode === 'VirementBancaire'
      ? 'Saisissez la référence du virement : elle permet de le retrouver sur le relevé.'
      : 'Recopiez la référence du SMS de confirmation : elle permet de retrouver la transaction.';
  }
  return saisie.length > LONGUEUR_MAX_REFERENCE ? `La référence ne peut pas dépasser ${LONGUEUR_MAX_REFERENCE} caractères.` : null;
}

/**
 * Les moyens de paiement activés par le centre (Paramètres › Paiements). Chaque formulaire d'encaissement
 * les relit en s'ouvrant : un réglage changé par le directeur arrive au guichet sans recharger la page.
 */
@Injectable({ providedIn: 'root' })
export class MoyensPaiement {
  private readonly api = inject(CentreApi);

  readonly acceptes = signal<readonly ModePaiement[]>(TOUS_LES_MODES);

  async actualiser(): Promise<void> {
    try {
      this.acceptes.set((await this.api.obtenir()).modesPaiement);
    } catch {
      // Illisibles, on garde les derniers connus : le serveur refuse de toute façon un moyen désactivé.
    }
  }
}
