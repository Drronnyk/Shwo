import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Role, Utilisateur } from '../modeles';
import { URL_API } from './configuration';

/**
 * Les appels de /api/utilisateurs, réservés au directeur. Pour une personne qui a une fiche du personnel, le rôle et
 * l'activation passent par PersonnelApi : la fiche décide, le compte suit.
 */
@Injectable({ providedIn: 'root' })
export class UtilisateursApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(URL_API)}/utilisateurs`;

  /** Tous les comptes du centre, personnel et apprenants, triés par e-mail. */
  lister(): Promise<Utilisateur[]> {
    return firstValueFrom(this.http.get<Utilisateur[]>(this.url));
  }

  /** La personne doit se reconnecter, avec ses nouveaux droits. */
  async changerRole(id: string, role: Role, siteId: string | null): Promise<void> {
    await firstValueFrom(this.http.put(`${this.url}/${id}/role`, { role, siteId }));
  }

  /** Désactive (actif = false) ou réactive un compte. Ses sessions ouvertes sont coupées. */
  async changerActivation(id: string, actif: boolean): Promise<void> {
    await firstValueFrom(this.http.post(`${this.url}/${id}/${actif ? 'reactivation' : 'desactivation'}`, {}));
  }
}
