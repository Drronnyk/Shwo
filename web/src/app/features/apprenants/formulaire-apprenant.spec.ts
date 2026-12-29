import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { Apprenant, ProfilApprenant } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { FormulaireApprenant } from './formulaire-apprenant';

const PROFIL: ProfilApprenant = {
  piece: { type: 'Cni', numero: '123456789', expireLe: '2030-01-31' },
  etatCivil: { dateNaissance: '1998-04-12', lieuNaissance: 'Bafoussam', sexe: 'Feminin', nationalite: 'CM', ville: 'Douala', quartier: 'Makepe' },
  niveauEtudes: 'Licence',
  profession: 'Infirmière',
  objectif: 'Visa',
  responsable: { nom: 'Rose Mbarga', filiation: 'Mere', telephone: '+33612345678' },
};

const FICHE_ANCIENNE: ProfilApprenant = {
  piece: null, etatCivil: null, niveauEtudes: null, profession: null, objectif: null, responsable: null,
};

/** La pièce et la naissance d'un majeur : le minimum pour enregistrer. */
const MINIMUM = [['date-naissance', '1998-04-12'], ['piece-type', 'Cni'], ['piece-numero', '123456789']];

const AICHA: Apprenant = {
  id: 'a1', nom: 'Mbarga', prenom: 'Aïcha', telephone: '+237677123456', email: null, langueInterface: 'Francais', siteId: 's1', profil: PROFIL,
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
    const enregistres: string[] = [];
    fixture.componentInstance.enregistre.subscribe((id) => enregistres.push(id));
    const element: HTMLElement = fixture.nativeElement;
    const champ = (id: string) => element.querySelector<HTMLInputElement>(`#${id}`)!;
    const saisir = (id: string, valeur: string) => {
      champ(id).value = valeur;
      champ(id).dispatchEvent(new Event(champ(id).tagName === 'SELECT' ? 'change' : 'input'));
      fixture.detectChanges();
    };
    return { fixture, enregistres, element, attendre, champ, saisir };
  }

  afterEach(() => {
    serveur.verify();
    sessionStorage.clear();
  });

  it('marque d’un astérisque rouge les champs obligatoires, et explique l’astérisque', async () => {
    const { element, champ } = await ouvrir();
    const marques = Array.from(element.querySelectorAll('shwo-champ'))
      .filter((c) => c.querySelector('.champ__obligatoire'))
      .map((c) => c.querySelector('label')!.getAttribute('for'));

    const obligatoires = ['prenom', 'nom', 'date-naissance', 'piece-type', 'piece-numero', 'telephone'];
    expect(marques).toEqual(obligatoires);
    for (const id of obligatoires) {
      expect(champ(id).getAttribute('aria-required')).toBe('true');
    }
    expect(element.querySelector('.formulaire__legende')!.textContent).toContain('Champ obligatoire');
  });

  it('donne un exemple dans chaque champ, sans texte d’aide sous le téléphone', async () => {
    const { element, champ } = await ouvrir();

    for (const id of ['prenom', 'nom', 'telephone', 'email']) {
      expect(champ(id).placeholder).not.toBe('');
    }
    expect(champ('telephone').placeholder).toBe('6 77 12 34 56');
    expect(element.querySelector('#telephone-message')).toBeNull();
  });

  it('enregistre un numéro étranger avec l’indicatif choisi dans la liste', async () => {
    const { fixture, element, champ, attendre, saisir } = await ouvrir();

    element.querySelector<HTMLButtonElement>('.indicatif__bouton')!.click();
    fixture.detectChanges();
    const recherche = element.querySelector<HTMLInputElement>('.indicatif__recherche')!;
    recherche.value = 'France';
    recherche.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    element.querySelector<HTMLElement>('[role="option"]')!.click();
    fixture.detectChanges();
    expect(champ('telephone').placeholder).toBe('Numéro sans l’indicatif');

    for (const [id, valeur] of [['prenom', 'Claire'], ['nom', 'Martin'], ['telephone', '6 12 34 56 78'], ...MINIMUM]) {
      saisir(id, valeur);
    }
    element.querySelector('form')!.dispatchEvent(new Event('submit'));

    const requete = serveur.expectOne('/api/apprenants');
    expect(requete.request.body.telephone).toBe('+33612345678');
    requete.flush({ apprenantId: 'a9', telephoneDejaConnu: false });
    await attendre();
  });

  it('garde le bouton Enregistrer grisé tant qu’un champ obligatoire manque', async () => {
    const { element, saisir } = await ouvrir();
    const bouton = element.querySelector<HTMLButtonElement>('button[type="submit"]')!;

    expect(bouton.disabled).toBe(true);
    saisir('prenom', 'Paul');
    saisir('nom', 'Ndongo');
    expect(bouton.disabled).toBe(true);
    saisir('telephone', '577 12 34 56');
    expect(bouton.disabled).toBe(true);
    saisir('telephone', '677 12 34 56');
    expect(bouton.disabled).toBe(true);
    for (const [id, valeur] of MINIMUM) {
      expect(bouton.disabled).toBe(true);
      saisir(id, valeur);
    }
    expect(bouton.disabled).toBe(false);
    saisir('email', 'pas-un-email');
    expect(bouton.disabled).toBe(true);
  });

  it('explique ce qui ne va pas dès qu’on quitte un champ mal rempli', async () => {
    const { fixture, element, champ } = await ouvrir();
    expect(element.querySelector('#telephone-message')).toBeNull();

    champ('telephone').value = '577 12 34 56';
    champ('telephone').dispatchEvent(new Event('input'));
    champ('telephone').dispatchEvent(new Event('blur'));
    fixture.detectChanges();

    expect(element.querySelector('#telephone-message')!.textContent).toContain('commençant par 6 ou 2');
    expect(element.querySelector('#prenom-message')).toBeNull();
  });

  it('enregistre le nouvel apprenant du directeur dans le site affiché en haut, sans choix possible', async () => {
    sessionStorage.setItem('shwo.site', 's2');
    const { element, enregistres, attendre, saisir } = await ouvrir(undefined, { siteId: null, role: 'Directeur' });

    expect(element.querySelector('#site')).toBeNull();
    expect(element.textContent!.replace(/\s+/g, '')).toContain('SiteBastos');

    for (const [id, valeur] of [['prenom', 'Paul'], ['nom', 'Ndongo'], ['telephone', '677123456'], ...MINIMUM]) {
      saisir(id, valeur);
    }
    element.querySelector('form')!.dispatchEvent(new Event('submit'));

    const requete = serveur.expectOne('/api/apprenants');
    expect(requete.request.body.siteId).toBe('s2');
    expect(requete.request.body.telephone).toBe('+237677123456');
    requete.flush({ apprenantId: 'a9', telephoneDejaConnu: true });
    await attendre();
    // Le message passe par une notification, pas par l'adresse : une actualisation ne le fait pas revenir.
    expect(enregistres).toEqual(['a9']);
    expect(TestBed.inject(Notifications).liste().map((n) => [n.ton, n.message.slice(0, 32)])).toEqual([
      ['attention', 'Un autre apprenant a déjà ce num'],
      ['succes', 'Fiche de Paul Ndongo enregistrée'],
    ]);
  });

  it('avec un identifiant, charge la fiche et pré-remplit les champs', async () => {
    const { element, attendre, champ } = await ouvrir('a1');
    serveur.expectOne('/api/apprenants/a1').flush(AICHA);
    await attendre();

    expect(champ('prenom').value).toBe('Aïcha');
    expect(champ('nom').value).toBe('Mbarga');
    expect(champ('telephone').value).toBe('677123456');
    expect(element.querySelector('.indicatif__bouton')!.textContent).toContain('+237');
    expect(element.querySelector<HTMLInputElement>('input[value="Francais"]')!.checked).toBe(true);
    expect(element.querySelector('#site')).toBeNull();
  });

  it('enregistre la fiche corrigée puis le signale au panneau', async () => {
    const { element, enregistres, attendre, champ } = await ouvrir('a1');
    serveur.expectOne('/api/apprenants/a1').flush(AICHA);
    await attendre();

    champ('nom').value = '  Mbarga Ndzi ';
    champ('nom').dispatchEvent(new Event('input'));
    champ('email').value = 'aicha@exemple.cm';
    champ('email').dispatchEvent(new Event('input'));
    element.querySelector('form')!.dispatchEvent(new Event('submit'));

    const requete = serveur.expectOne('/api/apprenants/a1');
    expect(requete.request.method).toBe('PUT');
    expect(requete.request.body).toEqual({
      nom: 'Mbarga Ndzi', prenom: 'Aïcha', telephone: '+237677123456', email: 'aicha@exemple.cm', langueInterface: 'Francais', profil: PROFIL,
    });
    requete.flush({ ...AICHA, nom: 'Mbarga Ndzi' });
    await attendre();

    expect(enregistres).toEqual(['a1']);
    expect(TestBed.inject(Notifications).liste()[0].message).toBe('Fiche de Aïcha Mbarga Ndzi mise à jour.');
  });

  it('exige un parent ou tuteur pour un mineur, et l’envoie en entier', async () => {
    const { element, saisir, attendre } = await ouvrir();
    const bouton = element.querySelector<HTMLButtonElement>('button[type="submit"]')!;
    const exige = () => element.querySelector('label[for="responsable-nom"] .champ__obligatoire') !== null;
    for (const [id, valeur] of [['prenom', 'Paul'], ['nom', 'Ndongo'], ['telephone', '677123456'], ...MINIMUM]) {
      saisir(id, valeur);
    }
    expect(exige()).toBe(false);

    const annee = new Date().getFullYear() - 10;
    saisir('date-naissance', `${annee}-01-01`);
    expect(exige()).toBe(true);
    expect(bouton.disabled).toBe(true);

    saisir('responsable-nom', ' Rose Ndongo ');
    saisir('responsable-filiation', 'Mere');
    expect(bouton.disabled).toBe(true);
    saisir('responsable-telephone', '699 88 77 66');
    expect(bouton.disabled).toBe(false);

    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    const requete = serveur.expectOne('/api/apprenants');
    expect(requete.request.body.profil.responsable).toEqual({ nom: 'Rose Ndongo', filiation: 'Mere', telephone: '+237699887766' });
    requete.flush({ apprenantId: 'a9', telephoneDejaConnu: false });
    await attendre();
  });

  it('n’accepte pas un parent ou tuteur à moitié rempli, même pour un majeur', async () => {
    const { element, saisir, attendre } = await ouvrir('a1');
    serveur.expectOne('/api/apprenants/a1').flush({ ...AICHA, profil: { ...PROFIL, responsable: null } });
    await attendre();
    const bouton = element.querySelector<HTMLButtonElement>('button[type="submit"]')!;
    expect(bouton.disabled).toBe(false);

    saisir('responsable-nom', 'Rose');
    expect(bouton.disabled).toBe(true);
    saisir('responsable-nom', '');
    expect(bouton.disabled).toBe(false);
  });

  it('oublie l’expiration d’un acte de naissance', async () => {
    const { element, saisir, champ, attendre } = await ouvrir('a1');
    serveur.expectOne('/api/apprenants/a1').flush(AICHA);
    await attendre();
    expect(champ('piece-expiration').value).toBe('2030-01-31');

    saisir('piece-type', 'ActeNaissance');
    expect(champ('piece-expiration')).toBeNull();
    element.querySelector('form')!.dispatchEvent(new Event('submit'));

    const requete = serveur.expectOne('/api/apprenants/a1');
    expect(requete.request.body.profil.piece).toEqual({ type: 'ActeNaissance', numero: '123456789', expireLe: null });
    requete.flush(AICHA);
    await attendre();
  });

  it('ouvre une fiche ancienne, à compléter avant d’enregistrer', async () => {
    const { element, attendre, champ, saisir } = await ouvrir('a1');
    serveur.expectOne('/api/apprenants/a1').flush({ ...AICHA, profil: FICHE_ANCIENNE });
    await attendre();

    const bouton = element.querySelector<HTMLButtonElement>('button[type="submit"]')!;
    expect(champ('piece-numero').value).toBe('');
    expect(bouton.disabled).toBe(true);
    for (const [id, valeur] of MINIMUM) {
      saisir(id, valeur);
    }
    expect(bouton.disabled).toBe(false);
  });

  it('sépare un numéro étranger enregistré en indicatif et numéro', async () => {
    const { element, attendre, champ } = await ouvrir('a1');
    serveur.expectOne('/api/apprenants/a1').flush({ ...AICHA, telephone: '+2348031234567' });
    await attendre();

    expect(element.querySelector('.indicatif__bouton')!.textContent).toContain('+234');
    expect(champ('telephone').value).toBe('8031234567');
  });

  it('signale une fiche introuvable (archivée ou d’un autre site)', async () => {
    const { element, attendre } = await ouvrir('a1');
    serveur.expectOne('/api/apprenants/a1').flush({ title: 'introuvable' }, { status: 404, statusText: 'Not Found' });
    await attendre();

    expect(element.querySelector('[role="alert"]')!.textContent).toContain('introuvable');
    expect(element.querySelector('form')).toBeNull();
  });

  it('corrige les coordonnées d’un client sans lui demander sa pièce', async () => {
    const { element, attendre, champ, saisir, enregistres } = await ouvrir('a1');
    serveur.expectOne('/api/apprenants/a1').flush({ ...AICHA, estClient: true, profil: FICHE_ANCIENNE });
    await attendre();
    expect(champ('piece-type')).toBeNull();
    expect(champ('date-naissance')).toBeNull();

    saisir('nom', 'Eto');
    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    await attendre();
    const requete = serveur.expectOne('/api/apprenants/a1');
    expect(requete.request.body).toMatchObject({ nom: 'Eto', profil: null });
    requete.flush({});
    await attendre();
    expect(enregistres).toEqual(['a1']);
  });
});
