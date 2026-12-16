import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { ParametresCentre } from '../../core/modeles';
import { Parametres, TAILLE_MAX_LOGO, refusLogo } from './parametres';

const CENTRE: ParametresCentre = {
  id: 'c1',
  nom: 'BingDeutsch',
  adresse: 'Rue Joss, Akwa, Douala',
  telephone: '+237677123456',
  email: null,
  mentionsRecu: null,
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

describe('Onglet Paramètres', () => {
  let serveur: HttpTestingController;

  async function ouvrir() {
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
    serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(Parametres);
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
      await fixture.whenStable();
      fixture.detectChanges();
    };
    fixture.detectChanges();
    serveur.expectOne('/api/centre').flush(CENTRE);
    await attendre();
    return { element: fixture.nativeElement as HTMLElement, attendre };
  }

  afterEach(() => serveur.verify());

  it('remplit le formulaire et l’aperçu du reçu avec le centre', async () => {
    const { element } = await ouvrir();

    expect(element.querySelector<HTMLInputElement>('#nom')!.value).toBe('BingDeutsch');
    expect(element.querySelector('.apercu')!.textContent).toContain('Rue Joss, Akwa, Douala');
    expect(element.textContent).toContain('Sans logo, les reçus portent celui de Shwo');
  });

  it('enregistre les coordonnées nettoyées : champs vides en null, téléphone au format international', async () => {
    const { element, attendre } = await ouvrir();

    const mentions = element.querySelector<HTMLTextAreaElement>('#mentionsRecu')!;
    mentions.value = '  Aucun remboursement après le début du niveau.  ';
    mentions.dispatchEvent(new Event('input'));
    await attendre();
    expect(element.querySelector('.apercu')!.textContent).toContain('Aucun remboursement');

    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    const requete = serveur.expectOne((r) => r.method === 'PUT' && r.url === '/api/centre');
    expect(requete.request.body).toEqual({
      nom: 'BingDeutsch',
      adresse: 'Rue Joss, Akwa, Douala',
      telephone: '+237677123456',
      email: null,
      mentionsRecu: 'Aucun remboursement après le début du niveau.',
    });
    requete.flush({ ...CENTRE, mentionsRecu: 'Aucun remboursement après le début du niveau.' });
    await attendre();
  });

  it('n’envoie rien quand le nom est vide', async () => {
    const { element, attendre } = await ouvrir();

    const nom = element.querySelector<HTMLInputElement>('#nom')!;
    nom.value = '';
    nom.dispatchEvent(new Event('input'));
    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    await attendre();

    expect(element.textContent).toContain('Saisissez le nom du centre.');
    serveur.expectNone((r) => r.method === 'PUT');
  });
});
