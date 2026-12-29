import { registerLocaleData } from '@angular/common';
import localeFr from '@angular/common/locales/fr';
import { LOCALE_ID, Type } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { imiterLesDialogues } from '../../shared/ui/dialogue-essais';
import { ListeExamens } from '../examens/liste-examens';
import { ChangementCreneau } from '../inscriptions/changement-creneau';
import { FormulaireInscription } from '../inscriptions/formulaire-inscription';
import { SectionCreneaux } from '../parametres/section-creneaux';
import { monterConfirmation } from '../../shared/ui/confirmation-essais';
import { uneSession } from './essais';
import { ListeSessions } from './liste-sessions';

registerLocaleData(localeFr);

const AKWA = { id: 's1', nom: 'Akwa', ville: 'Douala', actif: true };
const ANGLAIS = {
  id: 'l1', nom: 'Anglais', code: 'en', drapeau: 'gb', couleur: '#000000', description: null, fraisInscription: 10000,
  niveaux: [{ niveau: 'A1', dureeSemaines: 6 }, { niveau: 'B1', dureeSemaines: 12 }], sitesActifs: ['s1'],
};
const ALLEMAND = { ...ANGLAIS, id: 'l2', nom: 'Allemand', code: 'de', drapeau: 'de', niveaux: [{ niveau: 'B1', dureeSemaines: 12 }] };
const TARIF = { id: 't1', langueId: 'l1', siteId: 's1', niveau: 'A1', prix: 60000 };
const MATIN = { id: 'c1', nom: 'Matin', heureDebut: '08:00:00', heureFin: '10:30:00', actif: true };
const SOIR = { id: 'c2', nom: 'Soir', heureDebut: '17:00:00', heureFin: '19:00:00', actif: true };
const GOETHE = { id: 'g1', nom: 'Goethe-Zertifikat B1', organisme: 'Goethe-Institut', langueId: 'l2', niveau: 'B1', actif: true };

let serveur: HttpTestingController;

async function ouvrir<T>(composant: Type<T>, role: 'Directeur' | 'Secretaire', entrees: Record<string, unknown> = {}) {
  sessionStorage.setItem(
    'shwo.session',
    JSON.stringify({
      jeton: { valeur: 'j', expiration: new Date(Date.now() + 86_400_000).toISOString() },
      utilisateur: { id: 'u1', email: 'a@shwo.cm', role, siteId: role === 'Directeur' ? null : 's1' },
    }),
  );
  TestBed.configureTestingModule({
    providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: LOCALE_ID, useValue: 'fr' }],
  });
  serveur = TestBed.inject(HttpTestingController);
  const fixture = TestBed.createComponent(composant);
  Object.entries(entrees).forEach(([nom, valeur]) => fixture.componentRef.setInput(nom, valeur));
  const attendre = async () => {
    await new Promise((r) => setTimeout(r));
    fixture.detectChanges();
  };
  await attendre();
  serveur.match('/api/sites').forEach((r) => r.flush([AKWA]));
  serveur.match('/api/langues').forEach((r) => r.flush([ANGLAIS, ALLEMAND]));
  serveur.match('/api/tarifs').forEach((r) => r.flush([TARIF]));
  await attendre();
  const element = fixture.nativeElement as HTMLElement;
  const texte = (el: Element = element) => el.textContent!.replace(/\s+/g, ' ');
  const bouton = (libelle: string) =>
    Array.from(element.querySelectorAll<HTMLButtonElement>('button')).find((b) => b.textContent!.includes(libelle))!;
  const cliquer = async (cible: HTMLElement) => {
    cible.click();
    await attendre();
  };
  const saisir = async (selecteur: string, valeur: string) => {
    const champ = element.querySelector<HTMLInputElement | HTMLSelectElement>(selecteur)!;
    champ.value = valeur;
    champ.dispatchEvent(new Event('input', { bubbles: true }));
    champ.dispatchEvent(new Event('change', { bubbles: true }));
    await attendre();
  };
  const envoyer = async (selecteur: string) => {
    element.querySelector<HTMLFormElement>(selecteur)!.dispatchEvent(new Event('submit'));
    await attendre();
  };
  const repondre = async (url: string, reponse: object) => {
    const requete = serveur.expectOne((r) => r.url === url);
    requete.flush(reponse);
    await attendre();
    return requete.request;
  };
  const lignes = () => Array.from(element.querySelectorAll<HTMLElement>('.liste__tableau tbody tr'));
  return { fixture, element, lignes, attendre, texte, bouton, cliquer, saisir, envoyer, repondre };
}

