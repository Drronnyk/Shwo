import type { EtatCivil, NiveauEtudes, PieceIdentite, Sexe, TypePiece } from '../../core/modeles';
import { aujourdhuiIso } from './dates';
import { PAYS } from './indicatifs';

/** Les mots de l'état civil, communs aux fiches de personnes : pièce, sexe, nationalité, études. */

export interface Choix<T extends string> {
  valeur: T;
  libelle: string;
}

export const TYPES_PIECE: readonly Choix<TypePiece>[] = [
  { valeur: 'Cni', libelle: 'CNI' },
  { valeur: 'Passeport', libelle: 'Passeport' },
  { valeur: 'Recepisse', libelle: 'Récépissé de CNI' },
  { valeur: 'ActeNaissance', libelle: 'Acte de naissance' },
];

export const SEXES: readonly Choix<Sexe>[] = [
  { valeur: 'Feminin', libelle: 'Féminin' },
  { valeur: 'Masculin', libelle: 'Masculin' },
];

export const NIVEAUX_ETUDES: readonly Choix<NiveauEtudes>[] = [
  { valeur: 'Aucun', libelle: 'Aucun diplôme' },
  { valeur: 'Cep', libelle: 'CEP / FSLC' },
  { valeur: 'Bepc', libelle: 'BEPC / CAP / GCE O Level' },
  { valeur: 'Probatoire', libelle: 'Probatoire' },
  { valeur: 'Baccalaureat', libelle: 'Baccalauréat / GCE A Level' },
  { valeur: 'BacPlus2', libelle: 'BTS / DUT / HND' },
  { valeur: 'Licence', libelle: 'Licence' },
  { valeur: 'Master', libelle: 'Master' },
  { valeur: 'Doctorat', libelle: 'Doctorat' },
];

/** Le libellé d'une valeur de l'API ; vide si elle n'est pas renseignée. */
export function libelleDe<T extends string>(choix: readonly Choix<T>[], valeur: T | null | undefined): string {
  return choix.find((c) => c.valeur === valeur)?.libelle ?? '';
}

/** « CM » → « Cameroun ». */
export const nomDuPays = (iso: string | null | undefined): string => PAYS.find((p) => p.iso === iso)?.nom ?? '';

/** « Makepe, Douala » : le quartier puis la ville, sans ce qui manque. */
export const adresseDe = (e: Pick<EtatCivil, 'ville' | 'quartier'>): string => [e.quartier, e.ville].filter(Boolean).join(', ');

/** L'âge en années révolues. Les deux dates sont au format « 2027-01-10 », qui se compare comme du texte. */
export function ageAu(dateNaissance: string, aujourdHui = aujourdhuiIso()): number {
  const annees = Number(aujourdHui.slice(0, 4)) - Number(dateNaissance.slice(0, 4));
  // Né un 29 février : l'anniversaire tombe le 28 les autres années, comme sur le serveur.
  const bissextile = new Date(Number(aujourdHui.slice(0, 4)), 1, 29).getMonth() === 1;
  const jour = dateNaissance.slice(5);
  const anniversaire = jour === '02-29' && !bissextile ? '02-28' : jour;
  return aujourdHui.slice(5) < anniversaire ? annees - 1 : annees;
}

export const estMineur = (dateNaissance: string, aujourdHui = aujourdhuiIso()): boolean => ageAu(dateNaissance, aujourdHui) < 18;

export const pieceExpiree = (piece: Pick<PieceIdentite, 'expireLe'>, aujourdHui = aujourdhuiIso()): boolean =>
  !!piece.expireLe && piece.expireLe < aujourdHui;
