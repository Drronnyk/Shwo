import {
  AfterViewInit, ChangeDetectionStrategy, Component, ElementRef, computed, inject, input, output, signal, viewChild,
} from '@angular/core';
import { ChartColumn, BookOpen, Coins, GraduationCap, Pencil, X } from 'lucide';
import { LanguesApi } from '../../core/api/langues-api';
import { lireProbleme } from '../../core/api/problemes';
import { cequiManque, plageNiveaux, preparation } from '../../core/langues';
import { Langue } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { Referentiel } from '../../core/referentiel';
import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';
import { Onglet, Onglets } from '../../shared/ui/onglets';
import { OngletEnseignants } from './onglet-enseignants';
import { OngletNiveaux } from './onglet-niveaux';
import { OngletStatistiques } from './onglet-statistiques';
import { OngletTarifs } from './onglet-tarifs';

/**
 * Le panneau latéral d'une langue, ouvert par-dessus la liste : son identité, les sites où elle est ouverte,
 * puis quatre onglets (Niveaux, Tarifs, Enseignants, Statistiques). C'est une vraie boîte modale :
 * le focus y reste, Échap la ferme.
 */
@Component({
  selector: 'shwo-fiche-langue',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Bouton, Icone, Onglet, Onglets, OngletEnseignants, OngletNiveaux, OngletStatistiques, OngletTarifs],
  template: `
    <dialog #panneau class="panneau" aria-labelledby="panneau-titre" (close)="fermer.emit()" (click)="clicFond($event)">
      @if (langue(); as l) {
        <div class="panneau__contenu" [style.--couleur-langue]="l.couleur">
          <header class="panneau__entete">
            <img class="panneau__drapeau" [src]="'drapeaux/' + l.drapeau + '.svg'" alt="" width="48" height="36" />
            <div class="panneau__titres">
              <h2 id="panneau-titre">{{ l.nom }} <span class="panneau__code">{{ l.code.toUpperCase() }}</span></h2>
              <p>{{ plage(l) }} · {{ l.nombreEcheances }} échéance{{ l.nombreEcheances > 1 ? 's' : '' }} par niveau</p>
            </div>
            @if (peutModifier()) {
              <button shwoBouton variante="secondaire" type="button" (click)="modifier.emit(l)">
                <shwo-icone [icone]="icones.modifier" taille="1.05em" />
                Modifier
              </button>
            }
            <button type="button" class="panneau__fermer" aria-label="Fermer la fiche" (click)="panneau.close()">
              <shwo-icone [icone]="icones.fermer" taille="1.25em" />
            </button>
          </header>

          @if (l.description) {
            <p class="panneau__description">{{ l.description }}</p>
          }

          @if (erreur(); as message) {
            <p class="etat etat--erreur" role="alert">{{ message }}</p>
          }

          <section aria-labelledby="titre-sites">
            <h3 id="titre-sites" class="panneau__sous-titre">Sites</h3>
            <ul class="sites">
              @for (s of etatsSites(); track s.site.id) {
                <li class="site" [class.site--ouvert]="s.preparation.ouverte">
                  @if (peutModifier()) {
                    <label class="site__bascule">
                      <input type="checkbox" role="switch" [checked]="s.preparation.ouverte" [disabled]="envoiSite() === s.site.id"
                        (change)="ouvrir(l, s.site.id, $any($event.target).checked)" />
                      {{ s.site.nom }}
                    </label>
                  } @else {
                    <span class="site__bascule">{{ s.site.nom }}</span>
                  }
                  <span class="site__etat" [class.site__etat--prete]="s.preparation.prete">
                    {{ s.preparation.prete ? 'Prête' : s.manque }}
                  </span>
                </li>
              }
            </ul>
          </section>

          <shwo-onglets titre="Fiche de la langue">
            <shwo-onglet libelle="Niveaux" [icone]="icones.niveaux" [compteur]="l.niveaux.length">
              <shwo-onglet-niveaux [langue]="l" [peutModifier]="peutModifier()" (change)="changee()" />
            </shwo-onglet>
            <shwo-onglet libelle="Tarifs" [icone]="icones.tarifs" [alerte]="aCompleter()">
              <shwo-onglet-tarifs [langue]="l" [sites]="referentiel.sites()" [tarifs]="referentiel.tarifs()"
                [peutModifier]="peutModifier()" (change)="changee()" />
            </shwo-onglet>
            <shwo-onglet libelle="Enseignants" [icone]="icones.enseignants">
              <shwo-onglet-enseignants [langue]="l" [peutModifier]="peutModifier()" />
            </shwo-onglet>
            <shwo-onglet libelle="Statistiques" [icone]="icones.statistiques">
              <shwo-onglet-statistiques [langue]="l" [siteId]="siteId()" />
            </shwo-onglet>
          </shwo-onglets>
        </div>
      }
    </dialog>
  `,
  styles: `
    .panneau {
      position: fixed; inset: 0 0 0 auto; width: min(46rem, 100vw); max-width: none; height: 100dvh; max-height: none;
      margin: 0; padding: 0; border: 0; border-left: 1px solid var(--trait);
      background: var(--surface); color: var(--texte); box-shadow: var(--ombre-flottante);
      animation: panneau-entree 220ms ease-out;
    }
    .panneau::backdrop { background: color-mix(in srgb, var(--encre) 35%, transparent); }
    @keyframes panneau-entree { from { transform: translateX(2rem); opacity: 0; } }
    @media (prefers-reduced-motion: reduce) { .panneau { animation: none; } }
    .panneau__contenu {
      display: flex; flex-direction: column; gap: var(--e5); min-height: 100%;
      padding: var(--e5) var(--e5) var(--e7); border-top: 6px solid var(--couleur-langue);
    }
    .panneau__entete { display: flex; align-items: center; gap: var(--e4); }
    .panneau__drapeau { width: 3rem; height: auto; border-radius: 6px; box-shadow: 0 0 0 1px var(--trait); }
    .panneau__titres { flex: 1; min-width: 0; }
    .panneau__titres h2 { font-size: var(--taille-xl); }
    .panneau__titres p { color: var(--texte-doux); }
    .panneau__code {
      margin-left: var(--e1); padding: 1px var(--e2); border-radius: 6px; vertical-align: middle;
      background: var(--couleur-langue); color: #fff; font-size: var(--taille-s); font-weight: 700; letter-spacing: 0.05em;
    }
    .panneau__fermer {
      display: grid; place-items: center; width: 2.5rem; height: 2.5rem; border: 0; border-radius: 50%;
      background: transparent; color: var(--texte-doux); cursor: pointer;
    }
    .panneau__fermer:hover { background: var(--lavande); color: var(--encre); }
    .panneau__fermer:focus-visible { outline: none; box-shadow: var(--focus); }
    .panneau__description { color: var(--texte); }
    .panneau__sous-titre { margin-bottom: var(--e2); font-size: var(--taille-s); font-weight: 650; color: var(--texte-doux); }
    .sites { display: flex; flex-wrap: wrap; gap: var(--e2); margin: 0; padding: 0; list-style: none; }
    .site {
      display: flex; flex-direction: column; gap: 2px; padding: var(--e2) var(--e3);
      border: 1.5px dashed var(--trait); border-radius: var(--rayon-controle); color: var(--texte-doux);
    }
    .site--ouvert { border-style: solid; border-color: color-mix(in srgb, var(--couleur-langue) 45%, var(--trait)); color: var(--texte); }
    .site__bascule { display: flex; align-items: center; gap: var(--e2); font-weight: 600; cursor: pointer; }
    .site__bascule input { accent-color: var(--couleur-langue); }
    .site__etat { font-size: var(--taille-xs); font-weight: 600; color: var(--ocre); }
    .site__etat--prete { color: var(--vert); }
    @media (max-width: 600px) {
      .panneau__contenu { padding: var(--e4); }
      .panneau__entete { flex-wrap: wrap; }
    }
  `,
})
export class FicheLangue implements AfterViewInit {
  readonly langueId = input.required<string>();
  /** Le site filtré dans la liste ; null : tous les sites. */
  readonly siteId = input<string | null>(null);
  readonly peutModifier = input(false);
  readonly fermer = output<void>();
  readonly modifier = output<Langue>();
  /** Le référentiel a changé : la liste relit ses chiffres. */
  readonly change = output<void>();

