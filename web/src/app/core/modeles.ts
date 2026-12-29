/**
 * Les formes JSON renvoyées par l'API Shwo, alignées sur les DTO C# (voir la documentation Scalar sur /scalar).
 * Les énumérations arrivent sous forme de texte (JsonStringEnumConverter côté back).
 * Les dates sans heure (DateOnly) arrivent au format « 2027-01-10 ».
 */

export type { Probleme } from './api/problemes';

export type Role = 'Directeur' | 'Secretaire' | 'Enseignant';
export type Niveau = 'A1' | 'A2' | 'B1' | 'B2' | 'C1' | 'C2';
export type LangueInterface = 'Francais' | 'Anglais';
export type StatutInscription = 'Active' | 'Suspendue' | 'Terminee' | 'Annulee';
export type ModePaiement = 'Especes' | 'OrangeMoney' | 'MtnMobileMoney' | 'VirementBancaire';
/** « Mensualite » : l'ancien modèle, gardé pour les inscriptions faites avant le prix par niveau. */
export type TypeEcheance = 'FraisInscription' | 'PrixNiveau' | 'Mensualite';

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
  /** Le centre de langues du compte. */
  centreId?: string | null;
  /** Vrai pour qui administre la plateforme : il voit l'onglet Centres en plus de son rôle. */
  estAdministrateurPlateforme?: boolean;
  /** Prénom et nom. Null quand Shwo ne les connaît pas. */
  nom?: string | null;
  /** Le prénom seul, pour saluer la personne. */
  prenom?: string | null;
}

/** Ce que porte un lien d'invitation encore valable. Le prénom et le nom viennent de la fiche, quand la personne en a une. */
export interface Invitation {
  email: string;
  /** Vrai pour le premier directeur d'un centre qui vient d'ouvrir. */
  premierDirecteur: boolean;
  prenom: string | null;
  nom: string | null;
}

/** Le centre de la personne connectée, tel que l'onglet Paramètres le règle et que les reçus l'impriment. */
export interface ParametresCentre {
  id: string;
  nom: string;
  adresse: string | null;
  telephone: string | null;
  email: string | null;
  mentionsRecu: string | null;
  /** Faux : les reçus portent le logo de Shwo. */
  aLogo: boolean;
  /** Le moment du dernier import du logo (ISO 8601) : change à chaque import. */
  logoModifieLe: string | null;
  /** Les moyens de paiement proposés au guichet, au moins un. */
  modesPaiement: ModePaiement[];
  numeroAgrement: string | null;
  numeroContribuable: string | null;
  styleRecu: StyleRecu;
  /** Le texte des relances : celui du centre, ou celui de Shwo tant qu'il n'en a pas. */
  messageRelance: string;
}

/** La mise en page des reçus : le contenu est le même dans les trois. */
export type StyleRecu = 'FactureA5' | 'FactureA4' | 'Classique' | 'Moderne' | 'Compact';

export type MentionsLegales = Pick<ParametresCentre, 'numeroAgrement' | 'numeroContribuable'>;

export interface ModificationCentre {
  nom: string;
  adresse: string | null;
  telephone: string | null;
  email: string | null;
  mentionsRecu: string | null;
}

/** Un centre vu par l'administrateur de la plateforme : sa taille et son état, rien de ses données. */
export interface CentrePlateforme {
  id: string;
  nom: string;
  actif: boolean;
  creeLe: string;
  nombreSites: number;
  nombreApprenants: number;
  /** Null : un centre ouvert avant les abonnements. Rien ne lui est fermé. */
  abonnement: AbonnementCentre | null;
  /** Null dès que le directeur a activé son compte. */
  invitationDirecteur?: { email: string; envoyeeLe: string | null; expireLe: string | null } | null;
}

/** Après un renvoi : le centre à jour, et si l'e-mail est bien parti. */
export interface InvitationRenvoyee {
  centre: CentrePlateforme;
  emailEnvoye: boolean;
}

export type EtatAbonnement = 'AVenir' | 'EnCours' | 'BientotFini' | 'Termine';

/** Ce que l'administrateur choisit pour un centre. Dates au format « 2027-01-31 ». */
export interface SaisieAbonnement {
  forfaitId: string;
  debut: string;
  /** L'échéance : l'accès se ferme ce jour-là. */
  fin: string;
}

/** Le forfait d'un centre et où il en est aujourd'hui. */
export interface AbonnementCentre extends SaisieAbonnement {
  /** Le nom du forfait. */
  forfait: string;
  etat: EtatAbonnement;
  /** Zéro le jour de l'échéance, négatif ensuite. */
  joursRestants: number;
}

/** Où en est le centre pour une limite de son forfait. */
export interface UsageForfait {
  ressource: 'Etudiants' | 'Comptes' | 'Emplacements' | 'EmailsParMois';
  utilise: number;
  /** Null : sans limite. Zéro : non compris. */
  limite: number | null;
  /** Vrai à partir de 80 % des étudiants ou des e-mails du mois. */
  alerte: boolean;
}

export type StatutFacture = 'APayer' | 'Reglee' | 'Annulee';

