import { ChangeDetectionStrategy, Component, computed, effect, inject, input, output, resource, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CircleAlert, Save } from 'lucide';
import { DocumentsApi } from '../../core/api/documents-api';
import { LanguesApi } from '../../core/api/langues-api';
import { lireProbleme } from '../../core/api/problemes';
import { LIBELLES_NIVEAUX, NIVEAUX, semaines } from '../../core/langues';
import { DocumentVendu, Langue, Niveau } from '../../core/modeles';
import { ActionsPanneau } from '../../shared/ui/actions-panneau';
import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';
import { SuiviSaisie } from '../../shared/ui/saisie-en-cours';

interface LigneNiveau {
  niveau: Niveau;
  propose: boolean;
  duree: number;
  description: string;
  /** Les documents compris dans les frais ; null : la case n'est pas cochée. */
  livres: string[] | null;
}

/**
 * L'onglet Niveaux : les six niveaux du CECRL, cochés s'ils sont proposés, avec leur durée en semaines
 * une courte description et les livres compris dans les frais, s'il y en a.
 * La secrétaire les lit ; le directeur les coche, règle les durées et enregistre d'un coup.
 */
@Component({
  selector: 'shwo-onglet-niveaux',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ActionsPanneau, Bouton, Icone, RouterLink, SuiviSaisie],
  template: `
    @if (erreur(); as message) {
      <p class="etat etat--erreur" role="alert">
        <shwo-icone [icone]="icones.alerte" taille="1.15em" />
        <span>{{ message }}</span>
      </p>
    }

    @if (peutModifier()) {
      <ng-template shwoActionsPanneau>
        <button shwoBouton type="button" [chargement]="envoi()" [desactive]="!modifie()" (click)="enregistrer()">
          <shwo-icone [icone]="icones.enregistrer" taille="1.1em" />
          Enregistrer
        </button>
      </ng-template>
    }

    <ul class="rangees" [shwoSaisie]="modifie()" [style.--couleur-langue]="langue().couleur">
      @for (l of lignes(); track l.niveau; let i = $index) {
        <li class="rangee niveau" [class.niveau--propose]="l.propose">
          @if (peutModifier()) {
            <label class="niveau__case">
              <input type="checkbox" [checked]="l.propose" (change)="basculer(i, $event)" />
              <span class="niveau__code">{{ l.niveau }}</span>
              <span class="niveau__libelle">{{ libelles[l.niveau] }}</span>
            </label>
            <label class="niveau__duree">
              <input class="saisie-compacte" type="number" min="1" max="104" [value]="l.duree" [disabled]="!l.propose"
                [attr.aria-label]="'Durée du niveau ' + l.niveau + ' en semaines'" (input)="changerDuree(i, $event)" />
              semaines
            </label>
            @if (l.propose) {
              <input class="saisie-compacte niveau__description" type="text" maxlength="200" placeholder="Ce qu’on y apprend"
                [value]="l.description" [attr.aria-label]="'Description du niveau ' + l.niveau" (input)="decrire(i, $event)" />
              <div class="niveau__livres">
                <label class="niveau__livre">
                  <input type="checkbox" [checked]="l.livres !== null" (change)="comprendre(i, $event)" />
                  Livre compris dans les frais
                </label>
                @if (l.livres; as livres) {
                  <div class="niveau__choix" role="group" [attr.aria-label]="'Livres compris au niveau ' + l.niveau">
                    @for (d of proposes(l); track d.id) {
                      <label class="niveau__livre">
                        <input type="checkbox" [checked]="livres.includes(d.id)" (change)="choisirLivre(i, d.id, $event)" />
                        {{ d.titre }}{{ d.actif ? '' : ' (retiré du catalogue)' }}
                      </label>
                    } @empty {
                      @if (documents.hasValue()) {
                        <span>Aucun document pour ce niveau. <a routerLink="/documents">Ajouter un document</a></span>
                      }
                    }
                  </div>
                }
              </div>
            }
          } @else {
            <span class="niveau__case">
              <span class="niveau__code">{{ l.niveau }}</span>
              <span class="niveau__libelle">{{ libelles[l.niveau] }}</span>
            </span>
            <span class="niveau__duree">{{ l.propose ? semaines(l.duree) : 'Non proposé' }}</span>
            @if (l.propose && l.description) {
              <span class="niveau__description">{{ l.description }}</span>
            }
            @if (l.propose && titres(l); as livres) {
              <span class="niveau__description">Compris dans les frais : {{ livres }}</span>
            }
          }
        </li>
      }
    </ul>
  `,
  styles: `
    .niveau { flex-wrap: wrap; color: var(--texte-doux); }
    .niveau--propose { color: var(--texte); }
    .niveau__case { display: flex; align-items: center; gap: var(--e3); cursor: pointer; }
    .niveau__case input { width: 1.1rem; height: 1.1rem; accent-color: var(--couleur-langue); }
    .niveau__code {
      display: inline-grid; place-items: center; min-width: 2.5rem; padding: 2px var(--e2);
      border-radius: 6px; background: var(--lavande); font-weight: 600; color: var(--encre);
    }
    .niveau--propose .niveau__code { background: var(--couleur-langue); color: #fff; }
    .niveau__libelle { font-weight: 550; }
    .niveau__duree { display: flex; align-items: center; gap: var(--e2); margin-left: auto; font-size: var(--taille-s); }
    .niveau__duree input { width: 4.5rem; text-align: right; }
    .niveau__description { flex: 1 0 100%; min-width: 0; font-size: var(--taille-s); }
    .niveau__livres { display: grid; flex: 1 0 100%; gap: var(--e2); font-size: var(--taille-s); }
    .niveau__livre { display: flex; align-items: center; gap: var(--e2); min-height: 1.75rem; cursor: pointer; }
    .niveau__livre input { flex: none; width: 1rem; height: 1rem; accent-color: var(--couleur-langue); }
    .niveau__choix { display: grid; padding-left: var(--e5); }
  `,
})
export class OngletNiveaux {
  readonly langue = input.required<Langue>();
  readonly peutModifier = input(false);
  readonly change = output<Langue>();

