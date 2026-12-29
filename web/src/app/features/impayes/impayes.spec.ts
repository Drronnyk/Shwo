import { LOCALE_ID } from '@angular/core';
import { registerLocaleData } from '@angular/common';
import localeFr from '@angular/common/locales/fr';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { ListeImpayes, Role } from '../../core/modeles';
import { ListeDesImpayes } from './impayes';

const LISTE: ListeImpayes = {
  date: '2027-03-01',
  montantTotal: 75000,
  dossiers: [
    {
      inscriptionId: 'i1', apprenantId: 'a1', nom: 'Mbarga', prenom: 'Aïcha', telephone: '+237677123456',
      siteId: 's1', langueId: 'l1', niveau: 'B1', statut: 'Active', echeancesEnRetard: 2, montantEnRetard: 25000,
      plusAncienneEcheance: '2027-01-10', joursDeRetard: 50, resteAPayer: 50000,
      typesEnRetard: ['FraisInscription', 'PrixNiveau'], dateFinNiveau: '2027-02-07',
    },
    {
      inscriptionId: 'i2', apprenantId: 'a2', nom: 'Ngo Bassa', prenom: 'Lydie', telephone: '+237699000111',
      siteId: 's2', langueId: 'l1', niveau: 'A1', statut: 'Terminee', echeancesEnRetard: 1, montantEnRetard: 50000,
      plusAncienneEcheance: '2027-02-10', joursDeRetard: 19, resteAPayer: 50000,
      typesEnRetard: ['FraisInscription'], dateFinNiveau: '2027-05-05',
    },
  ],
};

registerLocaleData(localeFr);

