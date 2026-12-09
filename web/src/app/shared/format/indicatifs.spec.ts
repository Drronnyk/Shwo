import { PAYS, chercherPays, decouperTelephone, numeroValide, paysDeLIndicatif } from './indicatifs';

describe('Indicatifs des pays', () => {
  it('met le Cameroun en tête, puis les pays voisins, puis tous les autres par ordre alphabétique', () => {
    expect(PAYS[0]).toEqual({ iso: 'CM', nom: 'Cameroun', indicatif: '237', frequent: true });
    expect(PAYS[1].iso).toBe('NG');
    const autres = PAYS.filter((p) => !p.frequent).map((p) => p.nom);
    expect(autres).toEqual([...autres].sort((a, b) => a.localeCompare(b, 'fr')));
  });

  it('ne donne chaque pays qu’une fois', () => {
    expect(new Set(PAYS.map((p) => p.iso)).size).toBe(PAYS.length);
  });

  it('cherche par nom sans accents, par code ISO ou par indicatif', () => {
    expect(chercherPays('nigé').map((p) => p.iso)).toEqual(['NG', 'NE']);
    expect(chercherPays('tchad')[0].iso).toBe('TD');
    expect(chercherPays('fr').some((p) => p.iso === 'FR')).toBe(true);
    expect(chercherPays('+33').map((p) => p.iso)).toEqual(['FR']);
  });

  it('retrouve le pays d’un indicatif partagé', () => {
    expect(paysDeLIndicatif('1')!.iso).toBe('US');
    expect(paysDeLIndicatif('237')!.nom).toBe('Cameroun');
  });

  it('sépare un numéro enregistré en indicatif et numéro national', () => {
    expect(decouperTelephone('+237677123456')).toEqual({ indicatif: '237', national: '677123456' });
    expect(decouperTelephone('+33612345678')).toEqual({ indicatif: '33', national: '612345678' });
    expect(decouperTelephone('+18765550123')).toEqual({ indicatif: '1876', national: '5550123' });
  });

  it('vérifie le numéro comme le serveur', () => {
    expect(numeroValide('237', '6 77 12 34 56')).toBe(true);
    expect(numeroValide('237', '577123456')).toBe(false);
    expect(numeroValide('33', '6 12 34 56 78')).toBe(true);
    expect(numeroValide('33', '612')).toBe(false);
    expect(numeroValide('33', '61234567a')).toBe(false);
  });
});
