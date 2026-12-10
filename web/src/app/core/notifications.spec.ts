import { TestBed } from '@angular/core/testing';
import { DUREE_NOTIFICATION_MS, Notifications } from './notifications';

describe('Notifications', () => {
  let notifications: Notifications;

  beforeEach(() => {
    vi.useFakeTimers();
    notifications = TestBed.inject(Notifications);
  });

  afterEach(() => vi.useRealTimers());

  const messages = () => notifications.liste().map((n) => n.message);

  it('affiche un message de succès par défaut, puis l’efface au bout de 30 secondes', () => {
    notifications.afficher('Apprenant enregistré.');
    expect(notifications.liste()[0]).toMatchObject({ message: 'Apprenant enregistré.', ton: 'succes' });

    vi.advanceTimersByTime(DUREE_NOTIFICATION_MS - 1);
    expect(messages()).toEqual(['Apprenant enregistré.']);

    vi.advanceTimersByTime(1);
    expect(messages()).toEqual([]);
    expect(DUREE_NOTIFICATION_MS).toBe(30_000);
  });

  it('empile les messages, le plus récent en haut, chacun avec son propre délai', () => {
    notifications.afficher('Premier.');
    vi.advanceTimersByTime(10_000);
    notifications.afficher('Second.', 'attention');

    expect(messages()).toEqual(['Second.', 'Premier.']);
    vi.advanceTimersByTime(20_000);
    expect(messages()).toEqual(['Second.']);
  });

  it('se ferme à la demande', () => {
    notifications.afficher('Fiche mise à jour.');
    notifications.fermer(notifications.liste()[0].id);
    expect(messages()).toEqual([]);
  });

  it('attend que la souris quitte le message pour reprendre le décompte', () => {
    notifications.afficher('Fiche mise à jour.');
    const id = notifications.liste()[0].id;
    vi.advanceTimersByTime(25_000);

    notifications.suspendre(id);
    vi.advanceTimersByTime(60_000);
    expect(messages()).toEqual(['Fiche mise à jour.']);

    notifications.reprendre(id);
    vi.advanceTimersByTime(4_999);
    expect(messages()).toEqual(['Fiche mise à jour.']);
    vi.advanceTimersByTime(1);
    expect(messages()).toEqual([]);
  });
});
