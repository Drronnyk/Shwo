import { Routes } from '@angular/router';
import { exigeConnexion, exigeDeconnexion, exigeRole, exigeVerrouillage } from './core/authentification';

export const routes: Routes = [
  {
    path: 'connexion',
    title: 'Connexion · Shwo',
    canActivate: [exigeDeconnexion],
    loadComponent: () => import('./features/connexion/connexion').then((m) => m.Connexion),
  },
  {
    path: 'verrouillage',
    title: 'Session verrouillée · Shwo',
    canActivate: [exigeVerrouillage],
    loadComponent: () => import('./features/verrouillage/verrouillage').then((m) => m.Verrouillage),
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
        loadComponent: () => import('./features/apprenants/liste').then((m) => m.ListeApprenants),
      },
      {
        path: 'apprenants/nouveau',
        title: 'Nouvel apprenant · Shwo',
        loadComponent: () => import('./features/apprenants/formulaire-apprenant').then((m) => m.FormulaireApprenant),
      },
      {
        path: 'apprenants/:id/modifier',
        title: 'Modifier la fiche · Shwo',
        canActivate: [exigeRole('Directeur', 'Secretaire')],
        loadComponent: () => import('./features/apprenants/formulaire-apprenant').then((m) => m.FormulaireApprenant),
      },
      {
        path: 'apprenants/:id',
        title: 'Fiche de l’apprenant · Shwo',
        loadComponent: () => import('./features/apprenants/fiche-apprenant').then((m) => m.FicheApprenant),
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
        path: 'impayes',
        title: 'Impayés · Shwo',
        canActivate: [exigeRole('Directeur', 'Secretaire')],
        loadComponent: () => import('./features/impayes/impayes').then((m) => m.ListeDesImpayes),
      },
      {
        path: 'atelier',
        title: 'Atelier des composants · Shwo',
        loadComponent: () => import('./features/atelier/atelier').then((m) => m.Atelier),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
