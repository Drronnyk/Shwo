import { estLienCourt, lirePosition, nomDuLieu, vueDuLieu } from './localisation';

const AKWA = { latitude: 4.0511, longitude: 9.7021 };

describe('Lire une position collée', () => {
  it.each([
    ['4.0511, 9.7021'],
    ['  4.0511 9.7021 '],
    ['4,0511 9,7021'],
    ['4,0511 ; 9,7021'],
    ['https://www.google.com/maps?q=4.0511,9.7021'],
    ['https://www.google.com/maps/search/?api=1&query=4.0511%2C9.7021'],
    ['https://www.google.com/maps/@4.0511,9.7021,17z'],
    ['https://www.google.com/maps/search/4.0511,+9.7021'],
    ['https://www.google.com/maps/place/4.0511,9.7021'],
  ])('comprend %s', (saisie) => {
    expect(lirePosition(saisie)).toEqual(AKWA);
  });

  it('préfère le lieu épinglé au centre de la carte', () => {
    expect(
      lirePosition('https://www.google.com/maps/place/Akwa/@4.06,9.71,15z/data=!3m1!4b1!4m6!3m5!1s0x0:0x0!8m2!3d4.0511!4d9.7021'),
    ).toEqual(AKWA);
  });

  it('arrondit à six décimales, comme en base', () => {
    expect(lirePosition('4.05112349, -9.70210051')).toEqual({ latitude: 4.051123, longitude: -9.702101 });
  });

  it.each([[''], ['Rue Joss'], ['4.0511'], ['97, 9.7'], ['4, 181'], ['4,0511'], ['https://maps.app.goo.gl/abc123']])(
    'refuse « %s »',
    (saisie) => {
      expect(lirePosition(saisie)).toBeNull();
    },
  );

  it('reconnaît un lien court, qui ne contient pas la position', () => {
    expect(estLienCourt('https://maps.app.goo.gl/abc123')).toBe(true);
    expect(estLienCourt('https://www.google.com/maps?q=4,9')).toBe(false);
  });
});

describe('Le pays et la ville', () => {
  const VILLES = [
    { nom: 'Garoua', latitude: 9.301, longitude: 13.398 },
    { nom: 'Yaoundé', latitude: 3.867, longitude: 11.517 },
    { nom: 'Kribi', latitude: 2.941, longitude: 9.91 },
  ];

  it('ouvre la carte sur la ville, avec ou sans accents', () => {
    expect(vueDuLieu({ pays: 'CM', ville: ' yaounde ' }, VILLES)).toEqual({ latitude: 3.867, longitude: 11.517, zoom: 13 });
  });

  it('préfère le centre de la ville choisie, qui départage deux villes du même nom', () => {
    const centre = { latitude: 5, longitude: 10 };
    expect(vueDuLieu({ pays: 'CM', ville: 'Garoua', centre }, VILLES)).toEqual({ ...centre, zoom: 13 });
  });

  it('montre tout le pays quand la ville est inconnue ou pas encore choisie, et le monde sans liste', () => {
    const pays = vueDuLieu({ pays: 'CM', ville: '' }, VILLES);
    expect([pays.latitude, pays.longitude]).toEqual([3.867, 11.517]);
    expect(pays.zoom).toBeLessThan(9);
    expect(vueDuLieu({ pays: 'CM', ville: 'Mon village' }, VILLES)).toEqual(pays);
    expect(vueDuLieu({ pays: 'CM', ville: 'Douala' }, []).zoom).toBe(2);
  });

  it('ne nomme le pays que hors du Cameroun', () => {
    expect(nomDuLieu({ id: '1', nom: 'Akwa', ville: 'Douala' })).toBe('Douala');
    expect(nomDuLieu({ id: '1', nom: 'Akwa', ville: 'Douala', pays: 'CM' })).toBe('Douala');
    expect(nomDuLieu({ id: '2', nom: 'Plateau', ville: 'Dakar', pays: 'SN' })).toBe('Dakar, Sénégal');
  });
});
