import { Directive, booleanAttribute, input, output } from '@angular/core';

/**
 * Un champ où l'on choisit un mot de passe : <input shwoSaisieSecrete />.
 * Le navigateur n'empêche la copie que tant que les caractères sont masqués ; ici, elle est refusée même quand
 * l'œil les montre, pour qu'un mot de passe ne traîne pas dans le presse-papiers.
 * Avec « sansCollage » (la confirmation), il faut vraiment le saisir une seconde fois : coller une faute de frappe
 * la confirmerait. Un gestionnaire de mots de passe remplit toujours les champs : il ne passe pas par le collage.
 */
@Directive({
  selector: 'input[shwoSaisieSecrete]',
  host: {
    '(copy)': '$event.preventDefault()',
    '(cut)': '$event.preventDefault()',
    '(dragstart)': '$event.preventDefault()',
    '(paste)': 'entrer($event)',
    '(drop)': 'entrer($event)',
  },
})
export class SaisieSecrete {
  readonly sansCollage = input(false, { transform: booleanAttribute });
  /** Un collage vient d'être refusé : à l'écran de dire pourquoi. */
  readonly collageRefuse = output();

  protected entrer(evenement: Event): void {
    if (this.sansCollage()) {
      evenement.preventDefault();
      this.collageRefuse.emit();
    }
  }
}
