import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Connexion, EtatConnexion } from '../core/connexion';
import { BandeauConnexion } from './bandeau-connexion';

describe('Bandeau de connexion', () => {
  it('dit ce qui se passe, puis se tait au retour', () => {
    const etat = signal<EtatConnexion>('normale');
    TestBed.configureTestingModule({ providers: [{ provide: Connexion, useValue: { etat } }] });
    const fixture = TestBed.createComponent(BandeauConnexion);
    const texte = () => {
      fixture.detectChanges();
      return (fixture.nativeElement as HTMLElement).textContent!.trim();
    };

    expect(texte()).toBe('');
    etat.set('sans-internet');
    expect(texte()).toContain('Connexion Internet coupée');
    etat.set('sans-serveur');
    expect(texte()).toContain('Le serveur ne répond plus');
    etat.set('lente');
    expect(texte()).toContain('Le serveur met du temps à répondre');
    etat.set('normale');
    expect(texte()).toBe('');
  });

  it('repasse devant une boîte ouverte après la coupure', () => {
    TestBed.configureTestingModule({ providers: [{ provide: Connexion, useValue: { etat: signal<EtatConnexion>('sans-internet') } }] });
    const fixture = TestBed.createComponent(BandeauConnexion);
    fixture.detectChanges();
    const bandeau = (fixture.nativeElement as HTMLElement).querySelector<HTMLElement>('.bandeau')!;
    // jsdom ne connaît pas les popovers.
    const gestes: string[] = [];
    bandeau.hidePopover = () => void gestes.push('fermé');
    bandeau.showPopover = () => void gestes.push('ouvert');

    const boite = document.body.appendChild(document.createElement('dialog'));
    boite.setAttribute('open', '');
    boite.dispatchEvent(new Event('toggle'));
    boite.remove();

    expect(gestes).toEqual(['fermé', 'ouvert']);
  });
});
