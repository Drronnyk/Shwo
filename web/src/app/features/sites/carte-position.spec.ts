import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { SitesApi } from '../../core/api/sites-api';
import { ApiCartes, GoogleCartes } from '../../core/google-cartes';
import { PositionSite } from '../../core/modeles';
import { CartePosition } from './carte-position';

type Ecouteur = (e: unknown) => void;
const point = (lat: number, lng: number) => ({ latLng: { lat: () => lat, lng: () => lng } });

/** Un faux Google Maps, qui retient ce qu'on lui demande. */
function fauxGoogle() {
  class Objet {
    readonly ecouteurs: Record<string, Ecouteur> = {};
    position: unknown = null;
    carte: unknown = null;
    centre: unknown = null;
    zoom = 13;
    addListener(nom: string, f: Ecouteur) { this.ecouteurs[nom] = f; }
    setPosition(p: unknown) { this.position = p; }
    setMap(c: unknown) { this.carte = c; }
    setCenter(p: unknown) { this.centre = p; }
    getZoom() { return this.zoom; }
    setZoom(z: number) { this.zoom = z; }
  }
  const crees = { cartes: [] as Objet[], reperes: [] as Objet[] };
  const maps = {
    Map: class extends Objet { constructor() { super(); crees.cartes.push(this); } },
    Marker: class extends Objet { constructor() { super(); crees.reperes.push(this); } },
    Size: class {}, Point: class {}, event: { clearInstanceListeners: () => undefined },
  };
  return { maps: maps as unknown as ApiCartes, crees };
}

describe('Carte d’un site', () => {
  const AKWA: PositionSite = { latitude: 4.0511, longitude: 9.7021 };

  async function ouvrir(cleGoogle: string | null, charger: (cle: string) => Promise<ApiCartes>, position: PositionSite | null = null) {
    const google = { charger: vi.fn(charger), refusee: signal(false) };
    TestBed.configureTestingModule({
      providers: [
        { provide: SitesApi, useValue: { configurationCarte: () => Promise.resolve({ cleGoogle }) } },
        { provide: GoogleCartes, useValue: google },
      ],
    });
    const fixture = TestBed.createComponent(CartePosition);
    fixture.componentRef.setInput('position', position);
    fixture.componentRef.setInput('depart', { latitude: 4.051, longitude: 9.768, zoom: 13 });
    const choisis: PositionSite[] = [];
    fixture.componentInstance.choisir.subscribe((p) => choisis.push(p));
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    const openStreetMap = () => element.querySelector('.leaflet-container');
    return { fixture, element, google, choisis, openStreetMap };
  }

  it('sans clé, montre OpenStreetMap sans appeler Google ni alerter', async () => {
    const { element, google, openStreetMap } = await ouvrir(null, () => Promise.reject(new Error()));

    await vi.waitFor(() => expect(openStreetMap()).not.toBeNull());
    expect(google.charger).not.toHaveBeenCalled();
    expect(element.textContent).not.toContain('Google Maps');
  });

  it('avec une clé, montre Google Maps, y place le repère et propose le point cliqué ou glissé', async () => {
    const { maps, crees } = fauxGoogle();
    const { fixture, google, choisis, openStreetMap } = await ouvrir('cle', () => Promise.resolve(maps), AKWA);

    await vi.waitFor(() => { fixture.detectChanges(); expect(crees.reperes[0]?.carte).toBeTruthy(); });
    expect(google.charger).toHaveBeenCalledWith('cle');
    expect(openStreetMap()).toBeNull();
    expect(crees.reperes[0].position).toEqual({ lat: 4.0511, lng: 9.7021 });
    expect(crees.cartes[0].zoom).toBe(17);

    crees.cartes[0].ecouteurs['click'](point(4.05123456, 9.7));
    crees.reperes[0].ecouteurs['dragend'](point(4.06, 9.71));
    expect(choisis).toEqual([{ latitude: 4.051235, longitude: 9.7 }, { latitude: 4.06, longitude: 9.71 }]);

    // Le point vient de la carte : le repère suit, la vue ne bouge pas.
    const centre = crees.cartes[0].centre;
    fixture.componentRef.setInput('position', choisis[1]);
    fixture.detectChanges();
    expect(crees.reperes[0].position).toEqual({ lat: 4.06, lng: 9.71 });
    expect(crees.cartes[0].centre).toBe(centre);

    fixture.componentRef.setInput('position', null);
    fixture.detectChanges();
    expect(crees.reperes[0].carte).toBeNull();

    // Changer de ville déplace la même carte : chaque carte neuve compte dans le quota de Google.
    fixture.componentRef.setInput('depart', { latitude: 3.867, longitude: 11.517, zoom: 13 });
    fixture.detectChanges();
    expect([crees.cartes[0].centre, crees.cartes[0].zoom]).toEqual([{ lat: 3.867, lng: 11.517 }, 13]);
    expect(crees.cartes).toHaveLength(1);
  });

  it('passe à OpenStreetMap si Google ne se charge pas', async () => {
    const { fixture, element, openStreetMap } = await ouvrir('cle', () => Promise.reject(new Error('hors ligne')));

    await vi.waitFor(() => expect(openStreetMap()).not.toBeNull());
    fixture.detectChanges();
    expect(element.textContent).toContain('voici OpenStreetMap à la place');
  });

  it('passe à OpenStreetMap si Google refuse la clé après avoir affiché la carte', async () => {
    const { maps, crees } = fauxGoogle();
    const { fixture, element, google, openStreetMap } = await ouvrir('cle', () => Promise.resolve(maps), AKWA);
    await vi.waitFor(() => { fixture.detectChanges(); expect(crees.reperes[0]?.carte).toBeTruthy(); });

    google.refusee.set(true);
    fixture.detectChanges();

    await vi.waitFor(() => { fixture.detectChanges(); expect(openStreetMap()?.querySelector('svg')).toBeTruthy(); });
    expect(element.textContent).toContain('voici OpenStreetMap à la place');
  });
});
