import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Villes } from './villes';

describe('Villes d’un pays', () => {
  it('se téléchargent une seule fois, et de nouveau après un échec', async () => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    const serveur = TestBed.inject(HttpTestingController);
    const villes = TestBed.inject(Villes);

    const echec = villes.duPays('CM');
    serveur.expectOne('villes/CM.json').error(new ProgressEvent('coupure'));
    await expect(echec).rejects.toBeTruthy();

    const reussite = villes.duPays('CM');
    serveur.expectOne('villes/CM.json').flush([['Douala', 4.048, 9.704]]);
    await villes.duPays('CM');
    expect(await reussite).toEqual([{ nom: 'Douala', latitude: 4.048, longitude: 9.704, region: undefined }]);
    serveur.verify();
  });
});
