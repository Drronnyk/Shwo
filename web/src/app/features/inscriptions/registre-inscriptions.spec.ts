import { Component, LOCALE_ID } from '@angular/core';
import { registerLocaleData } from '@angular/common';
import localeFr from '@angular/common/locales/fr';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Router, provideRouter } from '@angular/router';
import { LigneInscription, PageInscriptions } from '../../core/modeles';
import { monterConfirmation } from '../../shared/ui/confirmation-essais';
import { uneSession } from '../sessions/essais';
import { Notifications } from '../../core/notifications';
import { RegistreInscriptions } from './registre-inscriptions';

registerLocaleData(localeFr);

/** La page du dossier, réduite à rien : la navigation après le niveau suivant doit trouver sa route. */
@Component({ template: '' })
class DossierFactice {}

const ligne = (p: Partial<LigneInscription>): LigneInscription => ({
  inscriptionId: 'i1', apprenantId: 'a1', nom: 'Mbarga', prenom: 'Aïcha', telephone: '+237677123456', langueId: 'l1',
  niveau: 'B1', statut: 'Active', dateDebut: '2027-03-20', dateFinNiveau: '2027-06-12', dateFin: null, totalDu: 85000,
  totalPaye: 85000, resteAPayer: 0, enRetard: false, niveauSuivant: 'B2', pretePourNiveauSuivant: true, ...p,
});

const PAGE: PageInscriptions = {
  lignes: [ligne({}), ligne({ inscriptionId: 'i2', apprenantId: 'a2', nom: 'Eto', prenom: 'Paul', pretePourNiveauSuivant: false, resteAPayer: 25000, totalPaye: 60000, enRetard: true })],
  page: 1, taille: 15, totalFiltre: 2, nombreDePages: 1,
  indicateurs: { enCours: 12, suspendues: 1, finissentBientot: 3, pretesPourNiveauSuivant: 1, enRetard: 2 },
};

