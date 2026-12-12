// Les nombres des graphiques : axes, graduations, parts.

/** 25 000 → « 25 k », 1 250 000 → « 1,25 M » : pour les axes, où la place manque. */
export function compacter(valeur: number): string {
  const nombre = (n: number) => n.toLocaleString('fr-FR', { maximumFractionDigits: 2 }).replace(/\s/g, ' ');
  if (valeur >= 1_000_000) {
    return `${nombre(valeur / 1_000_000)} M`;
  }
  if (valeur >= 1_000) {
    return `${nombre(valeur / 1_000)} k`;
  }
  return nombre(valeur);
}

/** Les graduations d'un axe qui part de zéro : au plus cinq intervalles, de pas rond (1, 2, 2,5 ou 5 × 10ⁿ). */
export function graduations(maximum: number): number[] {
  if (maximum <= 0) {
    return [0, 1];
  }
  const puissance = 10 ** Math.floor(Math.log10(maximum / 5));
  const pas = [1, 2, 2.5, 5, 10, 20]
    .map((f) => f * puissance)
    .find((p) => Math.ceil(maximum / p) <= 5)!;
  const intervalles = Math.ceil(maximum / pas);
  return Array.from({ length: intervalles + 1 }, (_, i) => Math.round(i * pas));
}

/** La part d'un tout, en pour cent arrondi. */
export const part = (valeur: number, total: number): number => (total > 0 ? Math.round((valeur / total) * 100) : 0);
