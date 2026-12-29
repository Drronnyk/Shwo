import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Session } from '../../core/session';
import { MonCompte } from './mon-compte';

const JETON = { valeur: 'j', expiration: new Date(Date.now() + 86_400_000).toISOString() };
const AWA = { id: 'u1', email: 'awa@shwo.cm', role: 'Secretaire', siteId: 's1', prenom: 'Awa', nom: 'Awa Ngo' };

describe('Mon compte', () => {
  let serveur: HttpTestingController;

  async function ouvrir() {
    sessionStorage.setItem('shwo.session', JSON.stringify({ jeton: JETON, utilisateur: AWA }));
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
    serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(MonCompte);
    const element: HTMLElement = fixture.nativeElement;
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    await attendre();
    const saisir = async (id: string, valeur: string) => {
      const champ = element.querySelector<HTMLInputElement>(id)!;
      champ.value = valeur;
      champ.dispatchEvent(new Event('input'));
      await attendre();
    };
    const envoyer = async (rang: number) => {
      element.querySelectorAll('form')[rang].dispatchEvent(new Event('submit'));
      await attendre();
    };
    return { element, attendre, saisir, envoyer };
  }

  afterEach(() => {
    serveur.verify();
    sessionStorage.clear();
  });

  it('corrige son nom, que l’en-tête reprend aussitôt', async () => {
    const { element, attendre, saisir, envoyer } = await ouvrir();
    expect(element.querySelector<HTMLInputElement>('#mon-prenom')!.value).toBe('Awa');
    expect(element.querySelector<HTMLInputElement>('#mon-nom')!.value).toBe('Ngo');

    await saisir('#mon-nom', 'Ngo Bell');
    await envoyer(0);
    const requete = serveur.expectOne({ method: 'PUT', url: '/api/auth/moi' });
    expect(requete.request.body).toEqual({ prenom: 'Awa', nom: 'Ngo Bell' });
    requete.flush({ ...JETON, valeur: 'j2' });
    await attendre();
    serveur.expectOne({ method: 'GET', url: '/api/auth/moi' }).flush({ ...AWA, nom: 'Awa Ngo Bell' });
    await attendre();

    const session = TestBed.inject(Session);
    expect(session.utilisateur()!.nom).toBe('Awa Ngo Bell');
    expect(session.jeton()).toBe('j2');
  });

  it('n’envoie pas un mot de passe trop faible ou mal confirmé', async () => {
    const { element, saisir, envoyer } = await ouvrir();
    await saisir('#mon-ancien', 'Ancien2026!');
    await saisir('#mon-nouveau', 'Nouveau2027!');
    await saisir('#ma-confirmation', 'Nouveau2028!');
    await envoyer(1);

    expect(element.textContent).toContain('Les deux mots de passe ne sont pas identiques.');
  });

  it('dit que le mot de passe actuel est faux, puis change le bon et reste connecté', async () => {
    const { element, attendre, saisir, envoyer } = await ouvrir();
    await saisir('#mon-ancien', 'Faux2026!!');
    await saisir('#mon-nouveau', 'Nouveau2027!');
    await saisir('#ma-confirmation', 'Nouveau2027!');
    await envoyer(1);
    serveur.expectOne('/api/auth/mot-de-passe').flush(
      { title: 'Le mot de passe actuel est incorrect.' }, { status: 400, statusText: 'Bad Request' });
    await attendre();
    expect(element.querySelector('[role="alert"]')!.textContent).toContain('Le mot de passe actuel est incorrect.');

    await saisir('#mon-ancien', 'Ancien2026!');
    await envoyer(1);
    const requete = serveur.expectOne('/api/auth/mot-de-passe');
    expect(requete.request.body).toEqual({ ancienMotDePasse: 'Ancien2026!', nouveauMotDePasse: 'Nouveau2027!' });
    requete.flush({ ...JETON, valeur: 'j2' });
    await attendre();
    serveur.expectOne('/api/auth/moi').flush(AWA);
    await attendre();

    expect(TestBed.inject(Session).jeton()).toBe('j2');
    expect(element.querySelector<HTMLInputElement>('#mon-ancien')!.value).toBe('');
  });
});
