import { Injectable, signal } from '@angular/core';

/** Un nombre, ou null : sans limite. */
export type Limite = number | null;

/** Un abonnement à Shwo, tel que la page le présente. Les critères sont ceux que l'administration réglera. */
export interface Forfait {
  code: string;
  nom: string;
  pourQui: string;
  /** Null : le prix n'est pas encore fixé, la page affiche « Prix sur demande ». */
  prixMensuelFcfa: number | null;
  misEnAvant?: true;
  etudiants: Limite;
  comptes: Limite;
  emplacements: Limite;
  emailsParMois: Limite;
  smsParMois: Limite;
  support: string;
}

/** Les limites sont des exemples, à confirmer avant l'ouverture aux clients. */
const FORFAITS_PROVISOIRES: Forfait[] = [
  {
    code: 'essentiel', nom: 'Essentiel', pourQui: 'Pour un centre qui démarre', prixMensuelFcfa: null,
    etudiants: 100, comptes: 5, emplacements: 1, emailsParMois: 500, smsParMois: 100, support: 'Support par e-mail',
  },
  {
    code: 'croissance', nom: 'Croissance', pourQui: 'Pour un centre qui se développe', prixMensuelFcfa: null, misEnAvant: true,
    etudiants: 500, comptes: 20, emplacements: 3, emailsParMois: 3000, smsParMois: 500, support: 'Support prioritaire',
  },
  {
    code: 'reseau', nom: 'Réseau', pourQui: 'Pour les centres à plusieurs sites', prixMensuelFcfa: null,
    etudiants: null, comptes: null, emplacements: null, emailsParMois: 10000, smsParMois: 2000, support: 'Un interlocuteur dédié',
  },
];

/**
 * Les forfaits affichés sur la page d'accueil. La page ne lit que ce service : quand l'administration de la plateforme
 * saura les régler, il suffira de remplir `liste` avec la réponse de l'API, sans toucher à la page.
 */
@Injectable({ providedIn: 'root' })
export class Forfaits {
  readonly liste = signal<Forfait[]>(FORFAITS_PROVISOIRES).asReadonly();
}

/** Les lignes d'un forfait : « 100 étudiants », « 1 emplacement », « Comptes utilisateurs illimités ». */
export function lignesForfait(forfait: Forfait): string[] {
  return [
    ligne(forfait.etudiants, 'étudiant', 'étudiants', 'Étudiants illimités'),
    ligne(forfait.comptes, 'compte utilisateur', 'comptes utilisateurs', 'Comptes utilisateurs illimités'),
    ligne(forfait.emplacements, 'emplacement', 'emplacements', 'Emplacements illimités'),
    ligne(forfait.emailsParMois, 'e-mail par mois', 'e-mails par mois', 'E-mails illimités'),
    ligne(forfait.smsParMois, 'SMS par mois', 'SMS par mois', 'SMS illimités'),
    forfait.support,
  ];
}

function ligne(limite: Limite, singulier: string, pluriel: string, sansLimite: string): string {
  return limite === null ? sansLimite : `${limite.toLocaleString('fr-FR')} ${limite > 1 ? pluriel : singulier}`;
}
