import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
  FiltresInscriptions, Inscription, Niveau, NouveauPaiement, NouvelleVente, PageInscriptions, PaiementEnregistre, Recu, RecuVente,
  VenteEnregistree,
} from '../modeles';
import { URL_API } from './configuration';

/** Les appels de /api/inscriptions : le registre, le dossier, les paiements, les reçus et le cycle de vie. */
@Injectable({ providedIn: 'root' })
export class InscriptionsApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(URL_API)}/inscriptions`;

  /**
   * Inscrit à une langue et un niveau : le prix vient de la grille du site de l'apprenant.
   * Renvoie l'identifiant de la nouvelle inscription. dateDebut au format « 2027-01-10 », ou aujourd'hui si absente.
   */
  inscrire(apprenantId: string, langueId: string, niveau: Niveau, dateDebut: string | null): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.url, { apprenantId, langueId, niveau, dateDebut }));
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

  /** Débute le niveau suivant d'un niveau fini et soldé ; renvoie l'identifiant de la nouvelle inscription. */
  niveauSuivant(id: string, dateDebut: string | null): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.url}/${id}/niveau-suivant`, { dateDebut }));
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

  obtenir(id: string): Promise<Inscription> {
    return firstValueFrom(this.http.get<Inscription>(`${this.url}/${id}`));
  }

  encaisser(id: string, paiement: NouveauPaiement): Promise<PaiementEnregistre> {
    return firstValueFrom(this.http.post<PaiementEnregistre>(`${this.url}/${id}/paiements`, paiement));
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

  recuVente(id: string, venteId: string): Promise<RecuVente> {
    return firstValueFrom(this.http.get<RecuVente>(`${this.url}/${id}/ventes/${venteId}/recu`));
  }
}
