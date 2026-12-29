import { Langue, Tarif } from './modeles';
import { cequiManque, languesPretes, plageNiveaux, preparation } from './langues';

const anglais: Langue = {
  id: 'en',
  nom: 'Anglais',
  code: 'en',
  drapeau: 'gb',
  couleur: '#1d4ed8',
  description: null,
  fraisInscription: 10000,
  niveaux: [
    { niveau: 'A1', dureeSemaines: 12 },
    { niveau: 'A2', dureeSemaines: 12 },
  ],
  sitesActifs: ['akwa'],
};

const prix = (niveau: 'A1' | 'A2', siteId = 'akwa'): Tarif => ({ id: niveau + siteId, langueId: 'en', siteId, niveau, prix: 75000 });

describe('Préparation d’une langue', () => {
  it('est prête dès qu’un niveau a un prix sur le site : les autres n’y sont pas proposés', () => {
    const p = preparation(anglais, [prix('A1'), prix('A2', 'bastos')], 'akwa');
    expect(p.prete).toBe(true);
    expect(p.niveauxProposes).toEqual(['A1']);
    expect(cequiManque(p)).toBeNull();
  });

  it('n’est pas prête tant qu’aucun niveau n’a de prix', () => {
    const p = preparation(anglais, [prix('A1', 'bastos')], 'akwa');
    expect(p.prete).toBe(false);
    expect(cequiManque(p)).toBe('Aucun prix sur ce site');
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
