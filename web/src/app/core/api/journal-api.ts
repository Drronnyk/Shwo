import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { CategorieJournal, PageJournal } from '../modeles';
import { URL_API } from './configuration';

/** /api/journal : le journal d'activité, en lecture seule, pour le directeur. */
@Injectable({ providedIn: 'root' })
export class JournalApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(URL_API)}/journal`;

  /** 50 actions par page, de la plus récente à la plus ancienne. */
  lister(categorie: CategorieJournal | null, page: number): Promise<PageJournal> {
    const params: Record<string, string | number> = categorie ? { categorie, page } : { page };
    return firstValueFrom(this.http.get<PageJournal>(this.url, { params }));
  }
}
