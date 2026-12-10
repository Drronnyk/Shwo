import { TestBed } from '@angular/core/testing';
import { Notifications } from '../../core/notifications';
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
