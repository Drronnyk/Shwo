import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
  ApercuLangue, CaseGrille, EnseignantLangue, Langue, Niveau, NiveauLangue, ParametresCentre, SaisieLangue,
  StatistiquesLangue, Tarif,
} from '../modeles';
import { URL_API } from './configuration';

/** Les appels de l'onglet Langues : le directeur paramètre, la secrétaire consulte son site. */
@Injectable({ providedIn: 'root' })
export class LanguesApi {
  private readonly http = inject(HttpClient);
  private readonly racine = inject(URL_API);
  private readonly url = `${this.racine}/langues`;

  /** Renvoie l'identifiant de la nouvelle langue. */
  creer(saisie: SaisieLangue): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.url, saisie));
  }

  modifier(id: string, saisie: SaisieLangue): Promise<Langue> {
    const { nom, drapeau, couleur, description, nombreEcheances } = saisie;
    return firstValueFrom(this.http.put<Langue>(`${this.url}/${id}`, { nom, drapeau, couleur, description, nombreEcheances }));
  }

  definirNiveaux(id: string, niveaux: NiveauLangue[]): Promise<Langue> {
    return firstValueFrom(this.http.put<Langue>(`${this.url}/${id}/niveaux`, { niveaux }));
  }

  /** Ouvre (ou ferme) la langue sur un site. */
  changerOuverture(id: string, siteId: string, ouverte: boolean): Promise<Langue> {
    const adresse = `${this.url}/${id}/sites/${siteId}`;
    return firstValueFrom(ouverte ? this.http.put<Langue>(adresse, {}) : this.http.delete<Langue>(adresse));
  }

  definirGrille(id: string, cases: CaseGrille[]): Promise<Tarif[]> {
    return firstValueFrom(this.http.put<Tarif[]>(`${this.url}/${id}/tarifs`, { cases }));
  }

  /** siteId absent : tous les sites (le serveur impose le sien à une secrétaire). */
  apercu(siteId: string | null): Promise<ApercuLangue[]> {
    const params: Record<string, string> = siteId ? { siteId } : {};
    return firstValueFrom(this.http.get<ApercuLangue[]>(`${this.url}/apercu`, { params }));
  }

  statistiques(id: string, siteId: string | null): Promise<StatistiquesLangue> {
    const params: Record<string, string> = siteId ? { siteId } : {};
    return firstValueFrom(this.http.get<StatistiquesLangue>(`${this.url}/${id}/statistiques`, { params }));
  }

  enseignants(id: string): Promise<EnseignantLangue[]> {
    return firstValueFrom(this.http.get<EnseignantLangue[]>(`${this.url}/${id}/enseignants`));
  }

  definirNiveauxEnseignant(id: string, membreId: string, niveaux: Niveau[]): Promise<EnseignantLangue> {
    return firstValueFrom(this.http.put<EnseignantLangue>(`${this.url}/${id}/enseignants/${membreId}`, { niveaux }));
  }

  parametres(): Promise<ParametresCentre> {
    return firstValueFrom(this.http.get<ParametresCentre>(`${this.racine}/parametres`));
  }

  modifierFraisInscription(fraisInscription: number): Promise<ParametresCentre> {
    return firstValueFrom(this.http.put<ParametresCentre>(`${this.racine}/parametres/frais-inscription`, { fraisInscription }));
  }
}
