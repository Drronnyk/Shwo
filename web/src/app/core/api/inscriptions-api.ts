import { HttpClient, HttpContext } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
  FiltresInscriptions, Inscription, NouveauPaiement, NouvelleVente, PageInscriptions, PaiementEnregistre, Recu, RecuVente,
  VenteEnregistree,
} from '../modeles';
import { ATTENDRE_LE_RETOUR } from '../connexion';
import { URL_API } from './configuration';

/** Les appels de /api/inscriptions : le registre, le dossier, les paiements, les reçus et le cycle de vie. */
/** Un reçu de paiement ou de vente : la partie de l'adresse qui les distingue. */
export type NatureRecu = 'paiements' | 'ventes';

@Injectable({ providedIn: 'root' })
export class InscriptionsApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(URL_API)}/inscriptions`;

  /**
   * Inscrit à une session, qui fixe le cours, les dates et le prix. Renvoie l'identifiant de la nouvelle inscription.
   */
  inscrire(apprenantId: string, sessionId: string): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.url, { apprenantId, sessionId }));
  }

  /** Le registre du site ; seuls les filtres renseignés partent dans l'adresse. */
  lister(filtres: FiltresInscriptions): Promise<PageInscriptions> {
    const params: Record<string, string> = {};
    for (const [cle, valeur] of Object.entries(filtres)) {
      if (valeur !== undefined && valeur !== null && valeur !== '') {
        params[cle] = String(valeur);
      }
    }
    return firstValueFrom(this.http.get<PageInscriptions>(this.url, { params }));
  }

  /** Débute le niveau suivant d'un niveau fini et soldé, dans la session choisie ; renvoie la nouvelle inscription. */
  niveauSuivant(id: string, sessionId: string): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.url}/${id}/niveau-suivant`, { sessionId }));
  }

  /** Passe à une autre session du même cours, aux mêmes dates : du matin au soir. Les paiements restent. */
  changerCreneau(id: string, sessionId: string): Promise<Inscription> {
    return firstValueFrom(this.http.post<Inscription>(`${this.url}/${id}/creneau`, { sessionId }));
  }

  /** Une pause : ce qui est dû ne change pas. */
  suspendre(id: string): Promise<Inscription> {
    return firstValueFrom(this.http.post<Inscription>(`${this.url}/${id}/suspension`, {}));
  }

  reprendre(id: string): Promise<Inscription> {
    return firstValueFrom(this.http.post<Inscription>(`${this.url}/${id}/reprise`, {}));
  }

  /** L'arrêt définitif, à la date donnée (aujourd'hui si absente). Les sommes dues restent à payer. */
  terminer(id: string, dateFin: string | null): Promise<Inscription> {
    return firstValueFrom(this.http.post<Inscription>(`${this.url}/${id}/fin`, { dateFin }));
  }

  /** Pour une inscription faite par erreur : plus rien n'est dû. Refusé tant qu'un paiement est valide ou un livre remis. */
  annuler(id: string, motif: string): Promise<Inscription> {
    return firstValueFrom(this.http.post<Inscription>(`${this.url}/${id}/annulation`, { motif }));
  }

  /** `attendreLeRetour: false` : pendant une coupure, échoue tout de suite au lieu d'attendre la connexion. */
  obtenir(id: string, { attendreLeRetour = true } = {}): Promise<Inscription> {
    const context = new HttpContext().set(ATTENDRE_LE_RETOUR, attendreLeRetour);
    return firstValueFrom(this.http.get<Inscription>(`${this.url}/${id}`, { context }));
  }

  encaisser(id: string, paiement: NouveauPaiement): Promise<PaiementEnregistre> {
    return firstValueFrom(this.http.post<PaiementEnregistre>(`${this.url}/${id}/paiements`, paiement));
  }

  /** Le paiement reste visible avec son motif ; ce qu'il réglait est de nouveau dû. */
  annulerPaiement(id: string, paiementId: string, motif: string): Promise<Inscription> {
    return firstValueFrom(this.http.post<Inscription>(`${this.url}/${id}/paiements/${paiementId}/annulation`, { motif }));
  }

  recu(id: string, paiementId: string): Promise<Recu> {
    return firstValueFrom(this.http.get<Recu>(`${this.url}/${id}/paiements/${paiementId}/recu`));
  }

  /** Vend un document payé comptant : les exemplaires sortent aussitôt du stock du site de l'inscription. */
  vendre(id: string, vente: NouvelleVente): Promise<VenteEnregistree> {
    return firstValueFrom(this.http.post<VenteEnregistree>(`${this.url}/${id}/ventes`, vente));
  }

  /** La vente reste visible avec son motif ; les exemplaires reviennent en stock. */
  annulerVente(id: string, venteId: string, motif: string): Promise<Inscription> {
    return firstValueFrom(this.http.post<Inscription>(`${this.url}/${id}/ventes/${venteId}/annulation`, { motif }));
  }

  /** Donne un livre compris dans les frais : rien à encaisser, un exemplaire sort du stock du site. */
  remettreLivre(id: string, livreId: string): Promise<Inscription> {
    return firstValueFrom(this.http.post<Inscription>(`${this.url}/${id}/livres/${livreId}/remise`, {}));
  }

  /** Le livre redevient à remettre et l'exemplaire revient en stock. */
  annulerRemise(id: string, livreId: string): Promise<Inscription> {
    return firstValueFrom(this.http.delete<Inscription>(`${this.url}/${id}/livres/${livreId}/remise`));
  }

  recuVente(id: string, venteId: string): Promise<RecuVente> {
    return firstValueFrom(this.http.get<RecuVente>(`${this.url}/${id}/ventes/${venteId}/recu`));
  }

  /** Le reçu mis en page dans le style du centre : le PDF à télécharger, ou la même feuille en image. */
  fichierRecu(id: string, nature: NatureRecu, operationId: string, format: 'pdf' | 'image'): Promise<Blob> {
    return firstValueFrom(this.http.get(`${this.url}/${id}/${nature}/${operationId}/recu/${format}`, { responseType: 'blob' }));
  }
}
