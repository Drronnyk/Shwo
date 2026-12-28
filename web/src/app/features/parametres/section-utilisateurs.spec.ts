import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { FicheOuverte } from '../../core/fiche-ouverte';
import { MembrePersonnel, Utilisateur } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { monterConfirmation } from '../../shared/ui/confirmation-essais';
import { SectionUtilisateurs } from './section-utilisateurs';

const BASE: Utilisateur = {
  id: 'u1', email: 'dir@shwo.cm', role: 'Directeur', siteId: null, actif: true, statut: 'Actif',
  membreId: null, apprenantId: null, nom: null, prenom: null, photoModifieeLe: null,
};
const AWA: Utilisateur = {
  ...BASE, id: 'u2', email: 'awa@shwo.cm', role: 'Secretaire', siteId: 's1', membreId: 'm2', nom: 'Ndongo', prenom: 'Awa',
};
const PAUL: Utilisateur = {
  ...AWA, id: 'u3', email: 'paul@shwo.cm', role: 'Enseignant', membreId: 'm3', nom: 'Fouda', prenom: 'Paul', statut: 'InvitationExpiree',
};
const GUICHET: Utilisateur = { ...BASE, id: 'u4', email: 'guichet@shwo.cm', role: 'Secretaire', siteId: 's1' };
const AICHA: Utilisateur = {
  ...BASE, id: 'u5', email: 'mbarga@mail.cm', role: 'Apprenant', siteId: 's1', apprenantId: 'a5', nom: 'Mbarga', prenom: 'Aïcha',
};
const FICHE_AWA: MembrePersonnel = {
  id: 'm2', nom: 'Ndongo', prenom: 'Awa', telephone: '+237677123456', email: 'awa@shwo.cm', role: 'Secretaire', siteId: 's1',
  languesEnseignees: [], arriveLe: '2027-05-20T09:30:00Z', actif: true,
};

