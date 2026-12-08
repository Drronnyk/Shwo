import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Langue, Site, Tarif } from '../modeles';
import { URL_API } from './configuration';

export interface DonneesReferentiel {
  sites: Site[];
  langues: Langue[];
  tarifs: Tarif[];
}

/** Les listes qui changent rarement : sites, langues et tarifs. */
@Injectable({ providedIn: 'root' })
export class ReferentielApi {
  private readonly http = inject(HttpClient);
  private readonly url = inject(URL_API);

  async charger(): Promise<DonneesReferentiel> {
    const [sites, langues, tarifs] = await Promise.all([
      firstValueFrom(this.http.get<Site[]>(`${this.url}/sites`)),
      firstValueFrom(this.http.get<Langue[]>(`${this.url}/langues`)),
      firstValueFrom(this.http.get<Tarif[]>(`${this.url}/tarifs`)),
    ]);
    return { sites, langues, tarifs };
  }
}
