import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { URL_API } from './configuration';

/** Les fiches qui portent une photo, telles qu'elles s'écrivent dans l'adresse de l'API. */
export type SujetPhoto = 'apprenants' | 'personnel' | 'examens' | 'documents';

/** /api/{fiches}/{id}/photo : la photo d'une fiche, avec les droits de cette fiche. */
@Injectable({ providedIn: 'root' })
export class PhotosApi {
  private readonly http = inject(HttpClient);
  private readonly racine = inject(URL_API);

  /** La version dans l'adresse évite que le navigateur ressorte l'ancienne image après un remplacement. */
  lire(sujet: SujetPhoto, id: string, version: string): Promise<Blob> {
    return firstValueFrom(this.http.get(this.url(sujet, id), { params: { v: version }, responseType: 'blob' }));
  }

  importer(sujet: SujetPhoto, id: string, fichier: File): Promise<{ photoModifieeLe: string | null }> {
    const formulaire = new FormData();
    formulaire.append('fichier', fichier, fichier.name);
    return firstValueFrom(this.http.put<{ photoModifieeLe: string | null }>(this.url(sujet, id), formulaire));
  }

  retirer(sujet: SujetPhoto, id: string): Promise<{ photoModifieeLe: string | null }> {
    return firstValueFrom(this.http.delete<{ photoModifieeLe: string | null }>(this.url(sujet, id)));
  }

  private url(sujet: SujetPhoto, id: string): string {
    return `${this.racine}/${sujet}/${id}/photo`;
  }
}
