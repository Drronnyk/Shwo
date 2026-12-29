import { TestBed } from '@angular/core/testing';
import { BoutonFiltres } from './bouton-filtres';

describe('BoutonFiltres', () => {
  it('déplie puis replie les choix, et rappelle qu’un filtre est appliqué', () => {
    const fixture = TestBed.createComponent(BoutonFiltres);
    fixture.detectChanges();
    const bouton: HTMLButtonElement = fixture.nativeElement.querySelector('button');
    expect(bouton.getAttribute('aria-expanded')).toBe('false');
    expect(bouton.textContent).not.toContain('appliqués');

    bouton.click();
    fixture.componentRef.setInput('actifs', true);
    fixture.detectChanges();
    expect(bouton.getAttribute('aria-expanded')).toBe('true');
    expect(bouton.textContent).toContain('appliqués');

    bouton.click();
    fixture.detectChanges();
    expect(bouton.getAttribute('aria-expanded')).toBe('false');
  });
});
