import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, output, resource, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { CircleAlert, CircleCheck, Printer, Search, UsersRound, Wallet } from 'lucide';
import { EncaissementsApi } from '../../core/api/encaissements-api';
import { lireProbleme } from '../../core/api/problemes';
import { ApprenantAEncaisser, Niveau, PaiementEnregistre } from '../../core/modeles';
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

/**
 * « Faire un encaissement », dans le volet de droite, en deux onglets :
 * 1. Apprenant : on choisit la langue et le niveau ; la liste ne garde que les apprenants qui doivent encore payer.
 *    On clique sur un nom, puis « Passer à l'encaissement » en bas du volet.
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
  /** Facultatif : l'apprenant et son cours déjà choisis (« Encaisser » depuis le registre) ; on ouvre sur l'onglet 2. */
  readonly preselection = input<{ apprenant: ApprenantAEncaisser; langueId: string; niveau: Niveau } | null>(null);
  readonly nomSite = input('');
  readonly fermer = output<void>();
  /** Un paiement vient d'être enregistré : la liste derrière doit se recharger. */
  readonly encaisse = output<void>();

  private readonly api = inject(EncaissementsApi);
  protected readonly referentiel = inject(Referentiel);
  protected readonly icones = { alerte: CircleAlert, ok: CircleCheck, imprimer: Printer, recherche: Search };

  protected readonly onglet = signal('apprenant');
  protected readonly langueId = signal<string | null>(null);
  protected readonly niveau = signal<Niveau | null>(null);
  protected readonly filtre = signal('');
  protected readonly choisi = signal<ApprenantAEncaisser | null>(null);
  protected readonly paiement = signal<PaiementEnregistre | null>(null);

  protected readonly onglets = computed<OngletFiche[]>(() => [
    { cle: 'apprenant', libelle: '1. Apprenant', icone: UsersRound },
    { cle: 'encaissement', libelle: '2. Encaissement', icone: Wallet, desactive: !this.choisi() },
  ]);

  /** Seules les langues ouvertes sur ce site, avec au moins un niveau. */
  protected readonly langues = computed(() =>
    this.referentiel.langues().filter((l) => l.sitesActifs.includes(this.siteId()) && l.niveaux.length > 0),
  );
  protected readonly langue = computed(() => this.langues().find((l) => l.id === this.langueId()) ?? null);

  protected readonly aEncaisser = resource({
    params: () => {
      const langueId = this.langueId();
      const niveau = this.niveau();
      return langueId && niveau ? { siteId: this.siteId(), langueId, niveau } : undefined;
    },
    loader: ({ params }) => this.api.aEncaisser(params.siteId, params.langueId, params.niveau),
  });

  protected readonly affiches = computed(() => {
    const liste = this.aEncaisser.hasValue() ? this.aEncaisser.value() : [];
    return liste.filter((a) => Recherche.correspond(a.nom, a.prenom, a.telephone, this.filtre()));
  });

  protected readonly erreur = computed(() => {
    const erreur = this.aEncaisser.error();
    return erreur ? lireProbleme(erreur).title : null;
  });

  protected readonly cours = computed(() => {
    const l = this.langue();
    return l && this.niveau() ? `${l.nom} ${this.niveau()}` : '';
  });

  ngOnInit(): void {
    const p = this.preselection();
    if (p) {
      this.langueId.set(p.langueId);
      this.niveau.set(p.niveau);
      this.choisi.set(p.apprenant);
      this.onglet.set('encaissement');
    }
  }

  protected choisirLangue(id: string): void {
    this.langueId.set(id);
    // Un niveau que la nouvelle langue ne propose pas n'a plus de sens.
    if (!this.langue()?.niveaux.some((n) => n.niveau === this.niveau())) {
      this.niveau.set(null);
    }
    this.choisi.set(null);
  }

  protected choisirNiveau(niveau: Niveau): void {
    this.niveau.set(niveau);
    this.choisi.set(null);
  }

  protected taper(evenement: Event): void {
    this.filtre.set((evenement.target as HTMLInputElement).value);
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
