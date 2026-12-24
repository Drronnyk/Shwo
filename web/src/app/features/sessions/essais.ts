import { SessionFormation } from '../../core/modeles';

/** Pour les tests seulement : une session de cours d'anglais B1, en cours et ouverte, que chaque test ajuste. */
export const uneSession = (p: Partial<SessionFormation> = {}): SessionFormation => ({
  id: 'x1', siteId: 's1', type: 'Cours', langueId: 'l1', niveau: 'B1', examenId: null, examen: null,
  dateDebut: '2027-01-06', dateFin: '2027-02-17', etat: 'EnCours', places: 15, placesPrises: 12, joursRetardAdmis: 5,
  dernierJourInscription: '2027-01-11', prix: 75000, enseignantId: null, enseignant: null, creneau: null, jours: [],
  inscriptionsFermees: false, refus: null, joursFermes: [], ...p,
});
