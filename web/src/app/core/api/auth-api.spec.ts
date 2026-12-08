import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { AuthApi } from './auth-api';
import { URL_API } from './configuration';

describe('AuthApi', () => {
  it('construit ses adresses à partir de URL_API, sans adresse en dur', async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: URL_API, useValue: 'https://api.shwo.cm/api' }],
    });
    const api = TestBed.inject(AuthApi);
    const serveur = TestBed.inject(HttpTestingController);

    const jeton = api.connecter('awa@shwo.cm', 'Secretaire2026');
    const requete = serveur.expectOne('https://api.shwo.cm/api/auth/connexion');
    expect(requete.request.body).toEqual({ email: 'awa@shwo.cm', motDePasse: 'Secretaire2026' });
    requete.flush({ valeur: 'abc', expiration: '2030-01-01T00:00:00Z' });
    expect((await jeton).valeur).toBe('abc');
    serveur.verify();
  });
});
