/** Les formes JSON renvoyées par l'API Shwo (voir la documentation Scalar sur /scalar). */

export type Role = 'Directeur' | 'Secretaire' | 'Enseignant';

export interface Jeton {
  valeur: string;
  expiration: string;
}

export interface UtilisateurConnecte {
  id: string;
  email: string;
  role: Role;
  /** Null pour le directeur, qui voit tous les sites. */
  siteId: string | null;
}

/** Le format standard des erreurs de l'API (RFC 9457). */
export interface Probleme {
  title: string;
  status: number;
  detail?: string;
}
