import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { intercepteurJeton } from '../core/authentification';
import { Role } from '../core/modeles';
import { Session } from '../core/session';
import { imiterLesDialogues } from '../shared/ui/dialogue-essais';
import { CadenasAcces } from './cadenas-acces';

describe('L’écran de blocage', () => {
  beforeAll(imiterLesDialogues);
  afterEach(() => sessionStorage.clear());

  async function ouvrir(role: Role = 'Directeur') {
    sessionStorage.setItem(
      'shwo.session',
      JSON.stringify({
        jeton: { valeur: 'j', expiration: new Date(Date.now() + 86_400_000).toISOString() },
        utilisateur: { id: 'u1', email: 'awa@goethe.cm', role, siteId: null },
      }),
    );
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(withInterceptors([intercepteurJeton])), provideHttpClientTesting()],
    });
    const naviguer = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const fixture = TestBed.createComponent(CadenasAcces);
    await fixture.whenStable();
    const dialogue = (fixture.nativeElement as HTMLElement).querySelector('dialog')!;
    const repondre = async (status: number, title: string) => {
      TestBed.inject(HttpClient).get('/api/sites').subscribe({ error: () => undefined });
      TestBed.inject(HttpTestingController)
        .expectOne('/api/sites')
        .flush({ title, status, detail: 'L’abonnement a pris fin le 31 janvier 2027.' }, { status, statusText: 'Refus' });
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    return { dialogue, repondre, naviguer, fixture, serveur: TestBed.inject(HttpTestingController), session: TestBed.inject(Session) };
  }

  it('s’ouvre dès que l’API répond que l’abonnement est terminé', async () => {
    const { dialogue, repondre } = await ouvrir();
    expect(dialogue.open).toBe(false);

    await repondre(402, 'abonnement-termine');

    expect(dialogue.open).toBe(true);
    expect(dialogue.textContent).toContain('31 janvier 2027');
    expect(dialogue.textContent).toContain('Réglez la facture');
  });

  it('laisse le directeur télécharger la facture à régler, sans fermer le cadenas', async () => {
    const { dialogue, repondre, fixture, serveur } = await ouvrir();
    await repondre(402, 'abonnement-termine');
    serveur.expectOne('/api/centre/factures').flush([
      { id: 'f1', numero: 'FAC-000001', statut: 'Reglee', montantFcfa: 35_000 },
      { id: 'f2', numero: 'FAC-000002', statut: 'APayer', montantFcfa: 35_000 },
    ]);
    await fixture.whenStable();

    dialogue.querySelector('button')!.click();
    expect(dialogue.querySelector('button')!.textContent).toContain('Télécharger la facture');
    serveur.expectOne('/api/centre/factures/f2/pdf');
    expect(dialogue.open).toBe(true);
  });

  it('déconnecte aussitôt quand on le ferme', async () => {
    const { dialogue, repondre, naviguer, session } = await ouvrir();
    await repondre(402, 'abonnement-termine');

    dialogue.querySelector('button')!.click();

    expect(session.estConnecte()).toBe(false);
    expect(session.blocage()).toBeNull();
    expect(naviguer).toHaveBeenCalledWith(['/connexion']);
  });

  it('renvoie le reste du personnel vers sa direction', async () => {
    const { dialogue, repondre } = await ouvrir('Secretaire');
    await repondre(402, 'abonnement-termine');
    expect(dialogue.textContent).toContain('direction de votre centre');
  });

  it('dit que l’accès est suspendu quand l’administrateur a bloqué le centre', async () => {
    const { dialogue, repondre } = await ouvrir('Secretaire');
    await repondre(402, 'centre-suspendu');
    expect(dialogue.open).toBe(true);
    expect(dialogue.textContent).toContain('Accès suspendu');
    expect(dialogue.textContent).toContain('auprès de l’administrateur de Shwo');
    expect(dialogue.textContent).not.toContain('31 janvier');
  });

  it('se retire au déblocage sans déconnecter, et la lecture refusée repart seule', async () => {
    const { dialogue, repondre, fixture, serveur, session } = await ouvrir('Secretaire');
    await repondre(402, 'centre-suspendu');

    TestBed.inject(HttpClient).get('/api/acces').subscribe();
    serveur.expectOne('/api/acces').flush(null, { status: 204, statusText: 'No Content' });
    await new Promise((r) => setTimeout(r));
    fixture.detectChanges();

    expect(dialogue.open).toBe(false);
    expect(session.estConnecte()).toBe(true);
    serveur.expectOne('/api/sites').flush([]);
  });

  it('refuse un envoi pour de bon', async () => {
    const { repondre, serveur } = await ouvrir('Secretaire');
    await repondre(402, 'centre-suspendu');
    const echec = vi.fn();
    TestBed.inject(HttpClient).post('/api/apprenants', {}).subscribe({ error: echec });
    serveur.expectOne('/api/apprenants').flush({ title: 'centre-suspendu', status: 402 }, { status: 402, statusText: 'Refus' });
    expect(echec).toHaveBeenCalledOnce();
  });

  it('reste fermé pour une autre erreur', async () => {
    const { dialogue, repondre } = await ouvrir();
    await repondre(403, 'interdit');
    expect(dialogue.open).toBe(false);
  });
});
