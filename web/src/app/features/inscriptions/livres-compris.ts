import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, output, resource, signal } from '@angular/core';
import { CircleAlert } from 'lucide';
import { DocumentsApi } from '../../core/api/documents-api';
import { InscriptionsApi } from '../../core/api/inscriptions-api';
import { lireProbleme } from '../../core/api/problemes';
import { estSansReponse } from '../../core/connexion';
import { Inscription, LivreCompris } from '../../core/modeles';
import { exemplaires, quantiteDans } from '../documents/stock';
import { Bouton } from '../../shared/ui/bouton';
import { Confirmation } from '../../shared/ui/confirmation';
import { Icone } from '../../shared/ui/icone';
import { Pastille } from '../../shared/ui/pastille';

/**
 * Les livres compris dans les frais d'une inscription : la secrétaire les remet d'un clic, sans rien encaisser, et le
 * stock du site baisse. Un livre épuisé reste « À remettre ».
 * Le même bloc dans le dossier et à la dernière étape de « Nouvelle inscription ».
 */
@Component({
  selector: 'shwo-livres-compris',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Bouton, DatePipe, Icone, Pastille],
  template: `
    @if (erreur(); as message) {
      <p class="etat etat--erreur" role="alert">
        <shwo-icone [icone]="icones.alerte" taille="1.15em" />
        <span>{{ message }}</span>
      </p>
    }
    <ul class="rangees" aria-label="Livres compris dans les frais">
      @for (l of livres(); track l.id) {
        @let quantite = stock(l);
        <li class="rangee livre">
          <span class="rangee__textes">
            <span class="rangee__nom">{{ l.titre }}</span>
            <span class="rangee__detail">
              Compris dans les frais{{ l.remisLe ? ', remis le ' + (l.remisLe | date: 'd MMMM y') : quantite ? ' · ' + exemplaires(quantite) : '' }}
            </span>
          </span>
          @if (l.remisLe) {
            <shwo-pastille ton="actif">Remis</shwo-pastille>
          } @else {
            <shwo-pastille ton="attente">À remettre</shwo-pastille>
            @if (quantite === 0) {
              <shwo-pastille ton="alerte">Épuisé</shwo-pastille>
            }
          }
          @if (peutRemettre()) {
            @if (l.remisLe) {
              <button shwoBouton variante="discret" type="button" [chargement]="enCours() === l.id" (click)="annulerRemise(l)">Annuler la remise</button>
            } @else if (quantite !== 0) {
              <button shwoBouton type="button" [chargement]="enCours() === l.id" (click)="changer(l)">Remettre</button>
            }
          }
        </li>
      }
    </ul>
  `,
  styles: `
    .livre { flex-wrap: wrap; }
    .livre .rangee__textes { flex: 1 1 12rem; }
  `,
})
export class LivresCompris {
  readonly inscriptionId = input.required<string>();
  /** Le site de l'inscription : c'est son stock qui baisse. */
  readonly siteId = input.required<string>();
  readonly livres = input.required<readonly LivreCompris[]>();
  readonly peutRemettre = input(false);
  /** Le dossier à jour, après une remise ou son annulation. */
  readonly modifie = output<Inscription>();

  private readonly inscriptionsApi = inject(InscriptionsApi);
  private readonly documentsApi = inject(DocumentsApi);
  private readonly confirmation = inject(Confirmation);
  protected readonly icones = { alerte: CircleAlert };
  protected readonly exemplaires = exemplaires;
  protected readonly enCours = signal<string | null>(null);
  protected readonly erreur = signal<string | null>(null);

  private readonly attendus = computed(() => this.peutRemettre() && this.livres().some((l) => !l.remisLe));
  private readonly catalogue = resource({
    params: () => (this.attendus() ? true : undefined),
    loader: () => this.documentsApi.lister(),
  });

  /** Les exemplaires du site ; null tant qu'on ne le sait pas : le serveur tranchera. */
  protected stock(livre: LivreCompris): number | null {
    const document = this.catalogue.hasValue() ? this.catalogue.value().find((d) => d.id === livre.documentId) : undefined;
    return document ? quantiteDans(document, this.siteId()) : null;
  }

  protected async annulerRemise(livre: LivreCompris): Promise<void> {
    await this.confirmation.demander({
      operation: `annuler la remise de « ${livre.titre} »`,
      consequence: 'L’exemplaire revient en stock.',
      bouton: 'Annuler la remise',
      danger: true,
      faire: () => this.changer(livre),
    });
  }

  protected async changer(livre: LivreCompris): Promise<void> {
    const id = this.inscriptionId();
    if (this.enCours()) return;
    this.enCours.set(livre.id);
    this.erreur.set(null);
    try {
      this.modifie.emit(await (livre.remisLe ? this.inscriptionsApi.annulerRemise(id, livre.id) : this.inscriptionsApi.remettreLivre(id, livre.id)));
    } catch (e) {
      // Sans réponse, on ne sait pas si la remise est passée : le dossier, relu au retour de la connexion, le dit.
      if (!estSansReponse(e)) {
        const probleme = lireProbleme(e);
        this.erreur.set(probleme.detail ?? probleme.title);
      }
      await this.inscriptionsApi.obtenir(id).then((i) => this.modifie.emit(i), () => undefined);
      this.catalogue.reload();
    } finally {
      this.enCours.set(null);
    }
  }
}
