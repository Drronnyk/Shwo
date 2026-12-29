import { ModePaiement } from '../../core/modeles';
import { formaterFcfa } from '../../shared/format/fcfa';
import { libelleMode } from '../../shared/format/libelles';
import { DemandeConfirmation } from '../../shared/ui/confirmation';

/** La question posée avant d'annuler un paiement, depuis le dossier comme depuis son reçu. */
export const demandeAnnulationPaiement = (
  paiement: { numeroRecu: string; montant: number; mode: ModePaiement },
  faire: (motif: string) => Promise<unknown>,
): DemandeConfirmation => ({
  operation: `annuler le paiement ${paiement.numeroRecu}`,
  consequence: `${formaterFcfa(paiement.montant)} FCFA, ${libelleMode(paiement.mode)}. Un paiement annulé ne se rétablit pas.`,
  bouton: 'Annuler le paiement',
  danger: true,
  saisie: {
    libelle: 'Motif',
    type: 'text',
    exemple: 'Ex. montant mal saisi, transaction refusée',
    obligatoire: 'Indiquez le motif : il reste dans l’historique du paiement.',
  },
  faire,
});
