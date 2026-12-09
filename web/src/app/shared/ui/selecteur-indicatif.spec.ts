import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { SelecteurIndicatif } from './selecteur-indicatif';

@Component({
  imports: [ReactiveFormsModule, SelecteurIndicatif],
  template: `<shwo-selecteur-indicatif [formControl]="indicatif" /><p id="ailleurs">Ailleurs</p>`,
})
class Hote {
  readonly indicatif = new FormControl('237', { nonNullable: true });
}

describe('Sélecteur d’indicatif', () => {
  function monter() {
    const fixture = TestBed.createComponent(Hote);
    fixture.detectChanges();
    const element: HTMLElement = fixture.nativeElement;
    document.body.appendChild(element);
    const bouton = element.querySelector<HTMLButtonElement>('.indicatif__bouton')!;
    const recherche = () => element.querySelector<HTMLInputElement>('.indicatif__recherche');
    const options = () => Array.from(element.querySelectorAll<HTMLElement>('[role="option"]'));
    const ouvrir = () => {
      bouton.click();
      fixture.detectChanges();
    };
    const taper = (texte: string) => {
      recherche()!.value = texte;
      recherche()!.dispatchEvent(new Event('input'));
      fixture.detectChanges();
    };
    const touche = (key: string) => {
      recherche()!.dispatchEvent(new KeyboardEvent('keydown', { key, bubbles: true }));
      fixture.detectChanges();
    };
    return { fixture, element, bouton, recherche, options, ouvrir, taper, touche };
  }

  it('affiche le Cameroun par défaut, nommé pour les lecteurs d’écran', () => {
    const { bouton } = monter();
    expect(bouton.textContent).toContain('+237');
    expect(bouton.getAttribute('aria-label')).toBe('Indicatif du pays : Cameroun, +237');
  });

  it('montre le drapeau du pays choisi, décoratif, et celui de chaque pays de la liste', () => {
    const { bouton, options, ouvrir } = monter();
    const drapeau = bouton.querySelector<HTMLImageElement>('img.indicatif__drapeau')!;
    expect(drapeau.getAttribute('src')).toBe('drapeaux/cm.svg');
    expect(drapeau.getAttribute('alt')).toBe('');

    ouvrir();
    const premier = options()[1].querySelector<HTMLImageElement>('img.indicatif__drapeau')!;
    expect(premier.getAttribute('src')).toBe('drapeaux/ng.svg');
    expect(premier.getAttribute('loading')).toBe('lazy');
  });

  it('s’ouvre sur une recherche, le pays choisi coché, les voisins en tête', () => {
    const { recherche, options, ouvrir } = monter();
    ouvrir();

    expect(document.activeElement).toBe(recherche());
    expect(options()[0].textContent).toContain('Cameroun');
    expect(options()[0].getAttribute('aria-selected')).toBe('true');
    expect(options()[1].textContent).toContain('Nigeria');
  });

  it('filtre la liste et choisit au clic', () => {
    const { fixture, bouton, options, ouvrir, taper } = monter();
    ouvrir();
    taper('france');

    expect(options().map((o) => o.querySelector('.indicatif__nom')!.textContent)).toEqual(['France']);
    expect(options()[0].querySelector('.indicatif__code')!.textContent).toBe('+33');
    options()[0].click();
    fixture.detectChanges();

    expect(fixture.componentInstance.indicatif.value).toBe('33');
    expect(bouton.textContent).toContain('+33');
    expect(options()).toHaveLength(0);
  });

  it('se pilote au clavier : flèches, Entrée, Échap', () => {
    const { fixture, bouton, options, ouvrir, taper, touche } = monter();
    ouvrir();
    taper('+23');
    touche('ArrowDown');
    const deuxieme = options()[1].textContent!;
    touche('Enter');

    expect(deuxieme).toContain(`+${fixture.componentInstance.indicatif.value}`);
    expect(document.activeElement).toBe(bouton);

    ouvrir();
    touche('Escape');
    expect(options()).toHaveLength(0);
    expect(document.activeElement).toBe(bouton);
  });

  it('se ferme au clic ailleurs, et suit la valeur du formulaire', () => {
    const { fixture, element, bouton, options, ouvrir } = monter();
    ouvrir();
    element.querySelector<HTMLElement>('#ailleurs')!.click();
    fixture.detectChanges();
    expect(options()).toHaveLength(0);

    fixture.componentInstance.indicatif.setValue('234');
    fixture.detectChanges();
    expect(bouton.getAttribute('aria-label')).toContain('Nigeria');
  });

  it('signale une recherche sans résultat', () => {
    const { element, ouvrir, taper } = monter();
    ouvrir();
    taper('atlantide');
    expect(element.querySelector('.indicatif__vide')!.textContent).toContain('Aucun pays');
  });
});
