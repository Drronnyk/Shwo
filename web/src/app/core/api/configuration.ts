import { InjectionToken } from '@angular/core';

/**
 * L'adresse de base de l'API, en un seul endroit. Par défaut « /api » : même origine que le front.
 * - En développement, `ng serve` relaie /api vers le back (proxy.conf.json) : pas de CORS à gérer.
 * - En production, le serveur web (Nginx, Caddy…) fait la même chose.
 * Si un jour l'API vit sur un autre domaine, on fournit une autre valeur dans app.config.ts
 * (et on ouvre le CORS côté back) sans toucher à un seul service.
 */
export const URL_API = new InjectionToken<string>('URL_API', { providedIn: 'root', factory: () => '/api' });
