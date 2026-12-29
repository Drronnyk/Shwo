import { registerLocaleData } from '@angular/common';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import localeFr from '@angular/common/locales/fr';
import { LOCALE_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ProfilApprenant, Role } from '../../core/modeles';
import { FicheApprenant } from './fiche-apprenant';

registerLocaleData(localeFr);

const VIDE: ProfilApprenant = { piece: null, etatCivil: null, niveauEtudes: null, profession: null, objectif: null, responsable: null };

describe('Fiche d’un apprenant : les informations', () => {
  async function monter(profil: ProfilApprenant, role: Role = 'Secretaire', estClient = false) {
    sessionStorage.setItem(
      'shwo.session',
      JSON.stringify({
        jeton: { valeur: 'j', expiration: new Date(Date.now() + 86_400_000).toISOString() },
        utilisateur: { id: 'u1', email: 'a@shwo.cm', role, siteId: 's1' },
      }),
    );
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: LOCALE_ID, useValue: 'fr' }],
    });
    const serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(FicheApprenant);
    fixture.componentRef.setInput('id', 'a1');
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    await attendre();
    serveur.match((r) => ['/api/sites', '/api/langues', '/api/tarifs', '/api/apprenants/a1/inscriptions'].includes(r.url)).forEach((r) => r.flush([]));
    serveur.expectOne('/api/apprenants/a1').flush({
      id: 'a1', nom: 'Mbarga', prenom: 'Aïcha', telephone: '+237677123456', email: null, langueInterface: 'Francais', siteId: 's1', profil, estClient,
    });
    await attendre();
    return { serveur, attendre, element: fixture.nativeElement as HTMLElement };
  }

  async function ouvrir(profil: ProfilApprenant, role: Role = 'Secretaire', estClient = false) {
    const { element } = await monter(profil, role, estClient);
    const lignes = new Map<string, string>();
    for (const dt of element.querySelectorAll('dl.fiche dt')) {
      lignes.set(dt.textContent!.trim(), dt.nextElementSibling!.textContent!.replace(/\s+/g, ' ').trim());
    }
    return lignes;
  }

  afterEach(() => sessionStorage.clear());

  it('montre le profil complet et signale une pièce expirée', async () => {
    const lignes = await ouvrir({
      piece: { type: 'Cni', numero: '123456789', expireLe: '2020-01-31' },
      etatCivil: { dateNaissance: '1998-04-12', lieuNaissance: 'Bafoussam', sexe: 'Feminin', nationalite: 'CM', ville: 'Douala', quartier: 'Makepe' },
      niveauEtudes: 'Licence',
      profession: 'Infirmière',
      objectif: 'RegroupementFamilial',
      responsable: { nom: 'Rose Mbarga', filiation: 'Mere', telephone: '+237699887766' },
    });

    expect(lignes.get('Pièce d’identité')).toBe('CNI n° 123456789 Expirée le 31 janvier 2020');
    expect(lignes.get('Naissance')).toMatch(/^12 avril 1998, Bafoussam \(\d+ ans\)$/);
    expect(lignes.get('Nationalité')).toBe('Cameroun');
    expect(lignes.get('Adresse')).toBe('Makepe, Douala');
    expect(lignes.get('Parent ou tuteur')).toContain('Rose Mbarga (Mère)');
    expect(lignes.get('Dernier diplôme')).toBe('Licence');
    expect(lignes.get('Objectif')).toBe('Regroupement familial');
  });

  it('dit ce qui reste à compléter sur une fiche ancienne, sans lister les champs facultatifs vides', async () => {
    const lignes = await ouvrir(VIDE);

    expect(lignes.get('Pièce d’identité')).toBe('À compléter');
    expect(lignes.get('Naissance')).toBe('À compléter');
    expect(lignes.has('Profession')).toBe(false);
    expect(lignes.has('Parent ou tuteur')).toBe(false);
  });

  it('ne parle pas de la pièce à l’enseignant, qui ne la reçoit pas', async () => {
    expect((await ouvrir(VIDE, 'Enseignant')).has('Pièce d’identité')).toBe(false);
  });

  it('ne réclame ni pièce ni naissance à un client, mais les demande avant de l’inscrire', async () => {
    const { serveur, attendre, element } = await monter(VIDE, 'Secretaire', true);
    const bouton = (texte: string) => Array.from(element.querySelectorAll('button')).find((b) => b.textContent!.includes(texte))!;
    expect(element.textContent).toContain('Client du site');
    expect(element.textContent).not.toContain('À compléter');

    bouton('Inscriptions').click();
    await attendre();
    bouton('Inscrire à un cours').click();
    await attendre();
    serveur.match('/api/apprenants/a1').forEach((r) => r.flush({
      id: 'a1', nom: 'Eto', prenom: 'Rose', telephone: '+237699887766', email: null, langueInterface: 'Francais', siteId: 's1', profil: VIDE, estClient: true,
    }));
    await attendre();
    expect(element.textContent).toContain('Compléter la fiche avant l’inscription');
    expect(element.querySelector('#piece-type')).not.toBeNull();
    expect(element.querySelector('shwo-formulaire-inscription')).toBeNull();
  });
});
