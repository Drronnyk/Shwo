import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { ParametresCentre } from '../../core/modeles';
import { Parametres } from './parametres';
import { SectionCentre } from './section-centre';
import { COTE_MIN_LOGO, SectionLogo, TAILLE_MAX_LOGO, refusDimensionsLogo, refusLogo } from './section-logo';
import { SectionRecus } from './section-recus';
import { GROUPES_PARAMETRES } from './sections';

const CENTRE: ParametresCentre = {
  id: 'c1',
  nom: 'BingDeutsch',
  adresse: 'Rue Joss, Akwa, Douala',
  telephone: '+237677123456',
  email: null,
  mentionsRecu: 'Aucun remboursement.',
  aLogo: false,
  logoModifieLe: null,
};

describe('refusLogo', () => {
  it('accepte une image PNG, JPEG ou WebP de 1 Mo au plus', () => {
    expect(refusLogo(new File([new Uint8Array(10)], 'logo.png', { type: 'image/png' }))).toBeNull();
    expect(refusLogo(new File([new Uint8Array(10)], 'logo.webp', { type: 'image/webp' }))).toBeNull();
  });

  it('refuse un SVG ou un PDF', () => {
    expect(refusLogo(new File(['<svg/>'], 'logo.svg', { type: 'image/svg+xml' }))).toContain('PNG, JPEG ou WebP');
    expect(refusLogo(new File(['%PDF'], 'logo.pdf', { type: 'application/pdf' }))).toContain('PNG, JPEG ou WebP');
  });

  it('refuse une image de plus de 1 Mo', () => {
    const gros = new File([new Uint8Array(TAILLE_MAX_LOGO + 1)], 'logo.jpg', { type: 'image/jpeg' });
    expect(refusLogo(gros)).toContain('1 Mo');
  });
});

describe('Sections des paramètres', () => {
  it('rangent chaque réglage dans un groupe, avec un titre, une phrase et une adresse uniques', () => {
    const sections = GROUPES_PARAMETRES.flatMap((g) => g.sections);
    expect(GROUPES_PARAMETRES.map((g) => g.titre)).toEqual(['Organisation', 'Enseignement', 'Guichet']);
    expect(sections.every((s) => s.titre && s.sousTitre)).toBe(true);
    expect(new Set(sections.map((s) => s.lien)).size).toBe(sections.length);
  });

  it('ouvrent dans la page les réglages propres aux Paramètres, et renvoient ailleurs pour Sites et Personnel', () => {
    const sections = GROUPES_PARAMETRES.flatMap((g) => g.sections);
    expect(sections.filter((s) => s.ailleurs).map((s) => s.lien)).toEqual(['/sites', '/personnel']);
    expect(sections.filter((s) => !s.ailleurs).every((s) => s.lien.startsWith('/parametres/'))).toBe(true);
  });
});