beforeAll(imiterLesDialogues);
afterEach(() => {
  serveur.verify();
  sessionStorage.clear();
});

describe('Onglet Sessions', () => {
  it('montre les sessions du site et les cherche par cours, examen ou créneau', async () => {
    const { element, lignes, texte, repondre, saisir } = await ouvrir(ListeSessions, 'Secretaire');
    const requete = await repondre('/api/sessions', [
      uneSession({ creneau: SOIR }),
      uneSession({ id: 'x2', type: 'Preparation', langueId: 'l2', examenId: 'g1', examen: 'Goethe-Zertifikat B1', etat: 'AVenir', prix: null, refus: 'Sans prix' }),
    ]);

    expect(requete.params.get('siteId')).toBe('s1');
    const chiffres = Array.from(element.querySelectorAll('.indicateur__textes')).map((i) => texte(i).trim());
    expect(chiffres).toEqual(['En cours1', 'À venir1', 'Inscriptions ouvertes1', 'Complètes0']);
    const textes = lignes().map((l) => texte(l));
    expect(textes[0]).toContain('Anglais B1');
    expect(textes[0]).toContain('Soir, 17 h – 19 h');
    expect(textes[0]).toContain('12 / 15');
    expect(textes[1]).toContain('Goethe-Zertifikat B1');
    expect(textes[1]).toContain('Prix à fixer');

    await saisir('input[type="search"]', 'soir');
    expect(lignes()).toHaveLength(1);
  });

  it('filtre d’un clic sur un indicateur, et ne charge les terminées que sur demande', async () => {
    const { lignes, bouton, cliquer, repondre, saisir } = await ouvrir(ListeSessions, 'Secretaire');
    const sessions = [uneSession(), uneSession({ id: 'x2', etat: 'AVenir', niveau: 'A1' })];
    const requete = await repondre('/api/sessions', sessions);
    expect(requete.params.get('terminees')).not.toBe('true');

    await cliquer(bouton('À venir'));
    expect(lignes().map((l) => l.textContent!.includes('Anglais A1'))).toEqual([true]);
    // Un second clic relâche le filtre.
    await cliquer(bouton('À venir'));
    expect(lignes()).toHaveLength(2);

    await saisir('select[name="vue"]', 'Terminees');
    const relecture = await repondre('/api/sessions', [...sessions, uneSession({ id: 'x3', etat: 'Terminee', niveau: 'A1' })]);
    expect(relecture.params.get('terminees')).toBe('true');
    expect(lignes()).toHaveLength(1);
  });

  it('ouvre un cours : la fin suit la durée du niveau, et le directeur fixe le retard admis', async () => {
    const { element, bouton, cliquer, saisir, envoyer, repondre, texte } = await ouvrir(ListeSessions, 'Directeur');
    await repondre('/api/sessions', []);
    await cliquer(bouton('Nouvelle session'));
    await repondre('/api/examens', [GOETHE]);
    await repondre('/api/creneaux', [MATIN, { ...SOIR, actif: false }]);

    await envoyer('#formulaire-session');
    expect(texte()).toContain('Choisissez la langue et le niveau.');

    // Le site ne propose que ce qui y a un prix : ni l'allemand, ni l'anglais B1.
    const choix = (id: string) => Array.from(element.querySelectorAll<HTMLOptionElement>(`${id} option`)).map((o) => o.value);
    expect(choix('#session-langue')).toEqual(['', 'l1']);
    await saisir('#session-langue', 'l1');
    expect(choix('#session-niveau')).toEqual(['', 'A1']);
    await saisir('#session-niveau', 'A1');
    await repondre('/api/langues/l1/enseignants', [
      { membreId: 'm1', nom: 'Fotso', prenom: 'Brice', siteId: 's1', actif: true, niveaux: [] },
      { membreId: 'm2', nom: 'Ndi', prenom: 'Rose', siteId: 's2', actif: true, niveaux: [] },
      { membreId: 'm3', nom: 'Eto', prenom: 'Luc', siteId: 's1', actif: true, niveaux: ['B1'] },
    ]);
    await saisir('#session-debut', '2027-01-06');
    expect(element.querySelector<HTMLInputElement>('#session-fin')!.value).toBe('2027-02-17');
    expect(texte()).toContain('Prix : 60 000 FCFA');
    // Ni l'enseignant d'un autre site, ni celui d'un autre niveau ; ni le créneau retiré.
    expect(Array.from(element.querySelectorAll('#session-enseignant option')).map((o) => o.textContent)).toEqual(['À désigner', 'Brice Fotso']);
    expect(element.querySelectorAll('#session-creneau option')).toHaveLength(2);

    await saisir('#session-retard', '5');
    await saisir('#session-places', '15');
    await saisir('#session-enseignant', 'm1');
    await saisir('#session-creneau', 'c1');
    await cliquer(element.querySelector<HTMLElement>('input[aria-label="mercredi"]')!);
    await cliquer(element.querySelector<HTMLElement>('input[aria-label="lundi"]')!);
    await envoyer('#formulaire-session');

    const requete = await repondre('/api/sessions', uneSession({ niveau: 'A1' }));
    expect(requete.body).toEqual({
      siteId: 's1', examenId: null, langueId: 'l1', niveau: 'A1',
      reglages: {
        dateDebut: '2027-01-06', dateFin: '2027-02-17', places: 15, joursRetardAdmis: 5, prix: null,
        enseignantId: 'm1', creneauId: 'c1', jours: ['Monday', 'Wednesday'],
      },
    });
    await repondre('/api/sessions', [uneSession()]);
    await repondre('/api/sessions/x1', { session: uneSession(), inscrits: [], supprimable: true });
  });

  it('ne laisse pas la secrétaire saisir le prix ni le retard admis', async () => {
    const { element, bouton, cliquer, saisir, envoyer, repondre, texte } = await ouvrir(ListeSessions, 'Secretaire');
    await repondre('/api/sessions', []);
    await cliquer(bouton('Nouvelle session'));
    await repondre('/api/examens', [GOETHE]);
    await repondre('/api/creneaux', []);
    await cliquer(element.querySelectorAll<HTMLElement>('input[name="type-session"]')[1]);

    expect(element.querySelector('#session-prix')).toBeNull();
    expect(element.querySelector('#session-retard')).toBeNull();
    expect(texte()).toContain('Prix à fixer par le directeur.');

    await saisir('#session-examen', 'g1');
    await repondre('/api/langues/l2/enseignants', []);
    await saisir('#session-debut', '2027-01-06');
    await saisir('#session-fin', '2027-01-05');
    await envoyer('#formulaire-session');
    expect(texte()).toContain('La session doit finir après avoir commencé.');

    await saisir('#session-fin', '2027-02-03');
    await envoyer('#formulaire-session');
    const requete = serveur.expectOne((r) => r.url === '/api/sessions' && r.method === 'POST');
    expect(requete.request.body).toMatchObject({ examenId: 'g1', langueId: null, niveau: null, reglages: { joursRetardAdmis: null, prix: null } });
    requete.flush({ title: 'Conflit', status: 409, detail: 'Cet examen a été retiré du catalogue.' }, { status: 409, statusText: 'Conflict' });
    await new Promise((r) => setTimeout(r));
  });

  it('ouvre la fiche avec ses inscrits et ferme les inscriptions', async () => {
    const { element, texte, bouton, cliquer, repondre } = await ouvrir(ListeSessions, 'Secretaire');
    await repondre('/api/sessions', [uneSession()]);
    await cliquer(element.querySelector<HTMLElement>('.personne__nom')!);
    const inscrit = {
      inscriptionId: 'i1', apprenantId: 'a1', nom: 'Mbarga', prenom: 'Aïcha', telephone: '+237677123456', statut: 'Active',
      dateDebut: '2027-01-08', resteAPayer: 25000, enRetard: false,
    };
    await repondre('/api/sessions/x1', { session: uneSession(), inscrits: [inscrit], supprimable: false });
    expect(texte()).toContain('Aïcha Mbarga');
    expect(texte()).toContain('depuis le 8 janv.');
    expect(element.querySelector('a[href="/inscriptions/i1"]')).not.toBeNull();

    await cliquer(bouton('Réglages'));
    expect(bouton('Supprimer la session')).toBeUndefined();
    const popup = monterConfirmation();
    await cliquer(bouton('Fermer les inscriptions'));
    serveur.expectNone('/api/sessions/x1/fermeture');
    await popup.attendre();
    expect(popup.texte()).toContain('Les inscrits continuent leur cours.');
    await popup.valider();
    const fermee = uneSession({ inscriptionsFermees: true, refus: 'Les inscriptions à cette session sont fermées.' });
    await repondre('/api/sessions/x1/fermeture', fermee);
    await repondre('/api/sessions/x1', { session: fermee, inscrits: [inscrit], supprimable: false });
    await repondre('/api/sessions', [fermee]);
    expect(bouton('Rouvrir les inscriptions')).toBeDefined();
  });

  it('supprime après confirmation une session qui n’a jamais eu d’inscrit', async () => {
    const { element, attendre, bouton, cliquer, repondre } = await ouvrir(ListeSessions, 'Secretaire');
    await repondre('/api/sessions', [uneSession()]);
    await cliquer(element.querySelector<HTMLElement>('.personne__nom')!);
    await repondre('/api/sessions/x1', { session: uneSession(), inscrits: [], supprimable: true });
    await cliquer(bouton('Réglages'));
    const popup = monterConfirmation();
    await cliquer(bouton('Supprimer la session'));
    await popup.attendre();
    expect(popup.texte()).toContain('supprimer la session Anglais B1');
    await popup.valider();
    const requete = serveur.expectOne('/api/sessions/x1');
    expect(requete.request.method).toBe('DELETE');
    requete.flush(null);
    await attendre();
    await attendre();
    await repondre('/api/sessions', []);
    expect(element.querySelector('shwo-fiche-session')).toBeNull();
  });
});

