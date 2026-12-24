import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Notifications } from '../../core/notifications';
import { ChampPhoto } from './champ-photo';

const VERSION = '2026-12-24T09:00:00Z';

describe('Champ photo', () => {
  let serveur: HttpTestingController;

  async function ouvrir(version: string | null = null) {
    vi.stubGlobal('createImageBitmap', async () => ({ width: 800, height: 800, close: () => undefined }));
    URL.createObjectURL = vi.fn(() => 'blob:apercu');
    URL.revokeObjectURL = vi.fn();
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
    serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(ChampPhoto);
    fixture.componentRef.setInput('sujet', 'examens');
    if (version) {
      fixture.componentRef.setInput('id', 'e1');
      fixture.componentRef.setInput('version', version);
    }
    const element: HTMLElement = fixture.nativeElement;
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    await attendre();
    const choisir = async (type: string) => {
      const champ = element.querySelector<HTMLInputElement>('input[type=file]')!;
      Object.defineProperty(champ, 'files', { value: [new File(['x'], 'logo', { type })], configurable: true });
      champ.dispatchEvent(new Event('change'));
      await attendre();
    };
    const retirer = () => element.querySelector<HTMLButtonElement>('.champ-photo__bouton--retirer');
    return { fixture, element, attendre, choisir, retirer };
  }

  afterEach(() => {
    serveur.verify();
    vi.unstubAllGlobals();
  });

  it('est facultatif : sans image choisie, rien ne part au serveur', async () => {
    const { fixture, retirer } = await ouvrir();
    expect(retirer()).toBeNull();
    expect(await fixture.componentInstance.enregistrer('e1')).toBeNull();
  });

  it('montre l’image choisie, mais ne l’envoie qu’à l’enregistrement', async () => {
    const { fixture, element, choisir } = await ouvrir();
    await choisir('image/png');
    expect(element.querySelector('img')!.getAttribute('src')).toBe('blob:apercu');
    serveur.expectNone('/api/examens/e1/photo');

    const envoi = fixture.componentInstance.enregistrer('e1');
    const requete = serveur.expectOne('/api/examens/e1/photo');
    expect(requete.request.method).toBe('PUT');
    expect((requete.request.body as FormData).get('fichier')).toBeInstanceOf(File);
    requete.flush({ photoModifieeLe: VERSION });
    expect(await envoi).toBe(VERSION);
  });

  it('explique le refus d’un fichier et garde l’image précédente', async () => {
    const { element, choisir } = await ouvrir();
    await choisir('image/png');
    await choisir('application/pdf');
    expect(element.querySelector('[role=alert]')!.textContent).toContain('PNG, JPEG ou WebP');
    expect(element.querySelector('img')).not.toBeNull();
  });

  it('retire la photo de la fiche à l’enregistrement seulement', async () => {
    const { fixture, attendre, retirer } = await ouvrir(VERSION);
    serveur.expectOne((r) => r.method === 'GET' && r.url === '/api/examens/e1/photo').flush(new Blob(['x']));
    await attendre();
    retirer()!.click();
    await attendre();

    const envoi = fixture.componentInstance.enregistrer('e1');
    const requete = serveur.expectOne('/api/examens/e1/photo');
    expect(requete.request.method).toBe('DELETE');
    requete.flush({ photoModifieeLe: null });
    expect(await envoi).toBeNull();
  });

  it('si l’envoi échoue, prévient et n’empêche pas la fiche d’être enregistrée', async () => {
    const { fixture, choisir } = await ouvrir();
    const afficher = vi.spyOn(TestBed.inject(Notifications), 'afficher');
    await choisir('image/png');

    const envoi = fixture.componentInstance.enregistrer('e1');
    serveur.expectOne('/api/examens/e1/photo')
      .flush({ title: 'invalide', detail: 'La photo est illisible.' }, { status: 400, statusText: 'Bad Request' });

    expect(await envoi).toBeNull();
    expect(afficher).toHaveBeenCalledWith(expect.stringContaining('La fiche est enregistrée, mais pas'), 'attention');
  });
});
