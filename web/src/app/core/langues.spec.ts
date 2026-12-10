import { Langue, Tarif } from './modeles';
import { cequiManque, languesPretes, plageNiveaux, preparation } from './langues';

const anglais: Langue = {
  id: 'en',
  nom: 'Anglais',
  code: 'en',
  drapeau: 'gb',
  couleur: '#1d4ed8',
  description: null,
  nombreEcheances: 3,
  niveaux: [
    { niveau: 'A1', dureeSemaines: 12 },
    { niveau: 'A2', dureeSemaines: 12 },
  ],
  sitesActifs: ['akwa'],
};

const prix = (niveau: 'A1' | 'A2', siteId = 'akwa'): Tarif => ({ id: niveau + siteId, langueId: 'en', siteId, niveau, mensualite: 20000 });

describe('Préparation d’une langue', () => {
  it('est prête quand elle est ouverte et que chaque niveau a un prix sur le site', () => {
    expect(preparation(anglais, [prix('A1'), prix('A2')], 'akwa').prete).toBe(true);
  });

  it('dit quels niveaux n’ont pas de prix', () => {
    const p = preparation(anglais, [prix('A1'), prix('A2', 'bastos')], 'akwa');
    expect(p.prete).toBe(false);
    expect(cequiManque(p)).toBe('Prix manquant : A2');
  });

  it('n’est pas prête sur un site où elle est fermée, même avec ses prix', () => {
    const p = preparation(anglais, [prix('A1', 'bastos'), prix('A2', 'bastos')], 'bastos');
    expect(p.prete).toBe(false);
    expect(cequiManque(p)).toBe('Fermée sur ce site');
  });

  it('ne propose à l’inscription que les langues prêtes sur le site', () => {
    const sansNiveau: Langue = { ...anglais, id: 'de', niveaux: [] };
    expect(languesPretes([anglais, sansNiveau], [prix('A1'), prix('A2')], 'akwa').map((l) => l.id)).toEqual(['en']);
  });
});

describe('Plage de niveaux', () => {
  it('résume des niveaux qui se suivent', () => {
    expect(plageNiveaux(anglais.niveaux)).toBe('A1 à A2');
  });

  it('énumère des niveaux qui ne se suivent pas', () => {
    expect(plageNiveaux([{ niveau: 'A1', dureeSemaines: 1 }, { niveau: 'B2', dureeSemaines: 1 }])).toBe('A1, B2');
  });

  it('le dit quand il n’y en a aucun', () => {
    expect(plageNiveaux([])).toBe('Aucun niveau');
  });
});