describe('Liste des impayés', () => {
  let serveur: HttpTestingController;

  async function ouvrir(role: Role, siteId: string | null, site?: string) {
    sessionStorage.setItem(
      'shwo.session',
      JSON.stringify({
        jeton: { valeur: 'j', expiration: new Date(Date.now() + 86_400_000).toISOString() },
        utilisateur: { id: 'u1', email: 'a@shwo.cm', role, siteId },
      }),
    );
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: LOCALE_ID, useValue: 'fr' }],
    });
    serveur = TestBed.inject(HttpTestingController);

    const fixture = TestBed.createComponent(ListeDesImpayes);
    if (site) fixture.componentRef.setInput('site', site);
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    await attendre();
    serveur.expectOne('/api/sites').flush([
      { id: 's1', nom: 'Akwa', ville: 'Douala' },
      { id: 's2', nom: 'Bonapriso', ville: 'Douala' },
    ]);
    serveur.expectOne('/api/langues').flush([{ id: 'l1', nom: 'Anglais', code: 'en' }]);
    serveur.expectOne('/api/tarifs').flush([]);
    await attendre();
    const element: HTMLElement = fixture.nativeElement;
    const lignes = () => Array.from(element.querySelectorAll('tbody tr')).map((l) => l.textContent ?? '');
    return { fixture, element, attendre, lignes };
  }

  afterEach(() => {
    serveur.verify();
    sessionStorage.clear();
  });

  it('montre à la secrétaire les impayés de son site, du plus ancien retard au plus récent', async () => {
    const { element, attendre, lignes } = await ouvrir('Secretaire', 's1');
    const requete = serveur.expectOne((r) => r.url === '/api/impayes');
    expect(requete.request.params.get('siteId')).toBe('s1');
    requete.flush(LISTE);
    await attendre();

    const chiffres = Array.from(element.querySelectorAll('.impayes__chiffres .indicateur')).map((c) => c.textContent!.trim());
    expect(chiffres[0]).toContain('75 000');
    expect(chiffres[1]).toMatch(/Dossiers en retard\s*2/);
    expect(chiffres[2]).toMatch(/Plus ancien retard\s*50 jours/);
    expect(lignes()[0]).toContain('Aïcha Mbarga');
    expect(lignes()[0]).toContain('50 jours');
    expect(lignes()[0]).toContain('Frais et solde du niveau');
    expect(lignes()[0]).toContain('niveau fini le 7 févr.');
    expect(lignes()[1]).toContain('Frais d’inscription');
    expect(lignes()[1]).toContain('dus depuis le 10 févr.');
    expect(element.querySelector('a[href="/inscriptions/i1"]')).not.toBeNull();
    // Une secrétaire n'a qu'un site : ni choix du site, ni colonne Site.
    expect(element.querySelector('#site')).toBeNull();
    expect(element.querySelector('thead')!.textContent).not.toContain('Site');
  });

  it('trie par montant quand on le demande', async () => {
    const { element, attendre, lignes } = await ouvrir('Secretaire', 's1');
    serveur.expectOne((r) => r.url === '/api/impayes').flush(LISTE);
    await attendre();

    element.querySelector<HTMLInputElement>('input[name="tri"][value="montant"]')!.click();
    await attendre();

    expect(lignes()[0]).toContain('Lydie Ngo Bassa');
  });

  it('signale une inscription terminée : la dette reste due même après l’arrêt des cours', async () => {
    const { attendre, lignes } = await ouvrir('Secretaire', 's1');
    serveur.expectOne((r) => r.url === '/api/impayes').flush(LISTE);
    await attendre();

    expect(lignes()[1]).toContain('Terminée');
    expect(lignes()[0]).not.toContain('Active');
  });

  it('montre au directeur le premier site par défaut, jamais tous les sites à la fois', async () => {
    const { element, attendre } = await ouvrir('Directeur', null);
    const requete = serveur.expectOne((r) => r.url === '/api/impayes');
    expect(requete.request.params.get('siteId')).toBe('s1');
    requete.flush({ ...LISTE, dossiers: [LISTE.dossiers[0]], montantTotal: 25000 });
    await attendre();

    // Le site se choisit en haut de l'écran : plus de liste déroulante ni de colonne Site dans la page.
    expect(element.querySelector('#site')).toBeNull();
    expect(element.querySelector('thead')!.textContent).not.toContain('Site');
  });

  it('demande le site choisi par le directeur dans l’adresse', async () => {
    const { attendre } = await ouvrir('Directeur', null, 's2');
    const requete = serveur.expectOne((r) => r.url === '/api/impayes');
    expect(requete.request.params.get('siteId')).toBe('s2');
    requete.flush({ ...LISTE, dossiers: [LISTE.dossiers[1]], montantTotal: 50000 });
    await attendre();
  });

  it('part du site affiché en haut de l’écran quand l’adresse n’en donne pas', async () => {
    sessionStorage.setItem('shwo.site', 's2');
    const { attendre } = await ouvrir('Directeur', null);
    const requete = serveur.expectOne((r) => r.url === '/api/impayes');
    expect(requete.request.params.get('siteId')).toBe('s2');
    requete.flush({ ...LISTE, dossiers: [LISTE.dossiers[1]], montantTotal: 50000 });
    await attendre();
  });

  it('relance par e-mail avec le message relu, puis actualise la liste', async () => {
    const { element, attendre, lignes } = await ouvrir('Secretaire', 's1');
    const avec = (relanceLe: string | null) => ({ ...LISTE, dossiers: [{ ...LISTE.dossiers[0], email: 'aicha@exemple.cm', relanceLe }, LISTE.dossiers[1]] });
    serveur.expectOne((r) => r.url === '/api/impayes').flush(avec(null));
    await attendre();
    expect(element.querySelector('a[href="tel:+237699000111"]')!.getAttribute('aria-label')).toBe('Appeler Lydie Ngo Bassa');

    element.querySelector<HTMLButtonElement>('button[aria-label="Relancer Aïcha Mbarga"]')!.click();
    await attendre();
    serveur.expectOne('/api/impayes/i1/relance').flush({ destinataire: 'aicha@exemple.cm', telephone: '+237677123456', objet: 'BingDeutsch', message: 'Bonjour Aïcha', relanceLe: null });
    await attendre();
    await attendre();
    const message = element.querySelector<HTMLTextAreaElement>('#message')!;
    expect(message.value).toBe('Bonjour Aïcha');
    message.value = 'Bonjour Aïcha, à bientôt';
    message.dispatchEvent(new Event('input'));
    element.querySelector<HTMLFormElement>('#formulaire-relance')!.dispatchEvent(new Event('submit'));
    const envoi = serveur.expectOne('/api/impayes/i1/relance');
    expect(envoi.request.body).toEqual({ message: 'Bonjour Aïcha, à bientôt' });
    envoi.flush({ relanceLe: '2027-03-01T09:00:00Z' });
    await attendre();
    await attendre();
    serveur.expectOne((r) => r.url === '/api/impayes').flush(avec('2027-03-01T09:00:00Z'));
    await attendre();
    expect(element.querySelector('#formulaire-relance')).toBeNull();
    expect(lignes()[0]).toContain('Relancé le 1 mars');
  });

  it('sans e-mail, ouvre WhatsApp avec le message relu et note la relance', async () => {
    const { element, attendre, lignes } = await ouvrir('Secretaire', 's1');
    serveur.expectOne((r) => r.url === '/api/impayes').flush(LISTE);
    await attendre();

    element.querySelector<HTMLButtonElement>('button[aria-label="Relancer Lydie Ngo Bassa"]')!.click();
    await attendre();
    serveur.expectOne('/api/impayes/i2/relance').flush({ destinataire: null, telephone: '+237699000111', objet: 'BingDeutsch', message: 'Bonjour Lydie', relanceLe: null });
    await attendre();
    await attendre();
    expect(element.querySelector('button[form="formulaire-relance"]')).toBeNull();
    const message = element.querySelector<HTMLTextAreaElement>('#message')!;
    const lien = element.querySelector<HTMLAnchorElement>('a[href^="https://wa.me/"]')!;
    lien.addEventListener('click', (e) => e.preventDefault());

    // Un message effacé n'ouvre rien et ne note rien.
    message.value = ' ';
    message.dispatchEvent(new Event('input'));
    lien.click();
    await attendre();
    expect(element.textContent).toContain('Écrivez un message');

    message.value = 'Bonjour Lydie & à bientôt';
    message.dispatchEvent(new Event('input'));
    await attendre();
    expect(lien.href).toBe('https://wa.me/237699000111?text=Bonjour%20Lydie%20%26%20%C3%A0%20bient%C3%B4t');
    lien.click();
    serveur.expectOne('/api/impayes/i2/relance/whatsapp').flush({ relanceLe: '2027-03-01T09:00:00Z' });
    await attendre();
    await attendre();
    serveur.expectOne((r) => r.url === '/api/impayes').flush({ ...LISTE, dossiers: [{ ...LISTE.dossiers[1], relanceLe: '2027-03-01T09:00:00Z' }] });
    await attendre();
    expect(element.querySelector('#formulaire-relance')).toBeNull();
    expect(lignes()[0]).toContain('Relancé le 1 mars');
  });

  it('dit clairement quand tout le monde est à jour', async () => {
    const { element, attendre } = await ouvrir('Secretaire', 's1');
    serveur.expectOne((r) => r.url === '/api/impayes').flush({ date: '2027-03-01', montantTotal: 0, dossiers: [] });
    await attendre();

    expect(element.textContent).toContain('Aucun impayé');
    expect(element.querySelector('table')).toBeNull();
  });
});
