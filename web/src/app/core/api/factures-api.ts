import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { EmetteurFactures, Facture, ReglementFacture } from '../modeles';
import { URL_API } from './configuration';

/** Les factures d'abonnement à Shwo. Celles du centre restent lisibles même quand son abonnement est terminé. */
@Injectable({ providedIn: 'root' })
export class FacturesApi {
  private readonly http = inject(HttpClient);
  private readonly api = inject(URL_API);

  deMonCentre(): Promise<Facture[]> {
    return firstValueFrom(this.http.get<Facture[]>(`${this.api}/centre/factures`));
  }

  pdfDeMonCentre(id: string): Promise<Blob> {
    return firstValueFrom(this.http.get(`${this.api}/centre/factures/${id}/pdf`, { responseType: 'blob' }));
  }

  /** Tout ce qui suit est réservé à l'administrateur de la plateforme. */
  toutes(): Promise<Facture[]> {
    return firstValueFrom(this.http.get<Facture[]>(`${this.api}/plateforme/factures`));
  }

  pdf(id: string): Promise<Blob> {
    return firstValueFrom(this.http.get(`${this.api}/plateforme/factures/${id}/pdf`, { responseType: 'blob' }));
  }

  /** Débloque le centre et ouvre le mois suivant. Renvoie toutes les factures à jour. */
  regler(id: string, reglement: ReglementFacture): Promise<Facture[]> {
    return firstValueFrom(this.http.post<Facture[]>(`${this.api}/plateforme/factures/${id}/reglement`, reglement));
  }

  emetteur(): Promise<EmetteurFactures> {
    return firstValueFrom(this.http.get<EmetteurFactures>(`${this.api}/plateforme/emetteur-factures`));
  }

  modifierEmetteur(emetteur: EmetteurFactures): Promise<EmetteurFactures> {
    return firstValueFrom(this.http.put<EmetteurFactures>(`${this.api}/plateforme/emetteur-factures`, emetteur));
  }
}
