import { HttpErrorResponse } from '@angular/common/http';

/**
 * Le format standard des erreurs de l'API (RFC 9457, ProblemDetails).
 * `errors` est rempli par les erreurs de validation : nom du champ → messages.
 */
export interface Probleme {
  title: string;
  status: number;
  detail?: string;
  errors?: Record<string, string[]>;
}

/**
 * Transforme n'importe quelle erreur d'appel en Probleme. Les écrans n'ont ainsi qu'une seule forme
 * d'erreur à afficher, qu'elle vienne du back, du réseau ou d'un bug.
 */
export function lireProbleme(erreur: unknown): Probleme {
  if (!(erreur instanceof HttpErrorResponse)) {
    return { title: 'Une erreur inattendue s’est produite.', status: -1 };
  }
  if (erreur.status === 0) {
    return { title: 'La connexion au serveur a échoué. Vérifiez votre accès à Internet, puis réessayez.', status: 0 };
  }
  const corps: unknown = erreur.error;
  if (estProbleme(corps)) {
    const { title, status, detail, errors } = corps;
    return { title, status, ...(detail ? { detail } : {}), ...(errors ? { errors } : {}) };
  }
  return { title: 'Le serveur n’a pas pu répondre. Réessayez dans un instant.', status: erreur.status };
}

/** Un centre proposé à qui a un compte dans plusieurs. */
export interface CentreAuChoix {
  id: string;
  nom: string;
}

/** Les centres entre lesquels choisir, quand c'est ce que répond l'API à la connexion. Sinon null. */
export function lireCentresAuChoix(erreur: unknown): CentreAuChoix[] | null {
  if (!(erreur instanceof HttpErrorResponse) || erreur.status !== 409) {
    return null;
  }
  const corps = erreur.error as { title?: string; centres?: CentreAuChoix[] } | null;
  return corps?.title === 'choix-du-centre' ? (corps.centres ?? null) : null;
}

export function estProbleme(corps: unknown): corps is Probleme {
  return typeof corps === 'object' && corps !== null && typeof (corps as Probleme).title === 'string';
}
