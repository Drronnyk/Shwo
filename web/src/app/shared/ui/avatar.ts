import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { initiales, initialesDuNom } from '../format/identite';

/**
 * Le rond aux initiales qui représente une personne :
 *   <shwo-avatar email="awa@shwo.cm" />                → « AW » (un compte du personnel)
 *   <shwo-avatar nom="Mbarga" prenom="Aïcha" />        → « AM » (un apprenant)
 * La teinte change d'une personne à l'autre (toujours la même pour la même personne) : une liste se lit mieux.
 * Décoratif : le nom ou l'adresse est toujours écrit à côté, en texte.
 */
@Component({
  selector: 'shwo-avatar',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { 'aria-hidden': 'true', '[style.--taille-avatar]': 'taille()', '[style.--teinte]': 'teinte()' },
  template: `{{ lettres() }}`,
  styles: `
    :host {
      display: inline-grid;
      place-items: center;
      flex-shrink: 0;
      width: var(--taille-avatar);
      height: var(--taille-avatar);
      border-radius: var(--bulle);
      background: linear-gradient(140deg, hsl(var(--teinte) 45% 58%), hsl(var(--teinte) 42% 38%));
      box-shadow: 0 0 0 2px var(--surface), 0 0 0 3.5px color-mix(in srgb, var(--amethyste) 35%, transparent);
      color: var(--blanc);
      font-size: calc(var(--taille-avatar) * 0.38);
      font-weight: var(--graisse-initiales);
      letter-spacing: 0.02em;
      user-select: none;
    }
  `,
})
export class Avatar {
  readonly email = input<string>();
  /** Le nom saisi par la personne pour son compte (« Awa Ndongo » → « AN »). Sans lui, l'adresse suffit. */
  readonly nomComplet = input<string | null>();
  readonly nom = input<string>();
  readonly prenom = input<string>();
  readonly taille = input('2.5rem');
  protected readonly lettres = computed(() => {
    const [prenom, ...suite] = this.nomComplet()?.trim().split(/\s+/) ?? [];
    if (prenom) {
      return initialesDuNom(prenom, suite.at(-1) ?? '');
    }
    return this.nom() !== undefined ? initialesDuNom(this.prenom() ?? '', this.nom() ?? '') : initiales(this.email() ?? '');
  });
  /** Une teinte tirée des lettres du nom, dans une gamme de violets, prunes et indigos accordée à Shwo. */
  protected readonly teinte = computed(() => {
    const texte = `${this.prenom() ?? ''}${this.nom() ?? ''}${this.email() ?? ''}`;
    let somme = 0;
    for (const lettre of texte) {
      somme = (somme * 31 + lettre.charCodeAt(0)) % 997;
    }
    return 235 + (somme % 90);
  });
}
