import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Receipt } from 'lucide';
import { Onglet, Onglets } from './onglets';

@Component({
  imports: [Onglets, Onglet],
  template: `
    <shwo-onglets titre="Dossier" [(actif)]="actif">
      <shwo-onglet libelle="Situation" detail="Reste 45 000 FCFA">Contenu situation</shwo-onglet>
      <shwo-onglet libelle="Échéances" [compteur]="4" [alerte]="true">Contenu échéances</shwo-onglet>
      <shwo-onglet libelle="Paiements" [icone]="recu">Contenu paiements</shwo-onglet>
    </shwo-onglets>
  `,
})
class Hote {
  readonly actif = signal(0);
  readonly recu = Receipt;
}

describe('Onglets', () => {
  async function monter() {
    const fixture = TestBed.createComponent(Hote);
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;
    const onglets = () => Array.from(element.querySelectorAll<HTMLButtonElement>('[role="tab"]'));
    const panneau = () => element.querySelector('[role="tabpanel"]')!;
    return { fixture, element, onglets, panneau };
  }

  it('affiche seulement le panneau de l’onglet actif', async () => {
    const { panneau } = await monter();
    expect(panneau().textContent).toContain('Contenu situation');
    expect(panneau().textContent).not.toContain('Contenu échéances');
  });

  it('montre le détail, le compteur et annonce l’alerte aux lecteurs d’écran', async () => {
    const { onglets } = await monter();
    expect(onglets()[0].textContent).toContain('Reste 45 000 FCFA');
    expect(onglets()[1].textContent).toContain('4');
    expect(onglets()[1].textContent).toContain('demande votre attention');
  });

  it('affiche l’icône facultative, décorative, seulement sur l’onglet qui en a une', async () => {
    const { onglets } = await monter();
    expect(onglets()[0].querySelector('svg')).toBeNull();
    expect(onglets()[2].querySelector('svg')?.getAttribute('aria-hidden')).toBe('true');
  });

  it('change de panneau au clic et prévient le parent', async () => {
    const { fixture, onglets, panneau } = await monter();
    onglets()[2].click();
    await fixture.whenStable();
    expect(panneau().textContent).toContain('Contenu paiements');
    expect(fixture.componentInstance.actif()).toBe(2);
    expect(onglets()[2].getAttribute('aria-selected')).toBe('true');
  });

  it('se parcourt au clavier, en boucle, avec les flèches, Début et Fin', async () => {
    const { fixture, onglets } = await monter();
    const touche = async (key: string) => {
      onglets()[fixture.componentInstance.actif()].dispatchEvent(new KeyboardEvent('keydown', { key }));
      await fixture.whenStable();
    };

    await touche('ArrowLeft');
    expect(fixture.componentInstance.actif()).toBe(2);
    await touche('ArrowRight');
    expect(fixture.componentInstance.actif()).toBe(0);
    await touche('End');
    expect(fixture.componentInstance.actif()).toBe(2);
    await touche('Home');
    expect(fixture.componentInstance.actif()).toBe(0);
  });

  it('ne laisse qu’un seul onglet dans l’ordre de tabulation', async () => {
    const { onglets } = await monter();
    expect(onglets().map((o) => o.tabIndex)).toEqual([0, -1, -1]);
  });
});
