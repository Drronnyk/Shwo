import { LOCALE_ID } from '@angular/core';
import { registerLocaleData } from '@angular/common';
import localeFr from '@angular/common/locales/fr';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { CentrePlateforme, Forfait } from '../../core/modeles';
import { CentresPlateforme } from './centres';
import { invitationExpiree } from './formulaire-invitation';
import { monterConfirmation } from '../../shared/ui/confirmation-essais';
import { imiterLesDialogues } from '../../shared/ui/dialogue-essais';

registerLocaleData(localeFr);

const MON_CENTRE = 'c-bing';
const CENTRES: CentrePlateforme[] = [
  { id: MON_CENTRE, nom: 'BingDeutsch', actif: true, creeLe: '2026-01-05T08:00:00Z', nombreSites: 2, nombreApprenants: 140, abonnement: null },
  { id: 'c-lingua', nom: 'Lingua Yaoundé', actif: true, creeLe: '2026-12-10T08:00:00Z', nombreSites: 1, nombreApprenants: 0,
    abonnement: { forfaitId: 'f1', forfait: 'Essentiel', debut: '2026-12-10', fin: '2027-01-10', etat: 'EnCours', joursRestants: 17 } },
];
const FORFAITS = [
  { id: 'f1', nom: 'Essentiel', prixMensuelFcfa: 15_000, publie: true },
  { id: 'f2', nom: 'Croissance', prixMensuelFcfa: 35_000, publie: true },
] as Forfait[];

