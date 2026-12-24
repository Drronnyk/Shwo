import { Forfait, UsageForfait } from '../../core/modeles';
import { formaterFcfa } from './fcfa';

/** « 15 000 » puis « FCFA par mois », pour écrire le montant en grand et le reste à côté. */
export function prixForfait({ prixMensuelFcfa: prix }: Pick<Forfait, 'prixMensuelFcfa'>): { montant: string; suite: string } {
  if (prix === null) {
    return { montant: 'Prix sur demande', suite: '' };
  }
  return prix === 0 ? { montant: 'Gratuit', suite: '' } : { montant: formaterFcfa(prix), suite: 'FCFA par mois' };
}

/**
 * Ce que comprend un forfait, une ligne par critère : « 100 étudiants », « Emplacements illimités ».
 * La page publique et l'écran d'administration lisent la même liste : on règle ce que le visiteur verra.
 */
export function lignesForfait({ limites, support, prixImportFcfa }: Pick<Forfait, 'limites' | 'support' | 'prixImportFcfa'>): string[] {
  return [
    ligne(limites.etudiants, 'étudiant', 'étudiants', 'Étudiants illimités'),
    ligne(limites.comptes, 'compte utilisateur', 'comptes utilisateurs', 'Comptes utilisateurs illimités'),
    ligne(limites.emplacements, 'emplacement', 'emplacements', 'Emplacements illimités'),
    ligne(limites.emailsParMois, 'e-mail par mois', 'e-mails par mois', 'E-mails illimités'),
    ligne(limites.smsParMois, 'SMS par mois', 'SMS par mois', 'SMS illimités'),
    support,
    ligneImport(prixImportFcfa),
  ].filter((texte) => texte !== null);
}

function ligne(limite: number | null, singulier: string, pluriel: string, sansLimite: string): string | null {
  if (limite === null) {
    return sansLimite;
  }
  return limite === 0 ? null : `${formaterFcfa(limite)} ${limite > 1 ? pluriel : singulier}`;
}

function ligneImport(prix: number | null): string | null {
  if (prix === null) {
    return null;
  }
  return prix === 0 ? 'Import de vos données offert' : `Import de vos données au démarrage\u00a0: ${formaterFcfa(prix)} FCFA`;
}

const LIBELLES_USAGE: Record<UsageForfait['ressource'], string> = {
  Etudiants: 'Étudiants',
  Comptes: 'Comptes utilisateurs',
  Emplacements: 'Emplacements',
  EmailsParMois: 'E-mails ce mois-ci',
};

export function libelleUsage({ ressource }: Pick<UsageForfait, 'ressource'>): string {
  return LIBELLES_USAGE[ressource];
}

/** « 82 sur 100 », « 82, sans limite » ou « Non compris ». */
export function valeurUsage({ utilise, limite }: Pick<UsageForfait, 'utilise' | 'limite'>): string {
  if (limite === null) {
    return `${formaterFcfa(utilise)}, sans limite`;
  }
  return limite === 0 ? 'Non compris' : `${formaterFcfa(utilise)} sur ${formaterFcfa(limite)}`;
}
