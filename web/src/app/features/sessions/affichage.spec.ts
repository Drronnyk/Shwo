import { comparerSessions, etatInscriptions, finDuNiveau, placesRestantes, resumeEmploiDuTemps, resumeJours, resumePlaces } from './affichage';
import { uneSession } from './essais';

const MATIN = { id: 'c1', nom: 'Matin', heureDebut: '08:00:00', heureFin: '10:30:00', actif: true };

describe('Affichage d’une session', () => {
  it('dit le créneau et les jours en une ligne, avec ce qui est réglé', () => {
    expect(resumeEmploiDuTemps(uneSession({ creneau: MATIN, jours: ['Wednesday', 'Monday'] }))).toBe('Matin, 8 h – 10 h 30 · lun., mer.');
    expect(resumeEmploiDuTemps(uneSession({ creneau: MATIN }))).toBe('Matin, 8 h – 10 h 30');
    expect(resumeEmploiDuTemps(uneSession())).toBeNull();
  });

  it('regroupe trois jours ou plus qui se suivent', () => {
    expect(resumeJours(['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday'])).toBe('lun.–ven.');
    expect(resumeJours(['Monday', 'Tuesday'])).toBe('lun., mar.');
    expect(resumeJours(['Monday', 'Wednesday', 'Friday'])).toBe('lun., mer., ven.');
  });

  it('compte les places, limitées ou non', () => {
    expect(resumePlaces(uneSession())).toBe('12 inscrits sur 15');
    expect(resumePlaces(uneSession({ places: null, placesPrises: 1 }))).toBe('1 inscrit');
    expect(placesRestantes(uneSession({ placesPrises: 14 }))).toBe('1 place restante');
    expect(placesRestantes(uneSession({ placesPrises: 15 }))).toBe('Complète');
    expect(placesRestantes(uneSession({ places: null }))).toBe('Places illimitées');
  });

  it('résume l’état des inscriptions par ce qui les bloque', () => {
    const libelle = (p: Parameters<typeof uneSession>[0]) => etatInscriptions(uneSession(p)).libelle;
    expect(libelle({})).toBe('Inscriptions ouvertes');
    expect(libelle({ placesPrises: 15, refus: 'Complète' })).toBe('Complète');
    expect(libelle({ inscriptionsFermees: true, refus: 'Fermées' })).toBe('Inscriptions fermées');
    expect(libelle({ prix: null, refus: 'Sans prix' })).toBe('Prix à fixer');
    expect(libelle({ refus: 'Trop tard' })).toBe('Délai dépassé');
    expect(libelle({ etat: 'Terminee', refus: 'Trop tard' })).toBe('Terminée');
  });

  it('range les sessions en cours, à venir, puis terminées', () => {
    const liste = [
      uneSession({ id: 'finie', etat: 'Terminee', dateDebut: '2026-09-01' }),
      uneSession({ id: 'mars', etat: 'AVenir', dateDebut: '2027-03-01' }),
      uneSession({ id: 'fevrier', etat: 'AVenir', dateDebut: '2027-02-01' }),
      uneSession({ id: 'janvier' }),
    ];
    expect(liste.sort(comparerSessions).map((s) => s.id)).toEqual(['janvier', 'fevrier', 'mars', 'finie']);
  });

  it('calcule la fin d’un niveau d’après sa durée', () => {
    expect(finDuNiveau('2027-01-06', 6)).toBe('2027-02-17');
    expect(finDuNiveau('', 6)).toBeNull();
  });
});
