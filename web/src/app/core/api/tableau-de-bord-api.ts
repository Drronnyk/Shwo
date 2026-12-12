import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { PeriodeTableau, TableauDeBord } from '../modeles';
import { URL_API } from './configuration';

/** Les appels de /api/tableau-de-bord. */
@Injectable({ providedIn: 'root' })
export class TableauDeBordApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(URL_API)}/tableau-de-bord`;

  /** Une secrétaire reçoit toujours son site : c'est le back qui l'impose. */
  obtenir(siteId: string, periode: PeriodeTableau, date: string | null): Promise<TableauDeBord> {
    const params: Record<string, string> = { siteId, periode };
    if (date) {
      params['date'] = date;
    }
    return firstValueFrom(this.http.get<TableauDeBord>(this.url, { params }));
  }
}
