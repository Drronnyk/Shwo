import { DestroyRef, Directive, Injectable, OnInit, TemplateRef, ViewContainerRef, inject, signal } from '@angular/core';

/** L'en-tête d'un panneau : les boutons que le formulaire affiché y place. Fourni par chaque panneau. */
@Injectable()
export class EntetePanneau {
  readonly actions = signal<TemplateRef<unknown> | null>(null);
}

/**
 * Les boutons d'un formulaire, montés en haut à droite du panneau qui le contient : la même place que sur les pages.
 *   <ng-template shwoActionsPanneau>
 *     <button shwoBouton variante="secondaire" type="button">Annuler</button>
 *     <button shwoBouton type="submit" form="formulaire-site">Enregistrer</button>
 *   </ng-template>
 * L'attribut form relie le bouton à son formulaire, même hors de lui. Sans panneau autour, les boutons restent sur place.
 */
@Directive({ selector: 'ng-template[shwoActionsPanneau]' })
export class ActionsPanneau implements OnInit {
  private readonly modele = inject<TemplateRef<unknown>>(TemplateRef);
  private readonly place = inject(ViewContainerRef);
  private readonly entete = inject(EntetePanneau, { optional: true });

  constructor() {
    inject(DestroyRef).onDestroy(() => {
      // Le formulaire suivant a pu déjà poser les siens : on ne retire que les nôtres.
      if (this.entete?.actions() === this.modele) {
        this.entete.actions.set(null);
      }
    });
  }

  ngOnInit(): void {
    if (this.entete) {
      this.entete.actions.set(this.modele);
    } else {
      this.place.createEmbeddedView(this.modele);
    }
  }
}
