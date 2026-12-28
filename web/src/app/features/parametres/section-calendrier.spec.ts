import { LOCALE_ID } from '@angular/core';
import { registerLocaleData } from '@angular/common';
import localeFr from '@angular/common/locales/fr';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { monterConfirmation } from '../../shared/ui/confirmation-essais';
import { SectionCalendrier } from './section-calendrier';

registerLocaleData(localeFr);

function saisir(element: HTMLElement, selecteur: string, valeur: string): void {
  const champ = element.querySelector<HTMLInputElement>(selecteur)!;
  champ.value = valeur;
  champ.dispatchEvent(new Event('input'));
}

describe('Paramètres › Calendrier', () => {
  let serveur: HttpTestingController;

  async function ouvrir() {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: LOCALE_ID, useValue: 'fr' }],
    });
    serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(SectionCalendrier);
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    fixture.detectChanges();
    await attendre();
    return { element: fixture.nativeElement as HTMLElement, attendre };
  }

  afterEach(() => serveur.verify());

  it('règle le calendrier : jours fériés de l’année, fermeture, suppression', async () => {
    const { element, attendre } = await ouvrir();
    const annee = new Date().getFullYear();
    const noms = () => Array.from(element.querySelectorAll('.jour__nom')).map((n) => n.textContent);
    const bouton = (texte: string) => Array.from(element.querySelectorAll('button')).find((b) => b.textContent!.includes(texte))!;
    const noel = { id: 'j1', nom: 'Noël', debut: `${annee}-12-25`, fin: `${annee}-12-25` };
    serveur.expectOne('/api/jours-fermes').flush([]);
    await attendre();
    expect(element.textContent).toContain(`Aucun jour fermé en ${annee}`);

    bouton('Ajouter les jours fériés').click();
    const feries = serveur.expectOne('/api/jours-fermes/feries');
    expect(feries.request.body).toEqual({ annee });
    feries.flush([noel]);
    await attendre();
    expect(noms()).toEqual(['Noël']);

    bouton('Nouvelle fermeture').click();
    await attendre();
    saisir(element, '#jour-nom', 'Congés');
    saisir(element, '#jour-debut', `${annee}-08-10`);
    saisir(element, '#jour-fin', `${annee}-08-01`);
    element.querySelector<HTMLFormElement>('.saisie')!.dispatchEvent(new Event('submit'));
    await attendre();
    expect(element.textContent).toContain('La fin est avant le début');
    saisir(element, '#jour-fin', '');
    element.querySelector<HTMLFormElement>('.saisie')!.dispatchEvent(new Event('submit'));
    const creation = serveur.expectOne({ url: '/api/jours-fermes', method: 'POST' });
    expect(creation.request.body).toEqual({ nom: 'Congés', debut: `${annee}-08-10`, fin: null });
    creation.flush({ id: 'j2', nom: 'Congés', debut: `${annee}-08-10`, fin: `${annee}-08-10` });
    await attendre();
    expect(noms()).toEqual(['Congés', 'Noël']);

    const popup = monterConfirmation();
    element.querySelector<HTMLButtonElement>('button[aria-label="Actions pour Congés"]')!.click();
    await attendre();
    bouton('Supprimer').click();
    await popup.attendre();
    expect(popup.texte()).toContain('supprimer « Congés » du calendrier ?');
    serveur.expectNone('/api/jours-fermes/j2');
    await popup.valider();
    serveur.expectOne({ url: '/api/jours-fermes/j2', method: 'DELETE' }).flush(null);
    await attendre();
    expect(noms()).toEqual(['Noël']);

    element.querySelector<HTMLButtonElement>('button[aria-label="Année suivante"]')!.click();
    await attendre();
    expect(noms()).toEqual([]);
  });
});
