import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/**
 * Habille un champ de saisie : libellé au-dessus (avec * si obligatoire), aide en dessous, erreur à la place de l'aide.
 *   <shwo-champ libelle="Téléphone" pour="tel" aide="9 chiffres, commençant par 6 ou 2" [erreur]="erreurTel()">
 *     <input id="tel" />
 *   </shwo-champ>
 * L'input reste celui du formulaire : le composant ne cache aucune logique, il ne fait que la mise en forme.
 */
@Component({
  selector: 'shwo-champ',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[class.champ--erreur]': '!!erreur()' },
  template: `
    <label class="champ__libelle" [attr.for]="pour()">
      {{ libelle() }}
      @if (obligatoire()) {
        <span class="champ__obligatoire" aria-hidden="true">*</span>
      }
      @if (facultatif()) {
        <span class="champ__facultatif">facultatif</span>
      }
    </label>
    <div class="champ__saisie"><ng-content /></div>
    @if (erreur(); as message) {
      <p class="champ__message champ__message--erreur" [id]="pour() + '-message'" role="alert">{{ message }}</p>
    } @else if (aide(); as message) {
      <p class="champ__message" [id]="pour() + '-message'">{{ message }}</p>
    }
  `,
  styles: `
    :host { display: flex; flex-direction: column; gap: var(--e1); }
    .champ__libelle { font-weight: var(--graisse-libelle); font-size: var(--taille-s); color: var(--encre); }
    .champ__obligatoire { margin-left: 2px; color: var(--rouge); font-size: 0.85em; font-weight: 700; }
    .champ__facultatif { font-weight: 400; color: var(--texte-doux); margin-left: var(--e1); }
    .champ__message { font-size: var(--taille-s); color: var(--texte-doux); }
    .champ__message--erreur { color: var(--rouge); font-weight: 600; }

    /* Le style s'applique à l'input projeté : il reste un input natif, mais à l'allure de Shwo. */
    .champ__saisie ::ng-deep :is(input, select, textarea) {
      width: 100%;
      min-height: var(--hauteur-champ);
      padding: var(--e2) var(--e3);
      border: var(--filet) solid var(--trait);
      border-radius: var(--rayon-controle);
      background: var(--surface);
      font: inherit;
      color: var(--texte);
      transition: border-color var(--duree), box-shadow var(--duree);
    }
    .champ__saisie ::ng-deep :is(input, select, textarea):hover { border-color: color-mix(in srgb, var(--amethyste) 45%, var(--trait)); }
    .champ__saisie ::ng-deep :is(input, select, textarea):focus { outline: none; border-color: var(--amethyste); box-shadow: var(--focus); }
    :host(.champ--erreur) .champ__saisie ::ng-deep :is(input, select, textarea) { border-color: var(--rouge); }
  `,
})
export class Champ {
  readonly libelle = input.required<string>();
  /** L'id de l'input : relie le libellé et le message au champ, pour le clic et les lecteurs d'écran. */
  readonly pour = input.required<string>();
  readonly aide = input<string>();
  readonly erreur = input<string | null>();
  readonly facultatif = input(false);
  /**
   * Un petit astérisque rouge après le libellé. Il est caché aux lecteurs d'écran :
   * mettre aussi aria-required="true" sur l'input, qui l'annonce comme « obligatoire ».
   */
  readonly obligatoire = input(false);
}
