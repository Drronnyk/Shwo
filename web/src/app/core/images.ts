/** Les règles de toutes les images importées (logo, photos des fiches). Le serveur fait la vérification finale. */
export const TYPES_IMAGE = ['image/png', 'image/jpeg', 'image/webp'];
export const TAILLE_MAX_IMAGE = 1024 * 1024;
/** La largeur et la hauteur minimales, en pixels. */
export const COTE_MIN_IMAGE = 500;

/** Une photo de téléphone pèse 3 à 8 Mo : on la réduit ici. Au-delà, ce n'est sûrement pas le bon fichier. */
const TAILLE_MAX_AVANT_REDUCTION = 20 * 1024 * 1024;
/** Le plus grand côté d'une photo réduite : largement assez pour une fiche. */
const COTE_MAX_REDUIT = 1200;

/** Une image refusée ; le message s'affiche tel quel sous le champ. */
export class ImageRefusee extends Error {}

/** La taille de l'image, lue par le navigateur ; null s'il n'y arrive pas (le serveur tranchera). */
export async function lireDimensions(fichier: File): Promise<{ largeur: number; hauteur: number } | null> {
  const image = await decoder(fichier);
  if (!image) {
    return null;
  }
  const dimensions = { largeur: image.width, hauteur: image.height };
  image.close();
  return dimensions;
}

async function decoder(fichier: File): Promise<ImageBitmap | null> {
  if (typeof createImageBitmap !== 'function') {
    return null;
  }
  try {
    return await createImageBitmap(fichier);
  } catch {
    return null;
  }
}

/** La taille à donner à une image : 1200 pixels au plus, sans jamais passer sous les 500 du petit côté. */
export function tailleReduite(largeur: number, hauteur: number): { largeur: number; hauteur: number } {
  const ratio = Math.min(1, Math.max(COTE_MAX_REDUIT / Math.max(largeur, hauteur), COTE_MIN_IMAGE / Math.min(largeur, hauteur)));
  return { largeur: Math.round(largeur * ratio), hauteur: Math.round(hauteur * ratio) };
}

/**
 * Vérifie une photo choisie et la prépare pour l'envoi, ou lance une ImageRefusee.
 * Un JPEG et une image trop lourde sont réenregistrés : plus légers, dans le bon sens, et sans les informations
 * cachées de l'appareil photo (dont le lieu de la prise de vue).
 */
export async function preparerPhoto(fichier: File): Promise<File> {
  if (!TYPES_IMAGE.includes(fichier.type)) {
    throw new ImageRefusee('Choisissez une image PNG, JPEG ou WebP.');
  }
  if (fichier.size > TAILLE_MAX_AVANT_REDUCTION) {
    throw new ImageRefusee('Ce fichier dépasse 20 Mo : choisissez une image plus légère.');
  }

  const image = await decoder(fichier);
  let pret = fichier;
  if (image) {
    try {
      const { width: largeur, height: hauteur } = image;
      if (largeur < COTE_MIN_IMAGE || hauteur < COTE_MIN_IMAGE) {
        throw new ImageRefusee(
          `La photo doit mesurer au moins ${COTE_MIN_IMAGE} × ${COTE_MIN_IMAGE} pixels (celle-ci fait ${largeur} × ${hauteur}).`,
        );
      }
      if (fichier.type === 'image/jpeg' || fichier.size > TAILLE_MAX_IMAGE) {
        pret = (await reenregistrer(image, fichier)) ?? fichier;
      }
    } finally {
      image.close();
    }
  }

  if (pret.size > TAILLE_MAX_IMAGE) {
    throw new ImageRefusee('Cette image dépasse 1 Mo : réduisez-la puis réessayez.');
  }
  return pret;
}

async function reenregistrer(image: ImageBitmap, fichier: File): Promise<File | null> {
  const { largeur, hauteur } = tailleReduite(image.width, image.height);
  const toile = document.createElement('canvas');
  toile.width = largeur;
  toile.height = hauteur;
  const dessin = toile.getContext('2d');
  if (!dessin) {
    return null;
  }
  dessin.imageSmoothingQuality = 'high';
  dessin.drawImage(image, 0, 0, largeur, hauteur);
  // Le JPEG ne connaît pas la transparence : un logo PNG trop lourd devient un WebP.
  const type = fichier.type === 'image/jpeg' ? 'image/jpeg' : 'image/webp';
  const blob = await new Promise<Blob | null>((fini) => toile.toBlob(fini, type, 0.88));
  return blob && new File([blob], fichier.name, { type: blob.type });
}