/** Un mois d'abonnement facturé à un centre, pour tous ses sites. Dates au format « 2027-01-31 ». */
export interface Facture {
  id: string;
  /** « FAC-000012 » */
  numero: string;
  centreId: string;
  centre: string;
  forfait: string;
  montantFcfa: number;
  emiseLe: string;
  echeance: string;
  statut: StatutFacture;
  regleeLe: string | null;
  mode: ModePaiement | null;
  reference: string | null;
}

export interface ReglementFacture {
  mode: ModePaiement;
  reference: string | null;
}

/** Ce qui s'imprime en tête des factures d'abonnement. Un champ null ne s'imprime pas. */
export interface EmetteurFactures {
  nom: string;
  adresse: string | null;
  telephone: string | null;
  email: string | null;
  numeroContribuable: string | null;
  /** En pour cent, comprise dans les prix. */
  tauxTva: number | null;
  consignesPaiement: string | null;
}

/** Ce que comprend un forfait. Null : sans limite. Zéro e-mail ou zéro SMS : non compris. */
export interface LimitesForfait {
  etudiants: number | null;
  comptes: number | null;
  emplacements: number | null;
  emailsParMois: number | null;
  smsParMois: number | null;
}

/** Un abonnement à Shwo : réglé par l'administrateur de la plateforme, affiché sur la page d'accueil publique. */
export interface Forfait {
  id: string;
  nom: string;
  pourQui: string;
  /** Null : « Prix sur demande ». */
  prixMensuelFcfa: number | null;
  /** L'import des données, payé une seule fois. Null : sur demande ; zéro : offert. */
  prixImportFcfa: number | null;
  limites: LimitesForfait;
  support: string;
  misEnAvant: boolean;
  /** Faux : seul l'administrateur le voit. */
  publie: boolean;
}

export type SaisieForfait = Omit<Forfait, 'id'>;

export interface NouveauCentre {
  nomCentre: string;
  emailDirecteur: string;
  abonnement: SaisieAbonnement;
}

/** Un jour de la semaine, tel que l'API le nomme. */
export type JourSemaine = 'Monday' | 'Tuesday' | 'Wednesday' | 'Thursday' | 'Friday' | 'Saturday' | 'Sunday';

/** Un jour d'ouverture d'un site : heures au format « 08:00:00 ». */
export interface HoraireSite {
  jour: JourSemaine;
  ouverture: string;
  fermeture: string;
}

/** Un point sur la carte, en degrés décimaux : ceux du GPS et de Google Maps. */
export interface PositionSite {
  latitude: number;
  longitude: number;
}

export interface Site {
  id: string;
  nom: string;
  ville: string;
  /** Code ISO à deux lettres (« CM »). */
  pays?: string;
  adresse?: string | null;
  /** Au format international (« +237233420000 »). */
  telephone?: string | null;
  responsableId?: string | null;
  /** Faux quand le site est fermé : plus de nouvelles inscriptions ni de nouveaux comptes. */
  actif?: boolean;
  /** Du lundi au dimanche ; un jour absent est fermé. */
  horaires?: HoraireSite[];
  /** Le point exact sur la carte ; absent tant que personne ne l'a placé. */
  position?: PositionSite | null;
}

/** Où est un site ; sans position, il n'est pas sur la carte. */
export interface LocalisationSaisie {
  pays: string;
  ville: string;
  position: PositionSite | null;
}

/** Ce qu'on envoie pour créer ou modifier un site (ce qui manque est effacé à la modification). */
export interface SaisieSite {
  nom: string;
  ville: string;
  /** À la création seulement ; ensuite, le pays se change avec la localisation. */
  pays?: string;
  adresse: string | null;
  telephone: string | null;
  responsableId?: string | null;
  horaires: HoraireSite[];
}

/** Un site d'un coup d'œil : effectifs du jour et personnel. */
export interface ApercuSite {
  siteId: string;
  apprenantsActifs: number;
  inscriptionsEnCours: number;
  secretaires: number;
  enseignants: number;
  /** « Prénom Nom », si un responsable actif est désigné. */
  responsable: string | null;
}

export interface NiveauLangue {
  niveau: Niveau;
  dureeSemaines: number;
  /** Ce qu'on y apprend, dans les mots du centre. */
  description?: string | null;
  /** Les documents donnés à chaque inscrit, compris dans les frais. */
  livresCompris?: string[];
}

/** Une langue du centre : créée une fois sur un site, puis ouverte sur les autres. */
export interface Langue {
  id: string;
  nom: string;
  code: string;
  /** Le code pays du drapeau (« gb ») : le fichier drapeaux/gb.svg. */
  drapeau: string;
  /** « #rrggbb ». */
  couleur: string;
  description: string | null;
  /** Payés une seule fois, au début de chaque inscription. */
  fraisInscription: number;
  /** Dans l'ordre du CECRL. */
  niveaux: NiveauLangue[];
  sitesActifs: string[];
}

/** Le prix du niveau entier d'une langue, dans un site (ex. 120 000 FCFA l'allemand B1). */
export interface Tarif {
  id: string;
  langueId: string;
  siteId: string;
  niveau: Niveau;
  prix: number;
}

