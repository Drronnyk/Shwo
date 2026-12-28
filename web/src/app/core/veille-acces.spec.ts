import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { intercepteurJeton } from './authentification';
import { Session } from './session';
import { PAUSE_APRES_ECHEC_MS, VeilleAcces } from './veille-acces';

describe('Veille de l’accès du centre', () => {
  let serveur: HttpTestingController;

  function demarrer(estAdministrateurPlateforme = false): void {
    vi.useFakeTimers();
    sessionStorage.setItem(
      'shwo.session',
      JSON.stringify({
        jeton: { valeur: 'j', expiration: new Date(Date.now() + 86_400_000).toISOString() },
        utilisateur: { id: 'u1', email: 'awa@goethe.cm', role: 'Secretaire', siteId: 's1', estAdministrateurPlateforme },
      }),
    );
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(withInterceptors([intercepteurJeton])), provideHttpClientTesting()],
    });
    vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    TestBed.inject(VeilleAcces);
    TestBed.tick();
    serveur = TestBed.inject(HttpTestingController);
  }

  afterEach(() => {
    TestBed.resetTestingModule();
    vi.useRealTimers();
    vi.restoreAllMocks();
    sessionStorage.clear();
  });

  const pause = () => vi.advanceTimersByTimeAsync(0);
  const attente = (connue: string) => serveur.expectOne(`/api/acces/changements?connue=${connue}`);
  const refuser = () =>
    serveur.expectOne('/api/acces').flush({ title: 'centre-suspendu', status: 402 }, { status: 402, statusText: 'Refus' });

  it('vérifie à l’ouverture, puis bloque et débloque dès que l’API le signale', async () => {
    demarrer();
    const session = TestBed.inject(Session);
    attente('').flush({ version: 'a-0' });
    await pause();
    serveur.expectOne('/api/acces').flush(null);
    await pause();
    expect(session.blocage()).toBeNull();

    attente('a-0').flush({ version: 'a-1' });
    await pause();
    refuser();
    await pause();
    expect(session.blocage()?.suspendu).toBe(true);

    attente('a-1').flush({ version: 'a-2' });
    await pause();
    serveur.expectOne('/api/acces').flush(null);
    await pause();
    expect(session.blocage()).toBeNull();
  });

  it('ne revérifie pas quand rien n’a changé', async () => {
    demarrer();
    attente('').flush({ version: 'a-0' });
    await pause();
    serveur.expectOne('/api/acces').flush(null);
    await pause();
    attente('a-0').flush({ version: 'a-0' });
    await pause();
    serveur.expectNone('/api/acces');
    attente('a-0');
  });

  it('patiente après un échec avant de reprendre', async () => {
    demarrer();
    attente('').error(new ProgressEvent('error'));
    await vi.advanceTimersByTimeAsync(PAUSE_APRES_ECHEC_MS - 1);
    serveur.expectNone('/api/acces/changements?connue=');
    await vi.advanceTimersByTimeAsync(1);
    attente('');
  });

  it('s’arrête quand l’onglet est caché ou la session fermée, et reprend au retour', async () => {
    demarrer();
    const premiere = attente('');
    const visibilite = vi.spyOn(document, 'visibilityState', 'get').mockReturnValue('hidden');
    document.dispatchEvent(new Event('visibilitychange'));
    TestBed.tick();
    expect(premiere.cancelled).toBe(true);
    await pause();

    visibilite.mockReturnValue('visible');
    document.dispatchEvent(new Event('visibilitychange'));
    TestBed.tick();
    const seconde = attente('');
    TestBed.inject(Session).deconnecter();
    TestBed.tick();
    expect(seconde.cancelled).toBe(true);
  });

  it('ne surveille pas l’administrateur de la plateforme, jamais bloqué', () => {
    demarrer(true);
    serveur.expectNone(() => true);
  });
});
