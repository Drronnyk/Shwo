import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Jeton, UtilisateurConnecte } from '../modeles';
import { URL_API } from './configuration';

/**
 * Les appels HTTP de /api/auth, et rien d'autre. Un service par contrôleur du back
 * (AuthApi, ApprenantsApi, InscriptionsApi…) : chaque écran sait exactement à quoi il parle,
 * et un changement de route côté back ne se corrige qu'à un endroit.
 */
@Injectable({ providedIn: 'root' })
export class AuthApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(URL_API)}/auth`;

  connecter(email: string, motDePasse: string): Promise<Jeton> {
    return firstValueFrom(this.http.post<Jeton>(`${this.url}/connexion`, { email, motDePasse }));
  }

  /** Le jeton est passé à la main : juste après la connexion, l'intercepteur ne le connaît pas encore. */
  moi(jeton: string): Promise<UtilisateurConnecte> {
    return firstValueFrom(
      this.http.get<UtilisateurConnecte>(`${this.url}/moi`, { headers: { Authorization: `Bearer ${jeton}` } }),
    );
  }
}
