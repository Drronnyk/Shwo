import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { DocumentVendu, MouvementStock, SaisieDocument, SortiesSite } from '../modeles';
import { URL_API } from './configuration';

/** /api/documents : le catalogue (directeur) et le stock des sites (directeur et secrétaire). */
@Injectable({ providedIn: 'root' })
export class DocumentsApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(URL_API)}/documents`;

  lister(): Promise<DocumentVendu[]> {
    return firstValueFrom(this.http.get<DocumentVendu[]>(this.url));
  }

  creer(document: SaisieDocument): Promise<DocumentVendu> {
    return firstValueFrom(this.http.post<DocumentVendu>(this.url, document));
  }

  modifier(id: string, document: SaisieDocument): Promise<DocumentVendu> {
    return firstValueFrom(this.http.put<DocumentVendu>(`${this.url}/${id}`, document));
  }

  /** Il ne se met plus en stock et ne se vend plus ; rien n'est effacé. */
  retirer(id: string): Promise<DocumentVendu> {
    return firstValueFrom(this.http.post<DocumentVendu>(`${this.url}/${id}/retrait`, {}));
  }

  remettreEnVente(id: string): Promise<DocumentVendu> {
    return firstValueFrom(this.http.post<DocumentVendu>(`${this.url}/${id}/remise-en-vente`, {}));
  }

  mettreEnStock(id: string, siteId: string, quantite: number): Promise<DocumentVendu> {
    return firstValueFrom(this.http.post<DocumentVendu>(`${this.url}/${id}/stock`, { siteId, quantite }));
  }

  /** Les exemplaires vendus, remis et à remettre, site par site. */
  sorties(id: string): Promise<SortiesSite[]> {
    return firstValueFrom(this.http.get<SortiesSite[]>(`${this.url}/${id}/sorties`));
  }

  /** Les 100 derniers mouvements, du plus récent au plus ancien. */
  mouvements(id: string, siteId: string | null): Promise<MouvementStock[]> {
    const params = siteId ? new HttpParams().set('siteId', siteId) : undefined;
    return firstValueFrom(this.http.get<MouvementStock[]>(`${this.url}/${id}/mouvements`, { params }));
  }
}
