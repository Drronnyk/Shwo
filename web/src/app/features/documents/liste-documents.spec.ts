import { registerLocaleData } from '@angular/common';
import localeFr from '@angular/common/locales/fr';
import { LOCALE_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { monterConfirmation } from '../../shared/ui/confirmation-essais';
import { ListeDocuments } from './liste-documents';

registerLocaleData(localeFr);

const AKWA = { id: 's1', nom: 'Akwa', ville: 'Douala', adresse: null, telephone: null, responsableId: null, actif: true, horaires: [] };
const BASTOS = { id: 's2', nom: 'Bastos', ville: 'Yaoundé', adresse: null, telephone: null, responsableId: null, actif: true, horaires: [] };
const ALLEMAND = {
  id: 'l1', nom: 'Allemand', code: 'de', drapeau: 'de', couleur: '#000000', description: null, fraisInscription: 10000,
  niveaux: [{ niveau: 'A1', dureeSemaines: 12 }, { niveau: 'A2', dureeSemaines: 12 }], sitesActifs: ['s1', 's2'],
};
const MENSCHEN = {
  id: 'd1', titre: 'Menschen A1', langueId: 'l1', niveau: 'A1', prix: 15000, actif: true,
  stocks: [{ siteId: 's1', quantite: 12 }, { siteId: 's2', quantite: 1 }],
};
const DICTIONNAIRE = { id: 'd2', titre: 'Dictionnaire bilingue', langueId: null, niveau: null, prix: 8000, actif: true, stocks: [] };
const ANCIEN = { id: 'd3', titre: 'Ancien manuel', langueId: null, niveau: null, prix: 5000, actif: false, stocks: [] };

describe('Onglet Documents', () => {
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

  async function ouvrir(role: 'Directeur' | 'Secretaire') {
    sessionStorage.setItem(
      'shwo.session',
      JSON.stringify({
        jeton: { valeur: 'j', expiration: new Date(Date.now() + 86_400_000).toISOString() },
        utilisateur: { id: 'u1', email: 'a@shwo.cm', role, siteId: role === 'Directeur' ? null : 's1' },
      }),
    );
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: LOCALE_ID, useValue: 'fr' }],
    });
    serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(ListeDocuments);
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    await attendre();
    serveur.expectOne('/api/sites').flush([AKWA, BASTOS]);
    serveur.expectOne('/api/langues').flush([ALLEMAND]);
    serveur.expectOne('/api/tarifs').flush([]);
    serveur.expectOne('/api/documents').flush([MENSCHEN, DICTIONNAIRE, ANCIEN]);
    await attendre();
    const element = fixture.nativeElement as HTMLElement;
    const texte = (el: Element = element) => el.textContent!.replace(/\s+/g, ' ');
    const bouton = (libelle: string) =>
      Array.from(element.querySelectorAll<HTMLButtonElement>('button')).find((b) => b.textContent!.includes(libelle))!;
    const saisir = async (selecteur: string, valeur: string) => {
      const champ = element.querySelector<HTMLInputElement | HTMLSelectElement>(selecteur)!;
      champ.value = valeur;
      // Comme un vrai navigateur : « input » à la frappe, puis « change », qui remonte jusqu'aux parents.
      champ.dispatchEvent(new Event('input', { bubbles: true }));
      champ.dispatchEvent(new Event('change', { bubbles: true }));
      await attendre();
    };
    const lignes = () => Array.from(element.querySelectorAll<HTMLElement>('.liste__tableau tbody tr'));
    const onglet = async (libelle: string) => {
      Array.from(element.querySelectorAll<HTMLButtonElement>('.panneau__onglet')).find((o) => o.textContent!.includes(libelle))!.click();
      await attendre();
    };
    return { element, attendre, texte, bouton, saisir, lignes, onglet };
  }

  afterEach(() => {
    serveur.verify();
    sessionStorage.clear();
  });

  it('montre à la secrétaire le stock de son site, sans les documents retirés ni le bouton de création', async () => {
    const { element, lignes, texte, bouton } = await ouvrir('Secretaire');

    const textes = lignes().map((l) => texte(l));
    expect(textes).toHaveLength(2);
    expect(textes[0]).toContain('Dictionnaire bilingue');
    expect(textes[0]).toContain('Document général');
    expect(textes[0]).toContain('Aucun exemplaire');
    expect(textes[0]).toContain('Épuisé');
    expect(textes[1]).toContain('Menschen A1');
    expect(textes[1]).toContain('Allemand A1');
    expect(textes[1]).toMatch(/15 000 ?FCFA/);
    expect(textes[1]).toContain('12 exemplaires');
    expect(textes[1]).toContain('En stock');
    const chiffres = Array.from(element.querySelectorAll('.indicateur__textes')).map((i) => texte(i).trim());
    expect(chiffres).toEqual(['En vente2', 'Stock bas0', 'Épuisés1', 'Retirés1']);
    expect(bouton('Nouveau document')).toBeUndefined();
    // Une seule action pour elle : un bouton direct, sans menu à dérouler.
    expect(bouton('Actions')).toBeUndefined();
    expect(bouton('Vendre un document').disabled).toBe(false);
  });

  it('réunit la vente et la création du directeur dans le bouton « Actions »', async () => {
    const { element, bouton, attendre } = await ouvrir('Directeur');
    expect(bouton('Vendre un document')).toBeUndefined();
    expect(bouton('Nouveau document')).toBeUndefined();

    bouton('Actions').click();
    await attendre();
    const choix = Array.from(element.querySelectorAll('[role="menuitem"]')).map((c) => c.textContent!.trim());
    expect(choix).toEqual(['Vendre un document', 'Nouveau document']);

    bouton('Vendre un document').click();
    await attendre();
    serveur.match(() => true);
    expect(element.querySelector('[role="menu"]')).toBeNull();
    expect(element.querySelector('shwo-panneau-vente')).not.toBeNull();
  });

  it('cherche par titre ou par langue, et filtre d’un clic sur un indicateur', async () => {
    const { element, lignes, bouton, saisir, attendre } = await ouvrir('Secretaire');

    await saisir('input[type="search"]', 'allem');
    expect(lignes()).toHaveLength(1);

    await saisir('input[type="search"]', '');
    bouton('Retirés').click();
    await attendre();
    expect(lignes()).toHaveLength(1);
    expect(lignes()[0].textContent).toContain('Ancien manuel');
    // Le menu « État » dit la même chose que l'indicateur.
    expect(element.querySelector<HTMLSelectElement>('select[name="vue"]')!.value).toBe('Retires');

    bouton('Réinitialiser').click();
    await attendre();
    expect(lignes()).toHaveLength(2);
  });

  it('met en stock les exemplaires reçus dans le site de la secrétaire', async () => {
    const { element, lignes, texte, bouton, onglet, saisir, attendre } = await ouvrir('Secretaire');

    bouton('Menschen A1').click();
    await attendre();
    serveur.expectOne('/api/documents/d1/sorties').flush([{ siteId: 's1', vendus: 3, remis: 5, aRemettre: 2 }]);
    serveur.expectOne('/api/documents/d1/mouvements').flush([
      { id: 'm1', siteId: 's1', type: 'Entree', quantite: 12, le: '2027-03-22T09:00:00Z', stockApres: 12 },
    ]);
    await attendre();
    expect(texte()).toContain('Stock à Akwa');
    await onglet('Historique');
    expect(texte()).toContain('+12 reçus');
    await onglet('Stock');
    // La secrétaire ne voit pas le détail des autres sites.
    expect(element.querySelector('.par-site')).toBeNull();

    await saisir('#entree-quantite', '8');
    const popup = monterConfirmation();
    bouton('Mettre en stock').click();
    await popup.attendre();
    expect(popup.texte()).toContain('ajouter 8 exemplaires de « Menschen A1 » au stock de Akwa ?');
    await popup.valider();
    const requete = serveur.expectOne('/api/documents/d1/stock');
    expect(requete.request.body).toEqual({ siteId: 's1', quantite: 8 });
    requete.flush({ ...MENSCHEN, stocks: [{ siteId: 's1', quantite: 20 }] });
    await attendre();
    serveur.expectOne('/api/documents/d1/sorties').flush([{ siteId: 's1', vendus: 3, remis: 5, aRemettre: 2 }]);
    serveur.expectOne('/api/documents/d1/mouvements').flush([]);
    await attendre();

    expect(texte(element.querySelector('.stock-site')!)).toContain('20 exemplaires');
    expect(texte(element.querySelector('.stock-site')!)).toMatch(/Vendus ?3 ?Remis avec les frais ?5 ?À remettre ?2/);
    expect(texte(lignes()[1])).toContain('20 exemplaires');
  });

  it('refuse une quantité nulle sans appeler l’API', async () => {
    const { texte, bouton, saisir, attendre } = await ouvrir('Secretaire');

    bouton('Menschen A1').click();
    await attendre();
    serveur.expectOne('/api/documents/d1/sorties').flush([{ siteId: 's1', vendus: 3, remis: 5, aRemettre: 2 }]);
    serveur.expectOne('/api/documents/d1/mouvements').flush([]);
    await attendre();

    await saisir('#entree-quantite', '0');
    bouton('Mettre en stock').click();
    await attendre();

    expect(texte()).toContain('Saisissez un nombre entier d’exemplaires, de 1 à 10');
  });

  it('montre au directeur le stock de chaque site', async () => {
    const { element, texte, bouton, attendre } = await ouvrir('Directeur');

    bouton('Menschen A1').click();
    await attendre();
    serveur.expectOne('/api/documents/d1/sorties').flush([{ siteId: 's1', vendus: 3, remis: 5, aRemettre: 2 }]);
    serveur.expectOne('/api/documents/d1/mouvements').flush([]);
    await attendre();

    const sites = Array.from(element.querySelectorAll('.par-site li')).map((li) =>
      Array.from(li.children).map((c) => c.textContent!.trim()),
    );
    expect(sites).toEqual([
      ['AkwaVendus : 3 · Remis : 5 · À remettre : 2', '12 exemplaires', 'En stock'],
      ['BastosVendus : 0 · Remis : 0', '1 exemplaire', 'Stock bas'],
    ]);
  });

  it('ouvre directement la modification depuis le menu de la ligne', async () => {
    const { element, bouton, attendre } = await ouvrir('Directeur');

    element.querySelector<HTMLElement>('button[aria-label="Actions pour Menschen A1"]')!.click();
    await attendre();
    bouton('Modifier').click();
    await attendre();
    serveur.expectOne('/api/documents/d1/sorties').flush([{ siteId: 's1', vendus: 3, remis: 5, aRemettre: 2 }]);
    serveur.expectOne('/api/documents/d1/mouvements').flush([]);
    await attendre();

    expect(element.querySelector<HTMLInputElement>('#document-titre')!.value).toBe('Menschen A1');
  });

  it('ne retire un document du catalogue qu’après confirmation', async () => {
    const { bouton, onglet, attendre } = await ouvrir('Directeur');
    bouton('Menschen A1').click();
    await attendre();
    serveur.expectOne('/api/documents/d1/sorties').flush([]);
    serveur.expectOne('/api/documents/d1/mouvements').flush([]);
    await attendre();
    await onglet('Informations');

    const popup = monterConfirmation();
    bouton('Retirer du catalogue').click();
    await popup.attendre();
    serveur.expectNone('/api/documents/d1/retrait');
    await popup.valider();
    serveur.expectOne('/api/documents/d1/retrait').flush({ ...MENSCHEN, actif: false });
    await attendre();
    serveur.expectOne('/api/documents/d1/sorties').flush([]);
    serveur.expectOne('/api/documents/d1/mouvements').flush([]);
    await attendre();
    expect(bouton('Remettre en vente')).toBeDefined();
  });

  it('laisse le directeur ajouter un manuel au catalogue, avec un niveau de la langue choisie', async () => {
    const { element, lignes, texte, bouton, saisir, attendre } = await ouvrir('Directeur');

    bouton('Actions').click();
    await attendre();
    bouton('Nouveau document').click();
    await attendre();
    expect(element.querySelector<HTMLSelectElement>('#document-niveau')!.disabled).toBe(true);

    bouton('Ajouter au catalogue').click();
    await attendre();
    expect(texte()).toContain('Saisissez le titre du document.');
    expect(texte()).toContain('Saisissez le prix d’un exemplaire.');

    await saisir('#document-titre', '  Menschen A2 ');
    await saisir('#document-prix', '16000');
    await saisir('#document-langue', 'l1');
    expect(Array.from(element.querySelectorAll('#document-niveau option')).map((o) => o.textContent)).toEqual(['Tous', 'A1', 'A2']);
    await saisir('#document-niveau', 'A2');
    bouton('Ajouter au catalogue').click();
    await attendre();

    const requete = serveur.expectOne((r) => r.method === 'POST' && r.url === '/api/documents');
    expect(requete.request.body).toEqual({ titre: 'Menschen A2', prix: 16000, langueId: 'l1', niveau: 'A2' });
    requete.flush({ id: 'd4', titre: 'Menschen A2', langueId: 'l1', niveau: 'A2', prix: 16000, actif: true, stocks: [] });
    await attendre();
    serveur.expectOne('/api/documents/d4/sorties').flush([{ siteId: 's1', vendus: 3, remis: 5, aRemettre: 2 }]);
    serveur.expectOne('/api/documents/d4/mouvements').flush([]);
    await attendre();

    expect(lignes().map((l) => texte(l)).join()).toContain('Menschen A2');
    expect(texte()).toContain('Stock à Akwa');
  });
});
