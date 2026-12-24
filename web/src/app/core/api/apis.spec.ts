import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ApprenantsApi } from './apprenants-api';
import { EncaissementsApi } from './encaissements-api';
import { ImpayesApi } from './impayes-api';
import { InscriptionsApi } from './inscriptions-api';
import { LanguesApi } from './langues-api';
import { ReferentielApi } from './referentiel-api';
import { TableauDeBordApi } from './tableau-de-bord-api';

describe('Services de l’API', () => {
  let serveur: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    serveur = TestBed.inject(HttpTestingController);
  });

  afterEach(() => serveur.verify());

  it('recherche un apprenant en passant le texte tapé dans l’adresse, encodé', async () => {
    const resultat = TestBed.inject(ApprenantsApi).rechercher('677 12');
    const requete = serveur.expectOne((r) => r.url === '/api/apprenants');
    expect(requete.request.params.get('q')).toBe('677 12');
    requete.flush([]);
    expect(await resultat).toEqual([]);
  });

  it('lit les dossiers d’un apprenant', async () => {
    const resultat = TestBed.inject(ApprenantsApi).inscriptions('a1');
    serveur.expectOne('/api/apprenants/a1/inscriptions').flush([{ id: 'i1' }]);
    expect((await resultat)[0].id).toBe('i1');
  });

  it('modifie la fiche d’un apprenant', async () => {
    const fiche = { nom: 'Mbarga', prenom: 'Aïcha', telephone: '699001122', email: null, langueInterface: 'Anglais' as const, profil: { piece: null, etatCivil: null, niveauEtudes: null, profession: null, objectif: null, responsable: null } };
    const resultat = TestBed.inject(ApprenantsApi).modifier('a1', fiche);
    const requete = serveur.expectOne('/api/apprenants/a1');
    expect(requete.request.method).toBe('PUT');
    expect(requete.request.body).toEqual(fiche);
    requete.flush({ id: 'a1', ...fiche, telephone: '+237699001122', siteId: 's1' });
    expect((await resultat).telephone).toBe('+237699001122');
  });

  it('archive un apprenant', async () => {
    const resultat = TestBed.inject(ApprenantsApi).archiver('a1');
    const requete = serveur.expectOne('/api/apprenants/a1/archivage');
    expect(requete.request.method).toBe('POST');
    requete.flush({ id: 'a1' });
    expect((await resultat).id).toBe('a1');
  });

  it('encaisse un paiement sur l’inscription', async () => {
    const resultat = TestBed.inject(InscriptionsApi).encaisser('i1', { montant: 20000, mode: 'OrangeMoney', reference: 'OM-1' });
    const requete = serveur.expectOne('/api/inscriptions/i1/paiements');
    expect(requete.request.method).toBe('POST');
    expect(requete.request.body).toEqual({ montant: 20000, mode: 'OrangeMoney', reference: 'OM-1' });
    requete.flush({ paiementId: 'p1', numeroRecu: 'REC-000001', resteAPayer: 0, avance: 0 });
    expect((await resultat).numeroRecu).toBe('REC-000001');
  });

  it('lit le reçu d’un paiement', async () => {
    const resultat = TestBed.inject(InscriptionsApi).recu('i1', 'p1');
    serveur.expectOne('/api/inscriptions/i1/paiements/p1/recu').flush({ numero: 'REC-000001' });
    expect((await resultat).numero).toBe('REC-000001');
  });

  it('charge le référentiel en trois appels parallèles', async () => {
    const resultat = TestBed.inject(ReferentielApi).charger();
    serveur.expectOne('/api/sites').flush([{ id: 's1', nom: 'Akwa', ville: 'Douala' }]);
    serveur.expectOne('/api/langues').flush([{ id: 'l1', nom: 'Anglais', code: 'en' }]);
    serveur.expectOne('/api/tarifs').flush([]);
    const referentiel = await resultat;
    expect(referentiel.sites[0].nom).toBe('Akwa');
    expect(referentiel.langues[0].nom).toBe('Anglais');
  });
  it('liste les encaissements avec les seuls filtres renseignés', async () => {
    const resultat = TestBed.inject(EncaissementsApi).lister({ siteId: 's1', texte: '', du: '2027-05-01', niveau: 'B1', page: 2, taille: 25 });
    const requete = serveur.expectOne((r) => r.url === '/api/encaissements');
    expect(requete.request.params.keys().sort()).toEqual(['du', 'niveau', 'page', 'siteId', 'taille']);
    expect(requete.request.params.get('taille')).toBe('25');
    requete.flush({ lignes: [], page: 2, taille: 25, totalFiltre: 0, nombreDePages: 0, montantTotal: 0 });
    expect((await resultat).taille).toBe(25);
  });

  it('demande les apprenants à encaisser pour une langue et un niveau', async () => {
    const resultat = TestBed.inject(EncaissementsApi).aEncaisser('s1', 'l1', 'A2');
    const requete = serveur.expectOne((r) => r.url === '/api/encaissements/a-encaisser');
    expect([requete.request.params.get('siteId'), requete.request.params.get('langueId'), requete.request.params.get('niveau')]).toEqual(['s1', 'l1', 'A2']);
    requete.flush([]);
    expect(await resultat).toEqual([]);
  });

  it('liste les impayés d’un site donné', async () => {
    const resultat = TestBed.inject(ImpayesApi).lister('s1');
    const requete = serveur.expectOne((r) => r.url === '/api/impayes');
    expect(requete.request.params.get('siteId')).toBe('s1');
    requete.flush({ date: '2027-03-01', montantTotal: 0, dossiers: [] });
    expect((await resultat).date).toBe('2027-03-01');
  });

  it('demande le tableau de bord d’un site pour une période, avec ou sans date', async () => {
    const api = TestBed.inject(TableauDeBordApi);
    const avecDate = api.obtenir('s1', 'Trimestre', '2026-10-01');
    const requete = serveur.expectOne((r) => r.url === '/api/tableau-de-bord');
    expect(requete.request.params.get('siteId')).toBe('s1');
    expect(requete.request.params.get('periode')).toBe('Trimestre');
    expect(requete.request.params.get('date')).toBe('2026-10-01');
    requete.flush({ periode: 'Trimestre' });
    expect((await avecDate).periode).toBe('Trimestre');

    const sansDate = api.obtenir('s1', 'Mois', null);
    const seconde = serveur.expectOne((r) => r.url === '/api/tableau-de-bord');
    expect(seconde.request.params.has('date')).toBe(false);
    seconde.flush({ periode: 'Mois' });
    await sansDate;
  });

  it('liste les impayés de tous les sites sans paramètre de site', async () => {
    const resultat = TestBed.inject(ImpayesApi).lister(null);
    const requete = serveur.expectOne((r) => r.url === '/api/impayes');
    expect(requete.request.params.has('siteId')).toBe(false);
    requete.flush({ date: '2027-03-01', montantTotal: 0, dossiers: [] });
    await resultat;
  });

  it('inscrit à une session, sans tarif ni date : la session les fixe', async () => {
    const resultat = TestBed.inject(InscriptionsApi).inscrire('a1', 's7');
    const requete = serveur.expectOne('/api/inscriptions');
    expect(requete.request.body).toEqual({ apprenantId: 'a1', sessionId: 's7' });
    requete.flush('i1');
    expect(await resultat).toBe('i1');
  });

  it('ouvre une langue sur un site par PUT et la ferme par DELETE', async () => {
    const api = TestBed.inject(LanguesApi);
    const ouverte = api.changerOuverture('en', 's1', true);
    const ouvrir = serveur.expectOne('/api/langues/en/sites/s1');
    expect(ouvrir.request.method).toBe('PUT');
    ouvrir.flush({ id: 'en' });
    await ouverte;

    const fermee = api.changerOuverture('en', 's1', false);
    const fermer = serveur.expectOne('/api/langues/en/sites/s1');
    expect(fermer.request.method).toBe('DELETE');
    fermer.flush({ id: 'en' });
    await fermee;
  });

  it('n’envoie le site de l’aperçu que s’il est choisi', async () => {
    const api = TestBed.inject(LanguesApi);
    const tous = api.apercu(null);
    const requete = serveur.expectOne((r) => r.url === '/api/langues/apercu');
    expect(requete.request.params.has('siteId')).toBe(false);
    requete.flush([]);
    await tous;

    const un = api.apercu('s1');
    serveur.expectOne((r) => r.url === '/api/langues/apercu' && r.params.get('siteId') === 's1').flush([]);
    await un;
  });

  it('enregistre la grille des prix d’un coup', async () => {
    const cases = [{ siteId: 's1', niveau: 'A1' as const, prix: 75000 }, { siteId: 's1', niveau: 'A2' as const, prix: null }];
    const resultat = TestBed.inject(LanguesApi).definirGrille('en', cases);
    const requete = serveur.expectOne('/api/langues/en/tarifs');
    expect(requete.request.method).toBe('PUT');
    expect(requete.request.body).toEqual({ cases });
    requete.flush([]);
    await resultat;
  });
});
