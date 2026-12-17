import { InjectionToken } from '@angular/core';

/**
 * Le strict nécessaire de « Google Identity Services », la bibliothèque officielle du bouton
 * « Se connecter avec Google ». On n'en déclare que ce que Shwo utilise.
 * https://developers.google.com/identity/gsi/web/reference/js-reference
 */
export interface ConfigurationBoutonGoogle {
  client_id: string;
  /** Appelé après le choix du compte : `credential` est le jeton d'identité signé par Google. */
  callback: (reponse: { credential: string }) => void;
  /** Jamais de connexion automatique : au guichet, l'ordinateur est partagé. */
  auto_select: boolean;
  ux_mode: 'popup';
  cancel_on_tap_outside: boolean;
}

export interface OptionsBoutonGoogle {
  type: 'standard';
  theme: 'outline' | 'filled_black';
  size: 'large';
  text: 'signin_with';
  shape: 'pill';
  locale: string;
  width: number;
}

export interface IdentiteGoogleApi {
  initialize(configuration: ConfigurationBoutonGoogle): void;
  renderButton(element: HTMLElement, options: OptionsBoutonGoogle): void;
}

const SCRIPT_GOOGLE = 'https://accounts.google.com/gsi/client';

let chargement: Promise<IdentiteGoogleApi> | null = null;

/** Charge le script de Google une seule fois, et seulement quand le bouton doit vraiment s'afficher. */
export function chargerScriptGoogle(): Promise<IdentiteGoogleApi> {
  chargement ??= new Promise<IdentiteGoogleApi>((resoudre, rejeter) => {
    const script = document.createElement('script');
    script.src = SCRIPT_GOOGLE;
    script.async = true;
    script.onload = () => {
      const api = (window as { google?: { accounts?: { id?: IdentiteGoogleApi } } }).google?.accounts?.id;
      if (api) {
        resoudre(api);
      } else {
        rejeter(new Error('Le script de Google est chargé, mais incomplet.'));
      }
    };
    script.onerror = () => rejeter(new Error('Le script de Google ne se charge pas.'));
    document.head.appendChild(script);
  }).catch((erreur: unknown) => {
    chargement = null; // on retentera au prochain affichage de la page
    throw erreur;
  });
  return chargement;
}

/** Remplacé dans les tests par un faux Google : aucun appel réseau vers Google. */
export const CHARGEUR_GOOGLE = new InjectionToken<() => Promise<IdentiteGoogleApi>>('CHARGEUR_GOOGLE', {
  providedIn: 'root',
  factory: () => chargerScriptGoogle,
});
