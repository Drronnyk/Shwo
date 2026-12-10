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

  it('affiche un message de succès par défaut, puis l’efface au bout de 5 secondes', () => {
    notifications.afficher('Apprenant enregistré.');
    expect(notifications.liste()[0]).toMatchObject({ message: 'Apprenant enregistré.', ton: 'succes' });

    vi.advanceTimersByTime(DUREE_NOTIFICATION_MS - 1);
    expect(messages()).toEqual(['Apprenant enregistré.']);

    vi.advanceTimersByTime(1);
    expect(messages()).toEqual([]);
    expect(DUREE_NOTIFICATION_MS).toBe(5_000);
  });

  it('empile les messages, le plus récent en haut, chacun avec son propre délai', () => {
    // Les délais sont relatifs à la durée : les tests suivent si on la change.
    const tiers = Math.floor(DUREE_NOTIFICATION_MS / 3);
    notifications.afficher('Premier.');
    vi.advanceTimersByTime(tiers);
    notifications.afficher('Second.', 'attention');

    expect(messages()).toEqual(['Second.', 'Premier.']);
    vi.advanceTimersByTime(DUREE_NOTIFICATION_MS - tiers);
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
    const ecoule = DUREE_NOTIFICATION_MS * 0.8;
    vi.advanceTimersByTime(ecoule);

    notifications.suspendre(id);
    vi.advanceTimersByTime(60_000);
    expect(messages()).toEqual(['Fiche mise à jour.']);

    // Il ne restait que 20 % du temps : le décompte reprend là où il s'était arrêté.
    notifications.reprendre(id);
    vi.advanceTimersByTime(DUREE_NOTIFICATION_MS - ecoule - 1);
    expect(messages()).toEqual(['Fiche mise à jour.']);
    vi.advanceTimersByTime(1);
    expect(messages()).toEqual([]);
  });
});
