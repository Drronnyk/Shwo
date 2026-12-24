import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

export interface Ville {
  nom: string;
  latitude: number;
  longitude: number;
  /** Seulement quand le pays a plusieurs villes de ce nom. */
  region?: string;
}

type LigneVille = [nom: string, latitude: number, longitude: number, region?: string];

/**
 * Les villes d'un pays (GeoNames), servies avec le front : un fichier par pays, téléchargé au moment où on le choisit.
 * Voir scripts/generer-villes.mjs.
 */
@Injectable({ providedIn: 'root' })
export class Villes {
  private readonly http = inject(HttpClient);
  private readonly parPays = new Map<string, Promise<Ville[]>>();

  duPays(iso: string): Promise<Ville[]> {
    let villes = this.parPays.get(iso);
    if (!villes) {
      villes = firstValueFrom(this.http.get<LigneVille[]>(`villes/${iso}.json`)).then((lignes) =>
        lignes.map(([nom, latitude, longitude, region]) => ({ nom, latitude, longitude, region })),
      );
      this.parPays.set(iso, villes);
      // Une coupure ne doit pas priver de la liste jusqu'au prochain chargement de la page.
      villes.catch(() => this.parPays.delete(iso));
    }
    return villes;
  }
}
