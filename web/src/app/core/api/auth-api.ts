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

  /** 409 « choix-du-centre » : l'adresse ouvre plusieurs centres. On refait l'appel avec celui qui est choisi. */
  connecter(email: string, motDePasse: string, centreId?: string): Promise<Jeton> {
    return firstValueFrom(this.http.post<Jeton>(`${this.url}/connexion`, { email, motDePasse, ...(centreId && { centreId }) }));
  }

  /** Échange le jeton d'identité Google contre un jeton Shwo. 401 : aucun compte ; 403 : pas ouvert à ce compte ; 409 : centre à choisir. */
  connecterAvecGoogle(jetonGoogle: string, centreId?: string): Promise<Jeton> {
    return firstValueFrom(this.http.post<Jeton>(`${this.url}/google`, { jetonGoogle, ...(centreId && { centreId }) }));
  }

  /** L'identifiant client Google ; null quand la connexion avec Google n'est pas configurée. */
  configurationGoogle(): Promise<{ clientId: string | null }> {
    return firstValueFrom(this.http.get<{ clientId: string | null }>(`${this.url}/google/configuration`));
  }

  /** Le jeton est passé à la main : juste après la connexion, l'intercepteur ne le connaît pas encore. */
  moi(jeton: string): Promise<UtilisateurConnecte> {
    return firstValueFrom(
      this.http.get<UtilisateurConnecte>(`${this.url}/moi`, { headers: { Authorization: `Bearer ${jeton}` } }),
    );
  }

  /** Le lien d'invitation est-il encore valable ? Renvoie l'adresse du compte, et s'il faut demander le nom ; 400 sinon. */
  verifierInvitation(jeton: string): Promise<{ email: string; nomDemande?: boolean }> {
    return firstValueFrom(this.http.post<{ email: string; nomDemande?: boolean }>(`${this.url}/invitation/verification`, { jeton }));
  }

  /** La personne invitée choisit son mot de passe ; un directeur donne aussi son nom (null : pas demandé). */
  accepterInvitation(jeton: string, motDePasse: string, confirmation: string, nom: string | null): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.url}/invitation/acceptation`, { jeton, motDePasse, confirmation, nom }));
  }

  /** Demande un lien « mot de passe oublié ». La réponse ne dit pas si l'adresse a un compte. */
  demanderReinitialisation(email: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.url}/mot-de-passe-oublie`, { email }));
  }

  /** Le lien « mot de passe oublié » est-il encore valable ? Renvoie l'adresse du compte ; 400 sinon. */
  verifierReinitialisation(jeton: string): Promise<{ email: string }> {
    return firstValueFrom(this.http.post<{ email: string }>(`${this.url}/mot-de-passe-oublie/verification`, { jeton }));
  }

  /** Choisit le nouveau mot de passe ; les sessions déjà ouvertes sont coupées. */
  reinitialiserParLien(jeton: string, motDePasse: string, confirmation: string): Promise<void> {
    return firstValueFrom(
      this.http.post<void>(`${this.url}/mot-de-passe-oublie/reinitialisation`, { jeton, motDePasse, confirmation }),
    );
  }
}