describe('Onglet Paramètres', () => {
  let serveur: HttpTestingController;

  async function ouvrir(adresse: string) {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([
          {
            path: 'parametres',
            component: Parametres,
            children: [
              { path: '', pathMatch: 'full', redirectTo: 'centre' },
              { path: 'centre', component: SectionCentre },
              { path: 'logo', component: SectionLogo },
              { path: 'recus', component: SectionRecus },
            ],
          },
        ]),
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });
    serveur = TestBed.inject(HttpTestingController);
    const harnais = await RouterTestingHarness.create();
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      harnais.detectChanges();
      await harnais.fixture.whenStable();
      harnais.detectChanges();
    };
    await harnais.navigateByUrl(adresse);
    serveur.expectOne('/api/centre').flush(CENTRE);
    await attendre();
    return { element: harnais.routeNativeElement as HTMLElement, attendre, harnais };
  }

  function saisir(element: HTMLElement, selecteur: string, valeur: string): void {
    const champ = element.querySelector<HTMLInputElement | HTMLTextAreaElement>(selecteur)!;
    champ.value = valeur;
    champ.dispatchEvent(new Event('input'));
  }

  afterEach(() => serveur.verify());

  it('montre les sections par groupe, avec leur phrase, et ouvre l’identité du centre par défaut', async () => {
    const { element } = await ouvrir('/parametres');

    const navigation = element.querySelector('nav')!;
    expect(navigation.textContent).toContain('Organisation');
    expect(navigation.textContent).toContain('Guichet');
    expect(navigation.textContent).toContain('Nom et coordonnées');
    expect(navigation.querySelector('[aria-current="page"]')!.textContent).toContain('Identité du centre');
    expect(element.querySelector('h2')!.textContent).toContain('Identité du centre');
    expect(element.querySelector<HTMLInputElement>('#nom')!.value).toBe('BingDeutsch');
  });

  it('enregistre l’identité nettoyée sans toucher aux mentions des reçus', async () => {
    const { element, attendre } = await ouvrir('/parametres/centre');

    expect(element.querySelector('.section__pied button')!.textContent).toContain('Enregistrer');
    expect(element.querySelector('.section__actions button')).toBeNull();
    saisir(element, '#email', '  contact@bingdeutsch.cm ');
    saisir(element, '#adresse', '');
    element.querySelector<HTMLButtonElement>('button[form="formulaire-centre"]')!.click();

    const requete = serveur.expectOne((r) => r.method === 'PUT' && r.url === '/api/centre');
    expect(requete.request.body).toEqual({
      nom: 'BingDeutsch',
      adresse: null,
      telephone: '+237677123456',
      email: 'contact@bingdeutsch.cm',
      mentionsRecu: 'Aucun remboursement.',
    });
    requete.flush({ ...CENTRE, adresse: null, email: 'contact@bingdeutsch.cm' });
    await attendre();
  });

  it('n’envoie rien quand le nom est vide', async () => {
    const { element, attendre } = await ouvrir('/parametres/centre');

    saisir(element, '#nom', '');
    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    await attendre();

    expect(element.textContent).toContain('Saisissez le nom du centre.');
    serveur.expectNone((r) => r.method === 'PUT');
  });

  it('montre les mentions dans l’aperçu du reçu et les enregistre sans toucher à l’identité', async () => {
    const { element, attendre } = await ouvrir('/parametres/recus');

    expect(element.querySelector('.apercu')!.textContent).toContain('Rue Joss, Akwa, Douala');
    saisir(element, '#mentionsRecu', '  Contribuable n° M0123.  ');
    await attendre();
    expect(element.querySelector('.apercu')!.textContent).toContain('Contribuable n° M0123.');

    element.querySelector<HTMLButtonElement>('button[form="formulaire-recus"]')!.click();
    const requete = serveur.expectOne((r) => r.method === 'PUT' && r.url === '/api/centre');
    expect(requete.request.body).toEqual({
      nom: 'BingDeutsch',
      adresse: 'Rue Joss, Akwa, Douala',
      telephone: '+237677123456',
      email: null,
      mentionsRecu: 'Contribuable n° M0123.',
    });
    requete.flush({ ...CENTRE, mentionsRecu: 'Contribuable n° M0123.' });
    await attendre();
  });

  it('ramène la section en haut quand on en change : la liste et la section défilent chacune de leur côté', async () => {
    const { element, attendre, harnais } = await ouvrir('/parametres/centre');
    const contenu = element.querySelector('.parametres__contenu')!;
    contenu.scrollTop = 300;

    await harnais.navigateByUrl('/parametres/logo');
    await attendre();

    expect(contenu.scrollTop).toBe(0);
  });

  it('garde le centre chargé en passant d’une section à l’autre', async () => {
    const { element, attendre, harnais } = await ouvrir('/parametres/centre');

    await harnais.navigateByUrl('/parametres/logo');
    await attendre();

    serveur.expectNone('/api/centre');
    expect(element.textContent).toContain('En tête des reçus');
    expect(element.textContent).toContain('500 × 500 pixels au moins');
  });
});
