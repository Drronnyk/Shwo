import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { ParametresCentre } from '../../core/modeles';
import { monterConfirmation } from '../../shared/ui/confirmation-essais';
import { Parametres } from './parametres';
import { SectionCentre } from './section-centre';
import { COTE_MIN_LOGO, SectionLogo, TAILLE_MAX_LOGO, refusDimensionsLogo, refusLogo } from './section-logo';
import { SectionMentionsLegales } from './section-mentions-legales';
import { SectionPaiements } from './section-paiements';
import { SectionRelances } from './section-relances';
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
  modesPaiement: ['Especes', 'OrangeMoney', 'MtnMobileMoney', 'VirementBancaire'],
  numeroAgrement: '123/MINEFOP',
  numeroContribuable: null,
  styleRecu: 'Classique',
  messageRelance: 'Bonjour {prénom}, il reste {montant}.',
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
  it('rangent chaque réglage dans un groupe, avec un titre et une adresse uniques, sans phrase d’explication', () => {
    const sections = GROUPES_PARAMETRES.flatMap((g) => g.sections);
    expect(GROUPES_PARAMETRES.map((g) => g.titre)).toEqual(['Organisation', 'Enseignement', 'Guichet']);
    expect(sections.every((s) => s.titre && !('sousTitre' in s))).toBe(true);
    expect(new Set(sections.map((s) => s.lien)).size).toBe(sections.length);
  });

  it('ouvrent dans la page les réglages propres aux Paramètres, et renvoient ailleurs pour Sites, Personnel et Langues', () => {
    const sections = GROUPES_PARAMETRES.flatMap((g) => g.sections);
    expect(sections.filter((s) => s.ailleurs).map((s) => s.lien)).toEqual(['/sites', '/personnel', '/langues']);
    expect(sections.filter((s) => !s.ailleurs).every((s) => s.lien.startsWith('/parametres/'))).toBe(true);
  });
});

