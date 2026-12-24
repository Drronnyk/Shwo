/// <reference types="google.maps" />
import { Injectable, signal } from '@angular/core';

export type ApiCartes = typeof google.maps;

const SCRIPT = 'https://maps.googleapis.com/maps/api/js';
const RAPPEL = 'shwoCartesGooglePretes';

/**
 * Le script de Google Maps, chargé une seule fois et seulement quand une carte s'ouvre.
 * https://developers.google.com/maps/documentation/javascript/load-maps-js-api
 */
@Injectable({ providedIn: 'root' })
export class GoogleCartes {
  private chargement: Promise<ApiCartes> | null = null;

  /** Google a refusé la clé (fausse, mal restreinte, sans facturation…). Il faut recharger la page pour réessayer. */
  readonly refusee = signal(false);

  charger(cle: string): Promise<ApiCartes> {
    this.chargement ??= new Promise<ApiCartes>((resoudre, rejeter) => {
      const global = window as unknown as Record<string, unknown>;
      global[RAPPEL] = () => resoudre(google.maps);
      // Le nom est imposé par Google, qui n'annonce le refus qu'ici, après avoir chargé le script sans erreur.
      global['gm_authFailure'] = () => this.refusee.set(true);

      const script = document.createElement('script');
      script.src = `${SCRIPT}?${new URLSearchParams({ key: cle, v: 'quarterly', loading: 'async', language: 'fr', region: 'CM', callback: RAPPEL })}`;
      script.async = true;
      script.onerror = () => rejeter(new Error('Le script de Google Maps ne se charge pas.'));
      document.head.appendChild(script);
    }).catch((erreur: unknown) => {
      this.chargement = null; // on retentera à la prochaine ouverture d'une carte
      throw erreur;
    });
    return this.chargement;
  }
}
