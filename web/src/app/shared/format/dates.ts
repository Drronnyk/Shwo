/** La date du jour au format de l'API (« 2027-01-10 »), dans le fuseau du navigateur. */
export function aujourdhuiIso(): string {
  return enIso(new Date());
}

/** Le même jour du mois suivant. Le 31 janvier donne le dernier jour de février, jamais début mars. */
export function unMoisApres(iso: string): string {
  const [annee, mois, jour] = iso.split('-').map(Number);
  // Le jour 0 d'un mois est le dernier du mois d'avant.
  const dernierJour = new Date(annee, mois + 1, 0).getDate();
  return enIso(new Date(annee, mois, Math.min(jour, dernierJour)));
}

/** Quelques jours plus tard, ou plus tôt si le nombre est négatif. */
export function joursApres(iso: string, jours: number): string {
  const [annee, mois, jour] = iso.split('-').map(Number);
  return enIso(new Date(annee, mois - 1, jour + jours));
}

function enIso(d: Date): string {
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}
