import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Role } from '../../core/modeles';
import { Visage } from './visage';

const AICHA = { nom: 'Mbarga', prenom: 'Aïcha', photoModifieeLe: '2027-03-01T09:00:00Z' };

describe('Visage', () => {
  let serveur: HttpTestingController;

  async function montrer(entrees: Record<string, unknown>, role: Role = 'Directeur') {
    URL.createObjectURL = vi.fn(() => 'blob:visage');
    sessionStorage.setItem(
      'shwo.session',
      JSON.stringify({
        jeton: { valeur: 'j', expiration: new Date(Date.now() + 86_400_000).toISOString() },
        utilisateur: { id: 'u1', email: 'a@shwo.cm', role, siteId: null },
      }),
    );
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
    serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(Visage);
    fixture.componentRef.setInput('id', 'p1');
    for (const [cle, valeur] of Object.entries(entrees)) fixture.componentRef.setInput(cle, valeur);
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    await attendre();
    return { element: fixture.nativeElement as HTMLElement, attendre };
  }

  afterEach(() => {
    serveur.verify();
    sessionStorage.clear();
    vi.unstubAllGlobals();
  });

  it('montre les initiales, sans rien demander au serveur, quand il n’y a pas de photo', async () => {
    const { element } = await montrer({ personne: { nom: 'Mbarga', prenom: 'Aïcha' } });

    expect(element.textContent!.trim()).toBe('AM');
    expect(element.querySelector('img')).toBeNull();
  });

  it('montre la photo à la place des initiales', async () => {
    const { element, attendre } = await montrer({ personne: AICHA });
    serveur.expectOne((r) => r.url === '/api/apprenants/p1/photo').flush(new Blob(['x']));
    await attendre();
    await attendre();

    expect(element.querySelector('img')!.getAttribute('src')).toBe('blob:visage');
    expect(element.textContent!.trim()).toBe('');
  });

  it('ne demande pas la photo d’un enseignant pour une secrétaire, qui n’y a pas droit', async () => {
    const { element } = await montrer({ sujet: 'personnel', personne: AICHA }, 'Secretaire');

    expect(element.textContent!.trim()).toBe('AM');
  });

  it('attend que la ligne approche de l’écran pour demander la photo', async () => {
    let approcher = (_: { isIntersecting: boolean }[]) => undefined as void;
    vi.stubGlobal(
      'IntersectionObserver',
      class {
        constructor(rappel: typeof approcher) {
          approcher = rappel;
        }
        observe() {}
        disconnect() {}
      },
    );
    const { attendre } = await montrer({ personne: AICHA });
    serveur.expectNone((r) => r.url === '/api/apprenants/p1/photo');

    approcher([{ isIntersecting: true }]);
    await attendre();

    serveur.expectOne((r) => r.url === '/api/apprenants/p1/photo').flush(new Blob(['x']));
  });
});
