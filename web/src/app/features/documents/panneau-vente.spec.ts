import { registerLocaleData } from '@angular/common';
import localeFr from '@angular/common/locales/fr';
import { LOCALE_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Router, provideRouter } from '@angular/router';
import { Acheteur, DocumentVendu, Site } from '../../core/modeles';
import { imiterLesDialogues } from '../../shared/ui/dialogue-essais';
import { PanneauVente } from './panneau-vente';

registerLocaleData(localeFr);

const AKWA = { id: 's1', nom: 'Akwa' } as Site;
const MENSCHEN = { id: 'd1', titre: 'Menschen A1', langueId: null, niveau: null, prix: 15000, actif: true, stocks: [{ siteId: 's1', quantite: 3 }] } as unknown as DocumentVendu;
const EPUISE = { ...MENSCHEN, id: 'd2', titre: 'Cahier', stocks: [{ siteId: 's2', quantite: 9 }] } as DocumentVendu;
const RETIRE = { ...MENSCHEN, id: 'd3', titre: 'Ancien manuel', actif: false } as DocumentVendu;
const PAUL: Acheteur = { id: 'a1', type: 'Apprenant', nom: 'Ndongo', prenom: 'Paul', telephone: '+237677001122', photoModifieeLe: null };
const ROSE: Acheteur = { id: 'c1', type: 'Client', nom: 'Eto', prenom: 'Rose', telephone: '+237699887766', photoModifieeLe: null };

describe('Vendre un document sans inscription', () => {
  let serveur: HttpTestingController;

  beforeAll(imiterLesDialogues);
  afterEach(() => serveur.verify());

  async function ouvrir() {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: LOCALE_ID, useValue: 'fr' }],
    });
    serveur = TestBed.inject(HttpTestingController);
    const naviguer = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const fixture = TestBed.createComponent(PanneauVente);
    fixture.componentRef.setInput('site', AKWA);
    fixture.componentRef.setInput('documents', [EPUISE, RETIRE, MENSCHEN]);
    const attendre = async () => {
      fixture.detectChanges();
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    await attendre();
    serveur.expectOne('/api/centre').flush({ modesPaiement: ['Especes', 'OrangeMoney'] });
    serveur.expectOne((r) => r.url === '/api/ventes/acheteurs').flush([PAUL]);
    await attendre();
    const element = fixture.nativeElement as HTMLElement;
    const bouton = (libelle: string) =>
      Array.from(element.querySelectorAll<HTMLButtonElement>('button')).find((b) => b.textContent!.includes(libelle))!;
    const cliquer = async (libelle: string) => {
      bouton(libelle).click();
      await attendre();
    };
    const saisir = async (selecteur: string, valeur: string) => {
      const champ = element.querySelector<HTMLInputElement>(selecteur)!;
      champ.value = valeur;
      champ.dispatchEvent(new Event('input', { bubbles: true }));
      await attendre();
    };
    return { fixture, element, attendre, bouton, cliquer, saisir, naviguer };
  }

  it('propose les livres en vente, les épuisés à la fin et sans pouvoir les choisir', async () => {
    const { element, bouton } = await ouvrir();

    expect(Array.from(element.querySelectorAll('.carte__nom')).map((n) => n.textContent)).toEqual(['Menschen A1', 'Cahier']);
    expect(bouton('Cahier').disabled).toBe(true);
    expect(bouton('2. Client').disabled).toBe(true);
  });

  it('vend à un apprenant : facturation, encaissement, puis l’aperçu du reçu', async () => {
    const { element, attendre, bouton, cliquer, saisir, naviguer } = await ouvrir();

    await cliquer('Menschen A1');
    await cliquer('Continuer');
    await cliquer('Paul Ndongo');
    await cliquer('Continuer');

    await saisir('#vente-quantite', '4');
    expect(element.textContent).toContain('Il n’en reste que 3 dans le site.');
    expect(bouton('4. Encaissement').disabled).toBe(true);
    await saisir('#vente-quantite', '2');
    expect(element.querySelector('.vente__total')!.textContent).toMatch(/30\s000/);
    await cliquer('Passer à l’encaissement');

    Array.from(element.querySelectorAll<HTMLLabelElement>('.option')).find((o) => o.textContent!.includes('Orange Money'))!.click();
    await attendre();
    await cliquer('Encaisser');
    expect(element.textContent).toContain('Recopiez la référence du SMS');
    await saisir('#vente-reference', ' OM-7 ');
    element.querySelector<HTMLFormElement>('#vente-encaissement')!.dispatchEvent(new Event('submit'));
    await attendre();

    serveur.expectOne((r) => r.url === '/api/encaissements').flush({ lignes: [] });
    await attendre();
    const requete = serveur.expectOne('/api/ventes');
    expect(requete.request.body).toEqual({
      siteId: 's1', documentId: 'd1', apprenantId: 'a1', clientId: null, quantite: 2, mode: 'OrangeMoney', reference: 'OM-7',
    });
    requete.flush({ venteId: 'v1', numeroRecu: 'REC-000009', montant: 30000, stockRestant: 1 });
    await attendre();

    expect(naviguer).toHaveBeenCalledWith(['/documents/ventes', 'v1', 'recu']);
  });

  it('crée un client externe avec trois champs, puis passe à la facturation', async () => {
    const { element, attendre, cliquer, saisir } = await ouvrir();
    await cliquer('Menschen A1');
    await cliquer('Continuer');
    await cliquer('Nouveau client');

    await cliquer('Créer et continuer');
    expect(element.textContent).toContain('Saisissez le prénom.');
    expect(element.textContent).toContain('Saisissez un numéro de téléphone.');

    await saisir('#client-prenom', 'Rose ');
    await saisir('#client-nom', 'Eto');
    await saisir('#client-telephone', '699 88 77 66');
    await cliquer('Créer et continuer');
    const requete = serveur.expectOne('/api/ventes/clients');
    expect(requete.request.body).toEqual({ prenom: 'Rose', nom: 'Eto', telephone: '+237699887766', siteId: 's1' });
    requete.flush(ROSE);
    await attendre();
    serveur.expectOne((r) => r.url === '/api/ventes/acheteurs').flush([ROSE, PAUL]);
    await attendre();

    expect(element.querySelector('.facture')!.textContent).toContain('Rose Eto');
  });

  it('dit pourquoi une vente est refusée et fait recharger le stock', async () => {
    const { fixture, element, attendre, cliquer, naviguer } = await ouvrir();
    let perime = 0;
    fixture.componentInstance.stockPerime.subscribe(() => perime++);
    await cliquer('Menschen A1');
    await cliquer('Continuer');
    await cliquer('Paul Ndongo');
    await cliquer('Continuer');
    await cliquer('Passer à l’encaissement');
    element.querySelector<HTMLFormElement>('#vente-encaissement')!.dispatchEvent(new Event('submit'));
    await attendre();
    serveur.expectOne((r) => r.url === '/api/encaissements').flush({ lignes: [] });
    await attendre();
    serveur.expectOne('/api/ventes').flush(
      { title: 'Conflit', detail: 'Il n’y a plus aucun exemplaire de « Menschen A1 » à Akwa.', status: 409 },
      { status: 409, statusText: 'Conflict' },
    );
    await attendre();

    expect(element.querySelector('[role="alert"]')!.textContent).toContain('plus aucun exemplaire');
    expect(perime).toBe(1);
    expect(naviguer).not.toHaveBeenCalled();
  });
});
