import { TestBed } from '@angular/core/testing';
import { Theme } from './theme';

describe('Theme', () => {
  beforeEach(() => {
    localStorage.clear();
    delete document.documentElement.dataset['theme'];
  });

  it('commence en clair et pose le thème sur la page', () => {
    const theme = TestBed.inject(Theme);
    expect(theme.mode()).toBe('clair');
    TestBed.tick();
    expect(document.documentElement.dataset['theme']).toBe('clair');
  });

  it('bascule en sombre et s’en souvient pour la prochaine visite', () => {
    TestBed.inject(Theme).basculer();
    TestBed.tick();
    expect(document.documentElement.dataset['theme']).toBe('sombre');
    expect(localStorage.getItem('shwo.theme')).toBe('sombre');
  });

  it('reprend le thème choisi lors de la visite précédente', () => {
    localStorage.setItem('shwo.theme', 'sombre');
    expect(TestBed.inject(Theme).mode()).toBe('sombre');
  });
});
