import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { Session } from './session';
import { SiteCourant } from './site-courant';

describe('SiteCourant', () => {
  function avecUtilisateur(siteId: string | null) {
    sessionStorage.clear();
    sessionStorage.setItem(
      'shwo.session',
      JSON.stringify({
        jeton: { valeur: 'x', expiration: new Date(Date.now() + 86_400_000).toISOString() },
        utilisateur: { id: '1', email: 'a@shwo.cm', role: siteId ? 'Secretaire' : 'Directeur', siteId },
      }),
    );
    TestBed.configureTestingModule({ providers: [provideRouter([{ path: 'connexion', children: [] }]), provideHttpClient(), provideHttpClientTesting()] });
    return TestBed.inject(SiteCourant);
  }

  it('laisse le directeur sur tous les sites par défaut, puis sur celui qu’il choisit', () => {
    const site = avecUtilisateur(null);
    expect(site.peutChanger()).toBe(true);
    expect(site.id()).toBeNull();
    site.choisir('site-akwa');
    expect(site.id()).toBe('site-akwa');
    expect(sessionStorage.getItem('shwo.site')).toBe('site-akwa');
  });

  it('fixe la secrétaire sur son site, quoi qu’on choisisse', () => {
    const site = avecUtilisateur('site-bonapriso');
    expect(site.peutChanger()).toBe(false);
    site.choisir('site-akwa');
    expect(site.id()).toBe('site-bonapriso');
  });

  it('oublie le choix du directeur à la déconnexion', () => {
    const site = avecUtilisateur(null);
    site.choisir('site-akwa');
    TestBed.inject(Session).deconnecter();
    TestBed.tick();
    expect(sessionStorage.getItem('shwo.site')).toBeNull();
  });
});
