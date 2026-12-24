import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { ChargementPage } from './chargement-page';

@Component({ template: 'Impayés' })
class PageLente {}

describe('ChargementPage', () => {
  async function monter() {
    let livrer!: (page: typeof PageLente) => void;
    let refuser!: (erreur: Error) => void;
    const page = new Promise<typeof PageLente>((ok, ko) => ([livrer, refuser] = [ok, ko]));
    TestBed.configureTestingModule({
      providers: [provideRouter([{ path: 'impayes', loadComponent: () => page }])],
    });
    const fixture = TestBed.createComponent(ChargementPage);
    await fixture.whenStable();
    const visible = () => fixture.nativeElement.querySelector('shwo-chargement') !== null;
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    return { visible, attendre, livrer, refuser, router: TestBed.inject(Router) };
  }

  it('montre le logo tant que la page demandée n’est pas arrivée', async () => {
    const { visible, attendre, livrer, router } = await monter();
    expect(visible()).toBe(false);

    const navigation = router.navigateByUrl('/impayes');
    await attendre();
    expect(visible()).toBe(true);

    livrer(PageLente);
    await navigation;
    await attendre();
    expect(visible()).toBe(false);
  });

  it('le retire aussi quand la page n’a pas pu être chargée', async () => {
    const { visible, attendre, refuser, router } = await monter();
    const navigation = router.navigateByUrl('/impayes').catch(() => undefined);
    await attendre();
    expect(visible()).toBe(true);

    refuser(new Error('réseau coupé'));
    await navigation;
    await attendre();
    expect(visible()).toBe(false);
  });
});