describe('S’inscrire à une session', () => {
  it('résume ce que coûte la session choisie, et bloque une session complète', async () => {
    const { element, texte, repondre, cliquer, envoyer } = await ouvrir(FormulaireInscription, 'Secretaire', { apprenantId: 'a1', siteId: 's1' });
    const complete = 'Cette session est complète (15 places). Ajoutez des places, ou choisissez une autre session.';
    await repondre('/api/sessions', [
      uneSession({ id: 'pleine', placesPrises: 15, refus: complete }),
      uneSession({ id: 'cours', dateDebut: '2099-01-06', dateFin: '2099-02-17' }),
      uneSession({ id: 'prepa', type: 'Preparation', langueId: 'l2', examenId: 'g1', examen: 'Goethe-Zertifikat B1', prix: 40000, dateDebut: '2099-02-01' }),
    ]);
    // On ne se débloque pas en cliquant sur « Inscrire » sans rien choisir.
    await envoyer('#formulaire-inscription');
    expect(texte()).toContain('Choisissez la session.');

    const choix = Array.from(element.querySelectorAll<HTMLInputElement>('input[name="session"]'));
    expect(choix.map((c) => [c.value, c.disabled])).toEqual([['cours', false], ['prepa', false], ['pleine', true]]);
    expect(texte()).toContain(complete);

    await cliquer(choix[1]);
    expect(texte()).toContain('Aucuns pour une préparation');
    expect(texte(element.querySelector('.resume-cours__total')!)).toContain('40 000');

    await cliquer(choix[0]);
    expect(texte(element.querySelector('.resume-cours__total')!)).toContain('85 000');
    await envoyer('#formulaire-inscription');
    const requete = serveur.expectOne('/api/inscriptions');
    expect(requete.request.body).toEqual({ apprenantId: 'a1', sessionId: 'cours' });
    requete.flush('i1');
  });

  it('dit où ouvrir une session quand il n’y en a pas', async () => {
    const { element, texte, repondre } = await ouvrir(FormulaireInscription, 'Secretaire', { apprenantId: 'a1', siteId: 's1' });
    await repondre('/api/sessions', []);
    expect(texte()).toContain('Aucune session sur le site Akwa');
    expect(element.querySelector('a[href="/sessions"]')).not.toBeNull();
  });

  it('ne propose, pour changer de créneau, que le même cours aux mêmes dates', async () => {
    const actuelle = uneSession({ id: 'matin', creneau: MATIN });
    const { element, texte, repondre, cliquer, envoyer } = await ouvrir(ChangementCreneau, 'Secretaire', { inscriptionId: 'i1', actuelle });
    await repondre('/api/sessions', [
      actuelle,
      // Le délai des retardataires est passé, mais l'apprenant suit déjà ce cours : il peut changer.
      uneSession({ id: 'soir', creneau: SOIR, refus: 'Le délai est dépassé.' }),
      uneSession({ id: 'pleine', placesPrises: 15 }),
      uneSession({ id: 'mars', dateDebut: '2027-03-03', dateFin: '2027-04-14' }),
      uneSession({ id: 'a1', niveau: 'A1' }),
    ]);
    const choix = Array.from(element.querySelectorAll<HTMLInputElement>('input[name="session"]'));
    expect(choix.map((c) => [c.value, c.disabled])).toEqual([['soir', false], ['pleine', true]]);
    expect(texte()).not.toContain('Le délai est dépassé.');

    await cliquer(choix[0]);
    await envoyer('#changement-creneau');
    const requete = serveur.expectOne('/api/inscriptions/i1/creneau');
    expect(requete.request.body).toEqual({ sessionId: 'soir' });
    requete.flush({ id: 'i1' });
  });
});

