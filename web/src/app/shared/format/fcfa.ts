import { decouperTelephone } from './indicatifs';

/**
 * 25000 → « 25 000 ». Le séparateur est une espace fine insécable : le nombre ne se coupe jamais
 * en fin de ligne, comme dans la typographie française. Le FCFA n'a pas de centimes.
 */
export function formaterFcfa(valeur: number): string {
  const entier = Math.round(valeur);
  const signe = entier < 0 ? '−' : '';
  const chiffres = Math.abs(entier).toString().replace(/\B(?=(\d{3})+(?!\d))/g, ' ');
  return signe + chiffres;
}

/**
 * +237677123456 → « 6 77 12 34 56 », la façon dont on dicte un numéro au Cameroun.
 * Un numéro étranger garde son indicatif : « +33 6 12 34 56 78 ». Un numéro inattendu est rendu tel quel.
 */
export function formaterTelephone(numero: string): string {
  const neuf = /^\+237([26]\d{8})$/.exec(numero)?.[1];
  if (!neuf) {
    return numero.startsWith('+') ? formaterEtranger(numero) : numero;
  }
  return `${neuf[0]} ${neuf.slice(1, 3)} ${neuf.slice(3, 5)} ${neuf.slice(5, 7)} ${neuf.slice(7, 9)}`;
}

/** « +33612345678 » → « +33 6 12 34 56 78 » : l'indicatif, puis les chiffres par paires en partant de la fin. */
function formaterEtranger(numero: string): string {
  const { indicatif, national } = decouperTelephone(numero);
  const paires = national.length % 2 === 0 ? [] : [national[0]];
  for (let i = national.length % 2; i < national.length; i += 2) {
    paires.push(national.slice(i, i + 2));
  }
  return `+${indicatif} ${paires.join(' ')}`;
}
