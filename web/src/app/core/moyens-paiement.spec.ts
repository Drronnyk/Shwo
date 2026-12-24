import { erreurDeReference } from './moyens-paiement';

describe('erreurDeReference', () => {
  it('ne demande rien pour les espèces, et la référence pour tout le reste', () => {
    expect(erreurDeReference('Especes', '')).toBeNull();
    expect(erreurDeReference('OrangeMoney', ' ')).toContain('SMS');
    expect(erreurDeReference('VirementBancaire', ' ')).toContain('référence du virement');
    expect(erreurDeReference('VirementBancaire', 'VIR-1')).toBeNull();
  });

  it('dit quand la référence est trop longue', () => {
    expect(erreurDeReference('VirementBancaire', 'x'.repeat(51))).toContain('50 caractères');
  });
});
