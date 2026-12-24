import { Injectable, inject } from '@angular/core';
import { Connexion, estSansReponse } from './connexion';

/** Laisse au serveur le temps de finir un envoi reçu juste avant la coupure. */
export const DELAI_SECONDE_LECTURE_MS = 2_000;

/** Un envoi d'argent dont on veut connaître le sort, même si la connexion se coupe avant la réponse. */
export interface EnvoiAVerifier<Element extends { id: string }, Resultat> {
  /** Les paiements (ou ventes) déjà enregistrés. `attendre` : patienter jusqu'au retour de la connexion. */
  lire(attendre: boolean): Promise<Element[]>;
  envoyer(): Promise<Resultat>;
  /** Vrai si cet élément est bien celui qu'on a envoyé. */
  estLeMeme(element: Element): boolean;
  /** Ce que l'API aurait répondu pour cet élément. */
  retrouver(element: Element): Resultat | Promise<Resultat>;
  /** Appelé quand la connexion se coupe pendant l'envoi, avant la vérification. */
  interrompu(): void;
}

/** L'envoi n'est pas arrivé au serveur : on peut recommencer sans risque. */
export class EnvoiPerdu extends Error {}

/**
 * Envoie une seule fois. Si la réponse se perd dans une coupure, relit le dossier au retour : l'envoi qui y figure est
 * rendu comme un succès, sinon EnvoiPerdu. On n'encaisse donc jamais deux fois en recommençant.
 */
@Injectable({ providedIn: 'root' })
export class EnvoiVerifie {
  private readonly connexion = inject(Connexion);

  async executer<E extends { id: string }, R>(envoi: EnvoiAVerifier<E, R>): Promise<R> {
    // Lus avant l'envoi : deux paiements identiques le même jour ne doivent pas être confondus.
    const connus = new Set((await envoi.lire(false)).map((e) => e.id));
    try {
      return await envoi.envoyer();
    } catch (erreur) {
      if (!estSansReponse(erreur)) throw erreur;
      envoi.interrompu();
    }

    const chercher = async () => (await this.lireAuRetour(envoi)).find((e) => !connus.has(e.id) && envoi.estLeMeme(e));
    let trouve = await chercher();
    if (!trouve) {
      await new Promise((r) => setTimeout(r, DELAI_SECONDE_LECTURE_MS));
      trouve = await chercher();
    }
    if (!trouve) throw new EnvoiPerdu();
    return envoi.retrouver(trouve);
  }

  /** La connexion peut se recouper pendant la vérification : on attend à nouveau, sans jamais conclure trop tôt. */
  private async lireAuRetour<E extends { id: string }, R>(envoi: EnvoiAVerifier<E, R>): Promise<E[]> {
    for (;;) {
      await this.connexion.retour();
      try {
        return await envoi.lire(true);
      } catch (erreur) {
        if (!estSansReponse(erreur)) throw erreur;
      }
    }
  }
}
