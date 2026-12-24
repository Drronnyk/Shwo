import { Injectable, effect, inject } from '@angular/core';
import { PhotosApi, SujetPhoto } from './api/photos-api';
import { Session } from './session';

/** Au-delà, on oublie les plus anciennes : une longue journée de guichet ne doit pas remplir la mémoire. */
const PHOTOS_GARDEES = 150;

/**
 * Les photos déjà lues, prêtes pour un <img>. Comme le logo, elles exigent le jeton : on les lit par HttpClient,
 * puis on en fait des adresses locales (blob:). Une photo affichée dans la liste et dans la fiche n'est lue qu'une fois.
 */
@Injectable({ providedIn: 'root' })
export class PhotosFiches {
  private readonly api = inject(PhotosApi);
  private readonly session = inject(Session);
  private readonly lues = new Map<string, Promise<string | null>>();

  constructor() {
    // Un poste partagé : les visages vus par l'un ne restent pas en mémoire pour le suivant.
    let compte = this.session.utilisateur()?.id;
    effect(() => {
      const actuel = this.session.utilisateur()?.id;
      if (actuel !== compte) {
        compte = actuel;
        [...this.lues.keys()].forEach((cle) => this.oublier(cle));
      }
    });
  }

  /** Null si la photo est illisible : la fiche garde alors ses initiales ou son drapeau. */
  adresse(sujet: SujetPhoto, id: string, version: string): Promise<string | null> {
    const cle = `${sujet}/${id}/${version}`;
    const lue = this.lues.get(cle);
    if (lue) {
      // Remise en fin de file : les plus anciennes sont celles qu'on n'a pas revues.
      this.lues.delete(cle);
      this.lues.set(cle, lue);
      return lue;
    }

    const lecture = this.api.lire(sujet, id, version).then(
      (image) => URL.createObjectURL(image),
      () => {
        this.lues.delete(cle); // Une coupure de réseau : on réessaiera au prochain affichage.
        return null;
      },
    );
    this.lues.set(cle, lecture);
    if (this.lues.size > PHOTOS_GARDEES) {
      this.oublier(this.lues.keys().next().value!);
    }
    return lecture;
  }

  private oublier(cle: string): void {
    void this.lues.get(cle)?.then((url) => url && URL.revokeObjectURL(url));
    this.lues.delete(cle);
  }
}