/** Ce que l'on envoie pour créer ou corriger une langue. */
export interface SaisieLangue {
  nom: string;
  code?: string;
  drapeau: string | null;
  couleur: string | null;
  description: string | null;
  fraisInscription: number;
  niveaux?: NiveauLangue[];
  /** À la création : les sites où la langue est ouverte d'emblée (celui où l'on travaille). */
  sites?: string[];
}

/** Une case de la grille niveau × site. Null : la case est vidée. */
export interface CaseGrille {
  siteId: string;
  niveau: Niveau;
  prix: number | null;
}

/** Où en est une langue sur un site : prête quand elle y est ouverte et qu'au moins un niveau y a un prix. */
export interface PreparationSite {
  siteId: string;
  ouverte: boolean;
  sansNiveau: boolean;
  /** Ceux qui ont un prix sur ce site. */
  niveauxProposes: Niveau[];
  prete: boolean;
}

export interface ApercuLangue {
  langueId: string;
  /** Les inscriptions en cours (actives ou suspendues). */
  inscrits: number;
  /** Tout ce qui a été payé, paiements annulés exclus. */
  encaisse: number;
  sites: PreparationSite[];
}

export interface Chiffres {
  inscrits: number;
  encaisse: number;
}

export interface StatistiquesLangue {
  langueId: string;
  total: Chiffres;
  parNiveau: (Chiffres & { niveau: Niveau })[];
  parSite: (Chiffres & { siteId: string })[];
}

export interface EnseignantLangue {
  membreId: string;
  nom: string;
  prenom: string;
  siteId: string | null;
  actif: boolean;
  /** Vide : tous les niveaux de la langue. */
  niveaux: Niveau[];
  /** Quand sa photo a été posée. Null ou absent : pas de photo, on montre ses initiales. */
  photoModifieeLe?: string | null;
}

/** La pièce présentée au guichet. Un acte de naissance n'expire pas. */
export type TypePiece = 'Cni' | 'Passeport' | 'Recepisse' | 'ActeNaissance';
export type Sexe = 'Feminin' | 'Masculin';
export type NiveauEtudes =
  | 'Aucun' | 'Cep' | 'Bepc' | 'Probatoire' | 'Baccalaureat' | 'BacPlus2' | 'Licence' | 'Master' | 'Doctorat';

export interface PieceIdentite {
  type: TypePiece;
  numero: string;
  /** « 2030-01-31 ». */
  expireLe: string | null;
}

export interface EtatCivil {
  /** « 1998-04-12 ». Toujours là pour un apprenant. */
  dateNaissance: string | null;
  lieuNaissance: string | null;
  sexe: Sexe | null;
  /** Le code ISO du pays : « CM ». */
  nationalite: string | null;
  ville: string | null;
  quartier: string | null;
}

export type Objectif = 'Visa' | 'Etudes' | 'Travail' | 'RegroupementFamilial' | 'Examen';
export type Filiation = 'Pere' | 'Mere' | 'Tuteur' | 'GrandParent' | 'OncleOuTante' | 'FrereOuSoeur' | 'Conjoint' | 'Autre';

/** Le parent ou tuteur. */
export interface Responsable {
  nom: string;
  filiation: Filiation;
  /** Au format international : +237677123456. */
  telephone: string;
}

export interface ProfilApprenant {
  /** Null : fiche créée avant ce champ, ou lecteur qui n'a pas à voir la pièce (enseignant, recherche). */
  piece: PieceIdentite | null;
  /** Null : fiche créée avant ce champ. */
  etatCivil: EtatCivil | null;
  niveauEtudes: NiveauEtudes | null;
  profession: string | null;
  objectif: Objectif | null;
  responsable: Responsable | null;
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
  /** La date de la photo, qui en est aussi la version. Absente : pas de photo. */
  photoModifieeLe?: string | null;
  profil: ProfilApprenant;
  /** Vrai tant que la personne n'a fait qu'acheter ; sa première inscription en fait un apprenant. */
  estClient?: boolean;
  estArchive?: boolean;
}

export type ChampRecherche = 'Tout' | 'Nom' | 'Telephone' | 'Email';
/**
 * « Client » : la personne a seulement acheté au comptoir, elle ne suit pas de cours.
 * « Archive » : retirée de la liste ; seul le directeur la retrouve, en filtrant sur cette situation.
 */
export type SituationApprenant = 'Inscrit' | 'EnRetard' | 'SansInscription' | 'Client' | 'Archive';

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
  /** Pour une préparation d'examen : le nom de l'examen, à afficher à la place de la langue et du niveau. */
  examen?: string | null;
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
  /** La date de la photo, qui en est aussi la version. Absente : pas de photo. */
  photoModifieeLe?: string | null;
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
  /** Null pour un client dont on corrige seulement les coordonnées. */
  profil: ProfilApprenant | null;
}

export interface NouvelApprenant {
  nom: string;
  prenom: string;
  telephone: string;
  email: string | null;
  langueInterface: LangueInterface;
  siteId: string;
  profil: ProfilApprenant;
}

export interface ApprenantEnregistre {
  apprenantId: string;
  /** Un autre apprenant a déjà ce numéro (frère, parent…) : simple avertissement. */
  telephoneDejaConnu: boolean;
}

