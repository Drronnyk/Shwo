import { AbstractControl, FormBuilder, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { DossierPersonnel, JourSemaine, ModeRemuneration, NiveauEtudes, TypeContrat } from '../../core/modeles';
import { INDICATIF_PAR_DEFAUT, decouperTelephone, numeroValide } from '../../shared/format/indicatifs';
import { creerGroupeEtatCivil, lireEtatCivil, remplirEtatCivil } from '../../shared/ui/champs-naissance';
import { creerGroupePiece, lirePiece, remplirPiece } from '../../shared/ui/champs-piece';
import { JOURS } from '../sites/horaires';

const ENTIER = Validators.pattern(/^\d+$/);

/** Les erreurs qui dépendent de plusieurs champs, chacune sous le nom du champ qui l'affiche. */
function coherence(groupe: AbstractControl): ValidationErrors | null {
  const v = groupe.getRawValue();
  const urgence = !!(v.urgenceNom.trim() || v.urgenceLien.trim() || v.urgenceTelephone.trim());
  const erreurs: ValidationErrors = {
    ...(v.contratType !== 'Cdi' && v.contratDebut && v.contratFin && v.contratFin < v.contratDebut && { contratFin: true }),
    ...(v.mobileMoney.trim() && !numeroValide(v.mobileMoneyIndicatif, v.mobileMoney) && { mobileMoney: true }),
    ...(urgence && !v.urgenceNom.trim() && { urgenceNom: true }),
    ...(urgence && !numeroValide(v.urgenceIndicatif, v.urgenceTelephone) && { urgenceTelephone: true }),
  };
  return Object.keys(erreurs).length > 0 ? erreurs : null;
}

export const creerGroupeDossier = (fb: FormBuilder) =>
  fb.nonNullable.group(
    {
      piece: creerGroupePiece(),
      etatCivil: creerGroupeEtatCivil({ dateObligatoire: false }),
      contratType: ['' as TypeContrat | '', [Validators.required]],
      contratDebut: [''],
      contratFin: [''],
      niveauEtudes: ['' as NiveauEtudes | ''],
      anneesExperience: [null as number | null, [Validators.min(0), Validators.max(60), ENTIER]],
      certifications: ['', [Validators.maxLength(300)]],
      jours: [[] as JourSemaine[]],
      mode: ['Mensuel' as ModeRemuneration],
      remuneration: [null as number | null, [Validators.min(0), Validators.max(999_999_999), ENTIER]],
      numeroCnps: ['', [Validators.maxLength(30)]],
      mobileMoneyIndicatif: [INDICATIF_PAR_DEFAUT],
      mobileMoney: [''],
      compteBancaire: ['', [Validators.maxLength(40)]],
      urgenceNom: ['', [Validators.maxLength(200)]],
      urgenceLien: ['', [Validators.maxLength(50)]],
      urgenceIndicatif: [INDICATIF_PAR_DEFAUT],
      urgenceTelephone: [''],
    },
    { validators: coherence },
  );

export type GroupeDossier = ReturnType<typeof creerGroupeDossier>;
export type ChampDossier = Exclude<keyof GroupeDossier['controls'], 'piece' | 'etatCivil'>;

export function remplirDossier(groupe: GroupeDossier, d: DossierPersonnel | null | undefined): void {
  const mobileMoney = decouperTelephone(d?.paie?.mobileMoney ?? '');
  const urgence = decouperTelephone(d?.urgence?.telephone ?? '');
  remplirPiece(groupe.controls.piece, d?.piece);
  remplirEtatCivil(groupe.controls.etatCivil, d?.etatCivil);
  groupe.patchValue({
    contratType: d?.contrat?.type ?? '',
    contratDebut: d?.contrat?.debut ?? '',
    contratFin: d?.contrat?.fin ?? '',
    niveauEtudes: d?.niveauEtudes ?? '',
    anneesExperience: d?.anneesExperience ?? null,
    certifications: d?.certifications ?? '',
    jours: d?.joursDisponibles ?? [],
    mode: d?.paie?.mode ?? 'Mensuel',
    remuneration: d?.paie?.remuneration ?? null,
    numeroCnps: d?.paie?.numeroCnps ?? '',
    mobileMoneyIndicatif: mobileMoney.indicatif,
    mobileMoney: mobileMoney.national,
    compteBancaire: d?.paie?.compteBancaire ?? '',
    urgenceNom: d?.urgence?.nom ?? '',
    urgenceLien: d?.urgence?.lien ?? '',
    urgenceIndicatif: urgence.indicatif,
    urgenceTelephone: urgence.national,
  });
}

const texte = (valeur: string): string | null => valeur.trim() || null;
const nombre = (valeur: number | string | null): number | null => (valeur === null || valeur === '' ? null : Number(valeur));
const numero = (indicatif: string, national: string): string | null => {
  const chiffres = national.replace(/\D/g, '');
  return chiffres ? `+${indicatif}${chiffres}` : null;
};

/** Le dossier à envoyer. À n'appeler que sur un groupe valide : la pièce et le type de contrat sont alors choisis. */
export function lireDossier(groupe: GroupeDossier, enseignant: boolean): DossierPersonnel {
  const v = groupe.getRawValue();
  const remuneration = nombre(v.remuneration);
  const paie = {
    mode: remuneration === null ? null : v.mode,
    remuneration,
    numeroCnps: texte(v.numeroCnps),
    mobileMoney: numero(v.mobileMoneyIndicatif, v.mobileMoney),
    compteBancaire: texte(v.compteBancaire),
  };
  const etatCivil = lireEtatCivil(groupe.controls.etatCivil);
  const telephone = numero(v.urgenceIndicatif, v.urgenceTelephone);
  return {
    piece: lirePiece(groupe.controls.piece),
    etatCivil: Object.values(etatCivil).some((c) => c !== null) ? etatCivil : null,
    contrat: {
      type: v.contratType as TypeContrat,
      debut: v.contratDebut || null,
      fin: v.contratType === 'Cdi' ? null : v.contratFin || null,
    },
    niveauEtudes: v.niveauEtudes || null,
    anneesExperience: nombre(v.anneesExperience),
    certifications: enseignant ? texte(v.certifications) : null,
    joursDisponibles: enseignant ? JOURS.map((j) => j.cle).filter((j) => v.jours.includes(j)) : [],
    paie: Object.values(paie).some((p) => p !== null) ? paie : null,
    urgence: telephone ? { nom: v.urgenceNom.trim(), lien: texte(v.urgenceLien), telephone } : null,
  };
}

/** Le message d'un champ du dossier, une fois touché ou après un essai d'enregistrement. */
export function erreurDossier(groupe: GroupeDossier, champ: ChampDossier, tentee: boolean): string | null {
  const controle = (groupe as FormGroup).controls[champ];
  if (!(tentee || controle.touched) || (controle.valid && !groupe.hasError(champ))) {
    return null;
  }
  const messages: Partial<Record<ChampDossier, string>> = {
    contratType: 'Choisissez le type de contrat.',
    contratFin: 'La fin du contrat doit suivre son début.',
    anneesExperience: 'Saisissez un nombre d’années entre 0 et 60.',
    remuneration: 'Saisissez un montant en FCFA, sans centimes.',
    mobileMoney: 'Ce numéro n’est pas valide.',
    urgenceNom: 'Saisissez le nom de la personne.',
    urgenceTelephone: 'Saisissez un numéro de téléphone valide.',
  };
  return messages[champ] ?? 'Ce texte est trop long.';
}
