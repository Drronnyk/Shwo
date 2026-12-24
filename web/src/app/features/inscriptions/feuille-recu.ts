import { booleanAttribute, ChangeDetectionStrategy, Component, DestroyRef, effect, inject, input, signal } from '@angular/core';
import { InscriptionsApi, NatureRecu } from '../../core/api/inscriptions-api';
import { lireProbleme } from '../../core/api/problemes';
import { enregistrerFichier } from '../../core/enregistrer-fichier';
import { Notifications } from '../../core/notifications';
import { Chargement } from '../../shared/ui/chargement';

/**
 * La feuille du reçu telle que le serveur la met en page, dans le style choisi par le centre : ce qu'on voit
 * est ce qui s'imprime et ce qui se télécharge en PDF. Le texte du reçu, donné en contenu, reste lisible par
 * les lecteurs d'écran, et s'affiche à la place de l'image si elle ne se charge pas.
 */
@Component({
  selector: 'shwo-feuille-recu',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Chargement],
  template: `
    @if (image(); as url) {
      <img class="feuille-recu" [class.feuille-recu--a4]="a4()" [src]="url" alt="" />
    } @else if (!echec()) {
      <shwo-chargement libelle="Mise en page du reçu…" />
    }
    <div [class.visuellement-cache]="!echec()"><ng-content /></div>
  `,
  styles: `
    :host { display: block; position: relative; }
    .feuille-recu {
      display: block;
      width: 100%;
      max-width: 148mm;
      border: 1px solid var(--trait);
      border-radius: var(--rayon-controle);
    }
    .feuille-recu--a4 { max-width: 210mm; }
    @media print {
      .feuille-recu { page: feuille; width: 148mm; max-width: none; border: 0; border-radius: 0; }
      .feuille-recu--a4 { page: feuille-a4; width: 210mm; height: 297mm; }
      .visuellement-cache { display: none; }
    }
  `,
})
export class FeuilleRecu {
  readonly inscriptionId = input.required<string>();
  readonly nature = input.required<NatureRecu>();
  readonly operationId = input.required<string>();
  /** « REC-000042 » : le nom du fichier téléchargé. */
  readonly numero = input.required<string>();
  /** La facture A4 s'imprime sur sa propre feuille ; les autres styles tiennent sur un A5. */
  readonly a4 = input(false, { transform: booleanAttribute });

  private readonly api = inject(InscriptionsApi);
  private readonly notifications = inject(Notifications);

  protected readonly image = signal<string | null>(null);
  protected readonly echec = signal(false);
  readonly telechargement = signal(false);

  constructor() {
    effect((nettoyer) => {
      let abandonne = false;
      nettoyer(() => (abandonne = true));
      this.api.fichierRecu(this.inscriptionId(), this.nature(), this.operationId(), 'image').then(
        (blob) => {
          if (!abandonne) this.montrer(URL.createObjectURL(blob));
        },
        () => {
          if (!abandonne) this.echec.set(true);
        },
      );
    });
    inject(DestroyRef).onDestroy(() => this.montrer(null));
  }

  async telecharger(): Promise<void> {
    this.telechargement.set(true);
    try {
      const pdf = await this.api.fichierRecu(this.inscriptionId(), this.nature(), this.operationId(), 'pdf');
      enregistrerFichier(pdf, `${this.numero()}.pdf`);
    } catch (e) {
      this.notifications.afficher(`Le PDF n’a pas pu être préparé. ${lireProbleme(e).title}`, 'erreur');
    } finally {
      this.telechargement.set(false);
    }
  }

  private montrer(url: string | null): void {
    const ancienne = this.image();
    if (ancienne) URL.revokeObjectURL(ancienne);
    this.image.set(url);
  }
}
