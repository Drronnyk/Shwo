import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ApprenantAEncaisser, FiltresEncaissements, Niveau, PageEncaissements } from '../modeles';
import { URL_API } from './configuration';

/**
 * Les appels de /api/encaissements : le journal des paiements et l'assistant d'encaissement.
 * Le paiement lui-même passe par InscriptionsApi.encaisser : il appartient à l'inscription.
 */
@Injectable({ providedIn: 'root' })
export class EncaissementsApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(URL_API)}/encaissements`;

  /** Seuls les filtres renseignés partent dans l'adresse. */
  lister(filtres: FiltresEncaissements): Promise<PageEncaissements> {
    const params: Record<string, string> = {};
    for (const [cle, valeur] of Object.entries(filtres)) {
      if (valeur !== undefined && valeur !== null && valeur !== '') {
        params[cle] = String(valeur);
      }
    }
    return firstValueFrom(this.http.get<PageEncaissements>(this.url, { params }));
  }

  aEncaisser(siteId: string, langueId: string, niveau: Niveau): Promise<ApprenantAEncaisser[]> {
    return firstValueFrom(
      this.http.get<ApprenantAEncaisser[]>(`${this.url}/a-encaisser`, { params: { siteId, langueId, niveau } }),
    );
  }
}
