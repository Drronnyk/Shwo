import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { CarrouselFond, PhotoFond } from './carrousel-fond';

const PHOTOS: PhotoFond[] = [
  { src: '/images/fond/a.webp', auteur: 'Awa', lien: 'https://unsplash.com/photos/a' },
  { src: '/images/fond/b.webp', auteur: 'Jean', lien: 'https://unsplash.com/photos/b' },
  { src: '/images/fond/c.webp', auteur: 'Marie', lien: 'https://unsplash.com/photos/c' },
];

@Component({
  imports: [CarrouselFond],
  template: `<shwo-carrousel-fond [photos]="photos()" [intervalle]="5000" />`,
})
class Hote {
  readonly photos = signal(PHOTOS);
}

describe('CarrouselFond', () => {
  function reduireLesAnimations(reduire: boolean) {
    vi.stubGlobal('matchMedia', (requete: string) => ({
      matches: reduire && requete.includes('reduce'),
      addEventListener: () => undefined,
      removeEventListener: () => undefined,
    }));
  }

  async function monter() {
    const fixture = TestBed.createComponent(Hote);
    await fixture.whenStable();
    const element: HTMLElement = fixture.nativeElement;
    const visible = () => element.querySelector<HTMLImageElement>('img.carrousel__photo--visible')?.getAttribute('src');
    const images = () => Array.from(element.querySelectorAll('img')).map((i) => i.getAttribute('src'));
    const avancer = async (ms: number) => {
      vi.advanceTimersByTime(ms);
      await fixture.whenStable();
    };
    return { fixture, element, visible, images, avancer };
  }

  beforeEach(() => vi.useFakeTimers({ toFake: ['setInterval', 'clearInterval'] }));
  afterEach(() => {
    vi.useRealTimers();
    vi.unstubAllGlobals();
  });

  it('montre la première photo, et ne charge que la suivante en avance', async () => {
    reduireLesAnimations(false);
    const { visible, images } = await monter();
    expect(visible()).toBe('/images/fond/a.webp');
    expect(images()).toEqual(['/images/fond/a.webp', '/images/fond/b.webp']);
  });

  it('passe à la photo suivante à chaque intervalle, puis revient au début', async () => {
    reduireLesAnimations(false);
    const { visible, avancer } = await monter();
    await avancer(5000);
    expect(visible()).toBe('/images/fond/b.webp');
    await avancer(5000);
    expect(visible()).toBe('/images/fond/c.webp');
    await avancer(5000);
    expect(visible()).toBe('/images/fond/a.webp');
  });

  it('reste sur la première photo quand le système demande de réduire les animations', async () => {
    reduireLesAnimations(true);
    const { visible, avancer } = await monter();
    await avancer(20000);
    expect(visible()).toBe('/images/fond/a.webp');
  });

  it('écarte une photo qui ne se charge pas', async () => {
    reduireLesAnimations(false);
    const { element, visible, fixture } = await monter();
    element.querySelector('img')!.dispatchEvent(new Event('error'));
    await fixture.whenStable();
    expect(visible()).toBe('/images/fond/b.webp');
  });

  it('crédite l’auteur de la photo affichée', async () => {
    reduireLesAnimations(false);
    const { element } = await monter();
    const credit = element.querySelector('a.carrousel__credit')!;
    expect(credit.textContent).toContain('Awa');
    expect(credit.getAttribute('href')).toBe('https://unsplash.com/photos/a');
  });
});
