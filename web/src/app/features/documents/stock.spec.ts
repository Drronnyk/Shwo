import { DocumentVendu, Langue } from '../../core/modeles';
import { aVendre, correspond, libelleMouvement, etatStock, exemplaires, quantiteDans, rattachement } from './stock';

const allemand = { id: 'de', nom: 'Allemand' } as Langue;
const manuel = (stocks: DocumentVendu['stocks']): DocumentVendu => ({
  id: 'm', titre: 'Menschen A1', langueId: 'de', niveau: 'A1', prix: 15000, actif: true, stocks,
});

describe('Le stock des documents', () => {
  it('lit la quantité du site, zéro sans stock ou sans site', () => {
    const document = manuel([{ siteId: 'akwa', quantite: 12 }]);
    expect(quantiteDans(document, 'akwa')).toBe(12);
    expect(quantiteDans(document, 'bastos')).toBe(0);
    expect(quantiteDans(document, null)).toBe(0);
  });

  it('dit épuisé, stock bas sous 5 exemplaires, en stock sinon', () => {
    expect(etatStock(0)).toEqual({ libelle: 'Épuisé', ton: 'alerte' });
    expect(etatStock(4)).toEqual({ libelle: 'Stock bas', ton: 'attente' });
    expect(etatStock(5)).toEqual({ libelle: 'En stock', ton: 'actif' });
  });

  it('accorde « exemplaire »', () => {
    expect(exemplaires(0)).toBe('Aucun exemplaire');
    expect(exemplaires(1)).toBe('1 exemplaire');
    expect(exemplaires(12)).toBe('12 exemplaires');
  });

  it('nomme la langue et le niveau, ou un document général', () => {
    expect(rattachement({ langueId: 'de', niveau: 'A1' }, [allemand])).toBe('Allemand A1');
    expect(rattachement({ langueId: 'de', niveau: null }, [allemand])).toBe('Allemand');
    expect(rattachement({ langueId: null, niveau: null }, [allemand])).toBe('Document général');
  });

  it('cherche sans tenir compte des accents ni des majuscules', () => {
    expect(correspond('ELEVE', 'Livre de l’élève')).toBe(true);
    expect(correspond('allem', 'Menschen', 'Allemand A1')).toBe(true);
    expect(correspond('  ', 'Menschen')).toBe(true);
    expect(correspond('anglais', 'Menschen', 'Allemand A1')).toBe(false);
  });

  it('propose à la vente les documents du site, ceux du cours d\'abord, puis ceux de la langue, puis les généraux', () => {
    const doc = (id: string, langueId: string | null, niveau: DocumentVendu['niveau'], quantite: number, actif = true): DocumentVendu => ({
      id, titre: id, langueId, niveau, prix: 1000, actif, stocks: [{ siteId: 'akwa', quantite }],
    });
    const catalogue = [
      doc('Anglais B1', 'en', 'B1', 9),
      doc('Dictionnaire', null, null, 4),
      doc('Allemand toutes', 'de', null, 2),
      doc('Menschen A2', 'de', 'A2', 3),
      doc('Menschen A1', 'de', 'A1', 7),
      doc('Retiré', 'de', 'A1', 5, false),
      doc('Épuisé A1', 'de', 'A1', 0),
    ];

    const proposes = aVendre(catalogue, 'akwa', 'de', 'A1');

    expect(proposes.map((p) => p.document.titre)).toEqual([
      'Menschen A1', 'Épuisé A1', 'Allemand toutes', 'Menschen A2', 'Dictionnaire', 'Anglais B1',
    ]);
    expect(proposes.map((p) => p.conseille)).toEqual([true, true, false, false, false, false]);
    expect(proposes.map((p) => p.autreLangue)).toEqual([false, false, false, false, false, true]);
    expect(proposes[0].quantite).toBe(7);
    expect(proposes[1].quantite).toBe(0);
  });

  it('nomme les entrées, les ventes et les ventes annulées de l\'historique', () => {
    expect(libelleMouvement({ type: 'Entree', quantite: 20 })).toEqual({ quantite: '+20', texte: 'reçus' });
    expect(libelleMouvement({ type: 'Vente', quantite: 1 })).toEqual({ quantite: '−1', texte: 'vendu' });
    expect(libelleMouvement({ type: 'RetourVente', quantite: 2 })).toEqual({ quantite: '+2', texte: 'rendus (vente annulée)' });
    expect(libelleMouvement({ type: 'Remise', quantite: 1 })).toEqual({ quantite: '−1', texte: 'remis, compris dans les frais' });
    expect(libelleMouvement({ type: 'RetourRemise', quantite: 1 })).toEqual({ quantite: '+1', texte: 'rendu (remise annulée)' });
  });
});
