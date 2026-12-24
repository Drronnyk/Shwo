import { deLangue, libelleEcheance, libelleMentionsLegales, libelleMode, libelleRole, libelleStatut, nomComplet, tonStatut } from './libelles';

describe('Libellés', () => {
  it('nomme les postes du personnel avec leurs accents', () => {
    expect(libelleRole('Secretaire')).toBe('Secrétaire');
    expect(libelleRole('Enseignant')).toBe('Enseignant');
  });

  it('nomme les modes de paiement comme au guichet', () => {
    expect(libelleMode('Especes')).toBe('Espèces');
    expect(libelleMode('OrangeMoney')).toBe('Orange Money');
    expect(libelleMode('MtnMobileMoney')).toBe('MTN MoMo');
    expect(libelleMode('VirementBancaire')).toBe('Virement bancaire');
  });

  it('nomme une échéance : les frais, le prix du niveau, et les mensualités de l’ancien modèle', () => {
    expect(libelleEcheance({ type: 'FraisInscription', numero: 0 })).toBe('Frais d’inscription');
    expect(libelleEcheance({ type: 'PrixNiveau', numero: 0 })).toBe('Prix du niveau');
    expect(libelleEcheance({ type: 'Mensualite', numero: 2 })).toBe('Mensualité 2');
  });

  it('donne à chaque statut un mot et un ton', () => {
    expect(libelleStatut('Terminee')).toBe('Terminée');
    expect(tonStatut('Active')).toBe('actif');
    expect(tonStatut('Suspendue')).toBe('attente');
    expect(tonStatut('Terminee')).toBe('neutre');
  });

  it('écrit le prénom avant le nom', () => {
    expect(nomComplet({ prenom: 'Aïcha', nom: 'Mbarga' })).toBe('Aïcha Mbarga');
  });
});

describe('libelleMentionsLegales', () => {
  it('n’écrit que les numéros saisis', () => {
    expect(libelleMentionsLegales({ numeroAgrement: '123', numeroContribuable: 'M01' })).toBe('Agrément n° 123 · Contribuable n° M01');
    expect(libelleMentionsLegales({ numeroAgrement: null, numeroContribuable: 'M01' })).toBe('Contribuable n° M01');
    expect(libelleMentionsLegales({ numeroAgrement: null, numeroContribuable: null })).toBe('');
  });
});

describe('deLangue', () => {
  it('fait l’élision devant une voyelle', () => {
    expect([deLangue('Anglais'), deLangue('Espagnol'), deLangue('Français')]).toEqual(['d’anglais', 'd’espagnol', 'de français']);
  });
});
