import { Facture } from '../../core/modeles';
import { TonPastille } from '../ui/pastille';
import { aujourdhuiIso } from './dates';

/** L'état d'une facture en un mot. Le jour de l'échéance, elle est déjà en retard : le centre est bloqué. */
export function etatFacture({ statut, echeance }: Pick<Facture, 'statut' | 'echeance'>): { libelle: string; ton: TonPastille } {
  switch (statut) {
    case 'Reglee':
      return { libelle: 'Réglée', ton: 'actif' };
    case 'Annulee':
      return { libelle: 'Annulée', ton: 'neutre' };
    case 'APayer':
      return echeance <= aujourdhuiIso() ? { libelle: 'En retard', ton: 'alerte' } : { libelle: 'À payer', ton: 'attente' };
  }
}
