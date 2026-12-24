import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { FicheOuverte } from '../core/fiche-ouverte';
import { imiterLesDialogues } from '../shared/ui/dialogue-essais';
import { HoteFiche } from './hote-fiche';

describe('Panneaux par-dessus la page', () => {
  let serveur: HttpTestingController;

  beforeAll(imiterLesDialogues);
  afterEach(() => sessionStorage.clear());

  async function ouvrir() {
    sessionStorage.setItem(
      'shwo.session',
      JSON.stringify({
        jeton: { valeur: 'j', expiration: new Date(Date.now() + 86_400_000).toISOString() },
        utilisateur: { id: 'u1', email: 'a@shwo.cm', role: 'Secretaire', siteId: 's1' },
      }),
    );
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
    serveur = TestBed.inject(HttpTestingController);
    const fiche = TestBed.inject(FicheOuverte);
    fiche.creer('apprenant');
    const fixture = TestBed.createComponent(HoteFiche);
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    await attendre();
    serveur.expectOne('/api/sites').flush([{ id: 's1', nom: 'Akwa', ville: 'Douala' }]);
    serveur.expectOne('/api/langues').flush([]);
    serveur.expectOne('/api/tarifs').flush([]);
    await attendre();
    const element: HTMLElement = fixture.nativeElement;
    const saisir = async (id: string, valeur: string) => {
      const champ = element.querySelector<HTMLInputElement>(`#${id}`)!;
      champ.value = valeur;
      champ.dispatchEvent(new Event(id === 'piece-type' ? 'change' : 'input'));
      await attendre();
    };
    return { fiche, element, attendre, saisir };
  }

  it('enregistre un nouvel apprenant dans un panneau, puis ouvre sa fiche et recharge la liste', async () => {
    const { fiche, element, attendre, saisir } = await ouvrir();
    expect(element.querySelector('.panneau__titre')!.textContent).toContain('Nouvel apprenant');
    expect(element.querySelector('.panneau__sous-titre')!.textContent).toContain('Site Akwa');
    expect(element.querySelector('.panneau__onglets')).toBeNull();
    await saisir('prenom', 'Paul');
    await saisir('nom', 'Ndongo');
    await saisir('telephone', '677123456');
    await saisir('date-naissance', '1998-04-12');
    await saisir('piece-type', 'Cni');
    await saisir('piece-numero', '123456789');

    element.querySelector<HTMLButtonElement>('.panneau__pied button[type="submit"]')!.click();
    serveur.expectOne('/api/apprenants').flush({ apprenantId: 'a9', telephoneDejaConnu: false });
    await attendre();

    expect(fiche.demande()).toEqual({ type: 'apprenant', id: 'a9', edition: false });
    expect(fiche.version()).toBe(1);
  });

  it('ne perd pas une saisie sur un clic à côté : il faut choisir d’abandonner', async () => {
    const { fiche, element, attendre, saisir } = await ouvrir();
    await saisir('prenom', 'Paul');

    element.querySelector<HTMLDialogElement>('dialog.panneau')!.click();
    await attendre();
    expect(fiche.demande()).not.toBeNull();

    element.querySelector<HTMLButtonElement>('.alerte-saisie__abandonner')!.click();
    await attendre();
    expect(fiche.demande()).toBeNull();
  });
});