export interface InscriptionResume {
  /** La date de fin est passée, mais le dossier n'est ni terminé ni passé au niveau suivant. */
  niveauFini?: boolean;
  id: string;
  langueId: string;
  niveau: Niveau;
  statut: StatutInscription;
  dateDebut: string;
  dateFin: string | null;
  resteAPayer: number;
  echeancesEnRetard: number;
  /** Le prix du niveau est dû ce jour-là. */
  dateFinNiveau: string;
  totalDu: number;
  /** Payé en trop : reporté sur le niveau suivant. */
  avance?: number;
  /** Le niveau d'après dans le CECRL ; null après le C2. */
  niveauSuivant: Niveau | null;
  /** Niveau fini et soldé : « Débuter le niveau suivant » est proposé. */
  pretePourNiveauSuivant: boolean;
  /** Pour une préparation d'examen : le nom de l'examen, à afficher à la place de la langue et du niveau. */
  examen?: string | null;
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

/** Un document vendu à l'apprenant : payé comptant, avec son propre reçu, hors de ce qu'il doit pour ses cours. */
export interface VenteDocument {
  id: string;
  numeroRecu: string;
  documentId: string;
  /** Le titre au jour de la vente. */
  titre: string;
  quantite: number;
  prixUnitaire: number;
  montant: number;
  mode: ModePaiement;
  reference: string | null;
  dateVente: string;
  estAnnulee: boolean;
  motifAnnulation: string | null;
}

export interface NouvelleVente {
  /** Confirmé au guichet : une seule transaction a payé pour deux personnes. */
  referencePartagee?: boolean;
  documentId: string;
  quantite: number;
  mode: ModePaiement;
  reference: string | null;
  /** Le paiement de cours fait juste avant : réglés ensemble, ils partagent une facture. */
  paiementId?: string;
}

export interface VenteEnregistree {
  venteId: string;
  numeroRecu: string;
  montant: number;
  /** Les exemplaires qui restent dans le site. */
  stockRestant: number;
}

/** À qui l'on vend au comptoir : un apprenant, ou un client qui ne suit pas de cours. */
export interface Acheteur {
  id: string;
  type: 'Apprenant' | 'Client';
  nom: string;
  prenom: string;
  telephone: string;
  photoModifieeLe: string | null;
}

export interface NouveauClient {
  nom: string;
  prenom: string;
  telephone: string;
  siteId: string;
}

/** Une vente sans inscription : l'acheteur, apprenant ou client, se désigne par sa fiche. */
export interface NouvelleVenteComptoir {
  /** Confirmé au guichet : une seule transaction a payé pour deux personnes. */
  referencePartagee?: boolean;
  siteId: string;
  documentId: string;
  apprenantId: string;
  quantite: number;
  mode: ModePaiement;
  reference: string | null;
}

export interface RecuVente {
  numero: string;
  dateVente: string;
  apprenant: string;
  telephone: string;
  site: string;
  document: string;
  quantite: number;
  prixUnitaire: number;
  montant: number;
  mode: ModePaiement;
  reference: string | null;
  estAnnulee: boolean;
  motifAnnulation: string | null;
  centre: ParametresCentre | null;
  /** Le paiement dont la facture porte aussi cette vente ; null si elle a son propre reçu. */
  paiementId?: string | null;
}

/** Un livre compris dans les frais : remis à l'apprenant sans rien encaisser. */
export interface LivreCompris {
  id: string;
  documentId: string;
  titre: string;
  /** Null : il reste à remettre. */
  remisLe: string | null;
}

export interface Inscription {
  /** La date de fin est passée, mais le dossier n'est ni terminé ni passé au niveau suivant. */
  niveauFini?: boolean;
  /** L'avance venue du niveau d'avant : elle compte dans totalPaye, mais n'est pas un encaissement. */
  avanceRecue?: number;
  /** L'avance partie vers le niveau suivant. */
  avanceReportee?: number;
  id: string;
  apprenantId: string;
  siteId: string;
  langueId: string;
  niveau: Niveau;
  statut: StatutInscription;
  dateDebut: string;
  dateFin: string | null;
  /** Le prix du niveau, copié à l'inscription. */
  prix: number;
  fraisInscription: number;
  /** Le prix du niveau est dû ce jour-là ; d'ici là, l'apprenant paie librement. */
  dateFinNiveau: string;
  totalDu: number;
  totalPaye: number;
  resteAPayer: number;
  avance: number;
  echeances: Echeance[];
  paiements: Paiement[];
  ventes: VenteDocument[];
  livresCompris?: LivreCompris[];
  niveauSuivant: Niveau | null;
  pretePourNiveauSuivant: boolean;
  /** Pour une préparation d'examen : le nom de l'examen, à afficher à la place de la langue et du niveau. */
  examen?: string | null;
  /** La session suivie ; null pour une inscription faite avant les sessions. */
  sessionId?: string | null;
  /** Null ou absent tant que l'inscription n'est pas annulée. */
  motifAnnulation?: string | null;
}

export interface NouveauPaiement {
  /** Confirmé au guichet : une seule transaction a payé pour deux personnes. */
  referencePartagee?: boolean;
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
  /** L'en-tête du reçu : le centre qui l'émet. */
  centre: ParametresCentre | null;
  /** Pour une préparation d'examen : le nom de l'examen, à afficher à la place de la langue et du niveau. */
  examen?: string | null;
  /** Les documents réglés en même temps que le cours, sur la même facture. */
  ventes?: VenteJointe[];
  /** Les titres des livres compris dans les frais, sur la première facture seulement. */
  livresCompris?: string[];
  /** Le cours et les documents joints. */
  total: number;
}

export interface VenteJointe {
  numero: string;
  document: string;
  quantite: number;
  prixUnitaire: number;
  montant: number;
}

/** Un dossier en retard : des frais non soldés 7 jours après le début, ou un solde du niveau dû après la fin du niveau. */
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
  /** Ce qui est en retard, du plus ancien au plus récent : frais, solde du niveau (ou mensualités d’avant). */
  typesEnRetard: TypeEcheance[];
  /** Le solde du niveau est en retard dès le lendemain de cette date. */
  dateFinNiveau: string;
  /** Null ou absent : on ne peut pas le relancer par e-mail. */
  email?: string | null;
  /** La dernière relance envoyée (ISO 8601). Null ou absent : jamais relancé. */
  relanceLe?: string | null;
  /** Pour une préparation d'examen : le nom de l'examen, à afficher à la place de la langue et du niveau. */
  examen?: string | null;
  /** Quand sa photo a été posée. Null ou absent : pas de photo, on montre ses initiales. */
  photoModifieeLe?: string | null;
}

