import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Apprenant, ApprenantEnregistre, FiltresApprenants, InscriptionResume, NouvelApprenant, PageApprenants } from '../modeles';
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

  /** Une page de la liste d'un site, avec les indicateurs. Les filtres vides ne sont pas envoyés. */
  lister(filtres: FiltresApprenants): Promise<PageApprenants> {
    const params: Record<string, string> = {};
    for (const [cle, valeur] of Object.entries(filtres)) {
      if (valeur !== undefined && valeur !== null && valeur !== '') {
        params[cle] = String(valeur);
      }
    }
    return firstValueFrom(this.http.get<PageApprenants>(`${this.url}/liste`, { params }));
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
