import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Invitation, Jeton, UtilisateurConnecte } from '../modeles';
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

  /** Échange le jeton d'identité Google contre un jeton Shwo. 401 : aucun compte ; 403 : pas ouvert à ce compte. */
  connecterAvecGoogle(jetonGoogle: string): Promise<Jeton> {
    return firstValueFrom(this.http.post<Jeton>(`${this.url}/google`, { jetonGoogle }));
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

  /** Son propre nom. Le jeton rendu le porte : il remplace l'ancien. */
  changerNom(prenom: string, nom: string): Promise<Jeton> {
    return firstValueFrom(this.http.put<Jeton>(`${this.url}/moi`, { prenom, nom }));
  }

  /** Son propre mot de passe. L'ancien jeton n'est plus accepté : celui de la réponse le remplace. */
  changerMotDePasse(ancienMotDePasse: string, nouveauMotDePasse: string): Promise<Jeton> {
    return firstValueFrom(this.http.post<Jeton>(`${this.url}/mot-de-passe`, { ancienMotDePasse, nouveauMotDePasse }));
  }

  /** Le lien d'invitation est-il encore valable ? 400 sinon. */
  verifierInvitation(jeton: string): Promise<Invitation> {
    return firstValueFrom(this.http.post<Invitation>(`${this.url}/invitation/verification`, { jeton }));
  }

  /** La personne invitée donne son prénom et son nom, et choisit son mot de passe. */
  accepterInvitation(jeton: string, motDePasse: string, confirmation: string, prenom: string, nom: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.url}/invitation/acceptation`, { jeton, motDePasse, confirmation, prenom, nom }));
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