/** L'e-mail de relance déjà rédigé, à relire avant l'envoi. */
/** La mise en route d'un centre, dans l'ordre des étapes. */
export interface EtapesDeDemarrage {
  site: boolean;
  languesEtPrix: boolean;
  creneaux: boolean;
  session: boolean;
  equipe: boolean;
}

export interface Relance {
  /** Null : l'apprenant n'a pas d'e-mail, le message part par WhatsApp. */
  destinataire: string | null;
  /** Au format international (« +237677123456 »). */
  telephone: string;
  objet: string;
  message: string;
  relanceLe: string | null;
}

export interface ListeImpayes {
  /** Le jour du calcul, selon l'horloge du serveur. */
  date: string;
  montantTotal: number;
  dossiers: Impaye[];
}

// ─── Le personnel ───────────────────────────────────────────────────────────────────────────

export type StatutMembre = 'Actif' | 'Desactive';

/** La fiche d'un membre du personnel. Ce n'est pas son compte de connexion, qui peut ne pas exister. */
export interface MembrePersonnel {
  id: string;
  nom: string;
  prenom: string;
  telephone: string;
  email: string | null;
  role: Role;
  /** Null pour un directeur : il travaille sur tous les sites. */
  siteId: string | null;
  /** Pour un enseignant seulement. */
  languesEnseignees: string[];
  /** Les niveaux précisés, langue par langue. Une langue absente : tous ses niveaux. */
  niveauxEnseignes?: { langueId: string; niveaux: Niveau[] }[];
  /** L'instant de l'enregistrement de la fiche (ISO 8601). */
  arriveLe: string;
  actif: boolean;
  /** La date de la photo, qui en est aussi la version. Absente : pas de photo. */
  photoModifieeLe?: string | null;
  /** Seulement quand on ouvre la fiche : absent dans les listes. */
  dossier?: DossierPersonnel | null;
}

export type TypeContrat = 'Cdi' | 'Cdd' | 'Vacataire' | 'Stagiaire';
export type ModeRemuneration = 'Mensuel' | 'Horaire';

/** Le reste de la fiche d'un membre, dans le même format à la lecture et à l'enregistrement. */
export interface DossierPersonnel {
  /** Obligatoire à l'enregistrement, comme le contrat. Null : fiche ancienne, pas encore complétée. */
  piece: PieceIdentite | null;
  contrat: { type: TypeContrat; debut: string | null; fin: string | null } | null;
  etatCivil: EtatCivil | null;
  niveauEtudes: NiveauEtudes | null;
  anneesExperience: number | null;
  /** Pour un enseignant seulement, comme les jours. */
  certifications: string | null;
  joursDisponibles: JourSemaine[];
  paie: {
    mode: ModeRemuneration | null;
    remuneration: number | null;
    numeroCnps: string | null;
    mobileMoney: string | null;
    compteBancaire: string | null;
  } | null;
  urgence: { nom: string; lien: string | null; telephone: string } | null;
}

/** Ce que l'on demande à GET /api/personnel/liste. */
export interface FiltresPersonnel {
  siteId: string;
  q?: string;
  role?: Role;
  statut?: StatutMembre;
  page: number;
  taille: number;
}

/** Les chiffres du site entier, directeurs compris, quels que soient la recherche et les filtres. */
export interface IndicateursPersonnel {
  total: number;
  secretaires: number;
  enseignants: number;
  desactives: number;
}

export interface PagePersonnel {
  membres: MembrePersonnel[];
  page: number;
  taille: number;
  totalFiltre: number;
  nombreDePages: number;
  indicateurs: IndicateursPersonnel;
}

