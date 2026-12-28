import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Forfait } from '../../core/modeles';
import { monterConfirmation } from '../../shared/ui/confirmation-essais';
import { imiterLesDialogues } from '../../shared/ui/dialogue-essais';
import { ForfaitsPlateforme } from './forfaits';

const URL = '/api/plateforme/forfaits';
const ESSENTIEL: Forfait = {
  id: 'f1', nom: 'Essentiel', pourQui: 'Pour démarrer', prixMensuelFcfa: 15000, prixImportFcfa: null,
  limites: { etudiants: 100, comptes: 5, emplacements: 1, emailsParMois: 500, smsParMois: 0 },
  support: 'Support par e-mail', misEnAvant: false, publie: true,
};
const RESEAU: Forfait = {
  ...ESSENTIEL, id: 'f2', nom: 'Réseau', prixMensuelFcfa: null, publie: false,
  limites: { ...ESSENTIEL.limites, etudiants: null },
};

describe('Onglet Forfaits et tarifs de la plateforme', () => {
  beforeAll(imiterLesDialogues);

  let serveur: HttpTestingController;

  async function ouvrir() {
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
    serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(ForfaitsPlateforme);
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
      await fixture.whenStable();
      fixture.detectChanges();
    };
    fixture.detectChanges();
    serveur.expectOne(URL).flush([ESSENTIEL, RESEAU]);
    await attendre();
    const element: HTMLElement = fixture.nativeElement;
    const cartes = () => [...element.querySelectorAll<HTMLElement>('.forfait')];
    const cliquer = async (texte: string, dans: HTMLElement = element) => {
      [...dans.querySelectorAll('button')].find((b) => b.textContent!.trim() === texte)!.click();
      await attendre();
    };
    /** Une action du menu ⋮ d'une carte. */
    const choisir = async (carte: number, action: string) => {
      cartes()[carte].querySelector<HTMLButtonElement>('.menu-ligne__bouton')!.click();
      await attendre();
      await cliquer(action, cartes()[carte]);
    };
    const saisir = (id: string, valeur: string) => {
      const champ = element.querySelector<HTMLInputElement>(`#${id}`)!;
      champ.value = valeur;
      champ.dispatchEvent(new Event('input'));
    };
    const enregistrer = async () => {
      element.querySelector('#formulaire-forfait')!.dispatchEvent(new Event('submit'));
      await attendre();
    };
    return { element, attendre, cartes, cliquer, choisir, saisir, enregistrer };
  }

  afterEach(() => serveur.verify());

  it('montre chaque forfait comme le visiteur le lira, et s’il est publié', async () => {
    const { cartes } = await ouvrir();
    const [essentiel, reseau] = cartes().map((c) => c.textContent!.replace(/\s+/g, ' '));

    expect(essentiel).toContain('15 000 FCFA par mois');
    expect(essentiel).toContain('Publié');
    expect(reseau).toContain('Prix sur demande');
    expect(reseau).toContain('Étudiants illimités');
    expect(reseau).toContain('Masqué');
  });

  it('modifie le prix et les limites, un prix vide redevenant « sur demande »', async () => {
    const { element, attendre, cartes, cliquer, saisir, enregistrer } = await ouvrir();

    await cliquer('Modifier', cartes()[0]);
    saisir('forfait-prix', '');
    saisir('forfait-import', '25000');
    saisir('limite-comptes', '8');
    element.querySelector<HTMLInputElement>('.limite input[type="checkbox"]')!.click();
    await enregistrer();

    const requete = serveur.expectOne(`${URL}/f1`);
    expect(requete.request.method).toBe('PUT');
    expect(requete.request.body).toEqual({
      nom: 'Essentiel', pourQui: 'Pour démarrer', support: 'Support par e-mail', misEnAvant: false, publie: true,
      prixMensuelFcfa: null, prixImportFcfa: 25000,
      limites: { etudiants: null, comptes: 8, emplacements: 1, emailsParMois: 500, smsParMois: 0 },
    });
    requete.flush([{ ...ESSENTIEL, prixMensuelFcfa: null }, RESEAU]);
    await attendre();

    expect(element.querySelector('#formulaire-forfait')).toBeNull();
    expect(cartes()[0].textContent).toContain('Prix sur demande');
  });

  it('refuse une limite vide ou un prix à virgule sans appeler le serveur', async () => {
    const { element, cliquer, cartes, saisir, enregistrer } = await ouvrir();

    await cliquer('Modifier', cartes()[0]);
    saisir('limite-etudiants', '');
    saisir('forfait-prix', '1500.5');
    await enregistrer();

    expect(element.textContent).toContain('ou cochez « Illimité »');
    expect(element.textContent).toContain('sans centimes');
  });

  it('publie un forfait masqué et change l’ordre', async () => {
    const { attendre, cartes, choisir } = await ouvrir();

    const popup = monterConfirmation();
    await choisir(1, 'Publier');
    serveur.expectNone(`${URL}/f2`);
    await popup.valider();
    const publication = serveur.expectOne(`${URL}/f2`);
    expect(publication.request.body).toMatchObject({ nom: 'Réseau', publie: true });
    publication.flush([ESSENTIEL, { ...RESEAU, publie: true }]);
    await attendre();
    expect(cartes()[1].textContent).toContain('Publié');

    await choisir(1, 'Placer avant');
    const ordre = serveur.expectOne(`${URL}/ordre`);
    expect(ordre.request.body).toEqual({ ids: ['f2', 'f1'] });
    ordre.flush([RESEAU, ESSENTIEL]);
    await attendre();
    expect(cartes()[0].textContent).toContain('Réseau');
  });

  it('ne supprime qu’après confirmation', async () => {
    const { attendre, cartes, choisir } = await ouvrir();

    const popup = monterConfirmation();
    await choisir(1, 'Supprimer');
    serveur.expectNone(`${URL}/f2`);
    await popup.valider();
    const requete = serveur.expectOne(`${URL}/f2`);
    expect(requete.request.method).toBe('DELETE');
    requete.flush([ESSENTIEL]);
    await attendre();

    expect(cartes()).toHaveLength(1);
  });
});
