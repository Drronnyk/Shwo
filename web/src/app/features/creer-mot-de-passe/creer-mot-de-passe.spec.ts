import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { CreerMotDePasse, ModeMotDePasse } from './creer-mot-de-passe';

describe('Créer mon mot de passe (lien d’invitation)', () => {
  let serveur: HttpTestingController;

  beforeEach(() => {
    // Le carrousel de photos demande « moins d'animations ? » : on répond oui, pour un test immobile.
    vi.stubGlobal('matchMedia', () => ({ matches: true, addEventListener: () => undefined, removeEventListener: () => undefined }));
  });

  afterEach(() => {
    serveur.verify();
    vi.unstubAllGlobals();
  });

  async function ouvrir(jeton: string | undefined = 'jeton-1', valable = true, mode: ModeMotDePasse = 'invitation', premierDirecteur = false) {
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
    serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(CreerMotDePasse);
    fixture.componentRef.setInput('mode', mode);
    if (jeton) {
      fixture.componentRef.setInput('jeton', jeton);
    }
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    await attendre();
    if (jeton) {
      const verification = serveur.expectOne(
        mode === 'invitation' ? '/api/auth/invitation/verification' : '/api/auth/mot-de-passe-oublie/verification',
      );
      expect(verification.request.body).toEqual({ jeton });
      if (valable) {
        const fiche = premierDirecteur ? { prenom: null, nom: null } : { prenom: 'Awa', nom: 'Ndongo' };
        verification.flush(mode === 'invitation' ? { email: 'awa@shwo.cm', premierDirecteur, ...fiche } : { email: 'awa@shwo.cm' });
      } else {
        verification.flush(
          { title: 'saisie-invalide', status: 400, detail: 'Ce lien n’est plus valable.' },
          { status: 400, statusText: 'Bad Request' },
        );
      }
    }
    await attendre();
    await attendre();
    const element: HTMLElement = fixture.nativeElement;
    const saisir = async (id: string, valeur: string) => {
      const input = element.querySelector<HTMLInputElement>(`#${id}`)!;
      input.value = valeur;
      input.dispatchEvent(new Event('input'));
      await attendre();
    };
    const reglesRespectees = () =>
      [...element.querySelectorAll('.regle--ok')].map((r) => r.querySelector('span')!.textContent!.trim());
    return { element, attendre, saisir, reglesRespectees };
  }

  it('affiche l’adresse du compte et les cinq règles, aucune cochée au départ', async () => {
    const { element, reglesRespectees } = await ouvrir();

    expect(element.querySelector('h1')!.textContent).toContain('Créez votre mot de passe');
    expect(element.textContent).toContain('awa@shwo.cm');
    expect(element.querySelectorAll('.regle')).toHaveLength(5);
    expect(reglesRespectees()).toEqual([]);
  });

  it('coche les règles au fil de la saisie', async () => {
    const { saisir, reglesRespectees } = await ouvrir();

    await saisir('mot-de-passe', 'bienvenue2027');

    expect(reglesRespectees()).toEqual(['Au moins 10 caractères', 'Une lettre minuscule', 'Un chiffre']);
  });

  it('n’envoie rien tant que les règles ou la confirmation ne sont pas bonnes', async () => {
    const { element, saisir, attendre } = await ouvrir();

    await saisir('mot-de-passe', 'Bienvenue2027!');
    await saisir('confirmation', 'Bienvenue2028!');
    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    await attendre();

    expect(element.textContent).toContain('Les deux mots de passe ne sont pas identiques.');
  });

  it('propose le nom de la fiche, l’enregistre avec le mot de passe, puis invite à se connecter', async () => {
    const { element, saisir, attendre } = await ouvrir();
    const valeur = (id: string) => element.querySelector<HTMLInputElement>(`#${id}`)!.value;
    expect([valeur('prenom'), valeur('nom')]).toEqual(['Awa', 'Ndongo']);

    await saisir('prenom', 'Awa Marie ');

    await saisir('mot-de-passe', 'Bienvenue2027!');
    await saisir('confirmation', 'Bienvenue2027!');
    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    await attendre();

    const acceptation = serveur.expectOne('/api/auth/invitation/acceptation');
    expect(acceptation.request.body).toEqual({
      jeton: 'jeton-1', motDePasse: 'Bienvenue2027!', confirmation: 'Bienvenue2027!', prenom: 'Awa Marie', nom: 'Ndongo',
    });
    acceptation.flush(null, { status: 204, statusText: 'No Content' });
    await attendre();
    await attendre();

    expect(element.querySelector('h1')!.textContent).toContain('Mot de passe enregistré');
    expect(element.querySelector('a[href="/connexion"]')).not.toBeNull();
  });

  it('demande son prénom et son nom au directeur d’un nouveau centre', async () => {
    const { element, saisir, attendre } = await ouvrir('jeton-1', true, 'invitation', true);
    expect(element.querySelector('h1')!.textContent).toContain('Activez votre compte');
    const envoyer = async () => {
      element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
      await attendre();
    };

    await saisir('mot-de-passe', 'Bienvenue2027!');
    await saisir('confirmation', 'Bienvenue2027!');
    await envoyer();
    expect(element.textContent).toContain('Saisissez votre prénom.');
    expect(element.textContent).toContain('Saisissez votre nom.');

    await saisir('prenom', 'Awa');
    await saisir('nom', ' Ndongo ');
    await envoyer();
    const acceptation = serveur.expectOne('/api/auth/invitation/acceptation');
    expect(acceptation.request.body).toMatchObject({ prenom: 'Awa', nom: 'Ndongo' });
    acceptation.flush(null, { status: 204, statusText: 'No Content' });
    await attendre();
    await attendre();
    expect(element.querySelector('h1')!.textContent).toContain('Compte activé');
  });

  it('refuse la copie du mot de passe, même affiché, et le collage dans la confirmation', async () => {
    const { element, attendre } = await ouvrir();
    const tenter = (id: string, type: string) => {
      const evenement = new Event(type, { bubbles: true, cancelable: true });
      element.querySelector(`#${id}`)!.dispatchEvent(evenement);
      return evenement.defaultPrevented ? 'refusé' : 'permis';
    };
    element.querySelector<HTMLElement>('[aria-label="Afficher le mot de passe"]')!.click();
    await attendre();

    for (const geste of ['copy', 'cut', 'dragstart']) {
      expect(tenter('mot-de-passe', geste)).toBe('refusé');
      expect(tenter('confirmation', geste)).toBe('refusé');
    }
    // Coller un mot de passe venu d'un gestionnaire reste possible dans le premier champ.
    expect(tenter('mot-de-passe', 'paste')).toBe('permis');
    expect(tenter('confirmation', 'paste')).toBe('refusé');
    expect(tenter('confirmation', 'drop')).toBe('refusé');
  });

  it('affiche ou masque la confirmation avec son propre œil', async () => {
    const { element, attendre } = await ouvrir();
    const type = (id: string) => element.querySelector<HTMLInputElement>(`#${id}`)!.type;

    element.querySelector<HTMLElement>('[aria-label="Afficher la confirmation"]')!.click();
    await attendre();
    expect([type('mot-de-passe'), type('confirmation')]).toEqual(['password', 'text']);
    element.querySelector<HTMLElement>('[aria-label="Masquer la confirmation"]')!.click();
    await attendre();
    expect(type('confirmation')).toBe('password');
  });

  it('dit quoi faire quand le lien a expiré ou a déjà été utilisé', async () => {
    const { element } = await ouvrir('jeton-perime', false);

    expect(element.querySelector('h1')!.textContent).toContain('Lien plus valable');
    expect(element.querySelector('[role="alert"]')!.textContent).toContain('nouvelle invitation est nécessaire');
  });

  it('après un oubli, enregistre le nouveau mot de passe par le lien de réinitialisation', async () => {
    const { element, saisir, attendre } = await ouvrir('jeton-2', true, 'reinitialisation');
    expect(element.querySelector('h1')!.textContent).toContain('Nouveau mot de passe');
    expect(element.querySelector('#prenom, #nom')).toBeNull();

    await saisir('mot-de-passe', 'Nouveau2027!');
    await saisir('confirmation', 'Nouveau2027!');
    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    await attendre();

    const requete = serveur.expectOne('/api/auth/mot-de-passe-oublie/reinitialisation');
    expect(requete.request.body).toEqual({ jeton: 'jeton-2', motDePasse: 'Nouveau2027!', confirmation: 'Nouveau2027!' });
    requete.flush(null, { status: 204, statusText: 'No Content' });
    await attendre();
    await attendre();

    expect(element.querySelector('h1')!.textContent).toContain('Mot de passe enregistré');
  });

  it('après un oubli, un lien expiré propose d’en demander un autre', async () => {
    const { element } = await ouvrir('jeton-perime', false, 'reinitialisation');

    expect(element.querySelector('a[href="/mot-de-passe-oublie"]')).not.toBeNull();
    expect(element.textContent).not.toContain('invitation');
  });

  it('traite un lien sans jeton comme un lien plus valable', async () => {
    const { element } = await ouvrir('');

    expect(element.querySelector('h1')!.textContent).toContain('Lien plus valable');
  });
});
