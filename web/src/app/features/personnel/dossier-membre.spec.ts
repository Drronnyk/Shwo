import { FormBuilder } from '@angular/forms';
import { DossierPersonnel } from '../../core/modeles';
import { creerGroupeDossier, erreurDossier, lireDossier, remplirDossier } from './dossier-membre';

const COMPLET: DossierPersonnel = {
  piece: { type: 'Passeport', numero: 'AB123', expireLe: '2030-01-31' },
  etatCivil: { dateNaissance: null, lieuNaissance: null, sexe: 'Feminin', nationalite: 'CM', ville: 'Douala', quartier: null },
  niveauEtudes: 'Licence',
  contrat: { type: 'Vacataire', debut: '2027-01-04', fin: '2027-06-30' },
  anneesExperience: 5,
  certifications: 'DELF B2',
  joursDisponibles: ['Monday', 'Saturday'],
  paie: { mode: 'Horaire', remuneration: 3000, numeroCnps: 'C-1', mobileMoney: '+237677123456', compteBancaire: null },
  urgence: { nom: 'Paul Ngo', lien: 'frère', telephone: '+33612345678' },
};

describe('Dossier d’un membre du personnel', () => {
  const groupe = () => creerGroupeDossier(new FormBuilder());

  it('rend à l’identique un dossier relu', () => {
    const g = groupe();
    remplirDossier(g, COMPLET);
    expect(g.valid).toBe(true);
    expect(lireDossier(g, true)).toEqual(COMPLET);
  });

  it('n’exige que la pièce et le type de contrat, et n’envoie ni paie ni urgence vides', () => {
    const g = groupe();
    expect(g.valid).toBe(false);
    g.controls.contratType.setValue('Cdi');
    expect(g.valid).toBe(false);
    g.controls.piece.patchValue({ type: 'Cni', numero: '123456789' });
    expect(g.valid).toBe(true);
    expect(lireDossier(g, false)).toEqual({
      piece: { type: 'Cni', numero: '123456789', expireLe: null },
      contrat: { type: 'Cdi', debut: null, fin: null }, etatCivil: null, niveauEtudes: null,
      anneesExperience: null, certifications: null, joursDisponibles: [], paie: null, urgence: null,
    });
  });

  it('oublie la fin d’un contrat devenu CDI, et les certifications d’un membre qui n’enseigne pas', () => {
    const g = groupe();
    remplirDossier(g, COMPLET);
    g.controls.contratType.setValue('Cdi');
    const dossier = lireDossier(g, false);
    expect(dossier.contrat).toEqual({ type: 'Cdi', debut: '2027-01-04', fin: null });
    expect(dossier.certifications).toBeNull();
    expect(dossier.joursDisponibles).toEqual([]);
  });

  it('refuse une fin avant le début, et une personne à prévenir sans numéro', () => {
    const g = groupe();
    g.controls.piece.patchValue({ type: 'Cni', numero: '123456789' });
    g.patchValue({ contratType: 'Cdd', contratDebut: '2027-05-01', contratFin: '2027-04-30', urgenceNom: 'Paul' });
    expect(erreurDossier(g, 'contratFin', true)).toBe('La fin du contrat doit suivre son début.');
    expect(erreurDossier(g, 'urgenceTelephone', true)).toBe('Saisissez un numéro de téléphone valide.');
    expect(erreurDossier(g, 'urgenceTelephone', false)).toBeNull();
    g.patchValue({ contratFin: '2027-05-01', urgenceTelephone: '699001122' });
    expect(g.valid).toBe(true);
  });
});
