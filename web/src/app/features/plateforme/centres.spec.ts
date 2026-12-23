import { LOCALE_ID } from '@angular/core';
import { registerLocaleData } from '@angular/common';
import localeFr from '@angular/common/locales/fr';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { CentrePlateforme } from '../../core/modeles';
import { CentresPlateforme } from './centres';
import { imiterLesDialogues } from '../../shared/ui/dialogue-essais';

registerLocaleData(localeFr);

const MON_CENTRE = 'c-bing';
const CENTRES: CentrePlateforme[] = [
  { id: MON_CENTRE, nom: 'BingDeutsch', actif: true, creeLe: '2026-01-05T08:00:00Z', nombreSites: 2, nombreApprenants: 140 },
  { id: 'c-lingua', nom: 'Lingua Yaoundé', actif: true, creeLe: '2026-12-10T08:00:00Z', nombreSites: 1, nombreApprenants: 0 },
];

describe('Onglet Centres de la plateforme', () => {
  beforeAll(imiterLesDialogues);

  let serveur: HttpTestingController;

  async function ouvrir() {
    sessionStorage.setItem(
      'shwo.session',
      JSON.stringify({
        jeton: { valeur: 'j', expiration: new Date(Date.now() + 86_400_000).toISOString() },
        utilisateur: { id: 'u1', email: 'a@shwo.cm', role: 'Directeur', siteId: null, centreId: MON_CENTRE, estAdministrateurPlateforme: true },
      }),
    );
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: LOCALE_ID, useValue: 'fr' }],
    });
    serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(CentresPlateforme);
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
      await fixture.whenStable();
      fixture.detectChanges();
    };
    fixture.detectChanges();
    serveur.expectOne('/api/plateforme/centres').flush(CENTRES);
    await attendre();
    const element: HTMLElement = fixture.nativeElement;
    const lignes = () => Array.from(element.querySelectorAll('tbody tr')) as HTMLElement[];
    return { element, attendre, lignes };
  }

  afterEach(() => {
    serveur.verify();
    sessionStorage.clear();
  });

  it('liste les centres avec leur taille et leur état, sans bouton pour suspendre son propre centre', async () => {
    const { element, lignes } = await ouvrir();

    expect(element.textContent).toContain('2 centres, dont 2 actifs');
    expect(lignes()[0].textContent).toContain('BingDeutsch');
    expect(lignes()[0].textContent).toContain('Votre centre');
    expect(lignes()[0].textContent).toContain('140');
    expect(lignes()[0].querySelector('button')).toBeNull();
    expect(lignes()[1].textContent).toContain('Actif');
    expect(lignes()[1].querySelector('button')!.textContent).toContain('Suspendre');
  });

  it('suspend un centre puis montre son nouvel état', async () => {
    const { attendre, lignes } = await ouvrir();

    lignes()[1].querySelector('button')!.click();
    const requete = serveur.expectOne('/api/plateforme/centres/c-lingua/suspension');
    expect(requete.request.method).toBe('POST');
    requete.flush({ ...CENTRES[1], actif: false });
    await attendre();

    expect(lignes()[1].textContent).toContain('Suspendu');
    expect(lignes()[1].querySelector('button')!.textContent).toContain('Réactiver');
  });

  it('ouvre un centre puis recharge la liste', async () => {
    const { element, attendre } = await ouvrir();

    Array.from(element.querySelectorAll('button')).find((b) => b.textContent?.includes('Nouveau centre'))!.click();
    await attendre();
    const saisir = (id: string, valeur: string) => {
      const champ = element.querySelector<HTMLInputElement>(`#${id}`)!;
      champ.value = valeur;
      champ.dispatchEvent(new Event('input'));
    };
    saisir('nomCentre', '  Lingua Douala ');
    saisir('emailDirecteur', 'directeur@lingua.cm');
    saisir('motDePasseDirecteur', 'provisoire-2026');
    element.querySelector('#formulaire-centre-client')!.dispatchEvent(new Event('submit'));

    const creation = serveur.expectOne((r) => r.method === 'POST' && r.url === '/api/plateforme/centres');
    expect(creation.request.body).toEqual({
      nomCentre: 'Lingua Douala',
      emailDirecteur: 'directeur@lingua.cm',
      motDePasseDirecteur: 'provisoire-2026',
    });
    creation.flush({ centreId: 'c-new', directeurId: 'd-new' });
    await attendre();
    serveur.expectOne('/api/plateforme/centres').flush(CENTRES);
    await attendre();

    expect(element.querySelector('#formulaire-centre-client')).toBeNull();
  });

  it('refuse un mot de passe provisoire trop court sans appeler le serveur', async () => {
    const { element, attendre } = await ouvrir();

    Array.from(element.querySelectorAll('button')).find((b) => b.textContent?.includes('Nouveau centre'))!.click();
    await attendre();
    const champ = element.querySelector<HTMLInputElement>('#motDePasseDirecteur')!;
    champ.value = 'court';
    champ.dispatchEvent(new Event('input'));
    element.querySelector('#formulaire-centre-client')!.dispatchEvent(new Event('submit'));
    await attendre();

    expect(element.textContent).toContain('au moins 10 caractères');
    serveur.expectNone((r) => r.method === 'POST');
  });
});
