import { Injectable, inject, signal } from '@angular/core';
import { CentreApi } from './api/centre-api';
import { ParametresCentre } from './modeles';

/**
 * Le logo du centre, prêt à afficher dans un <img>. Il est lu avec le jeton (HttpClient), puis transformé
 * en adresse locale (blob:). On ne le relit que s'il a changé : un autre centre, ou un nouvel import.
 */
@Injectable({ providedIn: 'root' })
export class LogoCentre {
  private readonly api = inject(CentreApi);
  private cle: string | null = null;

  /** Null : pas de logo, on affiche celui de Shwo. */
  readonly url = signal<string | null>(null);

  async suivre(centre: Pick<ParametresCentre, 'id' | 'aLogo' | 'logoModifieLe'> | null): Promise<void> {
    const cle = centre?.aLogo ? `${centre.id}:${centre.logoModifieLe}` : null;
    if (cle === this.cle) {
      return;
    }

    this.cle = cle;
    this.liberer();
    if (!cle) {
      return;
    }

    try {
      const image = await this.api.logo();
      // Entre-temps, un autre logo a pu être demandé : on ne garde que le dernier.
      if (this.cle === cle) {
        this.url.set(URL.createObjectURL(image));
      }
    } catch {
      // Sans logo lisible, les reçus gardent celui de Shwo : rien de bloquant.
    }
  }

  private liberer(): void {
    const url = this.url();
    if (url) {
      URL.revokeObjectURL(url);
    }
    this.url.set(null);
  }
}
