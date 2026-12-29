import { LigneEncaissement } from '../../core/modeles';
import { estVente, libelleVente, lienRecu } from './lien-recu';

const ligne = (vente: Partial<LigneEncaissement> = {}): LigneEncaissement =>
  ({ paiementId: 'p1', inscriptionId: 'i1', soldeApres: 5000, ...vente }) as LigneEncaissement;

describe('Une ligne de caisse', () => {
  it('mène au reçu du paiement pour un paiement de cours', () => {
    expect(estVente(ligne())).toBe(false);
    expect(lienRecu(ligne())).toEqual(['/inscriptions', 'i1', 'paiements', 'p1', 'recu']);
  });

  it('mène au reçu de la vente pour un document vendu, et nomme le document', () => {
    const vente = ligne({ document: 'Menschen A1', quantite: 2, soldeApres: null });
    expect(estVente(vente)).toBe(true);
    expect(lienRecu(vente)).toEqual(['/inscriptions', 'i1', 'ventes', 'p1', 'recu']);
    expect(libelleVente(vente)).toBe('Menschen A1 × 2');
    expect(libelleVente({ ...vente, quantite: 1 })).toBe('Menschen A1');
  });

  it('mène au reçu de l’onglet Documents pour une vente sans inscription', () => {
    expect(lienRecu(ligne({ inscriptionId: null, document: 'Menschen A1' }))).toEqual(['/documents/ventes', 'p1', 'recu']);
  });
});
