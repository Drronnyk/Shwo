import { TestBed } from '@angular/core/testing';
import { DUREE_NOTIFICATION_MS, Notifications } from '../../core/notifications';
import { PileNotifications } from './pile-notifications';

describe('Pile des notifications', () => {
  function monter() {
    const fixture = TestBed.createComponent(PileNotifications);
    const notifications = TestBed.inject(Notifications);
    fixture.detectChanges();
    const element: HTMLElement = fixture.nativeElement;
    return { fixture, notifications, element };
  }

  it('annonce les succès poliment et les erreurs tout de suite', () => {
    const { fixture, notifications, element } = monter();
    notifications.afficher('Apprenant enregistré.');
    notifications.afficher('Le serveur ne répond pas.', 'erreur');
    fixture.detectChanges();

    const cartes = Array.from(element.querySelectorAll('.notification'));
    expect(cartes.map((c) => c.getAttribute('role'))).toEqual(['alert', 'status']);
    expect(cartes[1].textContent).toContain('Apprenant enregistré.');
    expect(cartes[1].classList).toContain('notification--succes');
  });

  it('vide sa barre de durée en même temps que le décompte du service', () => {
    const { fixture, notifications, element } = monter();
    notifications.afficher('Fiche mise à jour.');
    fixture.detectChanges();

    const barre = element.querySelector<HTMLElement>('.notification__duree')!;
    expect(barre.style.animationDuration).toBe(`${DUREE_NOTIFICATION_MS}ms`);
  });

  it('se ferme avec sa croix', () => {
    const { fixture, notifications, element } = monter();
    notifications.afficher('Fiche mise à jour.');
    fixture.detectChanges();

    element.querySelector<HTMLButtonElement>('.notification__fermer')!.click();
    fixture.detectChanges();

    expect(element.querySelectorAll('.notification')).toHaveLength(0);
  });

  it('suspend le décompte au survol', () => {
    const { fixture, notifications, element } = monter();
    const suspendre = vi.spyOn(notifications, 'suspendre');
    const reprendre = vi.spyOn(notifications, 'reprendre');
    notifications.afficher('Fiche mise à jour.');
    fixture.detectChanges();

    const carte = element.querySelector('.notification')!;
    carte.dispatchEvent(new Event('mouseenter'));
    carte.dispatchEvent(new Event('mouseleave'));

    expect(suspendre).toHaveBeenCalledOnce();
    expect(reprendre).toHaveBeenCalled();
  });
});
