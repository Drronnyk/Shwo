import { registerLocaleData } from '@angular/common';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import localeFr from '@angular/common/locales/fr';
import { LOCALE_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { EmetteurFactures, Facture } from '../../core/modeles';
import { imiterLesDialogues } from '../../shared/ui/dialogue-essais';
import { FacturesPlateforme } from './factures';

registerLocaleData(localeFr);

const facture = (numero: number, reste: Partial<Facture>): Facture => ({
  id: `f${numero}`, numero: `FAC-00000${numero}`, centreId: 'c1', centre: 'Goethe Douala', forfait: 'Croissance', montantFcfa: 35_000,
  emiseLe: '2099-01-24', echeance: '2099-01-31', statut: 'APayer', regleeLe: null, mode: null, reference: null, ...reste,
});
const FACTURES = [facture(3, {}), facture(2, { echeance: '2020-01-31' }), facture(1, { statut: 'Reglee', regleeLe: '2020-01-02' })];
const EMETTEUR: EmetteurFactures = {
  nom: 'Shwo', adresse: null, telephone: null, email: null, numeroContribuable: null, tauxTva: null, consignesPaiement: null,
};

describe('Onglet Factures de la plateforme', () => {
  beforeAll(imiterLesDialogues);

  async function ouvrir() {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: LOCALE_ID, useValue: 'fr' }],
    });
    const serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(FacturesPlateforme);
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
      await fixture.whenStable();
    };
    fixture.detectChanges();
    serveur.expectOne('/api/plateforme/factures').flush(FACTURES);
    serveur.expectOne('/api/plateforme/emetteur-factures').flush(EMETTEUR);
    await attendre();
    const element: HTMLElement = fixture.nativeElement;
    const bouton = (texte: string) =>
      Array.from(element.querySelectorAll('button')).find((b) => (b.getAttribute('aria-label') ?? b.textContent ?? '').includes(texte))!;
    const saisir = (id: string, valeur: string) => {
      const champ = element.querySelector<HTMLInputElement>(`#${id}`)!;
      champ.value = valeur;
      champ.dispatchEvent(new Event(champ.tagName === 'SELECT' ? 'change' : 'input'));
    };
    return { element, serveur, attendre, bouton, saisir, lignes: () => Array.from(element.querySelectorAll('tbody tr')) };
  }

  it('montre ce qui reste à recevoir et l’état de chaque facture', async () => {
    const { element, lignes } = await ouvrir();

    expect(element.querySelector('h2')!.textContent).toMatch(/2 factures à payer, 70\s000\sFCFA/);
    expect(lignes().map((l) => l.querySelector('shwo-pastille')!.textContent)).toEqual(['À payer', 'En retard', 'Réglée']);
    expect(lignes()[2].textContent).not.toContain('Noter le paiement');
  });

  it('note un paiement et met la liste à jour', async () => {
    const { element, serveur, attendre, bouton, saisir, lignes } = await ouvrir();

    bouton('Noter le paiement de FAC-000002').click();
    await attendre();
    saisir('reglement-mode', 'MtnMobileMoney');
    saisir('reglement-reference', ' MP25 ');
    element.querySelector('#formulaire-reglement')!.dispatchEvent(new Event('submit'));

    const requete = serveur.expectOne('/api/plateforme/factures/f2/reglement');
    expect(requete.request.body).toEqual({ mode: 'MtnMobileMoney', reference: 'MP25' });
    requete.flush([FACTURES[0], { ...FACTURES[1], statut: 'Reglee' }, FACTURES[2]]);
    await attendre();
    expect(lignes()[1].textContent).toContain('Réglée');
    expect(element.querySelector('#formulaire-reglement')).toBeNull();
  });

  it('règle les coordonnées imprimées ; un champ vide part à null', async () => {
    const { element, serveur, attendre, bouton, saisir } = await ouvrir();

    bouton('Vos coordonnées').click();
    await attendre();
    saisir('emetteur-nom', 'Mon entreprise');
    saisir('emetteur-tva', '19.25');
    element.querySelector('#formulaire-emetteur')!.dispatchEvent(new Event('submit'));

    const requete = serveur.expectOne((r) => r.method === 'PUT');
    expect(requete.request.body).toEqual({ ...EMETTEUR, nom: 'Mon entreprise', tauxTva: 19.25 });
  });
});
