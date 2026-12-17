import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { CircleAlert, Image, ImageUp, Trash2 } from 'lucide';
import { lireProbleme } from '../../core/api/problemes';
import { LogoCentre } from '../../core/logo-centre';
import { Notifications } from '../../core/notifications';
import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';
import { Logo } from '../../shared/ui/logo';
import { EtatParametres } from './etat-parametres';
import { PanneauSection } from './panneau-section';

/** Les mêmes règles que le serveur, qui fait la vérification finale. */
export const TAILLE_MAX_LOGO = 1024 * 1024;
export const TYPES_LOGO = ['image/png', 'image/jpeg', 'image/webp'];
/** La largeur et la hauteur minimales, en pixels : des logos nets à l'impression et uniformes. */
export const COTE_MIN_LOGO = 500;

/** Pourquoi ce fichier ne peut pas servir de logo, ou null s'il convient. */
export function refusLogo(fichier: File): string | null {
  if (!TYPES_LOGO.includes(fichier.type)) {
    return 'Choisissez une image PNG, JPEG ou WebP.';
  }
  if (fichier.size > TAILLE_MAX_LOGO) {
    return 'Ce fichier dépasse 1 Mo : réduisez l’image puis réessayez.';
  }
  return null;
}

/** Pourquoi cette image est trop petite pour servir de logo, ou null si elle convient. */
export function refusDimensionsLogo(largeur: number, hauteur: number): string | null {
  if (largeur >= COTE_MIN_LOGO && hauteur >= COTE_MIN_LOGO) {
    return null;
  }
  return `Le logo doit mesurer au moins ${COTE_MIN_LOGO} × ${COTE_MIN_LOGO} pixels (celui-ci fait ${largeur} × ${hauteur}) : choisissez une image plus grande.`;
}

/** La taille de l'image, lue par le navigateur ; null s'il n'y arrive pas (le serveur tranchera). */
async function lireDimensions(fichier: File): Promise<{ largeur: number; hauteur: number } | null> {
  if (typeof createImageBitmap !== 'function') {
    return null;
  }
  try {
    const image = await createImageBitmap(fichier);
    const dimensions = { largeur: image.width, hauteur: image.height };
    image.close();
    return dimensions;
  } catch {
    return null;
  }
}

/**
 * Paramètres › Logo : l'image imprimée en tête des reçus. Pas de bouton « Enregistrer » ici :
 * importer ou retirer le logo l'enregistre aussitôt.
 */
@Component({
  selector: 'shwo-section-logo',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Bouton, Icone, Logo, PanneauSection],
  templateUrl: './section-logo.html',
  styleUrl: './section-logo.scss',
})
export class SectionLogo {
  protected readonly etat = inject(EtatParametres);
  private readonly notifications = inject(Notifications);
  protected readonly logo = inject(LogoCentre);
  protected readonly icones = { section: Image, alerte: CircleAlert, importer: ImageUp, retirer: Trash2 };

  protected readonly coteMin = COTE_MIN_LOGO;
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);

  protected async importer(evenement: Event): Promise<void> {
    const champ = evenement.target as HTMLInputElement;
    const fichier = champ.files?.[0];
    champ.value = ''; // Choisir de nouveau le même fichier doit relancer l'import.
    if (!fichier) {
      return;
    }

    this.erreur.set(refusLogo(fichier));
    if (this.erreur()) {
      return;
    }

    const dimensions = await lireDimensions(fichier);
    this.erreur.set(dimensions && refusDimensionsLogo(dimensions.largeur, dimensions.hauteur));
    if (this.erreur()) {
      return;
    }

    this.envoi.set(true);
    try {
      await this.etat.importerLogo(fichier);
      this.notifications.afficher('Logo importé : il figure désormais sur les reçus.');
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }

  protected async retirer(): Promise<void> {
    this.erreur.set(null);
    this.envoi.set(true);
    try {
      await this.etat.retirerLogo();
      this.notifications.afficher('Logo retiré : les reçus portent de nouveau celui de Shwo.');
    } catch (e) {
      this.erreur.set(lireProbleme(e).title);
    } finally {
      this.envoi.set(false);
    }
  }
}
