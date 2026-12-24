import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Logo } from './logo';

@Component({
  imports: [Logo],
  template: `
    <shwo-logo id="complet" />
    <shwo-logo id="icone" [avecNom]="false" taille="4rem" />
    <shwo-logo id="mono" [avecNom]="false" ton="mono" [tourne]="true" />
  `,
})
class Hote {}

describe('Logo', () => {
  it('affiche le nom et le sous-titre à côté de l’icône', async () => {
    const fixture = TestBed.createComponent(Hote);
    await fixture.whenStable();
    const complet: HTMLElement = fixture.nativeElement.querySelector('#complet');
    expect(complet.querySelector('.logo__nom')!.textContent).toBe('Shwo');
    expect(complet.querySelector('.logo__sous-titre')!.textContent).toBe('Centre de langues');
  });

  it('garde le nom pour les lecteurs d’écran quand l’icône est seule', async () => {
    const fixture = TestBed.createComponent(Hote);
    await fixture.whenStable();
    const icone: HTMLElement = fixture.nativeElement.querySelector('#icone');
    expect(icone.querySelector('.logo__nom')).toBeNull();
    expect(icone.querySelector('.visuellement-cache')!.textContent).toBe('Shwo');
    expect(icone.style.getPropertyValue('--taille-logo')).toBe('4rem');
  });

  it('donne à chaque logo son propre dégradé : deux logos sur une page ne se volent pas leurs couleurs', async () => {
    const fixture = TestBed.createComponent(Hote);
    await fixture.whenStable();
    const ids = [...fixture.nativeElement.querySelectorAll('linearGradient')].map((g: Element) => g.id);
    expect(ids).toHaveLength(2);
    expect(new Set(ids).size).toBe(2);
    const fond = fixture.nativeElement.querySelector('#complet rect') as SVGRectElement;
    expect(fond.getAttribute('fill')).toBe(`url(#${ids[0]})`);
  });

  it('tourne sur demande, et en une seule couleur il prend celle du texte', async () => {
    const fixture = TestBed.createComponent(Hote);
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;
    expect(element.querySelector('#complet .logo__icone--tourne')).toBeNull();
    expect(element.querySelector('#mono .logo__icone--tourne')).not.toBeNull();
    expect(element.querySelector('#mono rect')).toBeNull();
    expect(element.querySelector('#mono path:last-child')!.getAttribute('fill')).toBe('currentColor');
  });
});
