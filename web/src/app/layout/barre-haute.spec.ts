import { registerLocaleData } from '@angular/common';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import localeFr from '@angular/common/locales/fr';
import { LOCALE_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AbonnementCentre, Role, UsageForfait } from '../core/modeles';
import { BarreHaute } from './barre-haute';

registerLocaleData(localeFr);

const ABONNEMENT: AbonnementCentre = {
  forfaitId: 'f1', forfait: 'Croissance', debut: '2027-01-01', fin: '2027-01-31', etat: 'BientotFini', joursRestants: 7,
};

describe('Le compte', () => {
  afterEach(() => sessionStorage.clear());

  function ouvrir(identite: { prenom?: string; nom?: string }) {
    sessionStorage.setItem(
      'shwo.session',
      JSON.stringify({
        jeton: { valeur: 'j', expiration: new Date(Date.now() + 86_400_000).toISOString() },
        utilisateur: { id: 'u1', email: 'ronny.tech.app+gina@gmail.com', role: 'Secretaire', siteId: 's1', ...identite },
      }),
    );
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: LOCALE_ID, useValue: 'fr' }],
    });
    const fixture = TestBed.createComponent(BarreHaute);
    fixture.componentRef.setInput('ecranEtroit', false);
    fixture.componentRef.setInput('replie', false);
    fixture.componentRef.setInput('tiroirOuvert', false);
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    const bouton = element.querySelector<HTMLElement>('.barre__compte')!;
    bouton.click();
    fixture.detectChanges();
    return {
      initiales: bouton.querySelector('shwo-avatar')!.textContent!.trim(),
      barre: element.querySelector('.barre__compte-nom')!.textContent,
      menu: element.querySelector('.compte__nom')!.textContent,
    };
  }

  it('porte le prénom et le nom dans la barre et dans le menu, et leurs initiales', () => {
    expect(ouvrir({ prenom: 'Gina', nom: 'Gina Vega' })).toEqual({ initiales: 'GV', barre: 'Gina Vega', menu: 'Gina Vega' });
  });

  it('se rabat sur l’adresse quand le nom n’est pas connu', () => {
    expect(ouvrir({}).menu).toBe('ronny.tech.app+gina@gmail.com');
  });
});

describe('La cloche', () => {
  afterEach(() => sessionStorage.clear());

  async function ouvrir(role: Role, abonnement?: AbonnementCentre | null, usage: UsageForfait[] = []) {
    sessionStorage.setItem(
      'shwo.session',
      JSON.stringify({
        jeton: { valeur: 'j', expiration: new Date(Date.now() + 86_400_000).toISOString() },
        utilisateur: { id: 'u1', email: 'awa@goethe.cm', role, siteId: 's1' },
      }),
    );
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: LOCALE_ID, useValue: 'fr' }],
    });
    const fixture = TestBed.createComponent(BarreHaute);
    fixture.componentRef.setInput('ecranEtroit', false);
    fixture.componentRef.setInput('replie', false);
    fixture.componentRef.setInput('tiroirOuvert', false);
    fixture.detectChanges();
    const appels = TestBed.inject(HttpTestingController).match('/api/centre/abonnement');
    appels.forEach((a) => a.flush(abonnement ?? null));
    TestBed.inject(HttpTestingController).match('/api/centre/abonnement/usage').forEach((a) => a.flush(usage));
    await new Promise((r) => setTimeout(r));
    fixture.detectChanges();
    const cloche = (fixture.nativeElement as HTMLElement).querySelector<HTMLElement>('[aria-label^="Notifications"]')!;
    cloche.click();
    fixture.detectChanges();
    return { appels, cloche, element: fixture.nativeElement as HTMLElement };
  }

  it('prévient le directeur que l’abonnement arrive à échéance', async () => {
    const { cloche, element } = await ouvrir('Directeur', ABONNEMENT);

    expect(cloche.getAttribute('aria-label')).toContain('abonnement à renouveler');
    expect(cloche.querySelector('.barre__compteur')!.textContent).toBe('1');
    expect(element.textContent).toContain('prend fin dans 7 jours');
    expect(element.textContent).toContain('31 janvier 2027');
  });

  it('se tait tant que l’échéance est loin, ou sans abonnement', async () => {
    const { cloche } = await ouvrir('Directeur', { ...ABONNEMENT, etat: 'EnCours', joursRestants: 20 });
    expect(cloche.querySelector('.barre__compteur')).toBeNull();
  });

  it('prévient le directeur quand une limite du forfait approche', async () => {
    const { cloche, element } = await ouvrir('Directeur', { ...ABONNEMENT, etat: 'EnCours', joursRestants: 20 }, [
      { ressource: 'Etudiants', utilise: 82, limite: 100, alerte: true },
      { ressource: 'Emplacements', utilise: 1, limite: 1, alerte: false },
    ]);

    expect(cloche.querySelector('.barre__compteur')!.textContent).toBe('1');
    expect(cloche.getAttribute('aria-label')).toContain('limite du forfait proche');
    expect(element.textContent).toContain('Étudiants : 82 sur 100');
    expect(element.textContent).not.toContain('Emplacements');
  });

  it('ne demande pas l’abonnement pour une secrétaire', async () => {
    expect((await ouvrir('Secretaire')).appels).toHaveLength(0);
  });
});
