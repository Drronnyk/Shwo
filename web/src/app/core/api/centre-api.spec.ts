import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { CentreApi, PlateformeApi } from './centre-api';

describe('CentreApi et PlateformeApi', () => {
  let serveur: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    serveur = TestBed.inject(HttpTestingController);
  });

  afterEach(() => serveur.verify());

  it('modifie les paramètres du centre', async () => {
    const modification = { nom: 'BingDeutsch', adresse: null, telephone: '+237677123456', email: null, mentionsRecu: 'Merci.' };
    const resultat = TestBed.inject(CentreApi).modifier(modification);
    const requete = serveur.expectOne('/api/centre');
    expect(requete.request.method).toBe('PUT');
    expect(requete.request.body).toEqual(modification);
    requete.flush({ id: 'c1', ...modification, aLogo: false, logoModifieLe: null });
    expect((await resultat).nom).toBe('BingDeutsch');
  });

  it('envoie le logo dans un formulaire, sous le champ « fichier »', async () => {
    const fichier = new File([new Uint8Array([0x89, 0x50])], 'logo.png', { type: 'image/png' });
    const resultat = TestBed.inject(CentreApi).importerLogo(fichier);
    const requete = serveur.expectOne('/api/centre/logo');
    expect(requete.request.method).toBe('PUT');
    expect((requete.request.body as FormData).get('fichier')).toBeInstanceOf(File);
    requete.flush({ id: 'c1', aLogo: true });
    expect((await resultat).aLogo).toBe(true);
  });

  it('lit le logo comme une image', async () => {
    const resultat = TestBed.inject(CentreApi).logo();
    const requete = serveur.expectOne('/api/centre/logo');
    expect(requete.request.responseType).toBe('blob');
    requete.flush(new Blob(['x'], { type: 'image/png' }));
    expect((await resultat).type).toBe('image/png');
  });

  it('suspend un centre de la plateforme', async () => {
    const resultat = TestBed.inject(PlateformeApi).suspendre('c2');
    const requete = serveur.expectOne('/api/plateforme/centres/c2/suspension');
    expect(requete.request.method).toBe('POST');
    requete.flush({ id: 'c2', actif: false });
    expect((await resultat).actif).toBe(false);
  });
});