  private readonly api = inject(LanguesApi);
  private readonly documentsApi = inject(DocumentsApi);
  protected readonly icones = { alerte: CircleAlert, enregistrer: Save };
  protected readonly libelles = LIBELLES_NIVEAUX;
  protected readonly semaines = semaines;

  /** Le catalogue, pour choisir les livres compris (directeur) ou lire leurs titres (secrétaire). */
  protected readonly documents = resource({ loader: () => this.documentsApi.lister() });

  protected readonly lignes = signal<LigneNiveau[]>([]);
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);

  // Le référentiel se recharge souvent (création, prix, sites) et rend un nouvel objet Langue :
  // on ne repart du serveur que si ses niveaux ont vraiment changé, sinon on effacerait la saisie en cours.
  private readonly depart = computed(() => this.depuis(this.langue()), {
    equal: (a, b) => JSON.stringify(a) === JSON.stringify(b),
  });
  protected readonly modifie = computed(() => JSON.stringify(this.lignes()) !== JSON.stringify(this.depart()));

  constructor() {
    // Une autre langue, ou la même relue après enregistrement : on repart de ce que dit le serveur.
    effect(() => this.lignes.set(this.depart()));
  }

  protected basculer(index: number, evenement: Event): void {
    const propose = (evenement.target as HTMLInputElement).checked;
    this.lignes.update((l) => l.map((ligne, i) => (i === index ? { ...ligne, propose } : ligne)));
  }

  protected changerDuree(index: number, evenement: Event): void {
    const duree = Number((evenement.target as HTMLInputElement).value);
    this.lignes.update((l) => l.map((ligne, i) => (i === index ? { ...ligne, duree } : ligne)));
  }

  protected decrire(index: number, evenement: Event): void {
    const description = (evenement.target as HTMLInputElement).value;
    this.lignes.update((l) => l.map((ligne, i) => (i === index ? { ...ligne, description } : ligne)));
  }

  /** Coché : les documents rattachés à ce niveau sont choisis d'avance. */
  protected comprendre(index: number, evenement: Event): void {
    const coche = (evenement.target as HTMLInputElement).checked;
    this.lignes.update((l) =>
      l.map((ligne, i) =>
        i === index
          ? { ...ligne, livres: coche ? this.proposes(ligne).filter((d) => d.niveau === ligne.niveau).map((d) => d.id) : null }
          : ligne));
  }

  protected choisirLivre(index: number, id: string, evenement: Event): void {
    const coche = (evenement.target as HTMLInputElement).checked;
    this.lignes.update((l) =>
      l.map((ligne, i) => {
        if (i !== index) return ligne;
        const autres = (ligne.livres ?? []).filter((x) => x !== id);
        return { ...ligne, livres: coche ? [...autres, id] : autres };
      }));
  }

  /** Ceux du niveau, puis ceux sans niveau précis. Un livre déjà choisi reste visible, même retiré du catalogue. */
  protected proposes(ligne: LigneNiveau): DocumentVendu[] {
    const catalogue = this.documents.hasValue() ? this.documents.value() : [];
    const convient = (d: DocumentVendu) =>
      d.actif && (d.langueId === null || (d.langueId === this.langue().id && (d.niveau === null || d.niveau === ligne.niveau)));
    return catalogue
      .filter((d) => convient(d) || ligne.livres?.includes(d.id))
      .sort((a, b) => Number(b.niveau === ligne.niveau) - Number(a.niveau === ligne.niveau) || a.titre.localeCompare(b.titre, 'fr'));
  }

  protected titres(ligne: LigneNiveau): string {
    const catalogue = this.documents.hasValue() ? this.documents.value() : [];
    return catalogue.filter((d) => ligne.livres?.includes(d.id)).map((d) => d.titre).join(', ');
  }

  protected async enregistrer(): Promise<void> {
    this.erreur.set(null);
    const proposes = this.lignes().filter((l) => l.propose);
    if (proposes.some((l) => !Number.isInteger(l.duree) || l.duree < 1 || l.duree > 104)) {
      this.erreur.set('Chaque niveau proposé dure entre 1 et 104 semaines.');
      return;
    }
    const sansLivre = proposes.find((l) => l.livres?.length === 0);
    if (sansLivre) {
      this.erreur.set(`Choisissez le livre compris au niveau ${sansLivre.niveau}, ou décochez la case.`);
      return;
    }
    this.envoi.set(true);
    try {
      const langue = await this.api.definirNiveaux(
        this.langue().id,
        proposes.map((l) => ({
          niveau: l.niveau, dureeSemaines: l.duree, description: l.description.trim() || null, livresCompris: l.livres ?? [],
        })),
      );
      this.change.emit(langue);
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }

  private depuis(langue: Langue): LigneNiveau[] {
    return NIVEAUX.map((niveau) => {
      const n = langue.niveaux.find((x) => x.niveau === niveau);
      return {
        niveau, propose: !!n, duree: n?.dureeSemaines ?? 12, description: n?.description ?? '',
        livres: n?.livresCompris?.length ? n.livresCompris : null,
      };
    });
  }
}
