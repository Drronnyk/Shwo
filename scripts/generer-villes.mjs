// Fabrique web/public/villes/XX.json : les villes de chaque pays, pour choisir l'emplacement d'un site.
// Source : GeoNames (https://www.geonames.org), licence CC BY 4.0, par le paquet npm « cities.json » :
// les localités d'au moins 1 000 habitants environ, avec leur position.
//
// À relancer seulement pour rafraîchir la liste, dans un dossier vide hors du dépôt :
//   npm pack cities.json@1.1.67 ; tar xzf cities.json-1.1.67.tgz
//   node <dépôt>/scripts/generer-villes.mjs package
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';

const source = process.argv[2];
if (!source) {
  console.error('Usage : node generer-villes.mjs <dossier du paquet cities.json>');
  process.exit(1);
}
const depot = join(import.meta.dirname, '..');
const lire = (nom) => JSON.parse(readFileSync(join(source, nom), 'utf8'));

// Les mêmes pays que le choix de l'indicatif : une seule liste de pays dans Shwo.
const indicatifs = readFileSync(join(depot, 'web/src/app/shared/format/indicatifs.ts'), 'utf8');
const pays = new Set(Array.from(indicatifs.split('const FREQUENTS')[0].matchAll(/\b([A-Z]{2})\d+/g), (m) => m[1]));

const regions = new Map(lire('admin1.json').map((r) => [r.code, r.name]));
const parPays = new Map([...pays].map((iso) => [iso, []]));
for (const ville of lire('cities.json')) {
  parPays.get(ville.country)?.push(ville);
}

const arrondir = (degres) => Math.round(Number(degres) * 1000) / 1000; // une centaine de mètres : de quoi centrer la carte
const dossier = join(depot, 'web/public/villes');
mkdirSync(dossier, { recursive: true });
for (const [iso, villes] of parPays) {
  const combien = new Map();
  villes.forEach((v) => combien.set(v.name, (combien.get(v.name) ?? 0) + 1));

  // [nom, latitude, longitude], et la région seulement pour distinguer deux villes du même nom.
  const lignes = new Map();
  for (const v of villes) {
    const region = combien.get(v.name) > 1 ? regions.get(`${iso}.${v.admin1}`) : undefined;
    const cle = `${v.name}|${region ?? ''}`;
    if (!lignes.has(cle)) {
      lignes.set(cle, [v.name, arrondir(v.lat), arrondir(v.lng), ...(region ? [region] : [])]);
    }
  }
  const triees = [...lignes.values()].sort((a, b) => a[0].localeCompare(b[0], 'fr') || (a[3] ?? '').localeCompare(b[3] ?? '', 'fr'));
  writeFileSync(join(dossier, `${iso}.json`), `[\n${triees.map((l) => JSON.stringify(l)).join(',\n')}\n]\n`);
  if (triees.length === 0) {
    console.warn(`${iso} : aucune ville.`);
  }
}
console.log(`${parPays.size} pays écrits dans web/public/villes.`);
