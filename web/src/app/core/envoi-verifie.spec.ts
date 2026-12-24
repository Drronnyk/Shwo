import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { Connexion } from './connexion';
import { DELAI_SECONDE_LECTURE_MS, EnvoiPerdu, EnvoiVerifie } from './envoi-verifie';

interface Paiement { id: string; montant: number }

describe('EnvoiVerifie', () => {
  const COUPURE = new HttpErrorResponse({ status: 0 });
  const ANCIEN = { id: 'p1', montant: 20000 };
  const NOUVEAU = { id: 'p2', montant: 20000 };

  function preparer(lectures: (Paiement[] | HttpErrorResponse)[], envoi: () => Promise<string>) {
    TestBed.configureTestingModule({ providers: [{ provide: Connexion, useValue: { retour: () => Promise.resolve() } }] });
    const envoyer = vi.fn(envoi);
    const interrompu = vi.fn();
    const executer = () =>
      TestBed.inject(EnvoiVerifie).executer<Paiement, string>({
        lire: () => {
          const lecture = lectures.shift()!;
          return Array.isArray(lecture) ? Promise.resolve(lecture) : Promise.reject(lecture);
        },
        envoyer,
        estLeMeme: (p) => p.montant === 20000,
        retrouver: (p) => p.id,
        interrompu,
      });
    return { executer, envoyer, interrompu };
  }

  beforeEach(() => vi.useFakeTimers());
  afterEach(() => vi.useRealTimers());

  it('rend la réponse du serveur quand tout va bien', async () => {
    const { executer, interrompu } = preparer([[]], () => Promise.resolve('p2'));
    expect(await executer()).toBe('p2');
    expect(interrompu).not.toHaveBeenCalled();
  });

  it('retrouve le nouvel envoi, sans le confondre avec un ancien identique', async () => {
    const { executer, envoyer } = preparer([[ANCIEN], COUPURE, [ANCIEN, NOUVEAU]], () => Promise.reject(COUPURE));
    expect(await executer()).toBe('p2');
    expect(envoyer).toHaveBeenCalledTimes(1);
  });

  it('ne déclare l’envoi perdu qu’après une seconde lecture', async () => {
    const { executer } = preparer([[ANCIEN], [ANCIEN], [ANCIEN]], () => Promise.reject(COUPURE));
    const resultat = expect(executer()).rejects.toBeInstanceOf(EnvoiPerdu);
    await vi.advanceTimersByTimeAsync(DELAI_SECONDE_LECTURE_MS);
    await resultat;
  });

  it('n’envoie rien si la connexion est déjà coupée', async () => {
    const { executer, envoyer } = preparer([COUPURE], () => Promise.resolve('p2'));
    await expect(executer()).rejects.toBe(COUPURE);
    expect(envoyer).not.toHaveBeenCalled();
  });

  it('laisse passer un refus de l’API sans rien vérifier', async () => {
    const refus = new HttpErrorResponse({ status: 400, error: { title: 'Montant invalide', status: 400 } });
    const { executer, interrompu } = preparer([[]], () => Promise.reject(refus));
    await expect(executer()).rejects.toBe(refus);
    expect(interrompu).not.toHaveBeenCalled();
  });
});
