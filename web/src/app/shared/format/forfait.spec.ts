import { lignesForfait, prixForfait } from './forfait';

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

  it('annonce les SMS « bientôt » et l’import payé une seule fois', () => {
    const avec = (prixImportFcfa: number) =>
      lire(lignesForfait({ limites: { ...LIMITES, smsParMois: 50 }, support: 'S', prixImportFcfa }));

    expect(avec(25000)).toContain('50 SMS par mois (bientôt)');
    expect(avec(25000)).toContain('Import de vos données : 25 000 FCFA, une seule fois');
    expect(avec(0)).toContain('Import de vos données offert');
  });
});
