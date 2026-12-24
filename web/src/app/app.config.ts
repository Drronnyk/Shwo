import { ApplicationConfig, LOCALE_ID, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideRouter, withComponentInputBinding, withInMemoryScrolling, withNavigationErrorHandler } from '@angular/router';
import { registerLocaleData } from '@angular/common';
import localeFr from '@angular/common/locales/fr';
import { routes } from './app.routes';
import { intercepteurJeton } from './core/authentification';
import { intercepteurConnexion, pageNonChargee } from './core/connexion';

// Dates et nombres au format français (« 8 décembre 2026 »).
registerLocaleData(localeFr);

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    // Un lien avec une ancre (« /#demo ») descend jusqu'à la partie visée, même depuis une autre page.
    provideRouter(
      routes,
      withComponentInputBinding(),
      withInMemoryScrolling({ anchorScrolling: 'enabled' }),
      withNavigationErrorHandler((erreur) => void pageNonChargee(erreur.url)),
    ),
    provideHttpClient(withInterceptors([intercepteurConnexion, intercepteurJeton])),
    { provide: LOCALE_ID, useValue: 'fr' },
  ],
};
