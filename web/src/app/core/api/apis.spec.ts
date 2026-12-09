import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ApprenantsApi } from './apprenants-api';
import { ImpayesApi } from './impayes-api';
import { InscriptionsApi } from './inscriptions-api';
import { ReferentielApi } from './referentiel-api';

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
    const fiche = { nom: 'Mbarga', prenom: 'Aïcha', telephone: '699001122', email: null, langueInterface: 'Anglais' as const };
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
  it('liste les impayés d’un site donné', async () => {
    const resultat = TestBed.inject(ImpayesApi).lister('s1');
    const requete = serveur.expectOne((r) => r.url === '/api/impayes');
    expect(requete.request.params.get('siteId')).toBe('s1');
    requete.flush({ date: '2027-03-01', montantTotal: 0, dossiers: [] });
    expect((await resultat).date).toBe('2027-03-01');
  });

  it('liste les impayés de tous les sites sans paramètre de site', async () => {
    const resultat = TestBed.inject(ImpayesApi).lister(null);
    const requete = serveur.expectOne((r) => r.url === '/api/impayes');
    expect(requete.request.params.has('siteId')).toBe(false);
    requete.flush({ date: '2027-03-01', montantTotal: 0, dossiers: [] });
    await resultat;
  });
});
