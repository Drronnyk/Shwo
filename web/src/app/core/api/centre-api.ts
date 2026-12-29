import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { AbonnementCentre, CentrePlateforme, EtapesDeDemarrage, InvitationRenvoyee, MentionsLegales, ModePaiement, ModificationCentre, NouveauCentre, ParametresCentre, SaisieAbonnement, StyleRecu, UsageForfait } from '../modeles';
import { URL_API } from './configuration';

/** Les appels de /api/centre : le centre de la personne connectée (onglet Paramètres, en-tête des reçus). */
@Injectable({ providedIn: 'root' })
export class CentreApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(URL_API)}/centre`;

  obtenir(): Promise<ParametresCentre> {
    return firstValueFrom(this.http.get<ParametresCentre>(this.url));
  }

  /** Le forfait du centre et son échéance, pour le directeur. Null : le centre n'a pas d'abonnement (204). */
  abonnement(): Promise<AbonnementCentre | null> {
    return firstValueFrom(this.http.get<AbonnementCentre | null>(`${this.url}/abonnement`));
  }

  /** Ce que le centre utilise de son forfait, pour le directeur. Vide : pas d'abonnement, donc pas de limite. */
  usage(): Promise<UsageForfait[]> {
    return firstValueFrom(this.http.get<UsageForfait[]>(`${this.url}/abonnement/usage`));
  }

  /** Ce qui est réglé dans un nouveau centre, et ce qui reste à faire. */
  demarrage(): Promise<EtapesDeDemarrage> {
    return firstValueFrom(this.http.get<EtapesDeDemarrage>(`${this.url}/demarrage`));
  }

  modifier(modification: ModificationCentre): Promise<ParametresCentre> {
    return firstValueFrom(this.http.put<ParametresCentre>(this.url, modification));
  }

  modifierMentionsLegales(mentions: MentionsLegales): Promise<ParametresCentre> {
    return firstValueFrom(this.http.put<ParametresCentre>(`${this.url}/mentions-legales`, mentions));
  }

  /** Null : le centre reprend le texte de Shwo. */
  modifierMessageRelance(message: string | null): Promise<ParametresCentre> {
    return firstValueFrom(this.http.put<ParametresCentre>(`${this.url}/relances/message`, { message }));
  }

  choisirStyleRecu(style: StyleRecu): Promise<ParametresCentre> {
    return firstValueFrom(this.http.put<ParametresCentre>(`${this.url}/recu/style`, { style }));
  }

  /** L'image d'un reçu d'exemple, avec un style et des mentions pas encore enregistrés. */
  apercuRecu(style: StyleRecu, mentionsRecu: string | null): Promise<Blob> {
    return firstValueFrom(this.http.post(`${this.url}/recu/apercu`, { style, mentionsRecu }, { responseType: 'blob' }));
  }

  choisirModesPaiement(modes: ModePaiement[]): Promise<ParametresCentre> {
    return firstValueFrom(this.http.put<ParametresCentre>(`${this.url}/modes-paiement`, { modes }));
  }

  /**
   * L'image du logo. Elle est lue par HttpClient, et non par un simple <img src>, parce qu'elle exige le jeton :
   * le logo d'un centre n'est servi qu'à son personnel.
   */
  logo(): Promise<Blob> {
    return firstValueFrom(this.http.get(`${this.url}/logo`, { responseType: 'blob' }));
  }

  importerLogo(fichier: File): Promise<ParametresCentre> {
    const formulaire = new FormData();
    formulaire.append('fichier', fichier, fichier.name);
    return firstValueFrom(this.http.put<ParametresCentre>(`${this.url}/logo`, formulaire));
  }

  retirerLogo(): Promise<ParametresCentre> {
    return firstValueFrom(this.http.delete<ParametresCentre>(`${this.url}/logo`));
  }
}

/** Les appels de /api/plateforme : les centres clients, pour l'administrateur de la plateforme seulement. */
@Injectable({ providedIn: 'root' })
export class PlateformeApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(URL_API)}/plateforme/centres`;

  lister(): Promise<CentrePlateforme[]> {
    return firstValueFrom(this.http.get<CentrePlateforme[]>(this.url));
  }

  /** Ouvre le centre et invite son directeur. « emailEnvoye » est faux si l'invitation n'est pas partie : à renvoyer. */
  creer(centre: NouveauCentre): Promise<{ centreId: string; directeurId: string; emailEnvoye: boolean }> {
    return firstValueFrom(this.http.post<{ centreId: string; directeurId: string; emailEnvoye: boolean }>(this.url, centre));
  }

  renvoyerInvitation(id: string, email: string): Promise<InvitationRenvoyee> {
    return firstValueFrom(this.http.post<InvitationRenvoyee>(`${this.url}/${id}/invitation`, { email }));
  }

  definirAbonnement(id: string, saisie: SaisieAbonnement): Promise<CentrePlateforme> {
    return firstValueFrom(this.http.put<CentrePlateforme>(`${this.url}/${id}/abonnement`, saisie));
  }

  suspendre(id: string): Promise<CentrePlateforme> {
    return firstValueFrom(this.http.post<CentrePlateforme>(`${this.url}/${id}/suspension`, {}));
  }

  reactiver(id: string): Promise<CentrePlateforme> {
    return firstValueFrom(this.http.post<CentrePlateforme>(`${this.url}/${id}/reactivation`, {}));
  }
}