describe('Registre des inscriptions', () => {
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

  async function ouvrir(page: PageInscriptions = PAGE) {
    sessionStorage.setItem(
      'shwo.session',
      JSON.stringify({
        jeton: { valeur: 'j', expiration: new Date(Date.now() + 86_400_000).toISOString() },
        utilisateur: { id: 'u1', email: 'a@shwo.cm', role: 'Secretaire', siteId: 's1' },
      }),
    );
    TestBed.configureTestingModule({
      providers: [provideRouter([{ path: 'inscriptions/:id', component: DossierFactice }]), provideHttpClient(), provideHttpClientTesting(), { provide: LOCALE_ID, useValue: 'fr' }],
    });
    serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(RegistreInscriptions);
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    await attendre();
    serveur.expectOne('/api/sites').flush([{ id: 's1', nom: 'Akwa', ville: 'Douala' }]);
    serveur.expectOne('/api/langues').flush([
      {
        id: 'l1', nom: 'Anglais', code: 'en', drapeau: 'gb', couleur: '#1f6feb', description: null, fraisInscription: 10000,
        niveaux: [{ niveau: 'B1', dureeSemaines: 12 }, { niveau: 'B2', dureeSemaines: 10 }], sitesActifs: ['s1'],
      },
    ]);
    serveur.expectOne('/api/tarifs').flush([
      { id: 't1', langueId: 'l1', siteId: 's1', niveau: 'B1', prix: 75000 },
      { id: 't2', langueId: 'l1', siteId: 's1', niveau: 'B2', prix: 90000 },
    ]);
    await attendre();
    serveur.expectOne((r) => r.url === '/api/inscriptions').flush(page);
    await attendre();
    const element = fixture.nativeElement as HTMLElement;
    const texte = () => element.textContent!.replace(/\s+/g, ' ');
    const bouton = (libelle: string) =>
      Array.from(element.querySelectorAll<HTMLButtonElement>('button')).find((b) => b.textContent!.includes(libelle))!;
    /** Ouvre le menu ⋮ de la ligne n (à partir de 0) : ses actions n'existent qu'une fois le menu ouvert. */
    const menu = async (n: number) => {
      element.querySelectorAll('tbody tr')[n].querySelector<HTMLButtonElement>('.menu-ligne__bouton')!.click();
      await attendre();
    };
    return { fixture, element, attendre, texte, bouton, menu };
  }

  afterEach(() => {
    serveur.verify();
    sessionStorage.clear();
  });

  it('montre les indicateurs et chaque cours, avec ce qui est prêt pour la suite', async () => {
    const { element, texte } = await ouvrir();

    expect(element.querySelector('.indicateurs')!.textContent).toContain('12');
    expect(texte()).toContain('Prêt pour le B2');
    expect(texte()).toContain('Anglais B1');
    const lignes = Array.from(element.querySelectorAll('tbody tr')).map((l) => l.textContent!.replace(/\s+/g, ' '));
    expect(lignes[0]).toContain('Soldé');
    expect(lignes[1].replace(/\s/g, '')).toContain('reste25000');
  });

  it('ouvre l’assistant d’inscription quand l’accueil y envoie', async () => {
    const { fixture, element, attendre } = await ouvrir();
    expect(element.querySelector('shwo-assistant-inscription')).toBeNull();

    fixture.componentRef.setInput('nouvelle', '1');
    await attendre();
    await attendre();

    expect(element.querySelector('shwo-assistant-inscription')).not.toBeNull();
    serveur.match(() => true);
  });

  it('montre la photo de l’apprenant, et ses initiales s’il n’en a pas', async () => {
    URL.createObjectURL = vi.fn(() => 'blob:aicha');
    const { element, attendre } = await ouvrir({
      ...PAGE,
      lignes: [ligne({ photoModifieeLe: '2027-03-01T09:00:00Z' }), ligne({ inscriptionId: 'i2', apprenantId: 'a2', nom: 'Eto', prenom: 'Paul' })],
    });

    serveur.expectOne((r) => r.url === '/api/apprenants/a1/photo').flush(new Blob(['x']));
    await attendre();
    await attendre();

    const [aicha, paul] = Array.from(element.querySelectorAll('tbody tr'));
    expect(aicha.querySelector('img')!.getAttribute('src')).toBe('blob:aicha');
    expect(paul.querySelector('img')).toBeNull();
    expect(paul.querySelector('shwo-avatar')!.textContent).toBe('PE');
  });

  it('suspend un cours depuis le menu de la ligne', async () => {
    const { attendre, bouton, menu } = await ouvrir();

    const popup = monterConfirmation();
    await menu(0);
    bouton('Suspendre').click();
    await popup.attendre();
    expect(popup.texte()).toContain('suspendre le cours de Aïcha Mbarga ?');
    serveur.expectNone('/api/inscriptions/i1/suspension');
    await popup.valider();
    serveur.expectOne('/api/inscriptions/i1/suspension').flush({});
    await attendre();
    serveur.expectOne((r) => r.url === '/api/inscriptions').flush(PAGE);
  });

  it('reprend un cours suspendu après confirmation', async () => {
    const { attendre, bouton, menu } = await ouvrir({ ...PAGE, lignes: [ligne({ statut: 'Suspendue' })] });

    const popup = monterConfirmation();
    await menu(0);
    bouton('Reprendre').click();
    await popup.attendre();
    serveur.expectNone('/api/inscriptions/i1/reprise');
    await popup.valider();
    serveur.expectOne('/api/inscriptions/i1/reprise').flush({});
    await attendre();
    serveur.expectOne((r) => r.url === '/api/inscriptions').flush(PAGE);
  });

  it('termine un cours après confirmation, à la date choisie', async () => {
    const { attendre, bouton, menu } = await ouvrir();
    const popup = monterConfirmation();

    await menu(1);
    bouton('Terminer').click();
    await popup.attendre();
    expect(popup.texte()).toContain('Les 25 000 FCFA encore dus restent à payer.');
    await popup.saisir('2027-06-30');
    await popup.valider();

    const fin = serveur.expectOne('/api/inscriptions/i2/fin');
    expect(fin.request.body).toEqual({ dateFin: '2027-06-30' });
    fin.flush({});
    await attendre();
    serveur.expectOne((r) => r.url === '/api/inscriptions').flush(PAGE);
    await attendre();
    expect(popup.ouvert()).toBe(false);
    expect(bouton('Nouvelle inscription')).toBeDefined();
  });

  it('annule une inscription faite par erreur, avec son motif', async () => {
    const { attendre, bouton, menu } = await ouvrir({ ...PAGE, lignes: [ligne({ totalPaye: 0, resteAPayer: 85000, pretePourNiveauSuivant: false })] });
    const popup = monterConfirmation();

    await menu(0);
    bouton('Annuler l’inscription').click();
    await popup.attendre();
    expect(popup.texte()).toContain('Les 85 000 FCFA encore dus ne le seront plus.');
    await popup.valider();
    expect(popup.texte()).toContain('Indiquez le motif');
    await popup.saisir('Mauvais niveau');
    await popup.valider();

    const annulation = serveur.expectOne('/api/inscriptions/i1/annulation');
    expect(annulation.request.body).toEqual({ motif: 'Mauvais niveau' });
    annulation.flush({});
    await attendre();
    serveur.expectOne((r) => r.url === '/api/inscriptions').flush(PAGE);
  });

  it('demande d’annuler d’abord les paiements reçus', async () => {
    const { bouton, menu } = await ouvrir();
    const popup = monterConfirmation();

    await menu(1);
    bouton('Annuler l’inscription').click();
    await popup.attendre();

    expect(popup.ouvert()).toBe(false);
    expect(TestBed.inject(Notifications).liste()[0].message).toBe('Annulez d’abord les paiements de Paul Eto, dans son dossier.');
  });

  it('ne propose plus rien à payer ni à annuler sur une inscription annulée', async () => {
    const { element, bouton, menu } = await ouvrir({ ...PAGE, lignes: [ligne({ statut: 'Annulee', totalDu: 0, totalPaye: 0, pretePourNiveauSuivant: false })] });
    await menu(0);
    expect(element.querySelector('tbody tr')!.textContent).toContain('Annulée');
    expect(element.querySelector('tbody tr')!.textContent).not.toContain('Soldé');
    for (const action of ['Encaisser', 'Suspendre', 'Reprendre', 'Terminer', 'Annuler l’inscription']) {
      expect(bouton(action)).toBeUndefined();
    }
  });

  it('déduit l’avance du niveau fini de ce qu’il restera à payer', async () => {
    const { attendre, bouton, texte, menu } = await ouvrir({ ...PAGE, lignes: [ligne({ totalPaye: 105000 })] });
    await menu(0);
    bouton('Débuter le niveau suivant (B2)').click();
    await attendre();
    serveur.expectOne((r) => r.url === '/api/sessions').flush([uneSession({ id: 'b2', niveau: 'B2', prix: 90000 })]);
    await attendre();
    document.querySelector<HTMLInputElement>('input[name="session"]')!.click();
    await attendre();
    expect(texte().replace(/\s/g, '')).toContain('Avancereportée20000');
    expect(texte().replace(/\s/g, '')).toContain('Totalàpayer70000');
  });

  it('débute le niveau suivant sans redemander les frais d’inscription', async () => {
    const { attendre, bouton, texte, menu } = await ouvrir();

    await menu(0);
    bouton('Débuter le niveau suivant (B2)').click();
    await attendre();
    // Seules les sessions de ce niveau sont proposées.
    serveur.expectOne((r) => r.url === '/api/sessions').flush([
      uneSession({ id: 'b2', niveau: 'B2', prix: 90000 }),
      uneSession({ id: 'b1', niveau: 'B1' }),
      uneSession({ id: 'toefl', niveau: 'B2', type: 'Preparation', examenId: 'x', examen: 'TOEFL' }),
    ]);
    await attendre();
    const choix = Array.from(document.querySelectorAll<HTMLInputElement>('input[name="session"]'));
    expect(choix.map((c) => c.value)).toEqual(['b2']);
    choix[0].click();
    await attendre();
    expect(texte()).toContain('Anglais B2');
    expect(texte()).toContain('Déjà payés');
    expect(texte().replace(/\s/g, '')).toContain('Totalàpayer90000');

    bouton('Débuter le B2').click();
    await attendre();
    const suivant = serveur.expectOne('/api/inscriptions/i1/niveau-suivant');
    expect(suivant.request.body).toEqual({ sessionId: 'b2' });
    suivant.flush('i9');
    await attendre();
    serveur.expectOne((r) => r.url === '/api/inscriptions').flush(PAGE);
    await attendre();
    // On arrive sur le dossier du nouveau niveau, pour encaisser si besoin.
    expect(TestBed.inject(Router).url).toBe('/inscriptions/i9');
  });
});
