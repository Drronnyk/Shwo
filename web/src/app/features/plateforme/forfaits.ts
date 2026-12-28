import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { ArrowLeft, ArrowRight, Check, CircleAlert, Eye, EyeOff, Pencil, Plus, Trash2 } from 'lucide';
import { ForfaitsApi } from '../../core/api/forfaits-api';
import { lireProbleme } from '../../core/api/problemes';
import { Forfait } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { lignesForfait, prixForfait } from '../../shared/format/forfait';
import { Bouton } from '../../shared/ui/bouton';
import { Chargement } from '../../shared/ui/chargement';
import { Confirmation } from '../../shared/ui/confirmation';
import { Icone } from '../../shared/ui/icone';
import { MenuLigne } from '../../shared/ui/menu-ligne';
import { PanneauFiche } from '../../shared/ui/panneau-fiche';
import { Pastille } from '../../shared/ui/pastille';
import { FormulaireForfait } from './formulaire-forfait';

/**
 * L'onglet Forfaits et tarifs de l'administrateur de la plateforme : les abonnements à Shwo.
 * Chaque carte montre ce que le visiteur lit sur la page d'accueil ; un changement y est visible aussitôt.
 */
@Component({
  selector: 'shwo-forfaits-plateforme',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Bouton, Chargement, FormulaireForfait, Icone, MenuLigne, PanneauFiche, Pastille],
  templateUrl: './forfaits.html',
  styleUrl: './forfaits.scss',
})
export class ForfaitsPlateforme implements OnInit {
  private readonly api = inject(ForfaitsApi);
  private readonly notifications = inject(Notifications);
  private readonly confirmation = inject(Confirmation);
  protected readonly icones = {
    ajouter: Plus, alerte: CircleAlert, avancer: ArrowLeft, coche: Check, masquer: EyeOff, modifier: Pencil,
    publier: Eye, reculer: ArrowRight, supprimer: Trash2,
  };

  /** Null tant que la liste n'est pas arrivée. */
  protected readonly forfaits = signal<Forfait[] | null>(null);
  protected readonly cartes = computed(() =>
    (this.forfaits() ?? []).map((forfait) => ({ forfait, prix: prixForfait(forfait), lignes: lignesForfait(forfait) })),
  );
  protected readonly erreur = signal<string | null>(null);
  protected readonly envoi = signal(false);

  /** Le forfait ouvert dans le panneau, ou « nouveau ». */
  protected readonly edition = signal<Forfait | 'nouveau' | null>(null);
  protected readonly enEdition = computed(() => {
    const edition = this.edition();
    return edition === 'nouveau' ? null : edition;
  });

  async ngOnInit(): Promise<void> {
    await this.agir(() => this.api.lister());
  }

  protected enregistre(forfaits: Forfait[]): void {
    this.forfaits.set(forfaits);
    this.edition.set(null);
    this.notifications.afficher('Forfait enregistré.');
  }

  protected async publier(forfait: Forfait, publie: boolean): Promise<void> {
    const { id, ...saisie } = forfait;
    await this.confirmation.demander({
      operation: `${publie ? 'publier' : 'masquer'} « ${forfait.nom} »`,
      consequence: publie ? 'Les visiteurs le verront aussitôt sur la page d’accueil.' : 'Les visiteurs ne le verront plus sur la page d’accueil.',
      bouton: publie ? 'Publier' : 'Masquer',
      faire: async () => {
        this.forfaits.set(await this.api.modifier(id, { ...saisie, publie }));
        this.notifications.afficher(
          publie ? `« ${forfait.nom} » est visible sur la page d’accueil.` : `« ${forfait.nom} » n’est plus sur la page d’accueil.`,
        );
      },
    });
  }

  /** Échange le forfait avec son voisin : -1 vers le début, 1 vers la fin. */
  protected async deplacer(position: number, pas: -1 | 1): Promise<void> {
    const ids = (this.forfaits() ?? []).map((f) => f.id);
    [ids[position], ids[position + pas]] = [ids[position + pas], ids[position]];
    await this.agir(() => this.api.ordonner(ids));
  }

  protected async supprimer(forfait: Forfait): Promise<void> {
    await this.confirmation.demander({
      operation: `supprimer « ${forfait.nom} »`,
      consequence: 'Ses prix et ses limites seront perdus. Pour le retirer seulement de la page d’accueil, choisissez plutôt « Masquer ».',
      bouton: 'Supprimer',
      danger: true,
      faire: async () => {
        this.forfaits.set(await this.api.supprimer(forfait.id));
        this.notifications.afficher(`« ${forfait.nom} » est supprimé.`);
      },
    });
  }

  private async agir(action: () => Promise<Forfait[]>): Promise<void> {
    this.erreur.set(null);
    this.envoi.set(true);
    try {
      this.forfaits.set(await action());
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }
}