/** Ce que l'on envoie à PUT /api/personnel/{id} : la fiche corrigée, sans le poste ni le site. */
export interface ModificationMembre {
  nom: string;
  prenom: string;
  telephone: string;
  email: string | null;
  languesEnseignees: string[];
  dossier: DossierPersonnel;
}

export interface NouveauMembre extends ModificationMembre {
  role: Role;
  siteId: string | null;
}

/** Ce que l'on envoie à PUT /api/personnel/{id}/poste. */
export interface ChangementPoste {
  role: Role;
  siteId: string | null;
  languesEnseignees: string[];
}

/** La durée que regarde le tableau de bord, alignée sur le calendrier. */
export type PeriodeTableau = 'Mois' | 'Trimestre' | 'Annee';

/** Ce qui est entré en caisse, mode par mode. */
export interface TotauxCaisse {
  total: number;
  especes: number;
  orangeMoney: number;
  mtnMobileMoney: number;
  virementBancaire: number;
  operations: number;
}

/** Une opération du jour. Une vente au comptoir n'a ni langue ni niveau. */
export interface LigneCaisse {
  numeroRecu: string;
  payeur: string;
  langueId: string | null;
  niveau: Niveau | null;
  examen: string | null;
  document: string | null;
  quantite: number | null;
  montant: number;
  mode: ModePaiement;
  reference: string | null;
  encaissePar: string | null;
  /** Montrée pour pointer les reçus, comptée dans aucun total. */
  estAnnulee: boolean;
}

/** Le point de caisse d'un jour. `nom` est null pour les plus anciennes opérations. */
export interface PointDeCaisse {
  date: string;
  siteId: string | null;
  totaux: TotauxCaisse;
  parPersonne: { nom: string | null; totaux: TotauxCaisse }[];
  lignes: LigneCaisse[];
}

export interface TableauDeBord {
  /** Aujourd'hui, selon le serveur : le jour des impayés et des statuts. */
  date: string;
  siteId: string | null;
  periode: PeriodeTableau;
  debut: string;
  fin: string;
  finances: {
    recettes: number;
    recettesPeriodePrecedente: number;
    nombrePaiements: number;
    especes: number;
    orangeMoney: number;
    mtnMobileMoney: number;
    virementBancaire: number;
    /** La même somme, séparée : les cours, et les documents vendus. */
    cours: number;
    documents: number;
  };
  /** Ce qui est en retard aujourd'hui, quelle que soit la période. */
  impayes: { montant: number; dossiers: number; frais: number; cours: number };
  effectifs: {
    nouvellesInscriptions: number;
    nouvellesPeriodePrecedente: number;
    actives: number;
    suspendues: number;
    /** Niveau fini, mais ni terminées ni passées au niveau suivant. */
  niveauFini: number;
  termineesSurLaPeriode: number;
    /** Niveaux qui finissent dans les 14 jours : à réinscrire au niveau suivant. */
    finissentBientot: number;
    apprenantsActifs: number;
  };
  /** Les douze mois qui finissent avec la période. */
  evolution: { annee: number; mois: number; recettes: number; nouvellesInscriptions: number }[];
  parLangue: { langueId: string; actives: number }[];
  /** La comparaison des sites : null pour une secrétaire. */
  parSite: {
    siteId: string;
    nom: string;
    apprenantsActifs: number;
    inscriptionsActives: number;
    recettes: number;
    impayes: number;
  }[] | null;
}

/**
 * Un encaissement de l'onglet Encaissements : une ligne de caisse, paiement de cours ou vente de document.
 * Les paiements et ventes annulés n'y figurent pas.
 */
export interface LigneEncaissement {
  /** Le paiement, ou la vente quand document est renseigné : c'est l'identifiant de son reçu. */
  paiementId: string;
  /** Null pour une vente au comptoir, faite sans inscription ; la langue et le niveau aussi. */
  inscriptionId: string | null;
  /** La fiche du payeur, apprenant ou client. */
  apprenantId: string;
  nom: string;
  prenom: string;
  telephone: string;
  siteId: string;
  langueId: string | null;
  niveau: Niveau | null;
  datePaiement: string;
  montant: number;
  mode: ModePaiement;
  reference: string | null;
  /** « REC-000042 ». */
  numeroRecu: string;
  /** Ce qui restait à payer sur l'inscription juste après ce paiement. Null pour une vente de document. */
  soldeApres: number | null;
  /** Pour une vente : le titre du document vendu. */
  document?: string | null;
  quantite?: number | null;
  /** Pour une préparation d'examen : le nom de l'examen, à afficher à la place de la langue et du niveau. */
  examen?: string | null;
  /** Quand sa photo a été posée. Null ou absent : pas de photo, on montre ses initiales. */
  photoModifieeLe?: string | null;
}

export interface PageEncaissements {
  lignes: LigneEncaissement[];
  page: number;
  taille: number;
  totalFiltre: number;
  nombreDePages: number;
  /** La somme de tous les encaissements filtrés, toutes pages confondues. */
  montantTotal: number;
}

export interface FiltresEncaissements {
  siteId?: string;
  texte?: string;
  du?: string;
  au?: string;
  langueId?: string;
  niveau?: Niveau;
  apprenantId?: string;
  page?: number;
  taille?: number;
}

