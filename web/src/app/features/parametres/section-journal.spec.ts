import { LOCALE_ID } from '@angular/core';
import { registerLocaleData } from '@angular/common';
import localeFr from '@angular/common/locales/fr';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SectionJournal } from './section-journal';

registerLocaleData(localeFr);

const ligne = (id: string, le: string, texte: string, categorie = 'Argent') => ({ id, le, categorie, auteur: 'awa@shwo.cm', texte });

describe('Paramètres › Journal d’activité', () => {
  let serveur: HttpTestingController;

  async function ouvrir() {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: LOCALE_ID, useValue: 'fr' }],
    });
    serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(SectionJournal);
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    await attendre();
    const element = fixture.nativeElement as HTMLElement;
    const textes = () => Array.from(element.querySelectorAll('.action__texte')).map((t) => t.textContent);
    const bouton = (texte: string) => Array.from(element.querySelectorAll('button')).find((b) => b.textContent!.includes(texte))!;
    return { element, attendre, textes, bouton };
  }

  afterEach(() => serveur.verify());

  it('range les actions par jour et lit la suite sans répéter une ligne', async () => {
    const { element, attendre, textes, bouton } = await ouvrir();
    serveur.expectOne('/api/journal?page=1').flush({
      entrees: [ligne('3', '2026-12-24T10:00:00', 'Vente'), ligne('2', '2026-12-24T09:05:00', 'Paiement')],
      suite: true,
    });
    await attendre();
    expect(element.querySelectorAll('.journee')).toHaveLength(1);
    expect(element.textContent).toContain('jeudi 24 décembre 2026');
    expect(element.textContent).toContain('09:05');
    expect(element.textContent).toContain('awa@shwo.cm');

    bouton('Voir plus ancien').click();
    serveur.expectOne('/api/journal?page=2').flush({
      entrees: [ligne('2', '2026-12-24T09:05:00', 'Paiement'), ligne('1', '2026-12-23T09:00:00', 'Relance')],
      suite: false,
    });
    await attendre();
    expect(textes()).toEqual(['Vente', 'Paiement', 'Relance']);
    expect(element.querySelectorAll('.journee')).toHaveLength(2);
    expect(bouton('Voir plus ancien')).toBeUndefined();
  });

  it('filtre, et ignore la réponse d’un filtre déjà quitté', async () => {
    const { element, attendre, textes, bouton } = await ouvrir();
    const tout = serveur.expectOne('/api/journal?page=1');
    bouton('Accès').click();
    serveur.expectOne('/api/journal?categorie=Acces&page=1').flush({ entrees: [ligne('5', '2026-12-24T10:00:00', 'Compte créé', 'Acces')], suite: false });
    tout.flush({ entrees: [ligne('4', '2026-12-24T10:00:00', 'Paiement')], suite: true });
    await attendre();
    expect(textes()).toEqual(['Compte créé']);
    expect(bouton('Accès').getAttribute('aria-pressed')).toBe('true');

    bouton('Réglages').click();
    serveur.expectOne('/api/journal?categorie=Reglages&page=1').flush({ entrees: [], suite: false });
    await attendre();
    expect(element.textContent).toContain('Rien à afficher');
  });
});
