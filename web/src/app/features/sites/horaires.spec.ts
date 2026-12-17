import { JOURS, enHeure, resumeHoraires } from './horaires';

const h = (jour: string, ouverture: string, fermeture: string) => ({ jour, ouverture, fermeture }) as never;

describe('Horaires d’un site', () => {
  it('liste les jours du lundi au dimanche, en français', () => {
    expect(JOURS.map((j) => j.court)).toEqual(['lun.', 'mar.', 'mer.', 'jeu.', 'ven.', 'sam.', 'dim.']);
    expect(JOURS[0]).toEqual({ cle: 'Monday', nom: 'lundi', court: 'lun.' });
  });

  it('écrit une heure comme on la dit : 8 h, 18 h 30', () => {
    expect(enHeure('08:00:00')).toBe('8 h');
    expect(enHeure('18:30:00')).toBe('18 h 30');
  });

  it('regroupe les jours consécutifs qui ont les mêmes heures', () => {
    expect(resumeHoraires([
      h('Monday', '08:00:00', '18:00:00'), h('Tuesday', '08:00:00', '18:00:00'), h('Wednesday', '08:00:00', '18:00:00'),
      h('Thursday', '08:00:00', '18:00:00'), h('Friday', '08:00:00', '18:00:00'), h('Saturday', '08:00:00', '13:00:00'),
    ])).toBe('lun.–ven. 8 h – 18 h · sam. 8 h – 13 h');
  });

  it('garde séparés des jours qui ne se suivent pas, même avec les mêmes heures', () => {
    expect(resumeHoraires([h('Wednesday', '14:00:00', '18:00:00'), h('Monday', '14:00:00', '18:00:00')]))
      .toBe('lun. 14 h – 18 h · mer. 14 h – 18 h');
  });

  it('dit quand aucun horaire n’est donné', () => {
    expect(resumeHoraires([])).toBe('Horaires non renseignés');
    expect(resumeHoraires(undefined)).toBe('Horaires non renseignés');
  });
});
