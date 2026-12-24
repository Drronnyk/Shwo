import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { Langue } from '../../core/modeles';
import { SectionNiveaux } from './section-niveaux';

const ALLEMAND: Langue = {
  id: 'l1', nom: 'Allemand', code: 'de', drapeau: 'de', couleur: '#6439d2', description: null, fraisInscription: 0,
  niveaux: [{ niveau: 'A1', dureeSemaines: 12, description: 'Se présenter.' }], sitesActifs: ['s1'],
};
const ANGLAIS: Langue = { ...ALLEMAND, id: 'l2', nom: 'Anglais', code: 'en', niveaux: [{ niveau: 'B1', dureeSemaines: 16 }] };

describe('Paramètres › Langues et niveaux', () => {
  let serveur: HttpTestingController;

  beforeAll(() => {
    HTMLDialogElement.prototype.showModal = function (this: HTMLDialogElement) {
      this.setAttribute('open', '');
    };
    HTMLDialogElement.prototype.close = function (this: HTMLDialogElement) {
      this.removeAttribute('open');
      this.dispatchEvent(new Event('close'));
    };
  });

  function repondre(langues: Langue[]): void {
    serveur.expectOne('/api/sites').flush([{ id: 's1', nom: 'Akwa', ville: 'Douala' }]);
    serveur.expectOne('/api/langues').flush(langues);
    serveur.expectOne('/api/tarifs').flush([]);
  }

  async function ouvrir(langues = [ALLEMAND, ANGLAIS]) {
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
    serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(SectionNiveaux);
    const element: HTMLElement = fixture.nativeElement;
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
      // L'onglet Niveaux lit le catalogue, pour les livres compris dans les frais.
      serveur.match('/api/documents').forEach((r) => r.flush([]));
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    await attendre();
    repondre(langues);
    await attendre();
    const description = (niveau: string) =>
      element.querySelector<HTMLInputElement>(`[aria-label="Description du niveau ${niveau}"]`);
    const decrire = async (niveau: string, texte: string) => {
      description(niveau)!.value = texte;
      description(niveau)!.dispatchEvent(new Event('input'));
      await attendre();
    };
    const langue = async (nom: string) => {
      Array.from(element.querySelectorAll<HTMLButtonElement>('.langues button')).find((b) => b.textContent!.includes(nom))!.click();
      await attendre();
    };
    return { element, attendre, description, decrire, langue };
  }

  afterEach(() => serveur.verify());

  it('montre les niveaux de la première langue, puis ceux de la langue choisie', async () => {
    const { description, langue } = await ouvrir();
    expect(description('A1')!.value).toBe('Se présenter.');
    expect(description('B1')).toBeNull();

    await langue('Anglais');

    expect(description('A1')).toBeNull();
    expect(description('B1')!.value).toBe('');
  });

  it('enregistre la description avec la durée', async () => {
    const { element, attendre, decrire } = await ouvrir();

    await decrire('A1', '  Saluer et se présenter. ');
    element.querySelector<HTMLButtonElement>('.confirmer button')!.click();
    await attendre();

    const requete = serveur.expectOne('/api/langues/l1/niveaux');
    expect(requete.request.body).toEqual({
      niveaux: [{ niveau: 'A1', dureeSemaines: 12, description: 'Saluer et se présenter.', livresCompris: [] }],
    });
    requete.flush(ALLEMAND);
    await attendre();
    repondre([ALLEMAND, ANGLAIS]);
  });

  it('demande avant de changer de langue quand la saisie n’est pas enregistrée', async () => {
    const { element, attendre, description, decrire, langue } = await ouvrir();
    await decrire('A1', 'Autre texte');

    await langue('Anglais');
    expect(description('A1')!.value).toBe('Autre texte');

    element.querySelector<HTMLButtonElement>('.alerte-saisie__abandonner')!.click();
    await attendre();
    expect(description('B1')).not.toBeNull();
  });

  it('mène à l’écran Langues quand il n’y en a aucune', async () => {
    const { element } = await ouvrir([]);

    expect(element.querySelector('.etat a')!.getAttribute('href')).toBe('/langues');
  });
});
