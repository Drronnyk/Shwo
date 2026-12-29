import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Acheteur, NouveauClient, NouvelleVenteComptoir, RecuVente, VenteEnregistree } from '../modeles';
import { URL_API } from './configuration';

/** /api/ventes : la vente d'un document au comptoir, sans inscription. */
@Injectable({ providedIn: 'root' })
export class VentesApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(URL_API)}/ventes`;

  /** Les apprenants et les clients du site, 20 au plus. Sans texte : les premiers par ordre alphabétique. */
  acheteurs(siteId: string, texte: string): Promise<Acheteur[]> {
    const params = new HttpParams({ fromObject: { siteId, ...(texte && { q: texte }) } });
    return firstValueFrom(this.http.get<Acheteur[]>(`${this.url}/acheteurs`, { params }));
  }

  enregistrerClient(client: NouveauClient): Promise<Acheteur> {
    return firstValueFrom(this.http.post<Acheteur>(`${this.url}/clients`, client));
  }

  /** Payé comptant : les exemplaires sortent aussitôt du stock du site. */
  vendre(vente: NouvelleVenteComptoir): Promise<VenteEnregistree> {
    return firstValueFrom(this.http.post<VenteEnregistree>(this.url, vente));
  }

  recu(id: string): Promise<RecuVente> {
    return firstValueFrom(this.http.get<RecuVente>(`${this.url}/${id}/recu`));
  }

  fichierRecu(id: string, format: 'pdf' | 'image'): Promise<Blob> {
    return firstValueFrom(this.http.get(`${this.url}/${id}/recu/${format}`, { responseType: 'blob' }));
  }

  /** La vente reste visible avec son motif ; les exemplaires reviennent en stock. */
  annuler(id: string, motif: string): Promise<RecuVente> {
    return firstValueFrom(this.http.post<RecuVente>(`${this.url}/${id}/annulation`, { motif }));
  }
}
