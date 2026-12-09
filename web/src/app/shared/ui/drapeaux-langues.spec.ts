import { TestBed } from '@angular/core/testing';
import { DrapeauxLangues } from './drapeaux-langues';

describe('Drapeaux des langues enseignées', () => {
  function monter() {
    const fixture = TestBed.createComponent(DrapeauxLangues);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  it('fait défiler l’Espagne, la France, le Royaume-Uni, l’Allemagne et l’Italie', () => {
    const element = monter();
    const premiers = Array.from(element.querySelectorAll('.drapeaux__serie:first-child img')).map((i) => i.getAttribute('src'));

    expect(premiers).toEqual(['drapeaux/es.svg', 'drapeaux/fr.svg', 'drapeaux/gb.svg', 'drapeaux/de.svg', 'drapeaux/it.svg']);
  });

  it('annonce les langues une seule fois aux lecteurs d’écran', () => {
    const element = monter();
    const bande = element.querySelector('[role="img"]')!;

    expect(bande.getAttribute('aria-label')).toBe('Langues enseignées : espagnol, français, anglais, allemand, italien');
    // La deuxième série ne sert qu'à boucler le défilement sans saut : elle est cachée.
    expect(element.querySelectorAll('.drapeaux__serie')).toHaveLength(2);
    expect(element.querySelectorAll('img[alt=""]')).toHaveLength(10);
  });

  it('nomme chaque drapeau au survol', () => {
    const element = monter();
    expect(element.querySelector('img')!.getAttribute('title')).toBe('Espagnol');
  });
});
