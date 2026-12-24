import { Injectable, inject, signal } from '@angular/core';
import { CentreApi } from '../../core/api/centre-api';
import { lireProbleme } from '../../core/api/problemes';
import { LogoCentre } from '../../core/logo-centre';
import { MentionsLegales, ModePaiement, ModificationCentre, ParametresCentre, StyleRecu } from '../../core/modeles';

/**
 * Le centre tel que le serveur le connaît, partagé par toutes les sections des Paramètres.
 * Fourni par la page Paramètres : il est lu une fois en l'ouvrant, et passer d'une section à l'autre ne le relit pas.
 *
 * L'API n'a qu'une modification, qui reçoit tout le centre. Chaque section n'envoie que ses champs :
 * les autres sont repris du centre enregistré, pour qu'enregistrer les mentions n'efface pas l'adresse.
 */
@Injectable()
export class EtatParametres {
  private readonly api = inject(CentreApi);
  private readonly logo = inject(LogoCentre);

  readonly centre = signal<ParametresCentre | null>(null);
  readonly chargement = signal(true);
  readonly echecChargement = signal<string | null>(null);

  async charger(): Promise<void> {
    try {
      this.retenir(await this.api.obtenir());
    } catch (e) {
      this.echecChargement.set(lireProbleme(e).title);
    } finally {
      this.chargement.set(false);
    }
  }

  /** Enregistre ces champs, garde les autres tels qu'ils sont, et renvoie le centre à jour. Lance l'erreur HTTP. */
  async modifier(champs: Partial<ModificationCentre>): Promise<ParametresCentre> {
    const actuel = this.centre();
    if (!actuel) {
      throw new Error('Le centre n’est pas encore chargé.');
    }
    const { nom, adresse, telephone, email, mentionsRecu } = actuel;
    return this.retenir(await this.api.modifier({ nom, adresse, telephone, email, mentionsRecu, ...champs }));
  }

  async modifierMentionsLegales(mentions: MentionsLegales): Promise<ParametresCentre> {
    return this.retenir(await this.api.modifierMentionsLegales(mentions));
  }

  async modifierMessageRelance(message: string | null): Promise<ParametresCentre> {
    return this.retenir(await this.api.modifierMessageRelance(message));
  }

  async choisirStyleRecu(style: StyleRecu): Promise<ParametresCentre> {
    return this.retenir(await this.api.choisirStyleRecu(style));
  }

  async choisirModesPaiement(modes: ModePaiement[]): Promise<ParametresCentre> {
    return this.retenir(await this.api.choisirModesPaiement(modes));
  }

  async importerLogo(fichier: File): Promise<ParametresCentre> {
    return this.retenir(await this.api.importerLogo(fichier));
  }

  async retirerLogo(): Promise<ParametresCentre> {
    return this.retenir(await this.api.retirerLogo());
  }

  private retenir(centre: ParametresCentre): ParametresCentre {
    this.centre.set(centre);
    void this.logo.suivre(centre);
    return centre;
  }
}
