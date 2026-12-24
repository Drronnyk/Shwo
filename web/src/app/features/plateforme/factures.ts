import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { BadgeCheck, CircleAlert, Download, Landmark } from 'lucide';
import { FacturesApi } from '../../core/api/factures-api';
import { lireProbleme } from '../../core/api/problemes';
import { enregistrerFichier } from '../../core/enregistrer-fichier';
import { EmetteurFactures, Facture } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { etatFacture } from '../../shared/format/facture';
import { FcfaPipe } from '../../shared/format/pipes';
import { Bouton } from '../../shared/ui/bouton';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { PanneauFiche } from '../../shared/ui/panneau-fiche';
import { Pastille } from '../../shared/ui/pastille';
import { FormulaireEmetteur } from './formulaire-emetteur';
import { FormulaireReglement } from './formulaire-reglement';

/** L'onglet Factures de l'administrateur : les abonnements facturés à chaque centre, et ce qui reste à recevoir. */
@Component({
  selector: 'shwo-factures-plateforme',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Bouton, Chargement, DatePipe, FcfaPipe, FormulaireEmetteur, FormulaireReglement, Icone, PanneauFiche, Pastille],
  templateUrl: './factures.html',
  styleUrl: './factures.scss',
})
export class FacturesPlateforme implements OnInit {
  private readonly api = inject(FacturesApi);
  private readonly notifications = inject(Notifications);
  protected readonly icones = { alerte: CircleAlert, emetteur: Landmark, regler: BadgeCheck, telecharger: Download };
  protected readonly etat = etatFacture;

  /** Null tant que la liste n'est pas arrivée. */
  protected readonly factures = signal<Facture[] | null>(null);
  protected readonly emetteur = signal<EmetteurFactures | null>(null);
  protected readonly erreur = signal<string | null>(null);
  protected readonly aPayer = computed(() => (this.factures() ?? []).filter((f) => f.statut === 'APayer'));
  protected readonly totalAPayer = computed(() => this.aPayer().reduce((total, f) => total + f.montantFcfa, 0));

  protected readonly aRegler = signal<Facture | null>(null);
  protected readonly reglageOuvert = signal(false);

  async ngOnInit(): Promise<void> {
    try {
      const [factures, emetteur] = await Promise.all([this.api.toutes(), this.api.emetteur()]);
      this.factures.set(factures);
      this.emetteur.set(emetteur);
    } catch (e) {
      this.erreur.set(lireProbleme(e).title);
    }
  }

  protected reglee(factures: Facture[]): void {
    this.notifications.afficher(`Paiement de « ${this.aRegler()?.centre} » noté : son mois suivant est ouvert.`);
    this.factures.set(factures);
    this.aRegler.set(null);
  }

  protected emetteurEnregistre(emetteur: EmetteurFactures): void {
    this.emetteur.set(emetteur);
    this.reglageOuvert.set(false);
    this.notifications.afficher('Coordonnées de facturation enregistrées.');
  }

  protected async telecharger(facture: Facture): Promise<void> {
    try {
      enregistrerFichier(await this.api.pdf(facture.id), `${facture.numero}.pdf`);
    } catch (e) {
      this.notifications.afficher(`La facture n’a pas pu être préparée. ${lireProbleme(e).title}`, 'erreur');
    }
  }
}
