import { DocumentVendu, Langue } from '../../core/modeles';
import { correspond, etatStock, exemplaires, quantiteDans, rattachement } from './stock';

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
});
