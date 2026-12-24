import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { JourFerme, SaisieJourFerme } from '../modeles';
import { URL_API } from './configuration';

/** /api/jours-fermes : les jours fériés et les fermetures. Le directeur les règle, le secrétariat les lit. */
@Injectable({ providedIn: 'root' })
export class JoursFermesApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(URL_API)}/jours-fermes`;

  lister(): Promise<JourFerme[]> {
    return firstValueFrom(this.http.get<JourFerme[]>(this.url));
  }

  creer(jour: SaisieJourFerme): Promise<JourFerme> {
    return firstValueFrom(this.http.post<JourFerme>(this.url, jour));
  }

  modifier(id: string, jour: SaisieJourFerme): Promise<JourFerme> {
    return firstValueFrom(this.http.put<JourFerme>(`${this.url}/${id}`, jour));
  }

  supprimer(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.url}/${id}`));
  }

  /** Ajoute les jours fériés du Cameroun de l'année, et renvoie tous les jours fermés. */
  ajouterFeries(annee: number): Promise<JourFerme[]> {
    return firstValueFrom(this.http.post<JourFerme[]>(`${this.url}/feries`, { annee }));
  }
}
