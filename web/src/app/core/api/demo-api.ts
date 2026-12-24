import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { URL_API } from './configuration';

/** Le formulaire « Demander une démo » de la page d'accueil publique, ouvert sans compte. */
@Injectable({ providedIn: 'root' })
export class DemoApi {
  private readonly http = inject(HttpClient);
  private readonly url = inject(URL_API);

  /** L'équipe reçoit l'adresse par e-mail. Erreur HTTP 400 ou 429 si la demande n'a pas pu partir. */
  async demander(email: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${this.url}/demandes-demo`, { email }));
  }
}
