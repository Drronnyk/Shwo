import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Check } from 'lucide';
import { EtapesDeDemarrage } from '../../core/modeles';
import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';

interface Etape {
  cle: keyof EtapesDeDemarrage;
  libelle: string;
  /** Le bouton, quand c'est l'étape à faire maintenant. */
  action: string;
  lien: string;
  parametres?: Record<string, number>;
}

/** Dans l'ordre où chacune devient possible : une session demande un site, une langue avec un prix et un créneau. */
const ETAPES: Etape[] = [
  { cle: 'site', libelle: 'Site', action: 'Créer mon premier site', lien: '/sites', parametres: { nouveau: 1 } },
  { cle: 'languesEtPrix', libelle: 'Langues et prix', action: 'Régler les langues et les prix', lien: '/langues' },
  { cle: 'creneaux', libelle: 'Créneaux', action: 'Ajouter un créneau', lien: '/parametres/creneaux' },
  { cle: 'session', libelle: 'Première session', action: 'Ouvrir une session', lien: '/sessions' },
  { cle: 'equipe', libelle: 'Équipe', action: 'Ajouter mon équipe', lien: '/personnel' },
];

/**
 * La mise en route d'un nouveau centre, cochée d'après ce qui est enregistré. Un seul bouton : la première étape
 * qui reste à faire. Les autres restent ouvertes d'un clic, pour qui préfère un autre ordre.
 */
@Component({
  selector: 'shwo-premiers-pas',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Bouton, Icone, RouterLink],
  template: `
    <section class="feuille" aria-labelledby="titre-premiers-pas">
      <header class="entete">
        <h2 id="titre-premiers-pas">{{ siteFait() ? 'Préparez votre centre' : 'Commencez par votre premier site' }}</h2>
        @if (siteFait()) {
          <button shwoBouton variante="discret" type="button" (click)="masquer.emit()">Masquer</button>
        }
      </header>
      <ol class="etapes">
        @for (e of suivi(); track e.cle) {
          <li class="etape" [class.etape--faite]="e.faite" [class.etape--maintenant]="e.cle === prochaine()?.cle"
              [attr.aria-current]="e.cle === prochaine()?.cle ? 'step' : null">
            <span class="etape__rang">
              @if (e.faite) {
                <shwo-icone [icone]="fait" taille="1.1em" libelle="Fait" />
              } @else {
                {{ $index + 1 }}
              }
            </span>
            @if (siteFait() && !e.faite) {
              <a [routerLink]="e.lien" [queryParams]="e.parametres">{{ e.libelle }}</a>
            } @else {
              <span>{{ e.libelle }}</span>
            }
          </li>
        }
      </ol>
      @if (prochaine(); as p) {
        <a shwoBouton [routerLink]="p.lien" [queryParams]="p.parametres">{{ p.action }}</a>
      }
    </section>
  `,
  styles: `
    .feuille { padding: var(--e5); }
    .entete { display: flex; align-items: center; justify-content: space-between; gap: var(--e3); }
    .etapes {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(min(100%, 10rem), 1fr));
      gap: var(--e3) var(--e4);
      margin: var(--e4) 0 var(--e5);
      padding: 0;
      list-style: none;
    }
    .etape { display: flex; align-items: center; gap: var(--e3); font-size: 0.9375rem; font-weight: 600; color: var(--encre); }
    .etape a { color: inherit; }
    .etape--faite { font-weight: 500; color: var(--texte-doux); }
    .etape__rang {
      display: grid;
      place-items: center;
      flex: none;
      width: 2rem;
      height: 2rem;
      border: 1px solid var(--trait);
      border-radius: 50%;
      color: var(--texte-doux);
    }
    .etape--faite .etape__rang { border-color: transparent; background: var(--lavande); color: var(--amethyste); }
    .etape--maintenant .etape__rang { border-color: var(--amethyste); background: var(--amethyste); color: var(--blanc); }
  `,
})
export class PremiersPas {
  /** Null : pas encore lues (ou illisibles) ; le guide part alors du premier site. */
  readonly etapes = input<EtapesDeDemarrage | null>(null);
  readonly masquer = output<void>();

  protected readonly fait = Check;
  protected readonly siteFait = computed(() => !!this.etapes()?.site);
  protected readonly suivi = computed(() => ETAPES.map((e) => ({ ...e, faite: this.etapes()?.[e.cle] ?? false })));
  protected readonly prochaine = computed(() => this.suivi().find((e) => !e.faite));
}