describe('Onglet Certifications et examens', () => {
  it('range le catalogue par langue et ouvre une préparation depuis l’examen', async () => {
    const { element, lignes, texte, bouton, cliquer, repondre } = await ouvrir(ListeExamens, 'Secretaire');
    await repondre('/api/examens', [
      { ...GOETHE, id: 'i1', nom: 'IELTS', organisme: null, langueId: 'l1' },
      GOETHE,
      { ...GOETHE, id: 'g0', nom: 'Ancien examen', actif: false },
    ]);
    await repondre('/api/sessions', [uneSession({ type: 'Preparation', langueId: 'l2', examenId: 'g1', examen: GOETHE.nom })]);

    // Rangé par langue ; l'examen retiré n'apparaît que sur demande.
    expect(Array.from(element.querySelectorAll('.personne__nom')).map((n) => n.textContent!.trim())).toEqual(['Goethe-Zertifikat B1', 'IELTS']);
    expect(texte(lignes()[0])).toContain('1 ouverte');
    await cliquer(bouton('Retirés'));
    expect(lignes().map((l) => l.textContent!.includes('Ancien examen'))).toEqual([true]);
    await cliquer(bouton('Réinitialiser'));
    expect(bouton('Nouvel examen')).toBeUndefined();

    await cliquer(bouton('Goethe-Zertifikat B1'));
    expect(bouton('Retirer du catalogue')).toBeUndefined();
    await cliquer(bouton('Ouvrir une préparation'));
    await repondre('/api/examens', [GOETHE]);
    await repondre('/api/creneaux', []);
    await repondre('/api/langues/l2/enseignants', []);
    // L'examen est déjà choisi.
    expect(element.querySelector('input[name="type-session"]')).toBeNull();
    expect(element.querySelector<HTMLSelectElement>('#session-examen')!.value).toBe('g1');
  });

  it('ne retire un examen du catalogue qu’après confirmation', async () => {
    const { bouton, cliquer, repondre } = await ouvrir(ListeExamens, 'Directeur');
    await repondre('/api/examens', [GOETHE]);
    await repondre('/api/sessions', []);
    await cliquer(bouton('Goethe-Zertifikat B1'));

    const popup = monterConfirmation();
    await cliquer(bouton('Retirer du catalogue'));
    await popup.attendre();
    serveur.expectNone('/api/examens/g1/retrait');
    await popup.valider();
    await repondre('/api/examens/g1/retrait', { ...GOETHE, actif: false });
    expect(bouton('Remettre au catalogue')).toBeDefined();
  });

  it('laisse le directeur ajouter un examen à un niveau que la langue propose', async () => {
    const { element, bouton, cliquer, saisir, envoyer, repondre, texte } = await ouvrir(ListeExamens, 'Directeur');
    await repondre('/api/examens', []);
    await repondre('/api/sessions', []);
    await cliquer(bouton('Nouvel examen'));
    await saisir('#examen-nom', ' Goethe-Zertifikat B1 ');
    await saisir('#examen-langue', 'l2');
    expect(Array.from(element.querySelectorAll('#examen-niveau option')).map((o) => o.textContent)).toEqual(['Choisir…', 'B1']);
    await saisir('#examen-niveau', 'B1');
    await envoyer('#formulaire-examen');
    const requete = await repondre('/api/examens', GOETHE);
    expect(requete.body).toEqual({ nom: 'Goethe-Zertifikat B1', organisme: null, langueId: 'l2', niveau: 'B1' });
    expect(texte()).toContain('Préparations à Akwa');
  });
});

