import { TestBed } from '@angular/core/testing';
import { FicheOuverte } from './fiche-ouverte';

describe('Fiche ouverte', () => {
  it('ouvre une fiche en consultation par défaut, puis la ferme', () => {
    const fiche = TestBed.inject(FicheOuverte);
    fiche.ouvrir('apprenant', 'a1');
    expect(fiche.demande()).toEqual({ type: 'apprenant', id: 'a1', edition: false });

    fiche.fermer();
    expect(fiche.demande()).toBeNull();
  });

  it('ouvre une fiche en modification, et signale les changements aux listes', () => {
    const fiche = TestBed.inject(FicheOuverte);
    fiche.ouvrir('membre', 'm1', { edition: true });
    expect(fiche.demande()!.edition).toBe(true);

    fiche.signalerChangement();
    expect(fiche.version()).toBe(1);
  });
});