describe('Onglet Paramètres', () => {
  let serveur: HttpTestingController;

  async function ouvrir(adresse: string, centre = CENTRE) {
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
              { path: 'mentions-legales', component: SectionMentionsLegales },
              { path: 'paiements', component: SectionPaiements },
              { path: 'recus', component: SectionRecus },
              { path: 'relances', component: SectionRelances },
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
    serveur.expectOne('/api/centre').flush(centre);
    await attendre();
    return { element: harnais.routeNativeElement as HTMLElement, attendre, harnais };
  }

  function saisir(element: HTMLElement, selecteur: string, valeur: string): void {
    const champ = element.querySelector<HTMLInputElement | HTMLTextAreaElement>(selecteur)!;
    champ.value = valeur;
    champ.dispatchEvent(new Event('input'));
  }

  afterEach(() => serveur.verify());

  it('montre les sections par groupe et ouvre l’identité du centre par défaut', async () => {
    const { element } = await ouvrir('/parametres');

    const navigation = element.querySelector('nav')!;
    expect(navigation.textContent).toContain('Organisation');
    expect(navigation.textContent).toContain('Guichet');
    expect(navigation.textContent).toContain('Mentions légales');
    expect(navigation.querySelector('[aria-current="page"]')!.textContent).toContain('Identité du centre');
    expect(element.querySelector('h2')!.textContent).toContain('Identité du centre');
    expect(element.querySelector<HTMLInputElement>('#nom')!.value).toBe('BingDeutsch');
  });

  it('enregistre les mentions légales, et un champ vide efface l’ancien numéro', async () => {
    const { element, attendre } = await ouvrir('/parametres/mentions-legales');
    expect(element.querySelector<HTMLInputElement>('#numeroAgrement')!.value).toBe('123/MINEFOP');

    saisir(element, '#numeroAgrement', ' ');
    saisir(element, '#numeroContribuable', ' M012345678901A ');
    element.querySelector<HTMLButtonElement>('button[form="formulaire-mentions-legales"]')!.click();
    const requete = serveur.expectOne('/api/centre/mentions-legales');
    expect(requete.request.body).toEqual({ numeroAgrement: null, numeroContribuable: 'M012345678901A' });
    requete.flush({ ...CENTRE, numeroAgrement: null, numeroContribuable: 'M012345678901A' });
    await attendre();
    expect(element.querySelector<HTMLInputElement>('#numeroContribuable')!.value).toBe('M012345678901A');
  });

  it('rédige le message de relance avec un aperçu, et revient au texte de Shwo', async () => {
    const { element, attendre } = await ouvrir('/parametres/relances');
    const popup = monterConfirmation();
    expect(element.querySelector('.apercu')!.textContent).toBe('Bonjour Aïcha, il reste 35 000 FCFA.');

    saisir(element, '#messageRelance', 'Merci, ');
    const zone = element.querySelector<HTMLTextAreaElement>('#messageRelance')!;
    zone.setSelectionRange(7, 7);
    element.querySelectorAll<HTMLButtonElement>('.mot')[3].click();
    expect(zone.value).toBe('Merci, {centre}');
    element.querySelector<HTMLButtonElement>('button[form="formulaire-relances"]')!.click();
    const requete = serveur.expectOne('/api/centre/relances/message');
    expect(requete.request.body).toEqual({ message: 'Merci, {centre}' });
    requete.flush({ ...CENTRE, messageRelance: 'Merci, {centre}' });
    await attendre();
    expect(element.querySelector('.apercu')!.textContent).toBe('Merci, BingDeutsch');

    Array.from(element.querySelectorAll('button')).find((b) => b.textContent!.includes('Texte de Shwo'))!.click();
    await popup.attendre();
    expect(popup.texte()).toContain('Votre message sera perdu.');
    serveur.expectNone('/api/centre/relances/message');
    await popup.valider();
    const retour = serveur.expectOne('/api/centre/relances/message');
    expect(retour.request.body).toEqual({ message: null });
    retour.flush(CENTRE);
    await attendre();
    expect(zone.value).toBe(CENTRE.messageRelance);
  });

  it('active et désactive les moyens de paiement, mais jamais le dernier', async () => {
    const { element, attendre } = await ouvrir('/parametres/paiements');
    const interrupteurs = () => Array.from(element.querySelectorAll<HTMLInputElement>('input[role="switch"]'));
    expect(interrupteurs().map((i) => i.checked)).toEqual([true, true, true, true]);

    const popup = monterConfirmation();
    interrupteurs()[1].click();
    await popup.attendre();
    expect(popup.texte()).toContain('désactiver le paiement par Orange Money ?');
    await popup.annuler();
    expect(interrupteurs()[1].checked).toBe(true);
    serveur.expectNone('/api/centre/modes-paiement');

    interrupteurs()[1].click();
    await popup.attendre();
    await popup.valider();
    const requete = serveur.expectOne('/api/centre/modes-paiement');
    expect(requete.request.body).toEqual({ modes: ['Especes', 'MtnMobileMoney', 'VirementBancaire'] });
    requete.flush({ ...CENTRE, modesPaiement: ['VirementBancaire'] });
    await attendre();

    expect(interrupteurs().map((i) => i.checked)).toEqual([false, false, false, true]);
    expect(interrupteurs()[3].disabled).toBe(true);
    expect(element.textContent).toContain('Gardez au moins un moyen');

    // Refusé par le serveur : l'interrupteur revient à sa place.
    interrupteurs()[0].click();
    serveur.expectOne('/api/centre/modes-paiement').flush({ title: 'Impossible' }, { status: 400, statusText: 'Bad Request' });
    await attendre();
    expect(interrupteurs()[0].checked).toBe(false);
    expect(element.querySelector('[role="alert"]')).not.toBeNull();
  });

  it('ne retire le logo qu’après confirmation', async () => {
    const { element } = await ouvrir('/parametres/logo', { ...CENTRE, aLogo: true });
    serveur.match('/api/centre/logo').forEach((r) => r.flush(new Blob(['x'])));
    const popup = monterConfirmation();
    Array.from(element.querySelectorAll('button')).find((b) => b.textContent!.includes('Retirer'))!.click();
    await popup.attendre();
    expect(popup.texte()).toContain('retirer le logo du centre ?');
    await popup.annuler();
    serveur.expectNone('/api/centre/logo');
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

  it('redessine les aperçus pendant la saisie, puis enregistre les mentions et le style', async () => {
    let numero = 0;
    URL.createObjectURL = vi.fn(() => `blob:apercu-${++numero}`);
    URL.revokeObjectURL = vi.fn();
    const { element, attendre } = await ouvrir('/parametres/recus');
    const dessiner = () => {
      const demandes = serveur.match('/api/centre/recu/apercu');
      demandes.forEach((d) => d.flush(new Blob(['png'])));
      return demandes.map((d) => d.request.body);
    };
    await attendre();
    expect(dessiner()).toEqual(
      ['FactureA5', 'FactureA4', 'Classique', 'Moderne', 'Compact'].map((style) => ({ style, mentionsRecu: 'Aucun remboursement.' })),
    );
    await attendre();
    expect(element.querySelector('.apercu')!.getAttribute('src')).toBe('blob:apercu-3');

    saisir(element, '#mentionsRecu', '  Frais dus.  ');
    await attendre();
    expect(dessiner()).toEqual([]);
    await new Promise((r) => setTimeout(r, 450));
    expect(dessiner().map((d) => d.mentionsRecu)).toEqual(Array(5).fill('Frais dus.'));
    await attendre();

    element.querySelectorAll<HTMLInputElement>('.style input')[3].click();
    await attendre();
    expect(element.querySelector('.apercu')!.getAttribute('src')).toBe('blob:apercu-9');

    element.querySelector<HTMLButtonElement>('button[form="formulaire-recus"]')!.click();
    const requete = serveur.expectOne((r) => r.method === 'PUT' && r.url === '/api/centre');
    expect(requete.request.body).toEqual({
      nom: 'BingDeutsch',
      adresse: 'Rue Joss, Akwa, Douala',
      telephone: '+237677123456',
      email: null,
      mentionsRecu: 'Frais dus.',
    });
    requete.flush({ ...CENTRE, mentionsRecu: 'Frais dus.' });
    await attendre();
    const style = serveur.expectOne('/api/centre/recu/style');
    expect(style.request.body).toEqual({ style: 'Moderne' });
    style.flush({ ...CENTRE, mentionsRecu: 'Frais dus.', styleRecu: 'Moderne' });
    await attendre();
    expect(element.querySelectorAll<HTMLInputElement>('.style input')[3].checked).toBe(true);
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
    expect(element.querySelector('.section__titres')!.textContent!.trim()).toBe('Logo');
    expect(element.textContent).toContain('500 × 500 pixels au moins');
  });
});
