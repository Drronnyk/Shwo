import { valeurUsage, lignesForfait, prixForfait } from './forfait';

const LIMITES = { etudiants: 100, comptes: 1, emplacements: null, emailsParMois: 2000, smsParMois: 0 };
const lire = (textes: string[]) => textes.map((t) => t.replace(/\s/g, ' '));

describe('Forfaits en toutes lettres', () => {
  it('écrit le prix, « Gratuit » ou « Prix sur demande »', () => {
    expect(prixForfait({ prixMensuelFcfa: null }).montant).toBe('Prix sur demande');
    expect(prixForfait({ prixMensuelFcfa: 0 }).montant).toBe('Gratuit');
    expect(prixForfait({ prixMensuelFcfa: 15000 }).suite).toBe('FCFA par mois');
  });

  it('accorde les nombres, dit ce qui est illimité et tait ce qui n’est pas compris', () => {
    expect(lire(lignesForfait({ limites: LIMITES, support: 'Support par e-mail', prixImportFcfa: null }))).toEqual([
      '100 étudiants', '1 compte utilisateur', 'Emplacements illimités', '2 000 e-mails par mois', 'Support par e-mail',
    ]);
  });

  it('compte les SMS et donne le prix de l’import', () => {
    const avec = (prixImportFcfa: number) =>
      lire(lignesForfait({ limites: { ...LIMITES, smsParMois: 50 }, support: 'S', prixImportFcfa }));

    expect(avec(25000)).toContain('50 SMS par mois');
    expect(avec(25000)).toContain('Import de vos données au démarrage : 25 000 FCFA');
    expect(avec(0)).toContain('Import de vos données offert');
  });
});

describe('valeurUsage', () => {
  it('dit ce qui est utilisé, sans limite ou non compris', () => {
    expect(valeurUsage({ utilise: 82, limite: 100 })).toBe('82 sur 100');
    expect(valeurUsage({ utilise: 82, limite: null })).toBe('82, sans limite');
    expect(valeurUsage({ utilise: 0, limite: 0 })).toBe('Non compris');
  });
});
