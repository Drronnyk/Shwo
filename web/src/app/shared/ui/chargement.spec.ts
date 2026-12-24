import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Chargement, FormeChargement } from './chargement';

@Component({
  imports: [Chargement],
  template: `<shwo-chargement [libelle]="libelle()" [forme]="forme()" />`,
})
class Hote {
  readonly libelle = signal('Chargement des apprenants…');
  readonly forme = signal<FormeChargement>('bloc');
}

describe('Chargement', () => {
  async function monter(forme: FormeChargement = 'bloc') {
    const fixture = TestBed.createComponent(Hote);
    fixture.componentInstance.forme.set(forme);
    await fixture.whenStable();
    return (fixture.nativeElement as HTMLElement).querySelector<HTMLElement>('shwo-chargement')!;
  }

  it('fait tourner le logo et dit ce qui se charge', async () => {
    const element = await monter();
    expect(element.querySelector('.logo__icone--tourne')).not.toBeNull();
    expect(element.querySelector('.chargement__libelle')!.textContent).toBe('Chargement des apprenants…');
  });

  it('annonce l’attente aux lecteurs d’écran, sans leur lire le logo', async () => {
    const element = await monter();
    expect(element.getAttribute('role')).toBe('status');
    expect(element.querySelector('shwo-logo')!.getAttribute('aria-hidden')).toBe('true');
  });

  it('ne montre que le logo par-dessus un contenu, mais garde le texte pour les lecteurs d’écran', async () => {
    const element = await monter('superpose');
    expect(element.classList).toContain('chargement--superpose');
    expect(element.querySelector('.chargement__libelle')!.classList).toContain('visuellement-cache');
  });
});
