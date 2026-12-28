import { ApplicationRef } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { Site } from '../../core/modeles';
import { monterConfirmation } from '../../shared/ui/confirmation-essais';
import { LocalisationSite } from './localisation-site';

const AKWA: Site = { id: 's1', nom: 'Akwa', ville: 'Douala', pays: 'CM', position: null };
const PLACE: Site = { ...AKWA, position: { latitude: 4.0511, longitude: 9.7021 } };

describe('Onglet Localisation d’un site', () => {
  let serveur: HttpTestingController;

  async function ouvrir(site: Site) {
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
    serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(LocalisationSite);
    fixture.componentRef.setInput('site', site);
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      TestBed.inject(ApplicationRef).tick();
      fixture.detectChanges();
    };
    await attendre();
    serveur.expectOne('villes/CM.json').flush([['Douala', 4.048, 9.704], ['Yaoundé', 3.867, 11.517]]);
    await attendre();
    await attendre();
    serveur.expectOne('/api/sites/carte/configuration').flush({ cleGoogle: null });
    await attendre();
    const element = fixture.nativeElement as HTMLElement;
    const bouton = (libelle: string) =>
      Array.from(element.querySelectorAll<HTMLButtonElement>('button')).find((b) => b.textContent!.includes(libelle));
    const coller = async (texte: string) => {
      element.querySelector<HTMLInputElement>('#site-position')!.value = texte;
      element.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
      await attendre();
    };
    /** Ouvre une liste, y tape un texte et valide la première proposition. */
    const choisir = async (id: string, texte: string) => {
      element.querySelector<HTMLButtonElement>(`#${id}`)!.click();
      await attendre();
      const recherche = element.querySelector<HTMLInputElement>('.choix-recherche__recherche')!;
      recherche.value = texte;
      recherche.dispatchEvent(new Event('input'));
      await attendre();
      recherche.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter' }));
      await attendre();
    };
    const lire = (id: string) => element.querySelector(`#${id}`)!.textContent!.trim();
    const point = () => element.querySelector<HTMLInputElement>('#site-position')!.value;
    return { fixture, element, attendre, bouton, coller, choisir, lire, point };
  }

  const relire = (site: Site) => {
    serveur.expectOne('/api/sites').flush([site]);
    serveur.expectOne('/api/langues').flush([]);
    serveur.expectOne('/api/tarifs').flush([]);
  };

  afterEach(() => {
    serveur.verify();
    vi.unstubAllGlobals();
  });

  it('place un site avec des coordonnées collées, et n’enregistre qu’à la demande', async () => {
    const { fixture, element, attendre, bouton, coller } = await ouvrir(AKWA);
    expect(bouton('Enregistrer')).toBeUndefined();
    expect(element.textContent).not.toContain('Google Maps');

    await coller('https://www.google.com/maps?q=4.0511,9.7021');
    serveur.expectNone('/api/sites/s1/localisation');
    expect(element.querySelector<HTMLInputElement>('#site-position')!.value).toBe('4.0511, 9.7021');

    bouton('Enregistrer')!.click();
    await attendre();
    const envoi = serveur.expectOne('/api/sites/s1/localisation');
    expect([envoi.request.method, envoi.request.body]).toEqual(['PUT', { pays: 'CM', ville: 'Douala', position: PLACE.position }]);
    envoi.flush(PLACE);
    await attendre();
    relire(PLACE);
    fixture.componentRef.setInput('site', PLACE);
    await attendre();
    expect(bouton('Enregistrer')).toBeUndefined();
  });

  it('explique ce qu’il faut coller, sans toucher à la position', async () => {
    const { element, coller, bouton } = await ouvrir(PLACE);

    await coller('Rue Joss');
    expect(element.textContent).toContain('Collez deux nombres');
    await coller('https://maps.app.goo.gl/abc');
    expect(element.textContent).toContain('Ce lien court ne contient pas la position');
    expect(bouton('Enregistrer')).toBeUndefined();
  });

  it('demande le pays, puis une ville de ce pays, et oublie l’ancien point', async () => {
    const { element, attendre, bouton, choisir, coller, lire, point } = await ouvrir(PLACE);
    expect([lire('site-pays'), lire('site-ville')]).toEqual(['Cameroun', 'Douala']);

    await choisir('site-pays', 'senegal');
    serveur.expectOne('villes/SN.json').flush([['Dakar', 14.694, -17.444], ['Thiès', 14.788, -16.926]]);
    await attendre();
    expect([lire('site-pays'), lire('site-ville'), point()]).toEqual(['Sénégal', 'Choisir la ville', '']);

    bouton('Enregistrer')!.click();
    await attendre();
    expect(element.textContent).toContain('Choisissez la ville du site.');
    serveur.expectNone('/api/sites/s1/localisation');

    // Un point posé avant la ville reste quand on choisit la ville.
    await coller('14.79, -16.93');
    await choisir('site-ville', 'thies');
    expect([lire('site-ville'), point()]).toEqual(['Thiès', '14.79, -16.93']);

    bouton('Enregistrer')!.click();
    await attendre();
    const envoi = serveur.expectOne('/api/sites/s1/localisation');
    expect(envoi.request.body).toEqual({ pays: 'SN', ville: 'Thiès', position: { latitude: 14.79, longitude: -16.93 } });
    envoi.flush(PLACE);
    await attendre();
    relire(PLACE);
    await attendre();
  });

  it('accepte une ville absente de la liste, et « Annuler » rend le lieu et le point', async () => {
    const { attendre, bouton, choisir, lire, point } = await ouvrir(PLACE);

    await choisir('site-ville', 'Mon village');
    expect([lire('site-ville'), point()]).toEqual(['Mon village', '']);

    bouton('Annuler')!.click();
    await attendre();
    expect([lire('site-ville'), point()]).toEqual(['Douala', '4.0511, 9.7021']);
    expect(bouton('Enregistrer')).toBeUndefined();
  });

  it('« Annuler » revient à la position enregistrée', async () => {
    const { element, attendre, coller, bouton } = await ouvrir(PLACE);

    await coller('3.848, 11.502');
    bouton('Annuler')!.click();
    await attendre();
    expect(element.querySelector<HTMLInputElement>('#site-position')!.value).toBe('4.0511, 9.7021');
    expect(bouton('Enregistrer')).toBeUndefined();
  });

  it('prend la position de l’appareil et prévient quand elle est imprécise', async () => {
    vi.stubGlobal('navigator', {
      userAgent: navigator.userAgent, platform: '',
      geolocation: { getCurrentPosition: (ok: PositionCallback) => ok({ coords: { latitude: 4.05, longitude: 9.7, accuracy: 850.4 } } as GeolocationPosition) },
    });
    const { element, attendre, bouton } = await ouvrir(AKWA);

    bouton('Je suis sur place')!.click();
    await attendre();
    expect(element.querySelector<HTMLInputElement>('#site-position')!.value).toBe('4.05, 9.7');
    expect(element.textContent).toContain('à 850 m près : ajustez le repère');
  });

  it('retire le site de la carte seulement après confirmation', async () => {
    const { attendre, bouton } = await ouvrir(PLACE);

    const popup = monterConfirmation();
    bouton('Retirer de la carte')!.click();
    await popup.attendre();
    expect(popup.texte()).toContain('retirer le site Akwa de la carte ?');
    serveur.expectNone('/api/sites/s1/localisation');

    await popup.valider();
    const retrait = serveur.expectOne('/api/sites/s1/localisation');
    expect(retrait.request.body).toEqual({ pays: 'CM', ville: 'Douala', position: null });
    retrait.flush(AKWA);
    await attendre();
    relire(AKWA);
    await attendre();
  });
});
