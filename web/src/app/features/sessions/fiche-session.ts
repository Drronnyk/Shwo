import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, output, resource, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CalendarDays, CircleAlert, Lock, LockOpen, Pencil, UsersRound } from 'lucide';
import { lireProbleme } from '../../core/api/problemes';
import { SessionsApi } from '../../core/api/sessions-api';
import { SessionFormation } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { Referentiel } from '../../core/referentiel';
import { libelleStatut, tonStatut } from '../../shared/format/libelles';
import { FcfaPipe, TelephonePipe } from '../../shared/format/pipes';
import { Bouton } from '../../shared/ui/bouton';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { Montant } from '../../shared/ui/montant';
import { OngletFiche, PanneauFiche } from '../../shared/ui/panneau-fiche';
import { Pastille } from '../../shared/ui/pastille';
import { Visage } from '../../shared/ui/visage';
import { etatInscriptions, resumeEmploiDuTemps, resumePlaces } from './affichage';
import { FormulaireSession } from './formulaire-session';

/** La fiche d'une session, dans le volet de droite : ses inscrits, et ses réglages que l'on peut modifier. */
@Component({
  selector: 'shwo-fiche-session',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Bouton, Chargement, DatePipe, FcfaPipe, FormulaireSession, Icone, Montant, PanneauFiche, Pastille, RouterLink, TelephonePipe, Visage],
  templateUrl: './fiche-session.html',
})
export class FicheDeSession {
  readonly id = input.required<string>();
  /** Ouvre directement les réglages en modification (le « Modifier » du menu ⋮). */
  readonly edition = input(false);
  readonly fermer = output<void>();
  /** Un réglage a changé : la liste derrière se recharge. */
  readonly modifie = output<void>();

  private readonly api = inject(SessionsApi);
  private readonly notifications = inject(Notifications);
  protected readonly referentiel = inject(Referentiel);
  protected readonly icones = { alerte: CircleAlert, modifier: Pencil, fermer: Lock, rouvrir: LockOpen };
  protected readonly etat = etatInscriptions;
  protected readonly emploiDuTemps = resumeEmploiDuTemps;
  protected readonly places = resumePlaces;
  protected readonly libelleStatut = libelleStatut;
  protected readonly tonStatut = tonStatut;

  protected readonly fiche = resource({ params: () => this.id(), loader: ({ params }) => this.api.obtenir(params) });
  protected readonly session = computed(() => (this.fiche.hasValue() ? this.fiche.value().session : null));
  protected readonly inscrits = computed(() => (this.fiche.hasValue() ? this.fiche.value().inscrits : []));

  protected readonly onglet = linkedSignal<string>(() => (this.edition() ? 'reglages' : 'inscrits'));
  protected readonly onglets = computed<OngletFiche[]>(() => [
    { cle: 'inscrits', libelle: 'Inscrits', icone: UsersRound, compteur: this.fiche.hasValue() ? this.inscrits().length : null },
    { cle: 'reglages', libelle: 'Réglages', icone: CalendarDays },
  ]);
  protected readonly enEdition = linkedSignal(() => this.edition());
  protected readonly envoi = signal(false);
  private readonly echec = signal<string | null>(null);
  protected readonly erreur = computed(() => {
    const chargement = this.fiche.error();
    return this.echec() ?? (chargement ? lireProbleme(chargement).title : null);
  });

  protected modifier(): void {
    this.onglet.set('reglages');
    this.enEdition.set(true);
  }

  protected enregistree(session: SessionFormation): void {
    this.enEdition.set(false);
    this.fiche.reload(); // les dates des inscrits ont pu bouger aussi
    this.notifications.afficher(`Session ${this.referentiel.nomFormation(session)} enregistrée.`);
    this.modifie.emit();
  }

  protected async changerInscriptions(session: SessionFormation): Promise<void> {
    this.envoi.set(true);
    this.echec.set(null);
    try {
      const apres = await (session.inscriptionsFermees ? this.api.rouvrirInscriptions(session.id) : this.api.fermerInscriptions(session.id));
      this.fiche.reload();
      this.notifications.afficher(apres.inscriptionsFermees ? 'Inscriptions fermées pour cette session.' : 'Inscriptions rouvertes pour cette session.');
      this.modifie.emit();
    } catch (e) {
      const probleme = lireProbleme(e);
      this.echec.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }
}
