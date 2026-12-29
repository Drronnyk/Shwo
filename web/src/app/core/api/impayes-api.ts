import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ListeImpayes, Relance } from '../modeles';
import { URL_API } from './configuration';

/** Les appels de /api/impayes. */
@Injectable({ providedIn: 'root' })
export class ImpayesApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(URL_API)}/impayes`;

  /**
   * Sans site (null), le directeur reçoit tous les sites. Une secrétaire reçoit toujours le sien :
   * c'est le back qui l'impose, quel que soit le site demandé.
   */
  lister(siteId: string | null): Promise<ListeImpayes> {
    const params: Record<string, string> = siteId ? { siteId } : {};
    return firstValueFrom(this.http.get<ListeImpayes>(this.url, { params }));
  }

  /** Le message prérempli : rien n'est envoyé. */
  preparerRelance(inscriptionId: string): Promise<Relance> {
    return firstValueFrom(this.http.get<Relance>(`${this.url}/${inscriptionId}/relance`));
  }

  envoyerRelance(inscriptionId: string, message: string): Promise<{ relanceLe: string }> {
    return firstValueFrom(this.http.post<{ relanceLe: string }>(`${this.url}/${inscriptionId}/relance`, { message }));
  }

  /** Le message part du téléphone de la personne : l'API note seulement le jour. */
  noterRelanceWhatsApp(inscriptionId: string): Promise<{ relanceLe: string }> {
    return firstValueFrom(this.http.post<{ relanceLe: string }>(`${this.url}/${inscriptionId}/relance/whatsapp`, {}));
  }
}
