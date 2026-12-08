import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Apprenant, ApprenantEnregistre, InscriptionResume, NouvelApprenant } from '../modeles';
import { URL_API } from './configuration';

/** Les appels de /api/apprenants. */
@Injectable({ providedIn: 'root' })
export class ApprenantsApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(URL_API)}/apprenants`;

  /** Par nom, prénom ou téléphone. Le back exige au moins 2 caractères et renvoie 20 résultats au plus. */
  rechercher(texte: string): Promise<Apprenant[]> {
    return firstValueFrom(this.http.get<Apprenant[]>(this.url, { params: { q: texte } }));
  }

  obtenir(id: string): Promise<Apprenant> {
    return firstValueFrom(this.http.get<Apprenant>(`${this.url}/${id}`));
  }

  enregistrer(apprenant: NouvelApprenant): Promise<ApprenantEnregistre> {
    return firstValueFrom(this.http.post<ApprenantEnregistre>(this.url, apprenant));
  }

  inscriptions(id: string): Promise<InscriptionResume[]> {
    return firstValueFrom(this.http.get<InscriptionResume[]>(`${this.url}/${id}/inscriptions`));
  }
}
