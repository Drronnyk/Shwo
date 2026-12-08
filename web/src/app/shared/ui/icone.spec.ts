import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { LogOut, Wallet } from 'lucide';
import { Icone } from './icone';

@Component({
  imports: [Icone],
  template: `
    <shwo-icone id="deco" [icone]="Wallet" />
    <shwo-icone id="sens" [icone]="LogOut" libelle="Se déconnecter" />
  `,
})
class Hote {
  protected readonly Wallet = Wallet;
  protected readonly LogOut = LogOut;
}

describe('Icone', () => {
  it('dessine les tracés de l’icône Lucide', async () => {
    const fixture = TestBed.createComponent(Hote);
    await fixture.whenStable();
    const svg: SVGElement = fixture.nativeElement.querySelector('#deco svg');
    expect(svg.querySelectorAll('path').length).toBe(Wallet.length);
  });

  it('cache une icône décorative aux lecteurs d’écran, annonce une icône porteuse de sens', async () => {
    const fixture = TestBed.createComponent(Hote);
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;
    expect(element.querySelector('#deco svg')!.getAttribute('aria-hidden')).toBe('true');
    const sens = element.querySelector('#sens svg')!;
    expect(sens.getAttribute('role')).toBe('img');
    expect(sens.getAttribute('aria-label')).toBe('Se déconnecter');
  });
});
