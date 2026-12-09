/**
 * Les formes JSON renvoyées par l'API Shwo, alignées sur les DTO C# (voir la documentation Scalar sur /scalar).
 * Les énumérations arrivent sous forme de texte (JsonStringEnumConverter côté back).
 * Les dates sans heure (DateOnly) arrivent au format « 2027-01-10 ».
 */

export type { Probleme } from './api/problemes';

export type Role = 'Directeur' | 'Secretaire' | 'Enseignant';
export type Niveau = 'A1' | 'A2' | 'B1' | 'B2' | 'C1' | 'C2';
export type LangueInterface = 'Francais' | 'Anglais';
export type StatutInscription = 'Active' | 'Suspendue' | 'Terminee';
export type ModePaiement = 'Especes' | 'OrangeMoney' | 'MtnMobileMoney';
export type TypeEcheance = 'FraisInscription' | 'Mensualite';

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

export interface Site {
  id: string;
  nom: string;
  ville: string;
}

export interface Langue {
  id: string;
  nom: string;
  code: string;
}

export interface Tarif {
  id: string;
  langueId: string;
  niveau: Niveau;
  mensualite: number;
  fraisInscription: number;
}

export interface Apprenant {
  id: string;
  nom: string;
  prenom: string;
  /** Au format international : +237677123456. */
  telephone: string;
  email: string | null;
  langueInterface: LangueInterface;
  siteId: string;
}

export type ChampRecherche = 'Tout' | 'Nom' | 'Telephone' | 'Email';
export type SituationApprenant = 'Inscrit' | 'EnRetard' | 'SansInscription';

/** Ce que l'on demande à GET /api/apprenants/liste. */
export interface FiltresApprenants {
  siteId: string;
  q?: string;
  champ?: ChampRecherche;
  situation?: SituationApprenant;
  langueId?: string;
  page: number;
  taille: number;
}

export interface FormationEnCours {
  inscriptionId: string;
  langueId: string;
  niveau: Niveau;
}

export interface LigneApprenant {
  id: string;
  nom: string;
  prenom: string;
  telephone: string;
  email: string | null;
  siteId: string;
  formations: FormationEnCours[];
  situation: SituationApprenant;
  /** Tout ce qui reste dû, toutes inscriptions confondues. */
  resteAPayer: number;
}

/** Les chiffres du site entier, quels que soient la recherche et les filtres. */
export interface IndicateursApprenants {
  total: number;
  inscrits: number;
  enRetard: number;
  sansInscription: number;
}

export interface PageApprenants {
  apprenants: LigneApprenant[];
  page: number;
  taille: number;
  totalFiltre: number;
  nombreDePages: number;
  indicateurs: IndicateursApprenants;
}

/** Ce que l'on envoie à PUT /api/apprenants/{id} : la fiche corrigée, sans le site. */
export interface ModificationApprenant {
  nom: string;
  prenom: string;
  telephone: string;
  email: string | null;
  langueInterface: LangueInterface;
}

export interface NouvelApprenant {
  nom: string;
  prenom: string;
  telephone: string;
  email: string | null;
  langueInterface: LangueInterface;
  siteId: string;
}

export interface ApprenantEnregistre {
  apprenantId: string;
  /** Un autre apprenant a déjà ce numéro (frère, parent…) : simple avertissement. */
  telephoneDejaConnu: boolean;
}

export interface InscriptionResume {
  id: string;
  langueId: string;
  niveau: Niveau;
  statut: StatutInscription;
  dateDebut: string;
  dateFin: string | null;
  resteAPayer: number;
  echeancesEnRetard: number;
  prochaineDateEcheance: string | null;
}

export interface Echeance {
  type: TypeEcheance;
  numero: number;
  dateEcheance: string;
  montantDu: number;
  montantPaye: number;
  resteAPayer: number;
  estSoldee: boolean;
  enRetard: boolean;
}

export interface Paiement {
  id: string;
  numeroRecu: string;
  montant: number;
  mode: ModePaiement;
  reference: string | null;
  datePaiement: string;
  estAnnule: boolean;
  motifAnnulation: string | null;
}

export interface Inscription {
  id: string;
  apprenantId: string;
  siteId: string;
  langueId: string;
  niveau: Niveau;
  statut: StatutInscription;
  dateDebut: string;
  dateFin: string | null;
  mensualite: number;
  prochaineDateEcheance: string | null;
  totalDu: number;
  totalPaye: number;
  resteAPayer: number;
  avance: number;
  echeances: Echeance[];
  paiements: Paiement[];
}

export interface NouveauPaiement {
  montant: number;
  mode: ModePaiement;
  reference: string | null;
}

export interface PaiementEnregistre {
  paiementId: string;
  numeroRecu: string;
  resteAPayer: number;
  avance: number;
}

export interface Recu {
  numero: string;
  datePaiement: string;
  apprenant: string;
  telephone: string;
  site: string;
  langue: string;
  niveau: Niveau;
  montant: number;
  mode: ModePaiement;
  reference: string | null;
  estAnnule: boolean;
  motifAnnulation: string | null;
  resteAPayer: number;
  avance: number;
}

/** Un dossier en retard de paiement : une échéance au moins n'est pas soldée plus de 7 jours après sa date. */
export interface Impaye {
  inscriptionId: string;
  apprenantId: string;
  nom: string;
  prenom: string;
  telephone: string;
  siteId: string;
  langueId: string;
  niveau: Niveau;
  statut: StatutInscription;
  echeancesEnRetard: number;
  /** Ce qui reste à payer sur les échéances en retard seulement. */
  montantEnRetard: number;
  plusAncienneEcheance: string;
  joursDeRetard: number;
  /** Tout ce qui reste dû sur le dossier, retards compris. */
  resteAPayer: number;
}

export interface ListeImpayes {
  /** Le jour du calcul, selon l'horloge du serveur. */
  date: string;
  montantTotal: number;
  dossiers: Impaye[];
}
