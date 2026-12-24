import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { MembrePersonnel } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { FormulaireMembre } from './formulaire-membre';

const ESTHER: MembrePersonnel = {
  id: 'm1', nom: 'Ngo Bayiha', prenom: 'Esther', telephone: '+237677123456', email: null,
  role: 'Enseignant', siteId: 's1', languesEnseignees: ['l1'], arriveLe: '2027-05-20T09:30:00Z', actif: true,
};

describe('Formulaire d’un membre du personnel', () => {
  let serveur: HttpTestingController;

  async function ouvrir(id?: string) {
    sessionStorage.setItem(
      'shwo.session',
      JSON.stringify({
        jeton: { valeur: 'j', expiration: new Date(Date.now() + 86_400_000).toISOString() },
        utilisateur: { id: 'u1', email: 'd@shwo.cm', role: 'Directeur', siteId: null },
      }),
    );
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
    serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(FormulaireMembre);
    if (id) {
      fixture.componentRef.setInput('id', id);
    }
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    await attendre();
    serveur.expectOne('/api/sites').flush([{ id: 's1', nom: 'Akwa', ville: 'Douala' }]);
    serveur.expectOne('/api/langues').flush([
      { id: 'l1', nom: 'Anglais', code: 'en' },
      { id: 'l2', nom: 'Allemand', code: 'de' },
    ]);
    serveur.expectOne('/api/tarifs').flush([]);
    await attendre();
    const enregistres: string[] = [];
    fixture.componentInstance.enregistre.subscribe((id) => enregistres.push(id));
    const element: HTMLElement = fixture.nativeElement;
    const saisir = async (selecteur: string, valeur: string) => {
      const champ = element.querySelector<HTMLInputElement | HTMLSelectElement>(selecteur)!;
      champ.value = valeur;
      champ.dispatchEvent(new Event(champ instanceof HTMLSelectElement ? 'change' : 'input'));
      await attendre();
    };
    const bouton = () => element.querySelector<HTMLButtonElement>('button[type="submit"]')!;
    return { fixture, enregistres, element, attendre, saisir, bouton };
  }

  afterEach(() => {
    serveur.verify();
    sessionStorage.clear();
  });

  it('montre les langues seulement pour un enseignant, et grise le bouton tant qu’aucune n’est cochée', async () => {
    const { element, saisir, bouton } = await ouvrir();
    await saisir('#prenom', 'Esther');
    await saisir('#nom', 'Ngo Bayiha');
    await saisir('#telephone', '677 12 34 56');
    expect(element.querySelector('shwo-choix-langues')).toBeNull();
    expect(bouton().hasAttribute('disabled')).toBe(true);

    await saisir('#role', 'Enseignant');
    expect(element.querySelector('shwo-choix-langues')).not.toBeNull();
    expect(bouton().hasAttribute('disabled')).toBe(true);

    await saisir('#role', 'Secretaire');
    expect(element.querySelector('shwo-choix-langues')).toBeNull();
    expect(bouton().hasAttribute('disabled')).toBe(false);
  });

  it('enregistre un enseignant dans le site affiché, avec ses langues', async () => {
    const { element, enregistres, attendre, saisir, bouton } = await ouvrir();
    await saisir('#prenom', 'Esther');
    await saisir('#nom', 'Ngo Bayiha');
    await saisir('#telephone', '677 12 34 56');
    await saisir('#role', 'Enseignant');
    element.querySelectorAll<HTMLInputElement>('input[type="checkbox"]')[1].click();
    await attendre();
    expect(bouton().hasAttribute('disabled')).toBe(false);

    bouton().click();
    const requete = serveur.expectOne('/api/personnel');
    expect(requete.request.body).toEqual({
      prenom: 'Esther', nom: 'Ngo Bayiha', telephone: '+237677123456', email: null,
      languesEnseignees: ['l2'], role: 'Enseignant', siteId: 's1',
    });
    requete.flush({ ...ESTHER, languesEnseignees: ['l2'] });
    await attendre();
    expect(enregistres).toEqual(['m1']);
    expect(TestBed.inject(Notifications).liste()[0].message).toBe('Esther Ngo Bayiha fait maintenant partie du personnel (enseignant).');
  });

  it('enregistre un directeur sans site ni langues', async () => {
    const { element, attendre, saisir, bouton } = await ouvrir();
    await saisir('#prenom', 'Paul');
    await saisir('#nom', 'Tchoumi');
    await saisir('#telephone', '699887766');
    await saisir('#role', 'Directeur');
    expect(element.textContent).toContain('Tous les sites');

    bouton().click();
    const requete = serveur.expectOne('/api/personnel');
    expect(requete.request.body).toEqual(expect.objectContaining({ role: 'Directeur', siteId: null, languesEnseignees: [] }));
    requete.flush({ ...ESTHER, id: 'm2', role: 'Directeur', siteId: null, languesEnseignees: [] });
    await attendre();
  });

  it('en modification, charge la fiche, fige le poste et envoie la correction', async () => {
    const { element, attendre, saisir, bouton } = await ouvrir('m1');
    serveur.expectOne('/api/personnel/m1').flush(ESTHER);
    await attendre();
    await attendre();

    // Le poste se change ailleurs (« Changer le rôle ou le site ») : ici, seules les langues restent.
    expect(element.querySelector('#role')).toBeNull();
    expect(element.querySelectorAll('input[type="checkbox"]:checked').length).toBe(1);
    await saisir('#nom', 'Ngo Bayiha Mvogo');

    bouton().click();
    const requete = serveur.expectOne('/api/personnel/m1');
    expect(requete.request.method).toBe('PUT');
    expect(requete.request.body).toEqual({
      prenom: 'Esther', nom: 'Ngo Bayiha Mvogo', telephone: '+237677123456', email: null, languesEnseignees: ['l1'],
    });
    requete.flush(ESTHER);
    await attendre();
  });

  it('refuse d’enregistrer un enseignant si l’on décoche sa dernière langue', async () => {
    const { element, attendre, bouton } = await ouvrir('m1');
    serveur.expectOne('/api/personnel/m1').flush(ESTHER);
    await attendre();
    await attendre();

    element.querySelector<HTMLInputElement>('input[type="checkbox"]:checked')!.click();
    await attendre();
    expect(bouton().hasAttribute('disabled')).toBe(true);
    expect(element.textContent).toContain('Cochez au moins une langue enseignée.');
  });
});