/** Un apprenant qui doit encore payer pour une langue et un niveau : la liste de l'assistant d'encaissement. */
export interface ApprenantAEncaisser {
  inscriptionId: string;
  apprenantId: string;
  langueId: string;
  niveau: Niveau;
  nom: string;
  prenom: string;
  telephone: string;
  statut: StatutInscription;
  totalDu: number;
  totalPaye: number;
  resteAPayer: number;
  dateFinNiveau: string;
  enRetard: boolean;
  /** Pour une préparation d'examen : le nom de l'examen, à afficher à la place de la langue et du niveau. */
  examen?: string | null;
  /** Quand sa photo a été posée. Null ou absent : pas de photo, on montre ses initiales. */
  photoModifieeLe?: string | null;
}

/** Les vues du registre des inscriptions, une par indicateur (plus les terminées et les annulées). */
export type VueInscriptions = 'EnCours' | 'NiveauFini' | 'Suspendues' | 'FinissentBientot' | 'PretesPourNiveauSuivant' | 'EnRetard' | 'Terminees' | 'Annulees';

/** Une ligne du registre : qui suit quel cours, où il en est, et où en est l'argent. */
export interface LigneInscription {
  /** La date de fin est passée, mais le dossier n'est ni terminé ni passé au niveau suivant. */
  niveauFini?: boolean;
  /** L'avance venue du niveau d'avant : elle compte dans totalPaye, mais n'est pas un encaissement. */
  avanceRecue?: number;
  inscriptionId: string;
  apprenantId: string;
  nom: string;
  prenom: string;
  telephone: string;
  langueId: string;
  niveau: Niveau;
  statut: StatutInscription;
  dateDebut: string;
  dateFinNiveau: string;
  dateFin: string | null;
  totalDu: number;
  totalPaye: number;
  resteAPayer: number;
  enRetard: boolean;
  niveauSuivant: Niveau | null;
  pretePourNiveauSuivant: boolean;
  /** Pour une préparation d'examen : le nom de l'examen, à afficher à la place de la langue et du niveau. */
  examen?: string | null;
  /** Quand sa photo a été posée. Null ou absent : pas de photo, on montre ses initiales. */
  photoModifieeLe?: string | null;
}

export interface IndicateursInscriptions {
  enCours: number;
  suspendues: number;
  finissentBientot: number;
  pretesPourNiveauSuivant: number;
  enRetard: number;
}

export interface PageInscriptions {
  lignes: LigneInscription[];
  page: number;
  taille: number;
  totalFiltre: number;
  nombreDePages: number;
  indicateurs: IndicateursInscriptions;
}

export interface FiltresInscriptions {
  siteId?: string;
  texte?: string;
  vue?: VueInscriptions;
  langueId?: string;
  niveau?: Niveau;
  page?: number;
  taille?: number;
}

/** Où en est le compte de connexion d'un membre du personnel (GET /api/personnel/{id}/compte). */
export type StatutCompteMembre = 'Aucun' | 'InvitationEnvoyee' | 'InvitationExpiree' | 'Actif' | 'Desactive';

export interface CompteMembre {
  statut: StatutCompteMembre;
  /** L'adresse du compte ; sans compte, celle de la fiche, proposée pour l'invitation. */
  email: string | null;
  invitationEnvoyeeLe: string | null;
  invitationExpireLe: string | null;
  /** Après une invitation seulement : faux si l'e-mail n'est pas parti. */
  emailEnvoye?: boolean | null;
}

/** Un compte de connexion et la personne à qui il appartient (GET /api/utilisateurs). */
export interface Utilisateur {
  id: string;
  email: string;
  /** « Apprenant » : le compte ouvre l'espace d'un apprenant, pas Shwo côté centre. */
  role: Role | 'Apprenant';
  siteId: string | null;
  actif: boolean;
  statut: Exclude<StatutCompteMembre, 'Aucun'>;
  /** Sa fiche du personnel. Null pour un apprenant, ou un compte créé sans fiche. */
  membreId: string | null;
  apprenantId: string | null;
  /** Null pour un compte sans fiche : il ne reste que l'e-mail. */
  nom: string | null;
  prenom: string | null;
  photoModifieeLe: string | null;
}

/** Le nombre d'exemplaires d'un document dans un site. */
export interface StockSite {
  siteId: string;
  quantite: number;
}

/**
 * Un document vendu par le centre : manuel, cahier, dictionnaire… La langue et le niveau sont facultatifs.
 * La secrétaire ne reçoit que le stock de son site ; le directeur, celui de chaque site.
 */
export interface DocumentVendu {
  id: string;
  titre: string;
  langueId: string | null;
  niveau: Niveau | null;
  prix: number;
  /** Faux une fois retiré du catalogue : il ne se met plus en stock et ne se vend plus. */
  actif: boolean;
  stocks: StockSite[];
  /** La date de la photo, qui en est aussi la version. Absente : pas de photo. */
  photoModifieeLe?: string | null;
}

/** Ce que l'on envoie pour créer ou corriger un document. */
export interface SaisieDocument {
  titre: string;
  langueId: string | null;
  niveau: Niveau | null;
  prix: number;
}

