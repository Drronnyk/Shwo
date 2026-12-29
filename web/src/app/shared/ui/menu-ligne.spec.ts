import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MenuLigne } from './menu-ligne';

@Component({
  imports: [MenuLigne],
  template: `
    <shwo-menu-ligne libelle="Actions pour Aïcha Mbarga">
      <button type="button" role="menuitem" (click)="choisi = 'voir'">Voir</button>
      <button type="button" role="menuitem" (click)="choisi = 'modifier'">Modifier</button>
    </shwo-menu-ligne>
    <p id="ailleurs">Ailleurs</p>
  `,
})
class Hote {
  choisi = '';
}

describe('Menu d’une ligne (⋮)', () => {
  function monter() {
    const fixture = TestBed.createComponent(Hote);
    fixture.detectChanges();
    const element: HTMLElement = fixture.nativeElement;
    document.body.appendChild(element);
    const bouton = element.querySelector<HTMLButtonElement>('.menu-ligne__bouton')!;
    const menu = () => element.querySelector<HTMLElement>('[role="menu"]');
    return { fixture, element, bouton, menu };
  }

  it('est fermé au départ, avec un bouton nommé pour les lecteurs d’écran', () => {
    const { bouton, menu } = monter();

    expect(menu()).toBeNull();
    expect(bouton.getAttribute('aria-label')).toBe('Actions pour Aïcha Mbarga');
    expect(bouton.getAttribute('aria-haspopup')).toBe('menu');
    expect(bouton.getAttribute('aria-expanded')).toBe('false');
  });

  it('s’ouvre au clic et donne le focus au premier choix', () => {
    const { fixture, bouton, menu } = monter();

    bouton.click();
    fixture.detectChanges();

    expect(menu()).not.toBeNull();
    expect(bouton.getAttribute('aria-expanded')).toBe('true');
    expect(document.activeElement?.textContent).toContain('Voir');
  });

  it('se déplace avec les flèches et se ferme sur Échap en rendant le focus au bouton', () => {
    const { fixture, bouton, menu } = monter();
    bouton.click();
    fixture.detectChanges();

    menu()!.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowDown', bubbles: true }));
    expect(document.activeElement?.textContent).toContain('Modifier');
    menu()!.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowDown', bubbles: true }));
    expect(document.activeElement?.textContent).toContain('Voir');

    menu()!.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
    fixture.detectChanges();
    expect(menu()).toBeNull();
    expect(document.activeElement).toBe(bouton);
  });

  it('se ferme après un choix, et au clic ailleurs', () => {
    const { fixture, element, bouton, menu } = monter();
    bouton.click();
    fixture.detectChanges();

    element.querySelector<HTMLButtonElement>('[role="menuitem"]:nth-child(2)')!.click();
    fixture.detectChanges();
    expect(fixture.componentInstance.choisi).toBe('modifier');
    expect(menu()).toBeNull();

    bouton.click();
    fixture.detectChanges();
    element.querySelector<HTMLElement>('#ailleurs')!.click();
    fixture.detectChanges();
    expect(menu()).toBeNull();
  });

  it('montre un libellé quand il coiffe une page, et saute un choix indisponible', () => {
    TestBed.overrideComponent(Hote, {
      set: {
        template: `
          <shwo-menu-ligne libelle="Actions" texte="Actions">
            <button type="button" role="menuitem" disabled>Vendre</button>
            <button type="button" role="menuitem">Créer</button>
          </shwo-menu-ligne>`,
      },
    });
    const fixture = TestBed.createComponent(Hote);
    document.body.appendChild(fixture.nativeElement);
    fixture.detectChanges();
    const bouton = (fixture.nativeElement as HTMLElement).querySelector<HTMLButtonElement>('button[aria-haspopup="menu"]')!;
    expect(bouton.textContent!.trim()).toBe('Actions');

    bouton.click();
    fixture.detectChanges();
    expect(document.activeElement?.textContent).toBe('Créer');
  });
});
