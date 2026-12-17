import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ChangementPoste, CompteMembre, FiltresPersonnel, MembrePersonnel, ModificationMembre, NouveauMembre, PagePersonnel } from '../modeles';
import { URL_API } from './configuration';

/** Les appels de /api/personnel, réservés au directeur. */
@Injectable({ providedIn: 'root' })
export class PersonnelApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(URL_API)}/personnel`;

  /** Une page de la liste d'un site (directeurs compris), avec les indicateurs. Les filtres vides ne sont pas envoyés. */
  lister(filtres: FiltresPersonnel): Promise<PagePersonnel> {
    const params: Record<string, string> = {};
    for (const [cle, valeur] of Object.entries(filtres)) {
      if (valeur !== undefined && valeur !== null && valeur !== '') {
        params[cle] = String(valeur);
      }
    }
    return firstValueFrom(this.http.get<PagePersonnel>(`${this.url}/liste`, { params }));
  }

  obtenir(id: string): Promise<MembrePersonnel> {
    return firstValueFrom(this.http.get<MembrePersonnel>(`${this.url}/${id}`));
  }

  enregistrer(membre: NouveauMembre): Promise<MembrePersonnel> {
    return firstValueFrom(this.http.post<MembrePersonnel>(this.url, membre));
  }

  modifier(id: string, fiche: ModificationMembre): Promise<MembrePersonnel> {
    return firstValueFrom(this.http.put<MembrePersonnel>(`${this.url}/${id}`, fiche));
  }

  changerDePoste(id: string, poste: ChangementPoste): Promise<MembrePersonnel> {
    return firstValueFrom(this.http.put<MembrePersonnel>(`${this.url}/${id}/poste`, poste));
  }

  /** Désactive (actif = false) ou réactive un membre. 409 s'il est déjà dans cet état. */
  changerActivation(id: string, actif: boolean): Promise<MembrePersonnel> {
    return firstValueFrom(this.http.post<MembrePersonnel>(`${this.url}/${id}/${actif ? 'reactivation' : 'desactivation'}`, {}));
  }

  /** L'onglet Compte : le statut du compte de connexion, et l'adresse à proposer pour l'invitation. */
  compte(id: string): Promise<CompteMembre> {
    return firstValueFrom(this.http.get<CompteMembre>(`${this.url}/${id}/compte`));
  }

  /** Envoie (ou renvoie) l'invitation à créer son mot de passe. L'adresse devient celle de la fiche. */
  inviter(id: string, email: string): Promise<CompteMembre> {
    return firstValueFrom(this.http.post<CompteMembre>(`${this.url}/${id}/invitation`, { email }));
  }
}
