import { LigneEncaissement } from '../../core/modeles';

/** Une ligne de caisse est une vente de document quand elle nomme le document vendu. */
export const estVente = (ligne: LigneEncaissement): boolean => !!ligne.document;

/** Le reçu d'une vente faite sans inscription, depuis l'onglet Documents. */
export const lienRecuComptoir = (venteId: string): string[] => ['/documents/ventes', venteId, 'recu'];

/** Le lien vers le reçu d'une ligne de caisse : celui d'un paiement de cours, ou celui d'une vente de document. */
export const lienRecu = (ligne: LigneEncaissement): string[] =>
  !ligne.inscriptionId ? lienRecuComptoir(ligne.paiementId) : ['/inscriptions', ligne.inscriptionId, estVente(ligne) ? 'ventes' : 'paiements', ligne.paiementId, 'recu'];

/** « Menschen A1 », ou « Menschen A1 × 2 » pour plusieurs exemplaires. */
export const libelleVente = (ligne: LigneEncaissement): string =>
  `${ligne.document}${(ligne.quantite ?? 1) > 1 ? ` × ${ligne.quantite}` : ''}`;
