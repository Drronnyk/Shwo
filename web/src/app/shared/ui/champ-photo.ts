import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, input, signal } from '@angular/core';
import { BookOpen, GraduationCap, ImageUp, Trash2, UserRound } from 'lucide';
import { PhotosApi, SujetPhoto } from '../../core/api/photos-api';
import { lireProbleme } from '../../core/api/problemes';
import { COTE_MIN_IMAGE, ImageRefusee, TYPES_IMAGE, preparerPhoto } from '../../core/images';
import { Notifications } from '../../core/notifications';
import { Icone } from './icone';
import { Logo } from './logo';
import { PhotoFiche } from './photo-fiche';
import { SuiviSaisie } from './saisie-en-cours';

const LIBELLES: Record<SujetPhoto, string> = {
  apprenants: 'Photo',
  personnel: 'Photo',
  examens: 'Logo',
  documents: 'Couverture',
};

/**
 * Le champ photo d'un formulaire, toujours facultatif. L'image choisie s'affiche tout de suite, mais ne part
 * qu'avec le bouton « Enregistrer » : le formulaire appelle enregistrer(id) une fois la fiche enregistrée,
 * car une nouvelle fiche n'a pas encore d'identifiant avant.
 */
@Component({
  selector: 'shwo-champ-photo',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icone, Logo, PhotoFiche, SuiviSaisie],
  template: `
    <div class="champ-photo" role="group" aria-labelledby="champ-photo-libelle" [shwoSaisie]="modifiee()">
      <div class="champ-photo__vignette champ-photo__vignette--{{ sujet() }}">
        @if (apercu(); as url) {
          <img [src]="url" alt="Aperçu de l’image choisie" />
        } @else {
          <shwo-photo-fiche [sujet]="sujet()" [id]="id() ?? ''" [version]="retiree() ? null : version()" taille="5rem">
            <shwo-icone [icone]="icone()" taille="1.75rem" />
          </shwo-photo-fiche>
        }
      </div>
      <div class="champ-photo__reglages">
        <span id="champ-photo-libelle" class="champ-photo__libelle">{{ libelle() }}</span>
        <div class="champ-photo__actions">
          <label class="champ-photo__bouton" [class.champ-photo__bouton--occupe]="preparation()">
            @if (preparation()) {
              <shwo-logo aria-hidden="true" ton="mono" taille="1.1em" [avecNom]="false" [tourne]="true" />
            } @else {
              <shwo-icone [icone]="icones.importer" taille="1.1em" />
            }
            {{ presente() ? 'Remplacer' : 'Choisir une image' }}
            <input class="visuellement-cache" type="file" [accept]="types" [disabled]="preparation()"
                   aria-describedby="champ-photo-message" (change)="choisir($event)" />
          </label>
          @if (presente()) {
            <button type="button" class="champ-photo__bouton champ-photo__bouton--retirer" (click)="retirer()">
              <shwo-icone [icone]="icones.retirer" taille="1.1em" />
              Retirer
            </button>
          }
        </div>
        @if (erreur(); as message) {
          <p id="champ-photo-message" class="champ-photo__message champ-photo__message--erreur" role="alert">{{ message }}</p>
        } @else {
          <p id="champ-photo-message" class="champ-photo__message">PNG, JPEG ou WebP, {{ coteMin }} × {{ coteMin }} pixels au moins.</p>
        }
      </div>
    </div>
  `,
  styles: `
    :host { display: block; }
    .champ-photo { display: flex; align-items: center; gap: var(--e4); }
    .champ-photo__vignette {
      display: grid;
      place-items: center;
      flex: none;
      overflow: hidden;
      width: 5rem;
      height: 5rem;
      border-radius: var(--bulle);
      background: var(--lavande);
      color: var(--amethyste);
    }
    .champ-photo__vignette--examens { border-radius: var(--rayon-controle); }
    .champ-photo__vignette--documents { width: 3.75rem; border-radius: 6px; }
    .champ-photo__vignette > img { width: 100%; height: 100%; object-fit: cover; }
    .champ-photo__vignette--examens > img { padding: 2px; background: #fff; object-fit: contain; }
    .champ-photo__reglages { display: flex; flex-direction: column; gap: var(--e1); min-width: 0; }
    .champ-photo__libelle { font-size: var(--taille-s); font-weight: var(--graisse-libelle); color: var(--encre); }
    .champ-photo__actions { display: flex; flex-wrap: wrap; gap: var(--e2); }
    .champ-photo__bouton {
      display: inline-flex;
      align-items: center;
      gap: var(--e2);
      min-height: 2.5rem;
      padding: 0 var(--e3);
      border: var(--filet) solid var(--trait);
      border-radius: var(--rayon-controle);
      background: var(--surface);
      color: var(--amethyste);
      font: inherit;
      font-size: var(--taille-s);
      font-weight: 600;
      cursor: pointer;
      transition: border-color var(--duree);
    }
    .champ-photo__bouton:hover { border-color: currentColor; }
    .champ-photo__bouton:focus-within, .champ-photo__bouton:focus-visible { outline: none; box-shadow: var(--focus); }
    .champ-photo__bouton--occupe { opacity: 0.6; cursor: progress; }
    .champ-photo__bouton--retirer { color: var(--rouge); }
    .champ-photo__message { font-size: var(--taille-s); color: var(--texte-doux); }
    .champ-photo__message--erreur { color: var(--rouge); font-weight: 600; }
  `,
})
export class ChampPhoto {
  readonly sujet = input.required<SujetPhoto>();
  /** La fiche à corriger. Absent : une nouvelle fiche, sans photo. */
  readonly id = input<string>();
  /** La date de sa photo actuelle (photoModifieeLe). */
  readonly version = input<string | null>();

