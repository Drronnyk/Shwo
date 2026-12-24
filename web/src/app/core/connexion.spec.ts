import { HttpClient, HttpContext, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withNavigationErrorHandler } from '@angular/router';
import { ATTENDRE_LE_RETOUR, Connexion, DELAI_ABANDON_MS, DELAI_LENTEUR_MS, intercepteurConnexion, pageNonChargee } from './connexion';
import { Notifications } from './notifications';

@Component({ template: 'Impayés' })
class Page {}

describe('Connexion', () => {
  let http: HttpClient;
  let serveur: HttpTestingController;
  let connexion: Connexion;
  let chargerPage: () => Promise<typeof Page>;

  beforeEach(() => {
    vi.useFakeTimers();
    TestBed.configureTestingModule({
      providers: [
        provideRouter(
          [{ path: 'impayes', loadComponent: () => chargerPage() }],
          withNavigationErrorHandler((erreur) => void pageNonChargee(erreur.url)),
        ),
        provideHttpClient(withInterceptors([intercepteurConnexion])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpClient);
    serveur = TestBed.inject(HttpTestingController);
    connexion = TestBed.inject(Connexion);
  });

  afterEach(() => {
    serveur.verify();
    TestBed.resetTestingModule();
    vi.useRealTimers();
    vi.restoreAllMocks();
  });

  const messages = () => TestBed.inject(Notifications).liste().map((n) => n.message);
  const couper = (adresse: string) => serveur.expectOne(adresse).error(new ProgressEvent('error'));
  async function revenir(): Promise<void> {
    await vi.advanceTimersByTimeAsync(1_000);
    serveur.expectOne('/api/sante').flush('Healthy');
    await vi.advanceTimersByTimeAsync(0);
  }

  it('signale la coupure, réessaie seule, puis annonce le retour', async () => {
    http.post('/api/sites', {}).subscribe({ error: () => undefined });
    couper('/api/sites');
    expect(connexion.etat()).toBe('sans-serveur');

    await vi.advanceTimersByTimeAsync(1_000);
    couper('/api/sante');
    await vi.advanceTimersByTimeAsync(1_999);
    serveur.expectNone('/api/sante');
    await vi.advanceTimersByTimeAsync(1);
    serveur.expectOne('/api/sante').flush('Healthy');
    await vi.advanceTimersByTimeAsync(0);

    expect(connexion.etat()).toBe('normale');
    expect(messages()).toEqual(['Connexion rétablie.']);
  });

  it('réagit dès que le navigateur perd Internet, sans attendre un appel', async () => {
    const enLigne = vi.spyOn(navigator, 'onLine', 'get').mockReturnValue(false);
    window.dispatchEvent(new Event('offline'));
    expect(connexion.etat()).toBe('sans-internet');

    enLigne.mockReturnValue(true);
    window.dispatchEvent(new Event('online'));
    await vi.advanceTimersByTimeAsync(0);
    serveur.expectOne('/api/sante').flush('Healthy');
    await vi.advanceTimersByTimeAsync(0);
    expect(connexion.etat()).toBe('normale');
  });

  it('rejoue une lecture au retour : la page se remplit seule', async () => {
    const recu = vi.fn();
    http.get('/api/langues').subscribe(recu);
    couper('/api/langues');
    serveur.expectNone('/api/langues');

    await revenir();
    serveur.expectOne('/api/langues').flush(['Anglais']);
    expect(recu).toHaveBeenCalledWith(['Anglais']);
  });

  it('ne rejoue jamais un envoi, ni une lecture qui ne veut pas attendre', async () => {
    const erreur = vi.fn();
    http.post('/api/inscriptions/i1/paiements', {}).subscribe({ error: erreur });
    http.get('/api/langues', { context: new HttpContext().set(ATTENDRE_LE_RETOUR, false) }).subscribe({ error: erreur });
    couper('/api/inscriptions/i1/paiements');
    couper('/api/langues');
    expect(erreur).toHaveBeenCalledTimes(2);

    await revenir();
    serveur.expectNone('/api/inscriptions/i1/paiements');
    serveur.expectNone('/api/langues');
  });

  it('distingue un serveur lent d’une coupure', async () => {
    http.get('/api/langues').subscribe();
    await vi.advanceTimersByTimeAsync(DELAI_LENTEUR_MS - 1);
    expect(connexion.etat()).toBe('normale');
    await vi.advanceTimersByTimeAsync(1);
    expect(connexion.etat()).toBe('lente');

    serveur.expectOne('/api/langues').flush([]);
    expect(connexion.etat()).toBe('normale');
    expect(messages()).toEqual([]);
  });

  it('n’attend pas sans fin, sauf pour l’envoi d’un fichier', () => {
    http.get('/api/langues').subscribe();
    http.put('/api/photo', new FormData()).subscribe();
    expect(serveur.expectOne('/api/langues').request.timeout).toBe(DELAI_ABANDON_MS);
    expect(serveur.expectOne('/api/photo').request.timeout).toBeUndefined();
  });

  it('ne prend pas un refus ou une erreur de l’API pour une coupure', () => {
    for (const status of [400, 404, 500, 503]) {
      http.get('/api/langues').subscribe({ error: () => undefined });
      serveur.expectOne('/api/langues').flush({ title: 'Erreur', status }, { status, statusText: 'Erreur' });
      expect(connexion.etat()).toBe('normale');
    }
  });

  it('reconnaît un relais qui répond à la place du serveur', async () => {
    http.get('/api/langues').subscribe();
    serveur.expectOne('/api/langues').flush('<html>Bad gateway</html>', { status: 502, statusText: 'Bad Gateway' });
    expect(connexion.etat()).toBe('sans-serveur');
    await revenir();
    serveur.expectOne('/api/langues').flush([]);
  });

  it('ouvre au retour la première page, dont le code n’avait pas pu être chargé', async () => {
    chargerPage = () => Promise.reject(new TypeError('Failed to fetch dynamically imported module'));
    const router = TestBed.inject(Router);
    void router.navigateByUrl('/impayes').catch(() => undefined);
    await vi.advanceTimersByTimeAsync(0);
    couper('/api/sante');
    await vi.advanceTimersByTimeAsync(0);
    expect(connexion.etat()).toBe('sans-serveur');

    chargerPage = () => Promise.resolve(Page);
    await revenir();
    expect(router.url).toBe('/impayes');
  });

  it('propose d’actualiser quand la page manque alors que le serveur répond', async () => {
    chargerPage = () => Promise.reject(new TypeError('Failed to fetch dynamically imported module'));
    void TestBed.inject(Router).navigateByUrl('/impayes').catch(() => undefined);
    await vi.advanceTimersByTimeAsync(0);
    serveur.expectOne('/api/sante').flush('Healthy');
    await vi.advanceTimersByTimeAsync(0);
    expect(messages()).toEqual(['La page n’a pas pu s’ouvrir. Actualisez Shwo, puis réessayez.']);
    expect(connexion.etat()).toBe('normale');
  });
});