describe('Paramètres : les créneaux', () => {
  it('crée, corrige et retire un créneau', async () => {
    const { element, texte, bouton, cliquer, saisir, envoyer, repondre } = await ouvrir(SectionCreneaux, 'Directeur');
    await repondre('/api/creneaux', [SOIR]);

    await cliquer(bouton('Nouveau créneau'));
    await saisir('#creneau-nom', 'Matin');
    await saisir('#creneau-debut', '08:00');
    await saisir('#creneau-fin', '07:00');
    await envoyer('form.saisie');
    expect(texte()).toContain('Le créneau doit finir après avoir commencé.');
    await saisir('#creneau-fin', '10:30');
    await envoyer('form.saisie');
    const creation = await repondre('/api/creneaux', MATIN);
    expect(creation.body).toEqual({ nom: 'Matin', heureDebut: '08:00:00', heureFin: '10:30:00' });
    expect(Array.from(element.querySelectorAll('.creneau__nom')).map((c) => c.textContent)).toEqual(['Matin', 'Soir']);
    expect(texte()).toContain('8 h – 10 h 30');

    // Rien d'exposé sur la ligne : les actions sont dans le menu ⋮.
    const boutons = Array.from(element.querySelectorAll('.creneau button'));
    expect(boutons.map((b) => b.getAttribute('aria-label'))).toEqual(['Actions pour Matin', 'Actions pour Soir']);
    const choix = () => Array.from(element.querySelectorAll<HTMLElement>('[role="menuitem"]'));

    await cliquer(element.querySelector<HTMLElement>('button[aria-label="Actions pour Soir"]')!);
    expect(choix().map((c) => c.textContent!.trim())).toEqual(['Modifier', 'Retirer']);
    await cliquer(choix()[0]);
    expect(element.querySelector<HTMLInputElement>('#creneau-debut')!.value).toBe('17:00');
    await cliquer(bouton('Annuler'));

    await cliquer(element.querySelector<HTMLElement>('button[aria-label="Actions pour Matin"]')!);
    const popup = monterConfirmation();
    await cliquer(choix()[1]);
    serveur.expectNone('/api/creneaux/c1/retrait');
    await popup.attendre();
    expect(popup.texte()).toContain('retirer le créneau « Matin » ?');
    await popup.valider();
    await repondre('/api/creneaux/c1/retrait', { ...MATIN, actif: false });
    expect(element.querySelector('.creneau--retire')!.textContent).toContain('Matin');

    await cliquer(element.querySelector<HTMLElement>('button[aria-label="Actions pour Matin"]')!);
    expect(choix().map((c) => c.textContent!.trim())).toEqual(['Modifier', 'Remettre']);
  });
});
