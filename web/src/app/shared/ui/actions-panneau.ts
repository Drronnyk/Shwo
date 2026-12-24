import { DestroyRef, Directive, Injectable, OnInit, TemplateRef, ViewContainerRef, inject, signal } from '@angular/core';

/** Le pied d'un panneau : les boutons que le formulaire ou l'étape affichés y placent. Fourni par chaque panneau. */
@Injectable()
export class PiedPanneau {
  readonly actions = signal<TemplateRef<unknown> | null>(null);
}

/**
 * Les boutons d'un formulaire, placés en bas à droite du panneau qui le contient : on confirme là où la saisie se termine.
 * Le pied reste visible quand le formulaire défile.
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
  private readonly pied = inject(PiedPanneau, { optional: true });

  constructor() {
    inject(DestroyRef).onDestroy(() => {
      // Le formulaire suivant a pu déjà poser les siens : on ne retire que les nôtres.
      if (this.pied?.actions() === this.modele) {
        this.pied.actions.set(null);
      }
    });
  }

  ngOnInit(): void {
    if (this.pied) {
      this.pied.actions.set(this.modele);
    } else {
      this.place.createEmbeddedView(this.modele);
    }
  }
}
