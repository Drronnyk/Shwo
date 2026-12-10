import { PreparationSite } from '../../core/modeles';
import { etatLangue } from './liste-langues';

const site = (p: Partial<PreparationSite>): PreparationSite => ({
  siteId: 's', ouverte: true, sansNiveau: false, niveauxSansTarif: [], prete: true, ...p,
});

describe('État d’une langue dans la liste', () => {
  it('est prête quand elle l’est partout où elle est ouverte', () => {
    expect(etatLangue([site({}), site({ ouverte: false, prete: false })])).toEqual({ etat: 'prete', detail: null });
  });

  it('est à compléter dès qu’un site ouvert manque d’un prix, et dit lequel', () => {
    expect(etatLangue([site({}), site({ prete: false, niveauxSansTarif: ['B1'] })])).toEqual({
      etat: 'a-completer',
      detail: 'Prix manquant : B1',
    });
  });

  it('est fermée quand elle n’est ouverte sur aucun des sites regardés', () => {
    expect(etatLangue([site({ ouverte: false, prete: false })]).etat).toBe('fermee');
    expect(etatLangue([site({ ouverte: false, prete: false }), site({ ouverte: false, prete: false })]).detail).toBe(
      'Ouverte sur aucun site',
    );
  });
});
