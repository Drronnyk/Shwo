import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Langue } from '../../core/modeles';
import { OngletNiveaux } from './onglet-niveaux';

const espagnol = (): Langue => ({
  id: 'es-1',
  nom: 'Espagnol',
  code: 'es',
  drapeau: 'es',
  couleur: '#6439d2',
  description: null,
  fraisInscription: 10000,
  niveaux: [
    { niveau: 'A1', dureeSemaines: 12 },
    { niveau: 'A2', dureeSemaines: 12 },
  ],
  sitesActifs: ['akwa'],
});

@Component({
  imports: [OngletNiveaux],
  template: `<shwo-onglet-niveaux [langue]="langue()" [peutModifier]="true" />`,
})
class Hote {
  readonly langue = signal(espagnol());
}

describe('Onglet Niveaux', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
  });

  const caseDe = (el: HTMLElement, niveau: string) =>
    [...el.querySelectorAll<HTMLLIElement>('.niveau')]
      .find((li) => li.textContent?.includes(niveau))!
      .querySelector<HTMLInputElement>('input[type="checkbox"]')!;

  it('garde un niveau décoché quand le référentiel se recharge sans changement', async () => {
    const fixture = TestBed.createComponent(Hote);
    fixture.detectChanges();
    await fixture.whenStable();
    const el = fixture.nativeElement as HTMLElement;

    const a2 = caseDe(el, 'A2');
    a2.click();
    fixture.detectChanges();
    expect(caseDe(el, 'A2').checked).toBe(false);

    // Le référentiel rend un nouvel objet Langue, identique : la saisie ne doit pas sauter.
    fixture.componentInstance.langue.set(espagnol());
    fixture.detectChanges();
    await fixture.whenStable();

    expect(caseDe(el, 'A2').checked).toBe(false);
    expect(el.querySelector<HTMLButtonElement>('.niveaux__actions button')!.disabled).toBe(false);
  });

  it('repart du serveur quand ses niveaux ont vraiment changé', async () => {
    const fixture = TestBed.createComponent(Hote);
    fixture.detectChanges();
    await fixture.whenStable();
    const el = fixture.nativeElement as HTMLElement;

    caseDe(el, 'A2').click();
    fixture.detectChanges();

    fixture.componentInstance.langue.set({ ...espagnol(), niveaux: [{ niveau: 'B1', dureeSemaines: 16 }] });
    fixture.detectChanges();
    await fixture.whenStable();

    expect(caseDe(el, 'A2').checked).toBe(false);
    expect(caseDe(el, 'A1').checked).toBe(false);
    expect(caseDe(el, 'B1').checked).toBe(true);
  });
});
