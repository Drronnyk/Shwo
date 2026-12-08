import { Routes } from '@angular/router';
import { exigeConnexion, exigeDeconnexion } from './core/authentification';

export const routes: Routes = [
  {
    path: 'connexion',
    title: 'Connexion · Shwo',
    canActivate: [exigeDeconnexion],
    loadComponent: () => import('./features/connexion/connexion').then((m) => m.Connexion),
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
        path: 'atelier',
        title: 'Atelier des composants · Shwo',
        loadComponent: () => import('./features/atelier/atelier').then((m) => m.Atelier),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
