import { initiales, initialesDuNom, prenomASaluer, prenomDepuisEmail } from './identite';

describe('Identité affichée', () => {
  it('tire le prénom de la première partie de l’adresse', () => {
    expect(prenomDepuisEmail('awa@shwo.cm')).toBe('Awa');
    expect(prenomDepuisEmail('jean-paul.essomba@shwo.cm')).toBe('Jean-Paul');
    expect(prenomDepuisEmail('aicha_mbarga@shwo.cm')).toBe('Aicha');
  });

  it('renonce au prénom quand l’adresse ressemble à une fonction ou contient des chiffres', () => {
    expect(prenomDepuisEmail('directeur@shwo.cm')).toBeNull();
    expect(prenomDepuisEmail('secretaire.akwa@shwo.cm')).toBeNull();
    expect(prenomDepuisEmail('awa2026@shwo.cm')).toBeNull();
  });

  it('salue avec le prénom, sinon le premier mot du nom complet, sinon le prénom de l’adresse', () => {
    expect(prenomASaluer({ prenom: 'Marie Gina', nom: 'Marie Gina Vega', email: 'ronny.tech.app+gina@gmail.com' })).toBe('Marie Gina');
    expect(prenomASaluer({ nom: 'Giada Esperanza', email: 'direction@goethe.cm' })).toBe('Giada');
    expect(prenomASaluer({ nom: null, email: 'awa@shwo.cm' })).toBe('Awa');
    expect(prenomASaluer({ email: 'directeur@shwo.cm' })).toBeNull();
    expect(prenomASaluer(null)).toBeNull();
  });

  it('forme deux initiales à partir de l’adresse', () => {
    expect(initiales('awa@shwo.cm')).toBe('AW');
    expect(initiales('jean.essomba@shwo.cm')).toBe('JE');
    expect(initiales('')).toBe('?');
  });

  it('forme les initiales du prénom et du nom', () => {
    expect(initialesDuNom('Aïcha', 'Mbarga')).toBe('AM');
    expect(initialesDuNom('jean-paul', 'essomba')).toBe('JE');
  });
});
