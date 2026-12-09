import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Deroulant } from './deroulant';

@Component({
  imports: [Deroulant],
  template: `
    <shwo-deroulant #menu libelle="Menu">
      <button declencheur (click)="menu.basculer()">Ouvrir</button>
      <a href="#">Choix</a>
    </shwo-deroulant>
    <p class="ailleurs">Ailleurs</p>
  `,
})
class Hote {}

describe('Deroulant', () => {
  async function monter() {
    const fixture = TestBed.createComponent(Hote);
    document.body.appendChild(fixture.nativeElement);
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;
    const bouton = element.querySelector('button')!;
    const panneau = () => element.querySelector('[role="group"]');
    const rafraichir = () => fixture.whenStable();
    return { element, bouton, panneau, rafraichir };
  }

  it('s’ouvre et se ferme au clic sur le bouton', async () => {
    const { bouton, panneau, rafraichir } = await monter();
    expect(panneau()).toBeNull();
    bouton.click();
    await rafraichir();
    expect(panneau()?.getAttribute('aria-label')).toBe('Menu');
    bouton.click();
    await rafraichir();
    expect(panneau()).toBeNull();
  });

  it('se ferme au clic en dehors', async () => {
    const { element, bouton, panneau, rafraichir } = await monter();
    bouton.click();
    await rafraichir();
    element.querySelector<HTMLElement>('.ailleurs')!.click();
    await rafraichir();
    expect(panneau()).toBeNull();
  });

  it('se ferme à la touche Échap et rend le focus au bouton', async () => {
    const { bouton, panneau, rafraichir } = await monter();
    bouton.click();
    await rafraichir();
    panneau()!.querySelector('a')!.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
    await rafraichir();
    expect(panneau()).toBeNull();
    expect(document.activeElement).toBe(bouton);
  });
});
