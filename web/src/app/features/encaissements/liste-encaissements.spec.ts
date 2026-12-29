import { LOCALE_ID } from '@angular/core';
import { registerLocaleData } from '@angular/common';
import localeFr from '@angular/common/locales/fr';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { FicheOuverte } from '../../core/fiche-ouverte';
import { ApprenantAEncaisser, PageEncaissements } from '../../core/modeles';
import { ListeEncaissements } from './liste-encaissements';

registerLocaleData(localeFr);

const PAGE: PageEncaissements = {
  lignes: [
    {
      paiementId: 'p2', inscriptionId: 'i1', apprenantId: 'a1', nom: 'Mbarga', prenom: 'Aïcha', telephone: '+237677123456',
      siteId: 's1', langueId: 'l1', niveau: 'B1', datePaiement: '2027-05-10', montant: 30000, mode: 'OrangeMoney',
      reference: 'OM-77', numeroRecu: 'REC-000042', soldeApres: 55000,
    },
    {
      paiementId: 'p9', inscriptionId: 'i3', apprenantId: 'a3', nom: 'Eto', prenom: 'Paul', telephone: '+237699001122',
      siteId: 's1', langueId: 'l1', niveau: 'A1', datePaiement: '2027-05-09', montant: 135000, mode: 'Especes',
      reference: null, numeroRecu: 'REC-000041', soldeApres: 0,
    },
  ],
  page: 1, taille: 15, totalFiltre: 2, nombreDePages: 1, montantTotal: 165000,
};

const AICHA: ApprenantAEncaisser = {
  inscriptionId: 'i1', apprenantId: 'a1', langueId: 'l1', niveau: 'B1', nom: 'Mbarga', prenom: 'Aïcha', telephone: '+237677123456', statut: 'Active',
  totalDu: 135000, totalPaye: 80000, resteAPayer: 55000, dateFinNiveau: '2027-05-31', enRetard: false,
};

