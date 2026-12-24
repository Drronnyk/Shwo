import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Examen, SaisieExamen } from '../modeles';
import { URL_API } from './configuration';

/** /api/examens : le catalogue des certifications. Le directeur le tient, le secrétariat le lit. */
@Injectable({ providedIn: 'root' })
export class ExamensApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(URL_API)}/examens`;

  lister(): Promise<Examen[]> {
    return firstValueFrom(this.http.get<Examen[]>(this.url));
  }

  creer(examen: SaisieExamen): Promise<Examen> {
    return firstValueFrom(this.http.post<Examen>(this.url, examen));
  }

  /** La langue et le niveau ne changent pas : des sessions les ont déjà repris. */
  modifier(id: string, examen: Pick<SaisieExamen, 'nom' | 'organisme'>): Promise<Examen> {
    return firstValueFrom(this.http.put<Examen>(`${this.url}/${id}`, examen));
  }

  /** Plus de nouvelles préparations ; celles qui sont ouvertes continuent. */
  retirer(id: string): Promise<Examen> {
    return firstValueFrom(this.http.post<Examen>(`${this.url}/${id}/retrait`, {}));
  }

  remettre(id: string): Promise<Examen> {
    return firstValueFrom(this.http.post<Examen>(`${this.url}/${id}/remise`, {}));
  }
}
