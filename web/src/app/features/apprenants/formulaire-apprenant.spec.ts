import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter, Router } from '@angular/router';
import { Apprenant } from '../../core/modeles';
import { FormulaireApprenant } from './formulaire-apprenant';

const AICHA: Apprenant = {
  id: 'a1', nom: 'Mbarga', prenom: 'Aïcha', telephone: '+237677123456', email: null, langueInterface: 'Francais', siteId: 's1',
};

describe('Formulaire d’un apprenant', () => {
  let serveur: HttpTestingController;

  async function ouvrir(id?: string, { siteId = 's1' as string | null, role = 'Secretaire' } = {}) {
    sessionStorage.setItem(
      'shwo.session',
      JSON.stringify({
        jeton: { valeur: 'j', expiration: new Date(Date.now() + 86_400_000).toISOString() },
        utilisateur: { id: 'u1', email: 'a@shwo.cm', role, siteId },
      }),
    );
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
    serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(FormulaireApprenant);
    if (id) {
      fixture.componentRef.setInput('id', id);
    }
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    await attendre();
    serveur.expectOne('/api/sites').flush([
      { id: 's1', nom: 'Akwa', ville: 'Douala' },
      { id: 's2', nom: 'Bastos', ville: 'Yaoundé' },
    ]);
    serveur.expectOne('/api/langues').flush([]);
    serveur.expectOne('/api/tarifs').flush([]);
    await attendre();
    const element: HTMLElement = fixture.nativeElement;
    const champ = (id: string) => element.querySelector<HTMLInputElement>(`#${id}`)!;
    return { fixture, element, attendre, champ };
  }

  afterEach(() => {
    serveur.verify();
    sessionStorage.clear();
  });

  it('sans identifiant, enregistre un nouvel apprenant', async () => {
    const { element } = await ouvrir();
    expect(element.querySelector('h1')!.textContent).toContain('Nouvel apprenant');
  });

  it('enregistre le nouvel apprenant du directeur dans le site affiché en haut, sans choix possible', async () => {
    sessionStorage.setItem('shwo.site', 's2');
    const { element, champ, attendre } = await ouvrir(undefined, { siteId: null, role: 'Directeur' });

    expect(element.querySelector('#site')).toBeNull();
    expect(element.textContent).toContain('Site : Bastos, celui affiché en haut.');
    const navigation = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    for (const [id, valeur] of [['prenom', 'Paul'], ['nom', 'Ndongo'], ['telephone', '677123456']]) {
      champ(id).value = valeur;
      champ(id).dispatchEvent(new Event('input'));
    }
    element.querySelector('form')!.dispatchEvent(new Event('submit'));

    const requete = serveur.expectOne('/api/apprenants');
    expect(requete.request.body.siteId).toBe('s2');
    requete.flush({ apprenantId: 'a9', telephoneDejaConnu: false });
    await attendre();
    expect(navigation).toHaveBeenCalledWith(['/apprenants', 'a9'], { queryParams: { enregistre: 1 } });
  });

  it('avec un identifiant, charge la fiche et pré-remplit les champs', async () => {
    const { element, attendre, champ } = await ouvrir('a1');
    serveur.expectOne('/api/apprenants/a1').flush(AICHA);
    await attendre();

    expect(element.querySelector('h1')!.textContent).toContain('Modifier la fiche');
    expect(champ('prenom').value).toBe('Aïcha');
    expect(champ('nom').value).toBe('Mbarga');
    expect(champ('telephone').value).toBe('+237677123456');
    expect(element.querySelector<HTMLInputElement>('input[value="Francais"]')!.checked).toBe(true);
    expect(element.querySelector('#site')).toBeNull();
  });

  it('enregistre la fiche corrigée puis revient sur la fiche', async () => {
    const { element, attendre, champ } = await ouvrir('a1');
    serveur.expectOne('/api/apprenants/a1').flush(AICHA);
    await attendre();
    const navigation = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    champ('nom').value = '  Mbarga Ndzi ';
    champ('nom').dispatchEvent(new Event('input'));
    champ('email').value = 'aicha@exemple.cm';
    champ('email').dispatchEvent(new Event('input'));
    element.querySelector('form')!.dispatchEvent(new Event('submit'));

    const requete = serveur.expectOne('/api/apprenants/a1');
    expect(requete.request.method).toBe('PUT');
    expect(requete.request.body).toEqual({
      nom: 'Mbarga Ndzi', prenom: 'Aïcha', telephone: '+237677123456', email: 'aicha@exemple.cm', langueInterface: 'Francais',
    });
    requete.flush({ ...AICHA, nom: 'Mbarga Ndzi' });
    await attendre();

    expect(navigation).toHaveBeenCalledWith(['/apprenants', 'a1'], { queryParams: { modifie: 1 } });
  });

  it('signale une fiche introuvable (archivée ou d’un autre site)', async () => {
    const { element, attendre } = await ouvrir('a1');
    serveur.expectOne('/api/apprenants/a1').flush({ title: 'introuvable' }, { status: 404, statusText: 'Not Found' });
    await attendre();

    expect(element.querySelector('[role="alert"]')!.textContent).toContain('introuvable');
    expect(element.querySelector('form')).toBeNull();
  });
});
