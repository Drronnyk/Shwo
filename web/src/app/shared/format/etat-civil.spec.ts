import { NIVEAUX_ETUDES, adresseDe, ageAu, estMineur, libelleDe, nomDuPays, pieceExpiree } from './etat-civil';

describe('État civil', () => {
  it('compte l’âge en années révolues', () => {
    expect(ageAu('2009-05-21', '2027-05-20')).toBe(17);
    expect(ageAu('2009-05-20', '2027-05-20')).toBe(18);
    expect(estMineur('2009-05-21', '2027-05-20')).toBe(true);
    expect(estMineur('2009-05-20', '2027-05-20')).toBe(false);
  });

  it('fait tomber l’anniversaire d’un 29 février le 28 les autres années, comme le serveur', () => {
    expect(estMineur('2008-02-29', '2026-02-27')).toBe(true);
    expect(estMineur('2008-02-29', '2026-02-28')).toBe(false);
    expect(ageAu('2004-02-29', '2028-02-28')).toBe(23);
  });

  it('dit qu’une pièce est expirée le lendemain de sa date', () => {
    expect(pieceExpiree({ expireLe: '2027-05-20' }, '2027-05-20')).toBe(false);
    expect(pieceExpiree({ expireLe: '2027-05-19' }, '2027-05-20')).toBe(true);
    expect(pieceExpiree({ expireLe: null }, '2027-05-20')).toBe(false);
  });

  it('nomme les valeurs de l’API, et se tait sur ce qui manque', () => {
    expect(libelleDe(NIVEAUX_ETUDES, 'BacPlus2')).toBe('BTS / DUT / HND');
    expect(libelleDe(NIVEAUX_ETUDES, null)).toBe('');
    expect(nomDuPays('CM')).toBe('Cameroun');
    expect(nomDuPays(null)).toBe('');
    expect(adresseDe({ ville: 'Douala', quartier: 'Makepe' })).toBe('Makepe, Douala');
    expect(adresseDe({ ville: 'Douala', quartier: null })).toBe('Douala');
  });
});