describe('Paramètres › Utilisateurs et accès', () => {
  let serveur: HttpTestingController;

  beforeAll(() => {
    HTMLDialogElement.prototype.showModal = function (this: HTMLDialogElement) {
      this.setAttribute('open', '');
    };
    HTMLDialogElement.prototype.close = function (this: HTMLDialogElement) {
      this.removeAttribute('open');
      this.dispatchEvent(new Event('close'));
    };
  });

  async function ouvrir(utilisateurs = [BASE, AWA, PAUL, GUICHET, AICHA]) {
    sessionStorage.setItem(
      'shwo.session',
      JSON.stringify({
        jeton: { valeur: 'j', expiration: new Date(Date.now() + 86_400_000).toISOString() },
        utilisateur: { id: 'u1', email: 'dir@shwo.cm', role: 'Directeur', siteId: null },
      }),
    );
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
    serveur = TestBed.inject(HttpTestingController);
    const afficher = vi.spyOn(TestBed.inject(Notifications), 'afficher');
    const fixture = TestBed.createComponent(SectionUtilisateurs);
    const element: HTMLElement = fixture.nativeElement;
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    await attendre();
    serveur.expectOne('/api/sites').flush([{ id: 's1', nom: 'Akwa', ville: 'Douala' }]);
    serveur.expectOne('/api/langues').flush([]);
    serveur.expectOne('/api/tarifs').flush([]);
    serveur.expectOne('/api/utilisateurs').flush(utilisateurs);
    await attendre();

    const ligne = (texte: string) =>
      Array.from(element.querySelectorAll<HTMLElement>('.utilisateur')).find((l) => l.textContent!.includes(texte))!;
    const choix = async (texte: string) => {
      ligne(texte).querySelector<HTMLButtonElement>('.menu-ligne__bouton')!.click();
      await attendre();
      return Array.from(ligne(texte).querySelectorAll<HTMLButtonElement>('[role="menuitem"]'));
    };
    const choisir = async (texte: string, action: string) => {
      (await choix(texte)).find((b) => b.textContent!.includes(action))!.click();
      await attendre();
    };
    const popup = monterConfirmation();
    return { element, attendre, ligne, choix, choisir, afficher, popup };
  }

  const textes = (boutons: HTMLButtonElement[]) => boutons.map((b) => b.textContent!.trim());

  it('montre chaque compte avec le nom, le rôle, le site et le statut', async () => {
    const { ligne } = await ouvrir();

    expect(ligne('Awa Ndongo').textContent).toContain('awa@shwo.cm');
    expect(ligne('Awa Ndongo').textContent).toContain('Secrétaire · Akwa');
    expect(ligne('Awa Ndongo').textContent).toContain('Actif');
    expect(ligne('Paul Fouda').textContent).toContain('Invitation expirée');
    expect(ligne('dir@shwo.cm').textContent).toContain('Directeur · Tous les sites');
    expect(ligne('dir@shwo.cm').textContent).toContain('Vous');
  });

  it('cherche sans accents et filtre par rôle', async () => {
    const { element, attendre } = await ouvrir();
    const noms = () => Array.from(element.querySelectorAll('.utilisateur__nom')).map((n) => n.textContent!.trim());

    const recherche = element.querySelector<HTMLInputElement>('#recherche-utilisateur')!;
    recherche.value = 'aicha';
    recherche.dispatchEvent(new Event('input'));
    await attendre();
    expect(noms()).toEqual(['Aïcha Mbarga']);

    recherche.value = '';
    recherche.dispatchEvent(new Event('input'));
    const role = element.querySelector<HTMLSelectElement>('.filtres__choix select')!;
    role.value = 'Secretaire';
    role.dispatchEvent(new Event('change'));
    await attendre();
    expect(noms()).toEqual(['Awa Ndongo', 'guichet@shwo.cm']);
  });

  it('ne propose au directeur ni de se désactiver ni de changer son propre rôle', async () => {
    const { choix } = await ouvrir();

    expect(textes(await choix('dir@shwo.cm'))).toEqual(['Envoyer un lien de mot de passe']);
  });

  it('ne propose pas de changer le rôle d’un apprenant', async () => {
    const { choix } = await ouvrir();

    expect(textes(await choix('Aïcha'))).toEqual(['Voir la fiche', 'Envoyer un lien de mot de passe', 'Désactiver']);
  });

  it('ouvre la fiche de la personne', async () => {
    const { choisir } = await ouvrir();

    await choisir('Awa Ndongo', 'Voir la fiche');

    expect(TestBed.inject(FicheOuverte).demande()).toEqual({ type: 'membre', id: 'm2', edition: false });
  });

  it('renvoie une invitation expirée', async () => {
    const { choisir, attendre, afficher, popup } = await ouvrir();

    await choisir('Paul Fouda', 'Renvoyer l’invitation');
    serveur.expectNone('/api/personnel/m3/invitation');
    expect(popup.texte()).toContain('Le lien déjà reçu ne marchera plus.');
    await popup.valider();
    const requete = serveur.expectOne('/api/personnel/m3/invitation');
    expect(requete.request.body).toEqual({ email: 'paul@shwo.cm' });
    requete.flush({ statut: 'InvitationEnvoyee', email: 'paul@shwo.cm', invitationEnvoyeeLe: null, invitationExpireLe: null, emailEnvoye: true });
    await attendre();

    expect(afficher).toHaveBeenCalledWith('Invitation envoyée à paul@shwo.cm.');
    serveur.expectOne('/api/utilisateurs').flush([]);
  });

  it('envoie un lien de mot de passe à l’adresse du compte', async () => {
    const { choisir, attendre, afficher, popup } = await ouvrir();

    await choisir('Awa Ndongo', 'Envoyer un lien');
    serveur.expectNone('/api/auth/mot-de-passe-oublie');
    expect(popup.texte()).toContain('envoyer un lien de mot de passe à awa@shwo.cm ?');
    await popup.valider();
    const requete = serveur.expectOne('/api/auth/mot-de-passe-oublie');
    expect(requete.request.body).toEqual({ email: 'awa@shwo.cm' });
    requete.flush(null, { status: 202, statusText: 'Accepted' });
    await attendre();

    expect(afficher).toHaveBeenCalledOnce();
  });

  it('désactive par la fiche quand il y en a une, après confirmation', async () => {
    const { choisir, attendre, popup } = await ouvrir();

    await choisir('Awa Ndongo', 'Désactiver');
    expect(popup.texte()).toContain('Êtes-vous sûr de vouloir désactiver le compte de Awa Ndongo ?');
    expect(popup.texte()).toContain('sa fiche du personnel sera désactivée');
    await popup.valider();

    serveur.expectOne('/api/personnel/m2/desactivation').flush({});
    await attendre();
    serveur.expectOne('/api/utilisateurs').flush([{ ...AWA, actif: false, statut: 'Desactive' }]);
  });

  it('désactive le compte lui-même quand il n’a pas de fiche, et montre un refus du serveur', async () => {
    const { choisir, popup } = await ouvrir();

    await choisir('guichet@shwo.cm', 'Désactiver');
    await popup.valider();
    serveur
      .expectOne('/api/utilisateurs/u4/desactivation')
      .flush({ title: 'conflit', status: 409, detail: 'Refusé.' }, { status: 409, statusText: 'Conflict' });
    await popup.attendre();

    expect(popup.ouvert()).toBe(true);
    expect(popup.texte()).toContain('Refusé.');
  });

  it('ne réactive un compte qu’après confirmation', async () => {
    const { choisir, attendre, afficher, popup } = await ouvrir([BASE, { ...GUICHET, actif: false, statut: 'Desactive' }]);

    await choisir('guichet@shwo.cm', 'Réactiver');
    expect(popup.texte()).toContain('Êtes-vous sûr de vouloir réactiver le compte de guichet@shwo.cm ?');
    serveur.expectNone('/api/utilisateurs/u4/reactivation');

    await popup.valider();
    serveur.expectOne('/api/utilisateurs/u4/reactivation').flush({});
    await attendre();
    serveur.expectOne('/api/utilisateurs').flush([BASE, GUICHET]);
    expect(afficher).toHaveBeenCalledWith('guichet@shwo.cm peut de nouveau se connecter.');
  });

  it('change le poste par la fiche quand il y en a une', async () => {
    const { element, choisir, attendre } = await ouvrir();

    await choisir('Awa Ndongo', 'Changer le rôle');
    serveur.expectOne('/api/personnel/m2').flush(FICHE_AWA);
    await attendre();
    expect(element.querySelector('#poste-titre')!.textContent).toContain('Awa Ndongo');
    element.querySelector('.boite-poste form')!.dispatchEvent(new Event('submit'));
    await attendre();

    const requete = serveur.expectOne('/api/personnel/m2/poste');
    expect(requete.request.body).toEqual({ role: 'Secretaire', siteId: 's1', languesEnseignees: [] });
    requete.flush(FICHE_AWA);
    await attendre();
    serveur.expectOne('/api/utilisateurs').flush([]);
  });

  it('change le rôle d’un compte sans fiche, sans demander de langues à un enseignant', async () => {
    const { element, choisir, attendre, afficher, popup } = await ouvrir();

    await choisir('guichet@shwo.cm', 'Changer le rôle');
    const role = element.querySelector<HTMLSelectElement>('#poste-role')!;
    role.value = 'Enseignant';
    // Comme dans un vrai navigateur, l'événement remonte jusqu'à la page : rien n'est encore changé pour autant.
    role.dispatchEvent(new Event('change', { bubbles: true }));
    await attendre();
    expect(element.querySelector('shwo-choix-langues')).toBeNull();
    element.querySelector('.boite-poste form')!.dispatchEvent(new Event('submit'));
    await attendre();

    serveur.expectNone('/api/utilisateurs/u4/role');
    expect(afficher).not.toHaveBeenCalled();
    expect(popup.texte()).toContain('Nouveau poste : enseignant, site Akwa.');
    await popup.valider();
    const requete = serveur.expectOne('/api/utilisateurs/u4/role');
    expect(requete.request.body).toEqual({ role: 'Enseignant', siteId: 's1' });
    requete.flush({});
    await attendre();
    serveur.expectOne('/api/utilisateurs').flush([]);
  });
});
