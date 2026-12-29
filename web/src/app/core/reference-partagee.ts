import { DestroyRef, Signal, inject, signal } from '@angular/core';
import { FormControl } from '@angular/forms';
import { Probleme } from './api/problemes';

/** Le refus de l'API quand la référence a déjà payé pour une autre personne : on peut continuer, une fois confirmé. */
const CODE = 'reference-partagee';

export interface ReferencePartagee {
  /** L'avertissement à montrer ; null tant qu'il n'y a rien à confirmer. */
  avertissement: Signal<string | null>;
  /** Vrai si ce problème se confirme : l'avertissement s'affiche, et le prochain envoi passera. */
  aConfirmer(probleme: Probleme): boolean;
}

/**
 * Un seul transfert pour deux personnes (un parent, deux enfants) : un avertissement dans le formulaire, puis
 * « Encaisser quand même ». Une autre référence ou un autre mode de paiement annule la confirmation.
 */
export function surveillerReferencePartagee(champs: { reference: FormControl<string>; mode: FormControl }): ReferencePartagee {
  const avertissement = signal<string | null>(null);
  const abonnements = [champs.reference, champs.mode].map((c) => c.valueChanges.subscribe(() => avertissement.set(null)));
  inject(DestroyRef).onDestroy(() => abonnements.forEach((a) => a.unsubscribe()));
  return {
    avertissement: avertissement.asReadonly(),
    aConfirmer: (probleme) => {
      if (probleme.title !== CODE) return false;
      avertissement.set(probleme.detail ?? null);
      return true;
    },
  };
}