  private readonly api = inject(LanguesApi);
  private readonly notifications = inject(Notifications);
  protected readonly referentiel = inject(Referentiel);
  private readonly panneau = viewChild.required<ElementRef<HTMLDialogElement>>('panneau');
  protected readonly icones = {
    modifier: Pencil, fermer: X, niveaux: GraduationCap, tarifs: Coins, enseignants: BookOpen, statistiques: ChartColumn,
  };

  protected readonly envoiSite = signal<string | null>(null);
  protected readonly erreur = signal<string | null>(null);

  protected readonly langue = computed(() => this.referentiel.langue(this.langueId()));

  protected readonly etatsSites = computed(() => {
    const langue = this.langue();
    if (!langue) {
      return [];
    }
    return this.referentiel.sites().map((site) => {
      const p = preparation(langue, this.referentiel.tarifs(), site.id);
      return { site, preparation: p, manque: cequiManque(p) };
    });
  });

  /** Un site ouvert sans tous ses prix : l'onglet Tarifs le signale. */
  protected readonly aCompleter = computed(() =>
    this.etatsSites().some((s) => s.preparation.ouverte && !s.preparation.prete && !s.preparation.sansNiveau),
  );

  protected readonly plage = (l: Langue) => plageNiveaux(l.niveaux);

  ngAfterViewInit(): void {
    this.panneau().nativeElement.showModal();
  }

  /** Un clic sur le voile, hors du panneau, le ferme. */
  protected clicFond(evenement: MouseEvent): void {
    if (evenement.target === this.panneau().nativeElement) {
      this.panneau().nativeElement.close();
    }
  }

  protected async ouvrir(langue: Langue, siteId: string, ouverte: boolean): Promise<void> {
    this.erreur.set(null);
    this.envoiSite.set(siteId);
    try {
      await this.api.changerOuverture(langue.id, siteId, ouverte);
      this.notifications.afficher(
        `${langue.nom} est ${ouverte ? 'ouverte' : 'fermée'} sur le site ${this.referentiel.nomSite(siteId)}.`,
      );
      await this.changee();
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoiSite.set(null);
    }
  }

  protected async changee(): Promise<void> {
    await this.referentiel.recharger();
    this.change.emit();
  }
}
