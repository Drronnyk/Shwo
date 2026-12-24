import { TestBed } from '@angular/core/testing';
import { ChoixRecherche, OptionRecherche } from './choix-recherche';

describe('Choix dans une longue liste', () => {
  function ouvrir(options: OptionRecherche[], libre = false) {
    const fixture = TestBed.createComponent(ChoixRecherche);
    const entrees = { pour: 'ville', libelle: 'Ville', options, libre };
    Object.entries(entrees).forEach(([nom, valeur]) => fixture.componentRef.setInput(nom, valeur));
    const recus: string[] = [];
    fixture.componentInstance.choisir.subscribe((o) => recus.push(o.cle));
    fixture.componentInstance.ecrire.subscribe((texte) => recus.push(`« ${texte} »`));
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    const basculer = () => { element.querySelector('button')!.click(); fixture.detectChanges(); };
    const recherche = () => element.querySelector('input');
    const taper = (texte: string) => {
      recherche()!.value = texte;
      recherche()!.dispatchEvent(new Event('input'));
      fixture.detectChanges();
    };
    const touche = (key: string) => { recherche()!.dispatchEvent(new KeyboardEvent('keydown', { key })); fixture.detectChanges(); };
    const noms = () => Array.from(element.querySelectorAll('[role=option]'), (o) => o.textContent!.trim());
    basculer();
    return { element, recus, taper, touche, noms, recherche };
  }

  const VILLES = ['Bélabo', 'Édéa', 'Labo', 'Lagdo'].map((nom, i) => ({ cle: `${i}`, nom }));

  it('cherche sans accents, les noms qui commencent par le texte d’abord', () => {
    const { taper, noms } = ouvrir(VILLES);

    taper('ede');
    expect(noms()).toEqual(['Édéa']);
    taper('LA');
    expect(noms()).toEqual(['Labo', 'Lagdo', 'Bélabo']);
  });

  it('se parcourt aux flèches, choisit à Entrée et se ferme à Échap', () => {
    const { touche, recus, recherche, element } = ouvrir(VILLES);

    touche('ArrowDown');
    touche('Enter');
    expect(recus).toEqual(['1']);
    expect(recherche()).toBeNull();

    element.querySelector('button')!.click();
    TestBed.tick();
    touche('Escape');
    expect(recherche()).toBeNull();
    expect(recus).toHaveLength(1);
  });

  it('ne garde un texte hors liste que si on le permet', () => {
    const { taper, touche, noms, recus } = ouvrir(VILLES, true);

    taper('edea');
    expect(noms()).toEqual(['Édéa']);
    taper(' Mon village ');
    expect(noms()).toEqual(['Utiliser « Mon village »']);
    touche('Enter');
    expect(recus).toEqual(['« Mon village »']);

    TestBed.resetTestingModule();
    const strict = ouvrir(VILLES);
    strict.taper('Mon village');
    strict.touche('Enter');
    expect(strict.recus).toEqual([]);
    expect(strict.element.textContent).toContain('Aucun résultat');
  });

  it('n’affiche que trois cents lignes, et invite à affiner', () => {
    const { noms, element } = ouvrir(Array.from({ length: 5000 }, (_, i) => ({ cle: `${i}`, nom: `Ville ${i}` })));

    expect(noms()).toHaveLength(300);
    expect(element.textContent).toContain('Tapez les premières lettres');
  });
});
