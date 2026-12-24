import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Bouton } from './bouton';

@Component({
  imports: [Bouton],
  template: `<button shwoBouton type="button" [chargement]="envoi()">Encaisser</button>`,
})
class Hote {
  readonly envoi = signal(false);
}

describe('Bouton', () => {
  it('fait tourner le logo pendant l’envoi, sans pouvoir être cliqué deux fois', async () => {
    const fixture = TestBed.createComponent(Hote);
    await fixture.whenStable();
    const bouton: HTMLButtonElement = fixture.nativeElement.querySelector('button');
    expect(bouton.querySelector('shwo-logo')).toBeNull();
    expect(bouton.disabled).toBe(false);

    fixture.componentInstance.envoi.set(true);
    await fixture.whenStable();
    expect(bouton.disabled).toBe(true);
    expect(bouton.getAttribute('aria-busy')).toBe('true');
    expect(bouton.querySelector('shwo-logo .logo__icone--tourne')).not.toBeNull();

    fixture.componentInstance.envoi.set(false);
    await fixture.whenStable();
    expect(bouton.querySelector('shwo-logo')).toBeNull();
  });
});
