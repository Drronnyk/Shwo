import { libelleEcheance, libelleMode, libelleRole, libelleStatut, nomComplet, tonStatut } from './libelles';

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
