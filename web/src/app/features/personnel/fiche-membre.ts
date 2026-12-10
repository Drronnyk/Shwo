import { ChangeDetectionStrategy, Component, computed, inject, input, resource } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ArrowLeft, CircleAlert, Pencil } from 'lucide';
import { PersonnelApi } from '../../core/api/personnel-api';
import { lireProbleme } from '../../core/api/problemes';
import { Referentiel } from '../../core/referentiel';
import { libelleRole } from '../../shared/format/libelles';
import { TelephonePipe } from '../../shared/format/pipes';
import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';
import { Pastille } from '../../shared/ui/pastille';

/** La fiche d'un membre du personnel : son poste, ses coordonnées et sa date d'arrivée. */
@Component({
  selector: 'shwo-fiche-membre',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, DatePipe, TelephonePipe, Bouton, Icone, Pastille],
  template: `
    <div class="page">
      <header class="page__entete">
        <div>
          <a class="page__retour" routerLink="/personnel">
            <shwo-icone [icone]="icones.retour" taille="1em" />
            Personnel
          </a>
          @if (membre.value(); as m) {
            <h1>{{ m.prenom }} {{ m.nom }}</h1>
            <p>
              {{ libelleRole(m.role) }}
              <shwo-pastille [ton]="m.actif ? 'actif' : 'neutre'">{{ m.actif ? 'Actif' : 'Désactivé' }}</shwo-pastille>
            </p>
          } @else {
            <h1>Fiche du membre</h1>
          }
        </div>
        @if (membre.value()?.actif) {
          <a shwoBouton variante="secondaire" [routerLink]="['/personnel', id(), 'modifier']">
            <shwo-icone [icone]="icones.modifier" taille="1.1em" />
            Modifier
          </a>
        }
      </header>

      @if (erreur(); as probleme) {
        <p class="etat etat--erreur" role="alert">
          <shwo-icone [icone]="icones.alerte" taille="1.15em" />
          <span>{{ probleme.status === 404 ? "Ce membre du personnel n'existe pas." : probleme.title }}</span>
        </p>
      } @else if (membre.value(); as m) {
        <section class="feuille" aria-labelledby="titre-poste">
          <h2 id="titre-poste" class="fiche-membre__titre">Poste</h2>
          <dl class="fiche">
            <dt>Poste</dt>
            <dd>{{ libelleRole(m.role) }}</dd>
            <dt>Site</dt>
            <dd>{{ m.siteId ? referentiel.nomSite(m.siteId) : 'Tous les sites' }}</dd>
            @if (m.role === 'Enseignant') {
              <dt>Langues enseignées</dt>
              <dd>{{ langues() }}</dd>
            }
            <dt>Arrivée</dt>
            <dd>{{ m.arriveLe | date: 'd MMMM y' }}</dd>
          </dl>
        </section>

        <section class="feuille" aria-labelledby="titre-coordonnees">
          <h2 id="titre-coordonnees" class="fiche-membre__titre">Coordonnées</h2>
          <dl class="fiche">
            <dt>Téléphone</dt>
            <dd>{{ m.telephone | telephone }}</dd>
            <dt>E-mail</dt>
            <dd>{{ m.email ?? 'Non renseigné' }}</dd>
          </dl>
        </section>
      } @else {
        <p class="etat">Chargement de la fiche…</p>
      }
    </div>
  `,
  styles: `
    .feuille + .feuille {
      margin-top: var(--e5);
    }

    .fiche-membre__titre {
      margin-bottom: var(--e3);
      font-size: var(--taille-l);
    }

    shwo-pastille {
      margin-left: var(--e2);
    }
  `,
})
export class FicheMembre {
  /** Lu dans l'adresse : /personnel/:id */
  readonly id = input.required<string>();

  private readonly api = inject(PersonnelApi);
  protected readonly referentiel = inject(Referentiel);
  protected readonly icones = { retour: ArrowLeft, alerte: CircleAlert, modifier: Pencil };
  protected readonly libelleRole = libelleRole;

  protected readonly membre = resource({
    params: () => this.id(),
    loader: ({ params }) => this.api.obtenir(params),
  });

  protected readonly erreur = computed(() => {
    const erreur = this.membre.error();
    return erreur ? lireProbleme(erreur) : null;
  });

  protected readonly langues = computed(() =>
    (this.membre.value()?.languesEnseignees ?? []).map((l) => this.referentiel.nomLangue(l)).join(', '),
  );

  constructor() {
    void this.referentiel.charger().catch(() => undefined);
  }
}
