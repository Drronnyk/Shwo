import { Routes } from '@angular/router';
import {
  estVisiteur, exigeAdministrateurPlateforme, exigeConnexion, exigeDeconnexion, exigeRole, exigeUnSite, exigeVerrouillage,
} from './core/authentification';
import { ouvrirFiche } from './core/ouvrir-fiche';

export const routes: Routes = [
  {
    path: 'connexion',
    title: 'Connexion · Shwo',
    canActivate: [exigeDeconnexion],
    loadComponent: () => import('./features/connexion/connexion').then((m) => m.Connexion),
  },
  // Le lien de l'e-mail d'invitation : ouvert sans être connecté, avec ?jeton=….
  {
    path: 'creer-mot-de-passe',
    title: 'Créer mon mot de passe · Shwo',
    data: { mode: 'invitation' },
    loadComponent: () => import('./features/creer-mot-de-passe/creer-mot-de-passe').then((m) => m.CreerMotDePasse),
  },
  // Sans garde : on y vient de la connexion comme de l'écran de verrouillage.
  {
    path: 'mot-de-passe-oublie',
    title: 'Mot de passe oublié · Shwo',
    loadComponent: () => import('./features/mot-de-passe-oublie/mot-de-passe-oublie').then((m) => m.MotDePasseOublie),
  },
  // Le lien de l'e-mail « mot de passe oublié » : la même page que l'invitation, avec d'autres textes.
  {
    path: 'reinitialiser-mot-de-passe',
    title: 'Nouveau mot de passe · Shwo',
    data: { mode: 'reinitialisation' },
    loadComponent: () => import('./features/creer-mot-de-passe/creer-mot-de-passe').then((m) => m.CreerMotDePasse),
  },
  {
    path: 'verrouillage',
    title: 'Session verrouillée · Shwo',
    canActivate: [exigeVerrouillage],
    loadComponent: () => import('./features/verrouillage/verrouillage').then((m) => m.Verrouillage),
  },
  // « / » sans être connecté : la page d'accueil publique. Connecté (ou verrouillé), la route suivante prend le relais.
  {
    path: '',
    pathMatch: 'full',
    title: 'Shwo, la gestion des centres de langues',
    canMatch: [estVisiteur],
    loadComponent: () => import('./features/vitrine/vitrine').then((m) => m.Vitrine),
  },
  {
    path: '',
    canActivate: [exigeConnexion],
    loadComponent: () => import('./layout/coque').then((m) => m.Coque),
    children: [
      {
        path: '',
        title: 'Accueil · Shwo',
        loadComponent: () => import('./features/accueil/accueil').then((m) => m.Accueil),
      },
      {
        path: 'apprenants',
        title: 'Apprenants · Shwo',
        canActivate: [exigeUnSite],
        loadComponent: () => import('./features/apprenants/liste').then((m) => m.ListeApprenants),
      },
      // Les fiches et leurs formulaires s'ouvrent en panneau par-dessus la liste : ces adresses y mènent.
      {
        path: 'apprenants/nouveau',
        canActivate: [ouvrirFiche('apprenant', '/apprenants', { roles: ['Directeur', 'Secretaire'] })],
        children: [],
      },
      {
        path: 'apprenants/:id/modifier',
        canActivate: [ouvrirFiche('apprenant', '/apprenants', { edition: true, roles: ['Directeur', 'Secretaire'] })],
        children: [],
      },
      {
        path: 'apprenants/:id',
        canActivate: [ouvrirFiche('apprenant', '/apprenants')],
        children: [],
      },
      {
        path: 'parametres',
        title: 'Paramètres · Shwo',
        canActivate: [exigeRole('Directeur')],
        loadComponent: () => import('./features/parametres/parametres').then((m) => m.Parametres),
        // Une adresse par section : la liste de gauche (features/parametres/sections.ts) y mène.
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'centre' },
          {
            path: 'centre',
            title: 'Identité du centre · Paramètres · Shwo',
            loadComponent: () => import('./features/parametres/section-centre').then((m) => m.SectionCentre),
          },
          {
            path: 'logo',
            title: 'Logo · Paramètres · Shwo',
            loadComponent: () => import('./features/parametres/section-logo').then((m) => m.SectionLogo),
          },
          {
            path: 'mentions-legales',
            title: 'Mentions légales · Paramètres · Shwo',
            loadComponent: () => import('./features/parametres/section-mentions-legales').then((m) => m.SectionMentionsLegales),
          },
          {
            path: 'utilisateurs',
            title: 'Utilisateurs et accès · Paramètres · Shwo',
            loadComponent: () => import('./features/parametres/section-utilisateurs').then((m) => m.SectionUtilisateurs),
          },
          {
            path: 'abonnement',
            title: 'Abonnement et factures · Paramètres · Shwo',
            loadComponent: () => import('./features/parametres/section-abonnement').then((m) => m.SectionAbonnement),
          },
          {
            path: 'journal',
            title: 'Journal d’activité · Paramètres · Shwo',
            loadComponent: () => import('./features/parametres/section-journal').then((m) => m.SectionJournal),
          },
          {
            // Les niveaux et les prix se règlent dans l'onglet Langues, et là seulement.
            path: 'niveaux',
            redirectTo: '/langues',
          },
          {
            path: 'calendrier',
            title: 'Calendrier · Paramètres · Shwo',
            loadComponent: () => import('./features/parametres/section-calendrier').then((m) => m.SectionCalendrier),
          },
          {
            path: 'creneaux',
            title: 'Créneaux · Paramètres · Shwo',
            loadComponent: () => import('./features/parametres/section-creneaux').then((m) => m.SectionCreneaux),
          },
          {
            path: 'paiements',
            title: 'Paiements · Paramètres · Shwo',
            loadComponent: () => import('./features/parametres/section-paiements').then((m) => m.SectionPaiements),
          },
          {
            path: 'recus',
            title: 'Reçus · Paramètres · Shwo',
            loadComponent: () => import('./features/parametres/section-recus').then((m) => m.SectionRecus),
          },
          {
            path: 'relances',
            title: 'Relances · Paramètres · Shwo',
            loadComponent: () => import('./features/parametres/section-relances').then((m) => m.SectionRelances),
          },
        ],
      },
      {
        path: 'plateforme/centres',
        title: 'Centres · Shwo',
        canActivate: [exigeAdministrateurPlateforme],
        loadComponent: () => import('./features/plateforme/centres').then((m) => m.CentresPlateforme),
      },
      {
        path: 'plateforme/factures',
        title: 'Factures · Shwo',
        canActivate: [exigeAdministrateurPlateforme],
        loadComponent: () => import('./features/plateforme/factures').then((m) => m.FacturesPlateforme),
      },
      {
        path: 'plateforme/forfaits',
        title: 'Forfaits et tarifs · Shwo',
        canActivate: [exigeAdministrateurPlateforme],
        loadComponent: () => import('./features/plateforme/forfaits').then((m) => m.ForfaitsPlateforme),
      },
      {
        path: 'personnel',
        title: 'Personnel · Shwo',
        canActivate: [exigeRole('Directeur'), exigeUnSite],
        loadComponent: () => import('./features/personnel/liste-personnel').then((m) => m.ListePersonnel),
      },
      {
        path: 'personnel/nouveau',
        canActivate: [ouvrirFiche('membre', '/personnel', { roles: ['Directeur'] })],
        children: [],
      },
      {
        path: 'personnel/:id/modifier',
        canActivate: [ouvrirFiche('membre', '/personnel', { edition: true, roles: ['Directeur'] })],
        children: [],
      },
      {
        path: 'personnel/:id',
        canActivate: [ouvrirFiche('membre', '/personnel', { roles: ['Directeur'] })],
        children: [],
      },
      {
        path: 'inscriptions/:id',
        title: 'Dossier d’inscription · Shwo',
        loadComponent: () => import('./features/inscriptions/dossier').then((m) => m.DossierInscription),
      },
      {
        path: 'inscriptions/:id/paiements/:paiementId/recu',
        title: 'Reçu · Shwo',
        loadComponent: () => import('./features/inscriptions/recu').then((m) => m.RecuPaiement),
      },
      {
        path: 'inscriptions/:id/ventes/:venteId/recu',
        title: 'Reçu de vente · Shwo',
        loadComponent: () => import('./features/inscriptions/recu-vente').then((m) => m.RecuVente),
      },
      {
        path: 'tableau-de-bord',
        title: 'Tableau de bord · Shwo',
        canActivate: [exigeRole('Directeur', 'Secretaire'), exigeUnSite],
        loadComponent: () => import('./features/tableau-de-bord/tableau-de-bord').then((m) => m.TableauDeBord),
      },
      {
        path: 'inscriptions',
        title: 'Inscriptions · Shwo',
        canActivate: [exigeRole('Directeur', 'Secretaire'), exigeUnSite],
        loadComponent: () => import('./features/inscriptions/registre-inscriptions').then((m) => m.RegistreInscriptions),
      },
      {
        path: 'sessions',
        title: 'Sessions · Shwo',
        canActivate: [exigeRole('Directeur', 'Secretaire'), exigeUnSite],
        loadComponent: () => import('./features/sessions/liste-sessions').then((m) => m.ListeSessions),
      },
      {
        path: 'examens',
        title: 'Certifications et examens · Shwo',
        canActivate: [exigeRole('Directeur', 'Secretaire')],
        loadComponent: () => import('./features/examens/liste-examens').then((m) => m.ListeExamens),
      },
      {
        path: 'encaissements',
        title: 'Encaissements · Shwo',
        canActivate: [exigeRole('Directeur', 'Secretaire'), exigeUnSite],
        loadComponent: () => import('./features/encaissements/liste-encaissements').then((m) => m.ListeEncaissements),
      },
      {
        path: 'encaissements/point-de-caisse',
        title: 'Point de caisse · Shwo',
        canActivate: [exigeRole('Directeur', 'Secretaire'), exigeUnSite],
        loadComponent: () => import('./features/encaissements/point-de-caisse').then((m) => m.PageCaisse),
      },
      {
        path: 'impayes',
        title: 'Impayés · Shwo',
        canActivate: [exigeRole('Directeur', 'Secretaire'), exigeUnSite],
        loadComponent: () => import('./features/impayes/impayes').then((m) => m.ListeDesImpayes),
      },
      {
        path: 'documents',
        title: 'Documents · Shwo',
        canActivate: [exigeRole('Directeur', 'Secretaire')],
        loadComponent: () => import('./features/documents/liste-documents').then((m) => m.ListeDocuments),
      },
      {
        path: 'documents/ventes/:venteId/recu',
        title: 'Reçu de vente · Shwo',
        canActivate: [exigeRole('Directeur', 'Secretaire')],
        loadComponent: () => import('./features/inscriptions/recu-vente').then((m) => m.RecuVente),
      },
      {
        path: 'mon-compte',
        title: 'Mon compte · Shwo',
        loadComponent: () => import('./features/mon-compte/mon-compte').then((m) => m.MonCompte),
      },
      {
        path: 'sites',
        title: 'Sites · Shwo',
        canActivate: [exigeRole('Directeur')],
        loadComponent: () => import('./features/sites/liste-sites').then((m) => m.ListeSites),
      },
      {
        path: 'langues',
        title: 'Langues · Shwo',
        canActivate: [exigeRole('Directeur', 'Secretaire')],
        loadComponent: () => import('./features/langues/liste-langues').then((m) => m.ListeLangues),
      },
      {
        path: 'atelier',
        title: 'Atelier des composants · Shwo',
        canActivate: [exigeAdministrateurPlateforme],
        loadComponent: () => import('./features/atelier/atelier').then((m) => m.Atelier),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
