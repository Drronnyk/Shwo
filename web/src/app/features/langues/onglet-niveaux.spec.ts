import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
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
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
  });

  /** Le catalogue se lit à l'ouverture : whenStable() l'attendrait sans fin. */
  const repondreDocuments = async (fixture: { whenStable(): Promise<unknown>; detectChanges(): void }) => {
    TestBed.inject(HttpTestingController).expectOne('/api/documents').flush([
      { id: 'd1', titre: 'Aula A1', langueId: 'es-1', niveau: 'A1', prix: 9000, actif: true, stocks: [] },
      { id: 'd2', titre: 'Aula A2', langueId: 'es-1', niveau: 'A2', prix: 9000, actif: true, stocks: [] },
      { id: 'd3', titre: 'Dictionnaire', langueId: null, niveau: null, prix: 5000, actif: true, stocks: [] },
    ]);
    await fixture.whenStable();
    fixture.detectChanges();
  };

  const caseDe = (el: HTMLElement, niveau: string) =>
    [...el.querySelectorAll<HTMLLIElement>('.niveau')]
      .find((li) => li.textContent?.includes(niveau))!
      .querySelector<HTMLInputElement>('input[type="checkbox"]')!;

  it('garde un niveau décoché quand le référentiel se recharge sans changement', async () => {
    const fixture = TestBed.createComponent(Hote);
    fixture.detectChanges();
    await repondreDocuments(fixture);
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
    expect(el.querySelector<HTMLButtonElement>('button')!.disabled).toBe(false);
  });

  it('repart du serveur quand ses niveaux ont vraiment changé', async () => {
    const fixture = TestBed.createComponent(Hote);
    fixture.detectChanges();
    await repondreDocuments(fixture);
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

  it('propose d’avance le livre du niveau, et refuse une case cochée sans livre', async () => {
    const fixture = TestBed.createComponent(Hote);
    fixture.detectChanges();
    await repondreDocuments(fixture);
    const el = fixture.nativeElement as HTMLElement;
    const a1 = el.querySelector<HTMLLIElement>('.niveau')!;
    const livres = () => [...a1.querySelectorAll<HTMLInputElement>('.niveau__choix input')];
    const enregistrer = () => [...el.querySelectorAll('button')].find((b) => b.textContent!.includes('Enregistrer'))!.click();

    a1.querySelector<HTMLInputElement>('.niveau__livre input')!.click();
    fixture.detectChanges();
    expect([...a1.querySelectorAll('.niveau__choix label')].map((l) => l.textContent!.trim())).toEqual(['Aula A1', 'Dictionnaire']);
    expect(livres().map((c) => c.checked)).toEqual([true, false]);

    livres()[0].click();
    fixture.detectChanges();
    enregistrer();
    fixture.detectChanges();
    expect(el.querySelector('[role="alert"]')!.textContent).toContain('Choisissez le livre compris au niveau A1');

    livres()[0].click();
    fixture.detectChanges();
    enregistrer();
    const envoi = TestBed.inject(HttpTestingController).expectOne('/api/langues/es-1/niveaux');
    expect(envoi.request.body.niveaux.map((n: { livresCompris: string[] }) => n.livresCompris)).toEqual([['d1'], []]);
  });
});
