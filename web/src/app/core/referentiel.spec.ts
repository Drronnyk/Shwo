import { TestBed } from '@angular/core/testing';
import { DonneesReferentiel, ReferentielApi } from './api/referentiel-api';
import { Referentiel } from './referentiel';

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
});