describe('Encaissements', () => {
  let serveur: HttpTestingController;

  beforeAll(() => {
    // jsdom ne sait pas ouvrir une boîte de dialogue modale : on imite le navigateur.
    HTMLDialogElement.prototype.showModal = function (this: HTMLDialogElement) {
      this.setAttribute('open', '');
    };
    HTMLDialogElement.prototype.close = function (this: HTMLDialogElement) {
      this.removeAttribute('open');
      this.dispatchEvent(new Event('close'));
    };
  });

  async function ouvrir(entrees: Record<string, string> = {}) {
    sessionStorage.setItem(
      'shwo.session',
      JSON.stringify({
        jeton: { valeur: 'j', expiration: new Date(Date.now() + 86_400_000).toISOString() },
        utilisateur: { id: 'u1', email: 'a@shwo.cm', role: 'Secretaire', siteId: 's1' },
      }),
    );
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: LOCALE_ID, useValue: 'fr' }],
    });
    serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(ListeEncaissements);
    for (const [cle, valeur] of Object.entries(entrees)) fixture.componentRef.setInput(cle, valeur);
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    await attendre();
    serveur.expectOne('/api/sites').flush([{ id: 's1', nom: 'Akwa', ville: 'Douala' }]);
    serveur.expectOne('/api/langues').flush([
      {
        id: 'l1', nom: 'Anglais', code: 'en', drapeau: 'gb', couleur: '#1f6feb', description: null, fraisInscription: 10000,
        niveaux: [{ niveau: 'A1', dureeSemaines: 12 }, { niveau: 'B1', dureeSemaines: 12 }], sitesActifs: ['s1'],
      },
    ]);
    serveur.expectOne('/api/tarifs').flush([]);
    await attendre();
    const element = fixture.nativeElement as HTMLElement;
    const texte = () => element.textContent!.replace(/\s+/g, ' ');
    return { fixture, element, attendre, texte };
  }

  afterEach(() => {
    serveur.verify();
    sessionStorage.clear();
  });

  it('se recharge quand une fiche change : une nouvelle photo se voit en refermant le panneau', async () => {
    const { attendre } = await ouvrir();
    serveur.expectOne((r) => r.url === '/api/encaissements').flush(PAGE);
    await attendre();

    TestBed.inject(FicheOuverte).signalerChangement();
    await attendre();

    const requete = serveur.expectOne((r) => r.url === '/api/encaissements');
    expect(requete.request.params.has('version')).toBe(false);
    requete.flush(PAGE);
  });

  it('montre chaque encaissement comme une ligne de caisse, avec le solde après le paiement', async () => {
    const { element, attendre, texte } = await ouvrir();
    const requete = serveur.expectOne((r) => r.url === '/api/encaissements');
    expect(requete.request.params.get('siteId')).toBe('s1');
    expect(requete.request.params.get('taille')).toBe('15');
    expect(requete.request.params.has('du')).toBe(false);
    requete.flush(PAGE);
    await attendre();

    const lignes = Array.from(element.querySelectorAll('tbody tr')).map((l) => l.textContent!.replace(/\s+/g, ' '));
    expect(lignes[0]).toContain('Aïcha Mbarga');
    expect(lignes[0]).toContain('REC-000042');
    expect(lignes[0]).toContain('Anglais B1');
    expect(lignes[0]).toContain('OM-77');
    expect(lignes[1]).toContain('Soldé');
    expect(element.querySelector('.encaissements__chiffres')!.textContent).toMatch(/Paiements\s*2/);
    // Les actions sont en haut à droite, la principale au bout.
    expect(element.querySelector('.page__entete .actions button:last-child')!.textContent).toContain('Nouvel encaissement');
  });

  it('envoie les bornes du mois quand on filtre sur « Ce mois »', async () => {
    const { attendre } = await ouvrir({ periode: 'mois', niveau: 'B1', langue: 'l1' });
    const requete = serveur.expectOne((r) => r.url === '/api/encaissements');
    const maintenant = new Date();
    const mois = String(maintenant.getMonth() + 1).padStart(2, '0');
    expect(requete.request.params.get('du')).toBe(`${maintenant.getFullYear()}-${mois}-01`);
    expect(requete.request.params.get('au')).toMatch(new RegExp(`^${maintenant.getFullYear()}-${mois}-(28|29|30|31)$`));
    expect(requete.request.params.get('niveau')).toBe('B1');
    expect(requete.request.params.get('langueId')).toBe('l1');
    requete.flush({ ...PAGE, lignes: [], totalFiltre: 0, montantTotal: 0 });
    await attendre();
  });

  it('fait un encaissement : on tape un nom, puis le paiement et le reçu', async () => {
    const { element, attendre, texte } = await ouvrir();
    serveur.expectOne((r) => r.url === '/api/encaissements').flush(PAGE);
    await attendre();

    element.querySelector<HTMLButtonElement>('.actions button:last-child')!.click();
    await attendre();
    expect(element.querySelector('dialog[open]')).not.toBeNull();
    const passer = () =>
      Array.from(element.querySelectorAll<HTMLButtonElement>('dialog button')).find((b) => b.textContent!.includes('Passer à l’encaissement'))!;
    expect(passer().disabled).toBe(true);

    const paul = { ...AICHA, inscriptionId: 'i2', apprenantId: 'a2', nom: 'Fouda', prenom: 'Paul', telephone: '+237699000111', niveau: 'A1' };
    serveur.expectOne((r) => r.url === '/api/encaissements/a-encaisser').flush([paul, AICHA]);
    await attendre();
    const noms = () => Array.from(element.querySelectorAll('.apprenant-du__nom')).map((n) => n.textContent!.trim());
    expect(noms()).toEqual(['Paul Fouda', 'Aïcha Mbarga']);
    const recherche = element.querySelector<HTMLInputElement>('#filtre-assistant')!;
    recherche.value = 'aicha';
    recherche.dispatchEvent(new Event('input'));
    await attendre();
    expect(noms()).toEqual(['Aïcha Mbarga']);
    expect(element.querySelector('.apprenant-du')!.textContent).toContain('Anglais B1');

    element.querySelector<HTMLButtonElement>('.apprenant-du')!.click();
    await attendre();
    expect(passer().disabled).toBe(false);
    passer().click();
    await attendre();

    serveur.expectOne('/api/centre').flush({ modesPaiement: ['Especes', 'VirementBancaire'] });
    await attendre();
    expect(texte()).toContain('Reste à payer');
    expect(element.querySelector<HTMLInputElement>('#montant')!.value).toBe('55000');
    element.querySelector<HTMLFormElement>('#formulaire-encaissement')!.dispatchEvent(new Event('submit'));
    await attendre();
    serveur.expectOne('/api/inscriptions/i1').flush({ paiements: [], ventes: [] });
    await attendre();
    const paiement = serveur.expectOne('/api/inscriptions/i1/paiements');
    expect(paiement.request.body).toEqual({ montant: 55000, mode: 'Especes', reference: null });
    paiement.flush({ paiementId: 'p10', numeroRecu: 'REC-000043', resteAPayer: 0, avance: 0 });
    await attendre();

    expect(texte()).toContain('Encaissé. Reçu REC-000043.');
    expect(texte()).toContain('L’inscription est soldée.');
    expect(element.querySelector('dialog a[href="/inscriptions/i1/paiements/p10/recu"]')).not.toBeNull();
    // La liste derrière se recharge : le nouvel encaissement y apparaît.
    serveur.expectOne((r) => r.url === '/api/encaissements').flush(PAGE);
    await attendre();
  });
});
