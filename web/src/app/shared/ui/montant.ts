import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { formaterFcfa } from '../format/fcfa';

export type TonMontant = 'neutre' | 'du' | 'solde' | 'retard';

/**
 * Un montant en FCFA, chiffres en avant, devise en retrait :
 *   <shwo-montant [valeur]="35000" ton="du" taille="grand" />
 * Le ton dit ce que le montant signifie (à payer, soldé, en retard) ; la couleur n'est jamais
 * la seule information : un lecteur d'écran entend aussi « à payer » ou « en retard ».
 */
@Component({
  selector: 'shwo-montant',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[class]': "'montant montant--' + ton() + ' montant--' + taille()" },
  template: `
    <span class="montant__chiffres">{{ chiffres() }}</span>
    <span class="montant__devise">FCFA</span>
    @if (sens(); as s) {
      <span class="visuellement-cache">{{ s }}</span>
    }
  `,
  styles: `
    :host { display: inline-flex; align-items: baseline; gap: 0.3em; white-space: nowrap; color: var(--texte); }
    .montant__chiffres { font-weight: 600; letter-spacing: -0.01em; }
    .montant__devise { font-size: 0.72em; font-weight: 400; color: var(--texte-doux); }
    :host(.montant--du) { color: var(--ocre); }
    :host(.montant--retard) { color: var(--rouge); }
    :host(.montant--solde) { color: var(--vert); }
    :host(.montant--grand) { font-size: var(--taille-xxl); }
    :host(.montant--grand) .montant__chiffres { font-weight: 500; letter-spacing: -0.03em; }
    :host(.montant--grand) .montant__devise { font-size: .5em; }
    :host(.montant--normal) { font-size: var(--taille-m); }
  `,
})
export class Montant {
  readonly valeur = input.required<number>();
  readonly ton = input<TonMontant>('neutre');
  readonly taille = input<'normal' | 'grand'>('normal');

  protected readonly chiffres = computed(() => formaterFcfa(this.valeur()));
  protected readonly sens = computed(
    () => ({ neutre: '', du: 'à payer', solde: 'soldé', retard: 'en retard' })[this.ton()],
  );
}
