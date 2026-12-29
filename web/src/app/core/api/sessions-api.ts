import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { FicheSession, NouvelleSession, ReglagesSession, SessionFormation } from '../modeles';
import { URL_API } from './configuration';

/** /api/sessions : les sessions de cours et de préparation, au directeur et à la secrétaire (sur son site). */
@Injectable({ providedIn: 'root' })
export class SessionsApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(URL_API)}/sessions`;

  /** Les sessions du site, à venir et en cours ; les terminées sur demande. */
  lister(siteId: string, terminees = false): Promise<SessionFormation[]> {
    return firstValueFrom(this.http.get<SessionFormation[]>(this.url, { params: { siteId, terminees } }));
  }

  /** La session et ses inscrits. */
  obtenir(id: string): Promise<FicheSession> {
    return firstValueFrom(this.http.get<FicheSession>(`${this.url}/${id}`));
  }

  creer(session: NouvelleSession): Promise<SessionFormation> {
    return firstValueFrom(this.http.post<SessionFormation>(this.url, session));
  }

  /** Changer les dates déplace aussi les inscrits et leurs échéances. */
  modifier(id: string, reglages: ReglagesSession): Promise<SessionFormation> {
    return firstValueFrom(this.http.put<SessionFormation>(`${this.url}/${id}`, reglages));
  }

  /** Seulement si elle n'a jamais eu d'inscrit ; 409 sinon. */
  supprimer(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.url}/${id}`));
  }

  fermerInscriptions(id: string): Promise<SessionFormation> {
    return firstValueFrom(this.http.post<SessionFormation>(`${this.url}/${id}/fermeture`, {}));
  }

  rouvrirInscriptions(id: string): Promise<SessionFormation> {
    return firstValueFrom(this.http.post<SessionFormation>(`${this.url}/${id}/reouverture`, {}));
  }
}
