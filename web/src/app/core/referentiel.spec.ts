import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AuthApi } from './api/auth-api';
import { DonneesReferentiel, ReferentielApi } from './api/referentiel-api';
import { Referentiel } from './referentiel';
import { Session } from './session';
import { SiteCourant } from './site-courant';

describe('Référentiel', () => {
  function monter() {
    let repondre!: (donnees: DonneesReferentiel) => void;
    let echouer!: (erreur: Error) => void;
    const reponse = new Promise<DonneesReferentiel>((ok, ko) => ([repondre, echouer] = [ok, ko]));
    TestBed.configureTestingModule({ providers: [{ provide: ReferentielApi, useValue: { charger: () => reponse } }] });
    return { referentiel: TestBed.inject(Referentiel), repondre, echouer };
  }

  it('dit qu’il charge jusqu’à la réponse, pour ne pas confondre « en attente » et « aucun site »', async () => {
    const { referentiel, repondre } = monter();
    expect(referentiel.enChargement()).toBe(false);
    const chargement = referentiel.charger();
    expect(referentiel.enChargement()).toBe(true);
    expect(referentiel.sansSite()).toBe(false);
    repondre({ sites: [], langues: [], tarifs: [] });
    await chargement;
    expect(referentiel.enChargement()).toBe(false);
    expect(referentiel.sansSite()).toBe(true);
  });

  it('ne charge plus après un échec', async () => {
    const { referentiel, echouer } = monter();
    const chargement = referentiel.charger();
    echouer(new Error('réseau coupé'));
    await expect(chargement).rejects.toThrow('réseau coupé');
    expect(referentiel.enChargement()).toBe(false);
    expect(referentiel.sansSite()).toBe(false);
  });

  describe('quand un autre compte se connecte dans le même onglet', () => {
    const site = (id: string, nom: string) => ({ id, nom }) as DonneesReferentiel['sites'][number];

    function monterDeuxCentres() {
      sessionStorage.clear();
      const lectures: ((donnees: DonneesReferentiel) => void)[] = [];
      TestBed.configureTestingModule({
        providers: [
          provideRouter([{ path: '**', children: [] }]),
          { provide: ReferentielApi, useValue: { charger: () => new Promise<DonneesReferentiel>((ok) => lectures.push(ok)) } },
          {
            provide: AuthApi,
            useValue: {
              connecter: (email: string) => Promise.resolve({ valeur: email, expiration: '2099-01-01T00:00:00Z' }),
              moi: (jeton: string) => Promise.resolve({ id: jeton, email: jeton, role: 'Directeur', siteId: null }),
            },
          },
        ],
      });
      return { session: TestBed.inject(Session), referentiel: TestBed.inject(Referentiel), lectures };
    }

    afterEach(() => sessionStorage.clear());

    it('oublie les sites du centre précédent et relit ceux du nouveau', async () => {
      const { session, referentiel, lectures } = monterDeuxCentres();
      await session.connecter('a@centre-a.cm', 'x');
      const premiere = referentiel.charger();
      lectures[0]({ sites: [site('a', 'Biyem-Assi')], langues: [], tarifs: [] });
      await premiere;
      expect(TestBed.inject(SiteCourant).id()).toBe('a');

      session.deconnecter();
      expect(referentiel.sites()).toEqual([]);

      await session.connecter('b@centre-b.cm', 'x');
      expect(referentiel.sites()).toEqual([]);
      const seconde = referentiel.charger();
      expect(lectures.length).toBe(2);
      lectures[1]({ sites: [site('b', 'Akwa')], langues: [], tarifs: [] });
      await seconde;
      expect(referentiel.sites().map((s) => s.nom)).toEqual(['Akwa']);
      expect(TestBed.inject(SiteCourant).id()).toBe('b');
    });

    it('ignore la réponse du centre précédent si elle arrive après le changement de compte', async () => {
      const { session, referentiel, lectures } = monterDeuxCentres();
      await session.connecter('a@centre-a.cm', 'x');
      const premiere = referentiel.charger();
      session.deconnecter();
      await session.connecter('b@centre-b.cm', 'x');
      const seconde = referentiel.charger();

      lectures[1]({ sites: [site('b', 'Akwa')], langues: [], tarifs: [] });
      await seconde;
      lectures[0]({ sites: [site('a', 'Biyem-Assi')], langues: [], tarifs: [] });
      await premiere;

      expect(referentiel.sites().map((s) => s.nom)).toEqual(['Akwa']);
    });
  });
});
