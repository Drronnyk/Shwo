import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Creneau, SaisieCreneau } from '../modeles';
import { URL_API } from './configuration';

/** /api/creneaux : les plages horaires du centre. Le directeur les règle, le secrétariat les lit. */
@Injectable({ providedIn: 'root' })
export class CreneauxApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(URL_API)}/creneaux`;

  lister(): Promise<Creneau[]> {
    return firstValueFrom(this.http.get<Creneau[]>(this.url));
  }

  creer(creneau: SaisieCreneau): Promise<Creneau> {
    return firstValueFrom(this.http.post<Creneau>(this.url, creneau));
  }

  modifier(id: string, creneau: SaisieCreneau): Promise<Creneau> {
    return firstValueFrom(this.http.put<Creneau>(`${this.url}/${id}`, creneau));
  }

  /** Il ne se choisit plus ; les sessions qui l'utilisent le gardent. */
  retirer(id: string): Promise<Creneau> {
    return firstValueFrom(this.http.post<Creneau>(`${this.url}/${id}/retrait`, {}));
  }

  remettre(id: string): Promise<Creneau> {
    return firstValueFrom(this.http.post<Creneau>(`${this.url}/${id}/remise`, {}));
  }
}
