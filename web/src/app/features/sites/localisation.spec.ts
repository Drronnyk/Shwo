import { estLienCourt, liensGoogleMaps, lirePosition, vueDeDepart } from './localisation';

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

describe('Ouvrir la carte et Google Maps', () => {
  it('part de la ville du site, avec ou sans accents, sinon de tout le Cameroun', () => {
    expect(vueDeDepart(' Yaoundé ')).toEqual({ latitude: 3.848, longitude: 11.502, zoom: 13 });
    expect(vueDeDepart('Foumban').zoom).toBe(6);
    expect(vueDeDepart('constructor').zoom).toBe(6);
  });

  it('donne le lieu, l’itinéraire et la vue satellite', () => {
    const liens = liensGoogleMaps(AKWA);
    expect(liens.lieu).toBe('https://www.google.com/maps/search/?api=1&query=4.0511%2C9.7021');
    expect(liens.itineraire).toBe('https://www.google.com/maps/dir/?api=1&destination=4.0511%2C9.7021');
    expect(liens.satellite).toContain('basemap=satellite');
  });
});