export type TypeMouvementStock = 'Entree' | 'Vente' | 'RetourVente' | 'Remise' | 'RetourRemise';

/** Où sont passés les exemplaires d'un document, dans un site. */
export interface SortiesSite {
  siteId: string;
  vendus: number;
  /** Compris dans les frais et déjà donnés. */
  remis: number;
  /** Promis à des inscrits qui ne les ont pas encore. */
  aRemettre: number;
}

/** Une ligne de l'historique du stock. */
export interface MouvementStock {
  id: string;
  siteId: string;
  type: TypeMouvementStock;
  quantite: number;
  le: string;
  stockApres: number;
  /** Pour une vente ou son annulation : la vente concernée. */
  venteId?: string | null;
}

// ─── Les sessions de cours et de préparation ────────────────────────────────────────────────
// « SessionFormation » et non « Session » : core/session.ts est la session de connexion.

/** Une plage horaire du centre : « Matin », de 08:00:00 à 10:30:00. */
export interface Creneau {
  id: string;
  nom: string;
  heureDebut: string;
  heureFin: string;
  /** Faux une fois retiré : il ne se choisit plus, mais reste sur les sessions qui l'utilisent. */
  actif: boolean;
}

export type SaisieCreneau = Pick<Creneau, 'nom' | 'heureDebut' | 'heureFin'>;

/** Un jour férié ou une fermeture du centre. Il informe : aucune date de session ne bouge. */
export interface JourFerme {
  id: string;
  nom: string;
  debut: string;
  /** Le dernier jour fermé, compris. */
  fin: string;
}

/** La fin vide vaut un seul jour. */
export type SaisieJourFerme = Pick<JourFerme, 'nom' | 'debut'> & { fin: string | null };

/** Un examen officiel que le centre prépare : « Goethe-Zertifikat B1 ». */
export interface Examen {
  id: string;
  nom: string;
  organisme: string | null;
  langueId: string;
  niveau: Niveau;
  actif: boolean;
  /** La date de la photo, qui en est aussi la version. Absente : pas de photo. */
  photoModifieeLe?: string | null;
}

export type SaisieExamen = Pick<Examen, 'nom' | 'organisme' | 'langueId' | 'niveau'>;

export type TypeSession = 'Cours' | 'Preparation';
export type EtatSession = 'AVenir' | 'EnCours' | 'Terminee';

export interface SessionFormation {
  id: string;
  siteId: string;
  type: TypeSession;
  langueId: string;
  niveau: Niveau;
  examenId: string | null;
  examen: string | null;
  dateDebut: string;
  dateFin: string;
  etat: EtatSession;
  /** Null : pas de limite. */
  places: number | null;
  placesPrises: number;
  joursRetardAdmis: number;
  dernierJourInscription: string;
  /** Le prix du niveau, ou celui de la préparation. Null : pas encore fixé. */
  prix: number | null;
  enseignantId: string | null;
  enseignant: string | null;
  creneau: Creneau | null;
  jours: JourSemaine[];
  inscriptionsFermees: boolean;
  /** Pourquoi on ne peut pas s'y inscrire aujourd'hui ; null si c'est possible. */
  refus: string | null;
  /** Les jours fermés qui tombent sur un de ses cours. */
  joursFermes: JourFerme[];
}

export interface InscritSession {
  inscriptionId: string;
  apprenantId: string;
  nom: string;
  prenom: string;
  telephone: string;
  statut: StatutInscription;
  dateDebut: string;
  resteAPayer: number;
  enRetard: boolean;
  /** Quand sa photo a été posée. Null ou absent : pas de photo, on montre ses initiales. */
  photoModifieeLe?: string | null;
}

export interface FicheSession {
  session: SessionFormation;
  inscrits: InscritSession[];
  /** Elle n'a jamais eu d'inscrit, même annulé : on peut encore la supprimer. */
  supprimable: boolean;
}

export interface ReglagesSession {
  dateDebut: string;
  /** Null à la création d'un cours : le début plus la durée du niveau. */
  dateFin: string | null;
  places: number | null;
  /** Au directeur seul. Null : aucun retard admis à la création, inchangé ensuite. */
  joursRetardAdmis: number | null;
  /** Le prix d'une préparation, au directeur seul. Null : à fixer plus tard, ou inchangé. */
  prix: number | null;
  enseignantId: string | null;
  creneauId: string | null;
  jours: JourSemaine[];
}

/** Un cours (langue et niveau) ou une préparation (examen). */
export interface NouvelleSession {
  siteId: string;
  examenId: string | null;
  langueId: string | null;
  niveau: Niveau | null;
  reglages: ReglagesSession;
}

export type CategorieJournal = 'Argent' | 'Reglages' | 'Acces';

/** Une ligne du journal d'activité : le serveur l'écrit à chaque action, personne ne la modifie. */
export interface EntreeJournal {
  id: string;
  le: string;
  categorie: CategorieJournal;
  /** L'e-mail de la personne qui a agi. */
  auteur: string;
  texte: string;
}

export interface PageJournal {
  entrees: EntreeJournal[];
  /** Vrai s'il reste des actions plus anciennes. */
  suite: boolean;
}
