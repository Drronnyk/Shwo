import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { FAMILLES, SALUTS } from './contenu';
import { Forfait } from '../../core/modeles';
import { Vitrine } from './vitrine';

const FORFAIT: Forfait = {
  id: 'essai', nom: 'Forfait d’essai', pourQui: 'Pour essayer', prixMensuelFcfa: 25000, prixImportFcfa: null,
  limites: { etudiants: 1, comptes: 2, emplacements: 1, emailsParMois: null, smsParMois: 100 },
  support: 'Support par e-mail', misEnAvant: false, publie: true,
};

describe('Page d’accueil publique', () => {
  let serveur: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
    serveur = TestBed.inject(HttpTestingController);
  });

  afterEach(() => serveur.verify());

  /** Null : l'API ne répond pas. */
  async function ouvrir(forfaits: Forfait[] | null = [FORFAIT]) {
    const fixture = TestBed.createComponent(Vitrine);
    fixture.detectChanges();
    const requete = serveur.expectOne('/api/forfaits');
    if (forfaits) {
      requete.flush(forfaits);
    } else {
      requete.error(new ProgressEvent('error'));
    }
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    const demander = async (email: string) => {
      const champ = element.querySelector<HTMLInputElement>('#demo-email')!;
      champ.value = email;
      champ.dispatchEvent(new Event('input'));
      element.querySelector<HTMLButtonElement>('#demo button[type="submit"]')!.click();
      await attendre();
    };
    return { element, attendre, demander };
  }

  it('a un seul grand titre, mène à la connexion et porte les mentions de KR Mind', async () => {
    const { element } = await ouvrir();

    expect(element.querySelectorAll('h1')).toHaveLength(1);
    expect(element.querySelector('header a[href="/connexion"]')).not.toBeNull();
    const pied = element.querySelector('footer')!.textContent;
    expect(pied).toContain(`© ${new Date().getFullYear()} KR Mind. Tous droits réservés.`);
    expect(pied).not.toContain('création de KR Mind');
  });

  it('chaque lien interne mène à une partie qui existe', async () => {
    const { element } = await ouvrir();
    const ancres = [...element.querySelectorAll('a[href^="#"]')].map((a) => a.getAttribute('href')!);

    expect(ancres.length).toBeGreaterThan(0);
    for (const ancre of new Set(ancres)) {
      expect(element.querySelector(ancre), ancre).not.toBeNull();
    }
  });

  it('le menu du haut s’ouvre sur les familles de fonctions, puis se ferme avec Échap ou en choisissant', async () => {
    const { element, attendre } = await ouvrir();
    const bouton = element.querySelector<HTMLButtonElement>('header button[aria-controls="menu-fonctions"]')!;
    const cliquer = async (cible: HTMLElement) => {
      cible.click();
      await attendre();
    };
    expect(bouton.getAttribute('aria-expanded')).toBe('false');
    expect(element.querySelector('#menu-fonctions')).toBeNull();

    await cliquer(bouton);
    expect(bouton.getAttribute('aria-expanded')).toBe('true');
    const liens = [...element.querySelectorAll<HTMLAnchorElement>('#menu-fonctions .famille')];
    expect(liens.map((lien) => lien.getAttribute('href'))).toEqual(FAMILLES.map((f) => `#${f.ancre}`));
    for (const famille of FAMILLES) {
      expect(element.querySelector(`main #${famille.ancre}`), famille.ancre).not.toBeNull();
    }

    bouton.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
    await attendre();
    expect(element.querySelector('#menu-fonctions')).toBeNull();

    await cliquer(bouton);
    await cliquer(element.querySelector<HTMLElement>('#menu-fonctions .famille')!);
    expect(element.querySelector('#menu-fonctions')).toBeNull();
  });

  it('ne met jamais de photo à côté d’une dette', async () => {
    const { element } = await ouvrir();

    expect(element.querySelector('shwo-vitrine-histoire-impaye img')).toBeNull();
    expect(element.querySelector('shwo-vitrine-partout .appareil img')).toBeNull();
  });

  it('le défilé n’est lu qu’une fois par les lecteurs d’écran, chaque salut dans sa langue', async () => {
    const { element } = await ouvrir();
    const lus = [...element.querySelectorAll('.defile__serie:not([aria-hidden]) .salut__mot')];

    expect(lus.map((mot) => [mot.getAttribute('lang'), mot.textContent])).toEqual(SALUTS.map((s) => [s.langue, s.mot]));
  });

  it.each([[null], [[]]])('sans forfait à montrer (%s), la section Tarifs mène à la démo sans inventer de prix', async (forfaits) => {
    const { element, attendre } = await ouvrir(forfaits);
    await attendre();
    const section = element.querySelector('#tarifs')!;

    expect(section.querySelector('.forfait')).toBeNull();
    expect(section.querySelector('a[href="#demo"]')).not.toBeNull();
    expect(section.textContent).not.toContain('Chargement');
  });

  it('affiche les forfaits publiés, avec leur prix ou « Prix sur demande »', async () => {
    const { element, attendre } = await ouvrir([FORFAIT, { ...FORFAIT, id: 'autre', prixMensuelFcfa: null }]);
    await attendre();
    const [avecPrix, sansPrix] = [...element.querySelectorAll('.forfait')].map((f) => f.textContent!.replace(/\s/g, ' '));

    expect(avecPrix).toContain('Forfait d’essai');
    expect(avecPrix).toContain('25 000 FCFA par mois');
    expect(avecPrix).toContain('1 étudiant');
    expect(avecPrix).not.toContain('1 étudiants');
    expect(avecPrix).toContain('E-mails illimités');
    expect(sansPrix).toContain('Prix sur demande');
    expect(sansPrix).not.toContain('FCFA');
  });

  it('envoie la demande de démo puis la confirme', async () => {
    const { element, attendre, demander } = await ouvrir();

    await demander(' centre@exemple.cm ');
    const requete = serveur.expectOne('/api/demandes-demo');
    expect(requete.request.body).toEqual({ email: 'centre@exemple.cm' });
    requete.flush(null, { status: 202, statusText: 'Accepted' });
    await attendre();

    expect(element.querySelector('#demo [role="status"]')!.textContent).toContain('centre@exemple.cm');
    expect(element.querySelector('#demo form')).toBeNull();
  });

  it.each([
    ['', 'Saisissez votre adresse e-mail.'],
    ['centre', 'Cette adresse e-mail n’est pas valide.'],
  ])('n’envoie rien pour l’adresse « %s »', async (email, message) => {
    const { element, demander } = await ouvrir();

    await demander(email);

    expect(element.querySelector('#demo [role="alert"]')!.textContent).toContain(message);
  });

  it('garde l’adresse saisie et dit pourquoi la demande n’est pas partie', async () => {
    const { element, attendre, demander } = await ouvrir();

    await demander('centre@exemple.cm');
    serveur.expectOne('/api/demandes-demo').flush(
      { title: 'trop-de-demandes', status: 429, detail: 'Trop de demandes ont été envoyées. Réessayez dans une heure.' },
      { status: 429, statusText: 'Too Many Requests' },
    );
    await attendre();

    expect(element.querySelector('#demo [role="alert"]')!.textContent).toContain('Réessayez dans une heure');
    expect(element.querySelector<HTMLInputElement>('#demo-email')!.value).toBe('centre@exemple.cm');
  });
});
