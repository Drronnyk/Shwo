import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, output, resource, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { CircleAlert, CircleCheck, Printer, Search, UsersRound, Wallet } from 'lucide';
import { EncaissementsApi } from '../../core/api/encaissements-api';
import { lireProbleme } from '../../core/api/problemes';
import { NIVEAUX } from '../../core/langues';
import { ApprenantAEncaisser, PaiementEnregistre } from '../../core/modeles';
import { Referentiel } from '../../core/referentiel';
import { Recherche } from '../../shared/format/recherche';
import { FcfaPipe, TelephonePipe } from '../../shared/format/pipes';
import { ActionsPanneau } from '../../shared/ui/actions-panneau';
import { Bouton } from '../../shared/ui/bouton';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { Montant } from '../../shared/ui/montant';
import { OngletFiche, PanneauFiche } from '../../shared/ui/panneau-fiche';
import { Pastille } from '../../shared/ui/pastille';
import { Visage } from '../../shared/ui/visage';
import { FormulaireEncaissement } from '../inscriptions/formulaire-encaissement';

const NOMBRE_AFFICHE = 30;

/**
 * « Faire un encaissement », dans le volet de droite, en deux onglets :
 * 1. Apprenant : on tape un nom ou un téléphone parmi ceux qui doivent encore payer ; la langue et le niveau
 *    réduisent la liste si besoin. On clique sur un nom, puis « Passer à l'encaissement » en bas du volet.
 * 2. Encaissement : ce que l'apprenant doit, le formulaire, puis la confirmation avec le reçu à imprimer.
 */
@Component({
  selector: 'shwo-assistant-encaissement',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Chargement, DatePipe, RouterLink, FcfaPipe, TelephonePipe, ActionsPanneau, Bouton, Icone, Montant, PanneauFiche, Pastille, FormulaireEncaissement, Visage],
  templateUrl: './assistant-encaissement.html',
  styleUrl: './assistant-encaissement.scss',
})
export class AssistantEncaissement implements OnInit {
  readonly siteId = input.required<string>();
  /** Facultatif : l'inscription déjà choisie (« Encaisser » depuis le registre) ; on ouvre sur l'onglet 2. */
  readonly preselection = input<ApprenantAEncaisser | null>(null);
  readonly nomSite = input('');
  readonly fermer = output<void>();
  /** Un paiement vient d'être enregistré : la liste derrière doit se recharger. */
  readonly encaisse = output<void>();

  private readonly api = inject(EncaissementsApi);
  protected readonly referentiel = inject(Referentiel);
  protected readonly icones = { alerte: CircleAlert, ok: CircleCheck, imprimer: Printer, recherche: Search };

  protected readonly onglet = signal('apprenant');
  protected readonly filtre = signal('');
  protected readonly langueId = signal('');
  protected readonly niveau = signal('');
  protected readonly choisi = signal<ApprenantAEncaisser | null>(null);
  protected readonly paiement = signal<PaiementEnregistre | null>(null);

  protected readonly onglets = computed<OngletFiche[]>(() => [
    { cle: 'apprenant', libelle: '1. Apprenant', icone: UsersRound },
    { cle: 'encaissement', libelle: '2. Encaissement', icone: Wallet, desactive: !this.choisi() },
  ]);

  /** Tous ceux qui doivent encore payer sur ce site. Rien à demander quand l'apprenant est déjà choisi. */
  protected readonly aEncaisser = resource({
    params: () => (this.onglet() === 'apprenant' ? { siteId: this.siteId() } : undefined),
    loader: ({ params }) => this.api.aEncaisser(params.siteId),
  });
  private readonly tous = computed(() => (this.aEncaisser.hasValue() ? this.aEncaisser.value() : []));

  /** Les cours où quelqu'un doit de l'argent : un filtre ne propose jamais une liste vide. */
  protected readonly langues = computed(() => this.referentiel.langues().filter((l) => this.tous().some((a) => a.langueId === l.id)));
  protected readonly niveaux = computed(() =>
    NIVEAUX.filter((n) => this.tous().some((a) => a.niveau === n && (!this.langueId() || a.langueId === this.langueId()))),
  );

  protected readonly trouves = computed(() =>
    this.tous().filter(
      (a) =>
        (!this.langueId() || a.langueId === this.langueId()) &&
        (!this.niveau() || a.niveau === this.niveau()) &&
        Recherche.correspond(a.nom, a.prenom, a.telephone, this.filtre()),
    ),
  );
  /** Assez pour reconnaître quelqu'un ; au-delà, on tape son nom. */
  protected readonly affiches = computed(() => this.trouves().slice(0, NOMBRE_AFFICHE));

  protected readonly erreur = computed(() => {
    const erreur = this.aEncaisser.error();
    return erreur ? lireProbleme(erreur).title : null;
  });

  ngOnInit(): void {
    const p = this.preselection();
    if (p) {
      this.choisi.set(p);
      this.onglet.set('encaissement');
    }
  }

  protected choisirLangue(evenement: Event): void {
    this.langueId.set((evenement.target as HTMLSelectElement).value);
    // Un niveau où personne ne doit rien dans cette langue n'a plus de sens.
    if (!this.niveaux().some((n) => n === this.niveau())) {
      this.niveau.set('');
    }
    this.choisi.set(null);
  }

  protected choisirNiveau(evenement: Event): void {
    this.niveau.set((evenement.target as HTMLSelectElement).value);
    this.choisi.set(null);
  }

  protected taper(evenement: Event): void {
    this.filtre.set((evenement.target as HTMLInputElement).value);
    this.choisi.set(null);
  }

  protected passerALEncaissement(): void {
    if (this.choisi()) {
      this.paiement.set(null);
      this.onglet.set('encaissement');
    }
  }

  protected paiementEnregistre(resultat: PaiementEnregistre): void {
    this.paiement.set(resultat);
    this.encaisse.emit();
  }

  /** Après une confirmation : retour à la liste, mise à jour (l'apprenant soldé en sort). */
  protected encaisserUnAutre(): void {
    this.paiement.set(null);
    this.choisi.set(null);
    this.onglet.set('apprenant');
    this.aEncaisser.reload();
  }
}
