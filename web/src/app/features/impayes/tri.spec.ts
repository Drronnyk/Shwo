import { Impaye } from '../../core/modeles';
import { accordDu, libelleRetard, motifRetard, tonRetard, trierImpayes } from './tri';

function dossier(nom: string, joursDeRetard: number, montantEnRetard: number): Impaye {
  return {
    inscriptionId: nom,
    apprenantId: nom,
    nom,
    prenom: 'Test',
    telephone: '+237677000000',
    siteId: 's1',
    langueId: 'l1',
    niveau: 'A1',
    statut: 'Active',
    echeancesEnRetard: 1,
    montantEnRetard,
    plusAncienneEcheance: '2027-01-10',
    joursDeRetard,
    resteAPayer: montantEnRetard,
    typesEnRetard: ['PrixNiveau'],
    dateFinNiveau: '2027-01-10',
  };
}

describe('Tri des impayés', () => {
  const liste = [dossier('Ngo', 10, 50000), dossier('Abena', 40, 25000), dossier('Mbarga', 10, 75000)];
  const noms = (l: Impaye[]) => l.map((d) => d.nom);

  it('met le retard le plus ancien en tête, puis le plus gros montant à retard égal', () => {
    expect(noms(trierImpayes(liste, 'retard'))).toEqual(['Abena', 'Mbarga', 'Ngo']);
  });

  it('met le plus gros montant en tête', () => {
    expect(noms(trierImpayes(liste, 'montant'))).toEqual(['Mbarga', 'Ngo', 'Abena']);
  });

  it('range par nom dans l’ordre alphabétique français', () => {
    expect(noms(trierImpayes([dossier('Éto', 1, 1), dossier('Zang', 1, 1), dossier('Essomba', 1, 1)], 'nom'))).toEqual([
      'Essomba', 'Éto', 'Zang',
    ]);
  });

  it('ne modifie pas la liste reçue', () => {
    trierImpayes(liste, 'montant');
    expect(noms(liste)).toEqual(['Ngo', 'Abena', 'Mbarga']);
  });

  it('dit le retard en jours, au singulier comme au pluriel', () => {
    expect(libelleRetard(1)).toBe('1 jour');
    expect(libelleRetard(38)).toBe('38 jours');
  });

  it('passe en alerte à partir d’un mois de retard', () => {
    expect(tonRetard(29)).toBe('attente');
    expect(tonRetard(30)).toBe('alerte');
  });
});

describe('Ce qu’on réclame à un apprenant en retard', () => {
  it('nomme les frais, le solde du niveau, ou les deux', () => {
    expect(motifRetard(['FraisInscription'])).toBe('Frais d’inscription');
    expect(motifRetard(['PrixNiveau'])).toBe('Solde du niveau');
    expect(motifRetard(['FraisInscription', 'PrixNiveau'])).toBe('Frais et solde du niveau');
  });

  it('lit encore les mensualités des inscriptions faites avant le prix par niveau', () => {
    expect(motifRetard(['Mensualite'])).toBe('Mensualité de l’ancien tarif');
    expect(motifRetard(['FraisInscription', 'Mensualite', 'Mensualite'])).toBe('Frais et 2 mensualités de l’ancien tarif');
    expect(accordDu(['Mensualite', 'Mensualite'])).toBe('dues');
    expect(accordDu(['FraisInscription', 'Mensualite'])).toBe('dus');
  });
});
