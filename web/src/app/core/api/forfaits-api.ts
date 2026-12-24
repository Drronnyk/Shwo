import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Forfait, SaisieForfait } from '../modeles';
import { URL_API } from './configuration';

/** Les abonnements à Shwo. Chaque écriture renvoie la liste entière : un changement peut toucher un autre forfait. */
@Injectable({ providedIn: 'root' })
export class ForfaitsApi {
  private readonly http = inject(HttpClient);
  private readonly api = inject(URL_API);
  private readonly url = `${this.api}/plateforme/forfaits`;

  /** Ceux de la page d'accueil publique, lus sans compte. */
  publies(): Promise<Forfait[]> {
    return firstValueFrom(this.http.get<Forfait[]>(`${this.api}/forfaits`));
  }

  /** Tous, masqués compris : pour l'administrateur de la plateforme seulement, comme tout ce qui suit. */
  lister(): Promise<Forfait[]> {
    return firstValueFrom(this.http.get<Forfait[]>(this.url));
  }

  creer(saisie: SaisieForfait): Promise<Forfait[]> {
    return firstValueFrom(this.http.post<Forfait[]>(this.url, saisie));
  }

  modifier(id: string, saisie: SaisieForfait): Promise<Forfait[]> {
    return firstValueFrom(this.http.put<Forfait[]>(`${this.url}/${id}`, saisie));
  }

  ordonner(ids: string[]): Promise<Forfait[]> {
    return firstValueFrom(this.http.put<Forfait[]>(`${this.url}/ordre`, { ids }));
  }

  supprimer(id: string): Promise<Forfait[]> {
    return firstValueFrom(this.http.delete<Forfait[]>(`${this.url}/${id}`));
  }
}