  private readonly api = inject(PhotosApi);
  private readonly notifications = inject(Notifications);
  protected readonly icones = { importer: ImageUp, retirer: Trash2 };
  protected readonly types = TYPES_IMAGE.join(',');
  protected readonly coteMin = COTE_MIN_IMAGE;

  private readonly fichier = signal<File | null>(null);
  protected readonly apercu = signal<string | null>(null);
  protected readonly retiree = signal(false);
  protected readonly preparation = signal(false);
  protected readonly erreur = signal<string | null>(null);

  protected readonly libelle = computed(() => LIBELLES[this.sujet()]);
  protected readonly icone = computed(() => ({ examens: GraduationCap, documents: BookOpen, apprenants: UserRound, personnel: UserRound })[this.sujet()]);
  protected readonly presente = computed(() => !!this.fichier() || (!!this.version() && !this.retiree()));
  protected readonly modifiee = computed(() => !!this.fichier() || this.retiree());

  constructor() {
    inject(DestroyRef).onDestroy(() => this.changerApercu(null));
  }

  protected async choisir(evenement: Event): Promise<void> {
    const champ = evenement.target as HTMLInputElement;
    const choisi = champ.files?.[0];
    champ.value = ''; // Choisir de nouveau le même fichier doit relancer la vérification.
    if (!choisi) {
      return;
    }

    this.erreur.set(null);
    this.preparation.set(true);
    try {
      this.changerApercu(await preparerPhoto(choisi));
      this.retiree.set(false);
    } catch (e) {
      // L'image refusée ne remplace pas celle qui était déjà là.
      this.erreur.set(e instanceof ImageRefusee ? e.message : 'Cette image est illisible : choisissez-en une autre.');
    } finally {
      this.preparation.set(false);
    }
  }

  /** Une image tout juste choisie est oubliée ; celle de la fiche sera retirée à l'enregistrement. */
  protected retirer(): void {
    this.erreur.set(null);
    this.changerApercu(null);
    this.retiree.set(!!this.version());
  }

  /**
   * Envoie ou retire la photo de cette fiche, déjà enregistrée, et renvoie la date de sa photo.
   * Un échec ne fait pas échouer le formulaire : la fiche est bien enregistrée, on le dit et on garde l'ancienne photo.
   */
  async enregistrer(id: string): Promise<string | null> {
    const fichier = this.fichier();
    try {
      if (fichier) {
        return (await this.api.importer(this.sujet(), id, fichier)).photoModifieeLe;
      }
      if (this.retiree()) {
        return (await this.api.retirer(this.sujet(), id)).photoModifieeLe;
      }
    } catch (e) {
      const probleme = lireProbleme(e);
      this.notifications.afficher(
        `La fiche est enregistrée, mais pas le changement de photo. ${probleme.detail ?? probleme.title}`, 'attention');
    }
    return this.version() ?? null;
  }

  private changerApercu(fichier: File | null): void {
    const ancien = this.apercu();
    if (ancien) {
      URL.revokeObjectURL(ancien);
    }
    this.fichier.set(fichier);
    this.apercu.set(fichier && URL.createObjectURL(fichier));
  }
}
