import { PreparationSite } from '../../core/modeles';
import { etatLangue } from './liste-langues';

const site = (p: Partial<PreparationSite>): PreparationSite => ({
  siteId: 's', ouverte: true, sansNiveau: false, niveauxProposes: ['A1'], prete: true, ...p,
});

describe('État d’une langue dans la liste', () => {
  it('est prête quand elle l’est partout où elle est ouverte', () => {
    expect(etatLangue([site({}), site({ ouverte: false, prete: false })])).toEqual({ etat: 'prete', detail: null });
  });

  it('est à compléter dès qu’un site ouvert n’a aucun prix', () => {
    expect(etatLangue([site({}), site({ prete: false, niveauxProposes: [] })])).toEqual({
      etat: 'a-completer',
      detail: 'Aucun prix sur ce site',
    });
  });

  it('est fermée quand elle n’est ouverte sur aucun des sites regardés', () => {
    expect(etatLangue([site({ ouverte: false, prete: false })]).etat).toBe('fermee');
    expect(etatLangue([site({ ouverte: false, prete: false }), site({ ouverte: false, prete: false })]).detail).toBe(
      'Ouverte sur aucun site',
    );
  });
});
