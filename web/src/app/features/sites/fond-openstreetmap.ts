import type { Marker } from 'leaflet';
import { FondDeCarte, OptionsFond, TAILLE_REPERE, ZOOM_SITE, dessinerRepere } from './fond-de-carte';

/**
 * OpenStreetMap, sans clé ni compte, à condition de le créditer sur la carte et de rester raisonnable
 * (https://operations.osmfoundation.org/policies/tiles/).
 */
const TUILES = 'https://tile.openstreetmap.org/{z}/{x}/{y}.png';
const CREDIT = '© <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noopener">OpenStreetMap</a>';

/** @param enPanne Appelé quand le fond ne se charge plus, puis quand il revient. */
export async function ouvrirOpenStreetMap(
  { cadre, depart, choisir }: OptionsFond, enPanne: (panne: boolean) => void,
): Promise<FondDeCarte> {
  // Leaflet ne se télécharge qu'ici : les autres écrans n'en paient pas le poids.
  const module = await import('leaflet');
  const L = module.default ?? module;

  const carte = L.map(cadre, { zoomControl: false }).setView([depart.latitude, depart.longitude], depart.zoom);
  carte.attributionControl.setPrefix(false);
  L.control.zoom({ zoomInTitle: 'Zoomer', zoomOutTitle: 'Dézoomer' }).addTo(carte);
  L.tileLayer(TUILES, { maxZoom: 19, attribution: CREDIT })
    .on('tileerror', () => enPanne(true))
    .on('tileload', () => enPanne(false))
    .addTo(carte);
  carte.on('click', (e) => {
    const { lat, lng } = e.latlng.wrap();
    choisir(lat, lng);
  });

  const { largeur, hauteur } = TAILLE_REPERE;
  const icone = L.divIcon({
    className: '', html: dessinerRepere('var(--violet-500)'), iconSize: [largeur, hauteur], iconAnchor: [largeur / 2, hauteur - 1],
  });
  let repere: Marker | null = null;

  return {
    montrer(position, recentrer) {
      if (!position) {
        repere?.remove();
        repere = null;
        return;
      }
      const point: [number, number] = [position.latitude, position.longitude];
      if (repere) {
        repere.setLatLng(point);
      } else {
        const nouveau = L.marker(point, { icon: icone, draggable: true, keyboard: false, title: 'Glissez pour ajuster' });
        nouveau.on('dragend', () => {
          const { lat, lng } = nouveau.getLatLng().wrap();
          choisir(lat, lng);
        });
        repere = nouveau.addTo(carte);
      }
      if (recentrer) {
        carte.setView(point, Math.max(carte.getZoom(), ZOOM_SITE));
      }
    },
    aller: ({ latitude, longitude, zoom }) => void carte.setView([latitude, longitude], zoom),
    detruire: () => carte.remove(),
  };
}
