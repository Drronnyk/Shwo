import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { debounceTime, distinctUntilChanged, from, map, of, startWith, switchMap, catchError } from 'rxjs';
import { CircleAlert, Search, UserRoundPlus } from 'lucide';
import { ApprenantsApi } from '../../core/api/apprenants-api';
import { lireProbleme } from '../../core/api/problemes';
import { Apprenant } from '../../core/modeles';
import { Session } from '../../core/session';
import { Referentiel } from '../../core/referentiel';
import { TelephonePipe } from '../../shared/format/pipes';
import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';

type EtatRecherche =
  | { etape: 'attente' }
  | { etape: 'chargement' }
  | { etape: 'resultats'; apprenants: Apprenant[] }
  | { etape: 'erreur'; message: string };

/** Il faut au moins 2 caractères : c'est la règle du back, on l'applique avant d'appeler. */
const LONGUEUR_MINIMALE = 2;

/**
 * Le point de départ du guichet : retrouver un apprenant par son nom ou son téléphone.
 * La recherche part toute seule pendant la frappe, 250 ms après la dernière touche.
 */
@Component({
  selector: 'shwo-recherche-apprenants',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, Bouton, Icone, TelephonePipe],
  templateUrl: './recherche.html',
  styleUrl: './recherche.scss',
})
export class RechercheApprenants implements OnInit {
  /** Le texte venu de la recherche de la barre du haut (?q=…), pour lancer la recherche tout de suite. */
  readonly q = input<string>();

  private readonly api = inject(ApprenantsApi);
  protected readonly session = inject(Session);
  protected readonly referentiel = inject(Referentiel);
  protected readonly icones = { recherche: Search, nouveau: UserRoundPlus, alerte: CircleAlert };

  protected readonly texte = signal('');
  protected readonly peutEnregistrer = computed(() => this.session.aLeRole('Directeur', 'Secretaire'));
  protected readonly plusieursSites = computed(() => this.session.utilisateur()?.siteId === null);

  protected readonly etat = toSignal(
    toObservable(this.texte).pipe(
      map((t) => t.trim()),
      debounceTime(250),
      distinctUntilChanged(),
      switchMap((t) =>
        t.length < LONGUEUR_MINIMALE
          ? of<EtatRecherche>({ etape: 'attente' })
          : from(this.api.rechercher(t)).pipe(
              map((apprenants): EtatRecherche => ({ etape: 'resultats', apprenants })),
              catchError((e: unknown) => of<EtatRecherche>({ etape: 'erreur', message: lireProbleme(e).title })),
              startWith<EtatRecherche>({ etape: 'chargement' }),
            ),
      ),
    ),
    { initialValue: { etape: 'attente' } as EtatRecherche },
  );

  constructor() {
    // Le nom des sites, pour le directeur qui cherche dans tous les sites.
    void this.referentiel.charger().catch(() => undefined);
  }

  ngOnInit(): void {
    const q = this.q();
    if (q) {
      this.texte.set(q);
    }
  }

  protected saisir(evenement: Event): void {
    this.texte.set((evenement.target as HTMLInputElement).value);
  }
}
