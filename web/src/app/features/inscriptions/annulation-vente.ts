import { formaterFcfa } from '../../shared/format/fcfa';
import { DemandeConfirmation } from '../../shared/ui/confirmation';

/** La question posée avant d'annuler une vente, dans un dossier comme sur le reçu d'une vente au comptoir. */
export const demandeAnnulationVente = (
  vente: { numeroRecu: string; titre: string; montant: number; quantite: number },
  faire: (motif: string) => Promise<unknown>,
): DemandeConfirmation => ({
  operation: `annuler la vente ${vente.numeroRecu}`,
  consequence: `${vente.titre}, ${formaterFcfa(vente.montant)} FCFA. ${vente.quantite > 1 ? 'Les exemplaires reviennent' : 'L’exemplaire revient'} en stock.`,
  bouton: 'Annuler la vente',
  danger: true,
  saisie: {
    libelle: 'Motif',
    type: 'text',
    exemple: 'Ex. manuel rendu, erreur de saisie',
    obligatoire: 'Indiquez le motif : il reste dans l’historique de la vente.',
  },
  faire,
});
