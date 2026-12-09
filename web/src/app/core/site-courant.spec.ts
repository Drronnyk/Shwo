import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { Referentiel } from './referentiel';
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

  async function chargerLesSites() {
    const chargement = TestBed.inject(Referentiel).charger();
    const serveur = TestBed.inject(HttpTestingController);
    serveur.expectOne('/api/sites').flush([
      { id: 'site-akwa', nom: 'Akwa', ville: 'Douala' },
      { id: 'site-bastos', nom: 'Bastos', ville: 'Yaoundé' },
    ]);
    serveur.expectOne('/api/langues').flush([]);
    serveur.expectOne('/api/tarifs').flush([]);
    await chargement;
  }

  it('place le directeur sur le premier site par défaut, jamais sur « tous les sites »', async () => {
    const site = avecUtilisateur(null);
    expect(site.peutChanger()).toBe(true);
    expect(site.id()).toBeNull();
    await chargerLesSites();
    expect(site.id()).toBe('site-akwa');
  });

  it('garde le site choisi par le directeur, et le mémorise pour la session', async () => {
    const site = avecUtilisateur(null);
    await chargerLesSites();
    site.choisir('site-bastos');
    expect(site.id()).toBe('site-bastos');
    expect(sessionStorage.getItem('shwo.site')).toBe('site-bastos');
  });

  it('retombe sur le premier site si le site mémorisé n’existe plus', async () => {
    const site = avecUtilisateur(null);
    site.choisir('site-supprime');
    await chargerLesSites();
    expect(site.id()).toBe('site-akwa');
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
