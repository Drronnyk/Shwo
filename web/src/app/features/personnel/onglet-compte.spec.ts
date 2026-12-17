import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { LOCALE_ID } from '@angular/core';
import { registerLocaleData } from '@angular/common';
import localeFr from '@angular/common/locales/fr';
import { CompteMembre, MembrePersonnel } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { OngletCompte } from './onglet-compte';

registerLocaleData(localeFr);

const AWA: MembrePersonnel = {
  id: 'm1', nom: 'Ndongo', prenom: 'Awa', telephone: '+237677123456', email: 'awa@shwo.cm',
  role: 'Secretaire', siteId: 's1', languesEnseignees: [], arriveLe: '2027-05-20T09:30:00Z', actif: true,
};

const SANS_COMPTE: CompteMembre = { statut: 'Aucun', email: 'awa@shwo.cm', invitationEnvoyeeLe: null, invitationExpireLe: null };

describe('Onglet Compte de connexion', () => {
  let serveur: HttpTestingController;

  async function ouvrir(compte: CompteMembre, membre: MembrePersonnel = AWA) {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: LOCALE_ID, useValue: 'fr' }],
    });
    serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(OngletCompte);
    fixture.componentRef.setInput('membre', membre);
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    await attendre();
    serveur.expectOne('/api/personnel/m1/compte').flush(compte);
    await attendre();
    await attendre();
    const element: HTMLElement = fixture.nativeElement;
    const saisie = () => element.querySelector<HTMLInputElement>('#email-invitation');
    const bouton = () => element.querySelector<HTMLButtonElement>('button[type="submit"]');
    return { fixture, element, attendre, saisie, bouton };
  }

  afterEach(() => serveur.verify());

  it('propose l’adresse de la fiche, modifiable, et le bouton « Envoyer une invitation »', async () => {
    const { element, saisie, bouton } = await ouvrir(SANS_COMPTE);

    expect(element.textContent).toContain('Pas de compte');
    expect(saisie()!.value).toBe('awa@shwo.cm');
    expect(bouton()!.textContent).toContain('Envoyer une invitation');
  });

  it('envoie l’invitation à l’adresse corrigée et affiche le nouveau statut', async () => {
    const { element, attendre, saisie, bouton, fixture } = await ouvrir(SANS_COMPTE);
    const afficher = vi.spyOn(TestBed.inject(Notifications), 'afficher');
    let change = 0;
    fixture.componentInstance.change.subscribe(() => change++);

    saisie()!.value = 'awa.ndongo@gmail.com';
    saisie()!.dispatchEvent(new Event('input'));
    bouton()!.click();
    await attendre();

    const requete = serveur.expectOne('/api/personnel/m1/invitation');
    expect(requete.request.method).toBe('POST');
    expect(requete.request.body).toEqual({ email: 'awa.ndongo@gmail.com' });
    requete.flush({
      statut: 'InvitationEnvoyee', email: 'awa.ndongo@gmail.com', invitationEnvoyeeLe: '2027-05-17T09:00:00Z',
      invitationExpireLe: '2027-05-20T09:00:00Z', emailEnvoye: true,
    });
    await attendre();
    await attendre();

    expect(element.textContent).toContain('Invitation envoyée');
    expect(element.textContent).toContain('20 mai');
    expect(bouton()!.textContent).toContain('Renvoyer l’invitation'.replace('’', "'"));
    expect(afficher).toHaveBeenCalledWith('Invitation envoyée à awa.ndongo@gmail.com.');
    expect(change).toBe(1);
  });

  it('refuse d’envoyer sans adresse, sans appeler l’API', async () => {
    const { element, attendre, saisie, bouton } = await ouvrir({ ...SANS_COMPTE, email: null });

    expect(saisie()!.value).toBe('');
    bouton()!.click();
    await attendre();

    expect(element.querySelector('[role="alert"]')!.textContent).toContain('Saisissez l’adresse'.replace('’', "'"));
  });

  it('montre le refus de l’API sous le champ', async () => {
    const { element, attendre, bouton } = await ouvrir(SANS_COMPTE);

    bouton()!.click();
    await attendre();
    serveur
      .expectOne('/api/personnel/m1/invitation')
      .flush({ title: 'conflit', status: 409, detail: 'Cette adresse e-mail est déjà utilisée.' }, { status: 409, statusText: 'Conflict' });
    await attendre();
    await attendre();

    expect(element.querySelector('[role="alert"]')!.textContent).toContain('Cette adresse e-mail est déjà utilisée.');
  });

  it('propose de renvoyer une invitation expirée', async () => {
    const { element, bouton } = await ouvrir({
      statut: 'InvitationExpiree', email: 'awa@shwo.cm', invitationEnvoyeeLe: '2027-05-10T09:00:00Z', invitationExpireLe: '2027-05-13T09:00:00Z',
    });

    expect(element.textContent).toContain('Invitation expirée');
    expect(element.textContent).toContain('Le lien a expiré');
    expect(bouton()!.textContent).toContain('Renvoyer');
  });

  it('n’offre plus d’invitation quand le compte est actif', async () => {
    const { element, saisie } = await ouvrir({ statut: 'Actif', email: 'awa@shwo.cm', invitationEnvoyeeLe: null, invitationExpireLe: null });

    expect(element.textContent).toContain('Compte actif');
    expect(element.textContent).toContain('awa@shwo.cm');
    expect(saisie()).toBeNull();
  });

  it('demande de réactiver un membre désactivé avant de l’inviter', async () => {
    const { element, saisie } = await ouvrir(SANS_COMPTE, { ...AWA, actif: false });

    expect(saisie()).toBeNull();
    expect(element.textContent).toContain('Réactivez ce membre');
  });
});
