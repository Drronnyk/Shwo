import { ImageRefusee, preparerPhoto, tailleReduite } from './images';

/** Le navigateur de test ne décode pas les images : on lui dit leur taille. */
function decodeur(width: number, height: number): void {
  vi.stubGlobal('createImageBitmap', async () => ({ width, height, close: () => undefined }));
}

const fichier = (type: string, taille = 10): File => new File([new Uint8Array(taille)], 'image', { type });

describe('Préparer une photo', () => {
  afterEach(() => vi.unstubAllGlobals());

  it('refuse ce qui n’est pas un PNG, un JPEG ou un WebP', async () => {
    await expect(preparerPhoto(fichier('image/svg+xml'))).rejects.toThrow('PNG, JPEG ou WebP');
    await expect(preparerPhoto(fichier('application/pdf'))).rejects.toBeInstanceOf(ImageRefusee);
  });

  it('refuse moins de 500 pixels d’un côté, en donnant la taille de l’image', async () => {
    decodeur(499, 800);
    await expect(preparerPhoto(fichier('image/png'))).rejects.toThrow('au moins 500 × 500 pixels (celle-ci fait 499 × 800)');
  });

  it('envoie telle quelle une image PNG de 500 × 500 qui tient dans 1 Mo', async () => {
    decodeur(500, 500);
    const image = fichier('image/png', 1024 * 1024);
    expect(await preparerPhoto(image)).toBe(image);
  });

  it('refuse une image de plus de 1 Mo que le navigateur ne sait pas réduire', async () => {
    vi.stubGlobal('createImageBitmap', undefined);
    await expect(preparerPhoto(fichier('image/png', 1024 * 1024 + 1))).rejects.toThrow('dépasse 1 Mo');
  });

  it('réduit une photo de téléphone à 1200 pixels, sans agrandir ni passer sous 500', () => {
    expect(tailleReduite(4000, 3000)).toEqual({ largeur: 1200, hauteur: 900 });
    expect(tailleReduite(600, 800)).toEqual({ largeur: 600, hauteur: 800 });
    expect(tailleReduite(6000, 1000)).toEqual({ largeur: 3000, hauteur: 500 });
  });
});
