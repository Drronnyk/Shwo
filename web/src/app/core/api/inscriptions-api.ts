import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Inscription, NouveauPaiement, PaiementEnregistre, Recu } from '../modeles';
import { URL_API } from './configuration';

/** Les appels de /api/inscriptions : le dossier, les paiements et les reçus. */
@Injectable({ providedIn: 'root' })
export class InscriptionsApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(URL_API)}/inscriptions`;

  /** Renvoie l'identifiant de la nouvelle inscription. dateDebut au format « 2027-01-10 », ou aujourd'hui si absente. */
  inscrire(apprenantId: string, tarifId: string, dateDebut: string | null): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.url, { apprenantId, tarifId, dateDebut }));
  }

  obtenir(id: string): Promise<Inscription> {
    return firstValueFrom(this.http.get<Inscription>(`${this.url}/${id}`));
  }

  encaisser(id: string, paiement: NouveauPaiement): Promise<PaiementEnregistre> {
    return firstValueFrom(this.http.post<PaiementEnregistre>(`${this.url}/${id}/paiements`, paiement));
  }

  recu(id: string, paiementId: string): Promise<Recu> {
    return firstValueFrom(this.http.get<Recu>(`${this.url}/${id}/paiements/${paiementId}/recu`));
  }
}
