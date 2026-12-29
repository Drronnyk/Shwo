import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
  Apprenant, ApprenantEnregistre, FiltresApprenants, InscriptionResume, ModificationApprenant, NouvelApprenant, PageApprenants,
} from '../modeles';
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

  /** Corrige la fiche (secrétariat). Renvoie la fiche telle qu'enregistrée : téléphone au format +237…. */
  modifier(id: string, fiche: ModificationApprenant): Promise<Apprenant> {
    return firstValueFrom(this.http.put<Apprenant>(`${this.url}/${id}`, fiche));
  }

  /** Archive l'apprenant (directeur) : il sort de la liste, rien n'est effacé. 409 s'il a un cours ou une dette. */
  archiver(id: string): Promise<Apprenant> {
    return firstValueFrom(this.http.post<Apprenant>(`${this.url}/${id}/archivage`, {}));
  }

  /** Remet un apprenant archivé dans la liste (directeur). 409 si la limite d'étudiants du forfait est atteinte. */
  remettre(id: string): Promise<Apprenant> {
    return firstValueFrom(this.http.delete<Apprenant>(`${this.url}/${id}/archivage`));
  }

  inscriptions(id: string): Promise<InscriptionResume[]> {
    return firstValueFrom(this.http.get<InscriptionResume[]>(`${this.url}/${id}/inscriptions`));
  }
}
