import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ApercuSite, PositionSite, SaisieSite, Site } from '../modeles';
import { URL_API } from './configuration';

/** Les appels de gestion de /api/sites (la liste vient du référentiel). Réservés au directeur. */
@Injectable({ providedIn: 'root' })
export class SitesApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(URL_API)}/sites`;

  /** Renvoie l'identifiant du nouveau site. */
  creer(site: SaisieSite): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.url, site));
  }

  modifier(id: string, site: SaisieSite): Promise<Site> {
    return firstValueFrom(this.http.put<Site>(`${this.url}/${id}`, site));
  }

  /** Plus de nouveaux apprenants, inscriptions, comptes ni membres du personnel ; les données restent. */
  fermer(id: string): Promise<Site> {
    return firstValueFrom(this.http.post<Site>(`${this.url}/${id}/fermeture`, {}));
  }

  rouvrir(id: string): Promise<Site> {
    return firstValueFrom(this.http.post<Site>(`${this.url}/${id}/reouverture`, {}));
  }

  /** Place le site sur la carte, ou le déplace. */
  placer(id: string, position: PositionSite): Promise<Site> {
    return firstValueFrom(this.http.put<Site>(`${this.url}/${id}/position`, position));
  }

  retirerDeLaCarte(id: string): Promise<Site> {
    return firstValueFrom(this.http.delete<Site>(`${this.url}/${id}/position`));
  }

  /** La clé Google Maps de la carte ; null : pas de clé, la carte est celle d'OpenStreetMap. */
  configurationCarte(): Promise<{ cleGoogle: string | null }> {
    return firstValueFrom(this.http.get<{ cleGoogle: string | null }>(`${this.url}/carte/configuration`));
  }

  apercu(): Promise<ApercuSite[]> {
    return firstValueFrom(this.http.get<ApercuSite[]>(`${this.url}/apercu`));
  }
}