describe('Onglet Centres de la plateforme', () => {
  beforeAll(imiterLesDialogues);

  let serveur: HttpTestingController;

  async function ouvrir(centres = CENTRES) {
    sessionStorage.setItem(
      'shwo.session',
      JSON.stringify({
        jeton: { valeur: 'j', expiration: new Date(Date.now() + 86_400_000).toISOString() },
        utilisateur: { id: 'u1', email: 'a@shwo.cm', role: 'Directeur', siteId: null, centreId: MON_CENTRE, estAdministrateurPlateforme: true },
      }),
    );
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: LOCALE_ID, useValue: 'fr' }],
    });
    serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(CentresPlateforme);
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
      await fixture.whenStable();
      fixture.detectChanges();
    };
    fixture.detectChanges();
    serveur.expectOne('/api/plateforme/centres').flush(centres);
    serveur.expectOne('/api/plateforme/forfaits').flush(FORFAITS);
    await attendre();
    const element: HTMLElement = fixture.nativeElement;
    const lignes = () => Array.from(element.querySelectorAll('tbody tr')) as HTMLElement[];
    const saisir = (id: string, valeur: string) => {
      const champ = element.querySelector<HTMLInputElement | HTMLSelectElement>(`#${id}`)!;
      champ.value = valeur;
      champ.dispatchEvent(new Event(champ instanceof HTMLSelectElement ? 'change' : 'input'));
      champ.dispatchEvent(new Event('change'));
    };
    return { element, attendre, lignes, saisir };
  }

  afterEach(() => {
    serveur.verify();
    sessionStorage.clear();
  });

  it('liste les centres avec leur taille et leur état, sans bouton pour bloquer son propre centre', async () => {
    const { element, lignes } = await ouvrir();

    expect(element.textContent).toContain('2 centres, dont 2 actifs');
    expect(lignes()[0].textContent).toContain('BingDeutsch');
    expect(lignes()[0].textContent).toContain('Votre centre');
    expect(lignes()[0].textContent).toContain('140');
    expect(lignes()[0].querySelector('.centres__action button')).toBeNull();
    expect(lignes()[1].textContent).toContain('Actif');
    expect(lignes()[1].querySelector('.centres__action button')!.textContent).toContain('Bloquer');
  });

  it('bloque puis débloque un centre, après confirmation', async () => {
    const { attendre, lignes } = await ouvrir();

    const popup = monterConfirmation();
    lignes()[1].querySelector<HTMLElement>('.centres__action button')!.click();
    await popup.attendre();
    expect(popup.texte()).toContain('Êtes-vous sûr de vouloir bloquer « Lingua Yaoundé » ?');
    serveur.expectNone('/api/plateforme/centres/c-lingua/suspension');
    await popup.valider();
    const requete = serveur.expectOne('/api/plateforme/centres/c-lingua/suspension');
    expect(requete.request.method).toBe('POST');
    requete.flush({ ...CENTRES[1], actif: false });
    await attendre();

    expect(lignes()[1].textContent).toContain('Bloqué');
    expect(lignes()[1].querySelector('.centres__action button')!.textContent).toContain('Débloquer');

    lignes()[1].querySelector<HTMLElement>('.centres__action button')!.click();
    await popup.attendre();
    serveur.expectNone('/api/plateforme/centres/c-lingua/reactivation');
    await popup.valider();
    serveur.expectOne('/api/plateforme/centres/c-lingua/reactivation').flush(CENTRES[1]);
    await attendre();
    expect(lignes()[1].textContent).toContain('Actif');
  });

  it('ouvre un centre avec son forfait et ses dates, puis recharge la liste', async () => {
    const { element, attendre, saisir } = await ouvrir();

    Array.from(element.querySelectorAll('button')).find((b) => b.textContent?.includes('Nouveau centre'))!.click();
    await attendre();
    saisir('nomCentre', '  Lingua Douala ');
    saisir('emailDirecteur', 'directeur@lingua.cm');
    // Sans forfait, rien ne part.
    element.querySelector('#formulaire-centre-client')!.dispatchEvent(new Event('submit'));
    await attendre();
    expect(element.textContent).toContain('Choisissez un forfait.');
    serveur.expectNone((r) => r.method === 'POST');

    saisir('abonnement-forfait', 'f2');
    saisir('abonnement-debut', '2027-01-31');
    // La date de fin suit le début, un mois plus tard, tant qu'on ne la choisit pas soi-même.
    expect(element.querySelector<HTMLInputElement>('#abonnement-fin')!.value).toBe('2027-02-28');
    element.querySelector('#formulaire-centre-client')!.dispatchEvent(new Event('submit'));

    const creation = serveur.expectOne((r) => r.method === 'POST' && r.url === '/api/plateforme/centres');
    expect(creation.request.body).toEqual({
      nomCentre: 'Lingua Douala',
      emailDirecteur: 'directeur@lingua.cm',
      abonnement: { forfaitId: 'f2', debut: '2027-01-31', fin: '2027-02-28' },
    });
    creation.flush({ centreId: 'c-new', directeurId: 'd-new', emailEnvoye: true });
    await attendre();
    serveur.expectOne('/api/plateforme/centres').flush(CENTRES);
    serveur.expectOne('/api/plateforme/forfaits').flush(FORFAITS);
    await attendre();

    expect(element.querySelector('#formulaire-centre-client')).toBeNull();
  });

  it('renouvelle un centre arrivé à échéance, et refuse des dates à l’envers', async () => {
    const termine: CentrePlateforme = {
      ...CENTRES[1], abonnement: { ...CENTRES[1].abonnement!, etat: 'Termine', joursRestants: 0 },
    };
    const { element, attendre, lignes, saisir } = await ouvrir([CENTRES[0], termine]);
    expect(element.textContent).toContain('dont 1 actif');
    expect(lignes()[1].textContent).toContain('Bloqué');

    lignes()[1].querySelector<HTMLElement>('.centres__action button')!.click();
    await attendre();
    expect(element.querySelector<HTMLInputElement>('#abonnement-debut')!.value).toBe('2026-12-10');
    const envoyer = () => element.querySelector('#formulaire-abonnement')!.dispatchEvent(new Event('submit'));

    saisir('abonnement-fin', '2026-12-01');
    envoyer();
    await attendre();
    expect(element.textContent).toContain('La date de fin doit venir après la date de début.');

    saisir('abonnement-fin', '2027-02-10');
    envoyer();
    const requete = serveur.expectOne('/api/plateforme/centres/c-lingua/abonnement');
    expect(requete.request.method).toBe('PUT');
    expect(requete.request.body).toEqual({ forfaitId: 'f1', debut: '2026-12-10', fin: '2027-02-10' });
    requete.flush(CENTRES[1]);
    await attendre();
    expect(lignes()[1].textContent).toContain('Actif');
    expect(element.querySelector('#formulaire-abonnement')).toBeNull();
  });

  it('montre l’invitation en attente et la renvoie à une adresse corrigée', async () => {
    const invitationDirecteur = { email: 'directrise@lingua.cm', envoyeeLe: '2026-12-10T08:00:00Z', expireLe: '2026-12-13T08:00:00Z' };
    const { element, attendre, lignes, saisir } = await ouvrir([CENTRES[0], { ...CENTRES[1], invitationDirecteur }]);
    expect(lignes()[0].textContent).not.toContain('nvit');

    lignes()[1].querySelector<HTMLElement>('.centres__invitation button')!.click();
    await attendre();
    expect(element.querySelector<HTMLInputElement>('#invitation-email')!.value).toBe('directrise@lingua.cm');
    saisir('invitation-email', 'directrice@lingua.cm');
    element.querySelector('#formulaire-invitation')!.dispatchEvent(new Event('submit'));

    const renvoi = serveur.expectOne('/api/plateforme/centres/c-lingua/invitation');
    expect(renvoi.request.body).toEqual({ email: 'directrice@lingua.cm' });
    renvoi.flush({
      emailEnvoye: true,
      centre: { ...CENTRES[1], invitationDirecteur: { email: 'directrice@lingua.cm', envoyeeLe: null, expireLe: '2999-01-01T00:00:00Z' } },
    });
    await attendre();
    expect(element.querySelector('#formulaire-invitation')).toBeNull();
    expect(lignes()[1].textContent).toContain('Directeur invité');
  });

  it('dit si un lien d’invitation a expiré', () => {
    const invite = (expireLe: string | null) => ({ ...CENTRES[1], invitationDirecteur: { email: 'd@l.cm', envoyeeLe: null, expireLe } });
    const maintenant = Date.parse('2026-12-24T12:00:00Z');
    expect(invitationExpiree(invite('2026-12-24T11:00:00Z'), maintenant)).toBe(true);
    expect(invitationExpiree(invite(null), maintenant)).toBe(true);
    expect(invitationExpiree(invite('2026-12-25T11:00:00Z'), maintenant)).toBe(false);
    expect(invitationExpiree(CENTRES[1], maintenant)).toBe(false);
  });
});
