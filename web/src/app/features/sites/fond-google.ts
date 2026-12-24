import { ApiCartes } from '../../core/google-cartes';
import { FondDeCarte, OptionsFond, TAILLE_REPERE, ZOOM_SITE, dessinerRepere } from './fond-de-carte';

/**
 * Google Maps, en plan ou en vue satellite. Chaque ouverture compte pour un « chargement de carte » :
 * c'est l'unité que Google limite et facture.
 */
export function ouvrirGoogleMaps(maps: ApiCartes, { cadre, depart, choisir }: OptionsFond, sombre: boolean): FondDeCarte {
  const carte = new maps.Map(cadre, {
    center: { lat: depart.latitude, lng: depart.longitude },
    zoom: depart.zoom,
    colorScheme: sombre ? 'DARK' : 'LIGHT',
    mapTypeControl: true,
    zoomControl: true,
    cameraControl: false,
    fullscreenControl: false,
    // Street View se facture à part ; et un clic sur un commerce doit placer le site, pas ouvrir sa fiche.
    streetViewControl: false,
    clickableIcons: false,
    gestureHandling: 'greedy',
  });

  const { largeur, hauteur } = TAILLE_REPERE;
  const couleur = getComputedStyle(cadre).getPropertyValue('--violet-500').trim();
  // Google préfère AdvancedMarkerElement, mais il exige en plus un « Map ID » créé dans sa console. Marker reste
  // maintenu, sans date de fin : https://developers.google.com/maps/deprecations
  const repere = new maps.Marker({
    draggable: true,
    title: 'Glissez pour ajuster',
    icon: {
      url: `data:image/svg+xml,${encodeURIComponent(dessinerRepere(couleur))}`,
      scaledSize: new maps.Size(largeur, hauteur),
      anchor: new maps.Point(largeur / 2, hauteur - 1),
    },
  });

  const signaler = ({ latLng }: google.maps.MapMouseEvent): void => {
    if (latLng) {
      choisir(latLng.lat(), latLng.lng());
    }
  };
  carte.addListener('click', signaler);
  repere.addListener('dragend', signaler);

  return {
    montrer(position, recentrer) {
      if (!position) {
        repere.setMap(null);
        return;
      }
      const point = { lat: position.latitude, lng: position.longitude };
      repere.setPosition(point);
      repere.setMap(carte);
      if (recentrer) {
        carte.setCenter(point);
        carte.setZoom(Math.max(carte.getZoom() ?? 0, ZOOM_SITE));
      }
    },
    aller({ latitude, longitude, zoom }) {
      carte.setCenter({ lat: latitude, lng: longitude });
      carte.setZoom(zoom);
    },
    detruire() {
      maps.event.clearInstanceListeners(carte);
      maps.event.clearInstanceListeners(repere);
      repere.setMap(null);
    },
  };
}
