import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { CircleAlert, Wallet } from 'lucide';
import { lireProbleme } from '../../core/api/problemes';
import { ModePaiement } from '../../core/modeles';
import { TOUS_LES_MODES, demandeReference } from '../../core/moyens-paiement';
import { Notifications } from '../../core/notifications';
import { libelleMode } from '../../shared/format/libelles';
import { Icone } from '../../shared/ui/icone';
import { EtatParametres } from './etat-parametres';
import { PanneauSection } from './panneau-section';

/**
 * Paramètres › Paiements : un interrupteur par moyen de paiement. Désactivé, un moyen ne se propose plus au guichet ;
 * les paiements déjà reçus et leurs reçus ne changent pas. Le dernier moyen actif ne se désactive pas.
 */
@Component({
  selector: 'shwo-section-paiements',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icone, PanneauSection],
  template: `
    <shwo-panneau-section cle="paiements" titre="Paiements" sousTitre="Les moyens proposés au guichet." [icone]="icones.section">
      @if (erreur(); as message) {
        <p class="etat etat--erreur" role="alert">
          <shwo-icone [icone]="icones.alerte" taille="1.15em" />
          <span>{{ message }}</span>
        </p>
      }

      <ul class="rangees" aria-label="Moyens de paiement">
        @for (m of moyens(); track m.mode) {
          <li class="rangee">
            <span class="rangee__textes">
              <span class="rangee__nom">{{ m.libelle }}</span>
              <span class="rangee__detail">{{ m.detail }}</span>
            </span>
            <label class="interrupteur">
              <span class="visuellement-cache">Accepter : {{ m.libelle }}</span>
              <input type="checkbox" role="switch" [checked]="m.actif" [disabled]="envoi() || m.dernier"
                (change)="basculer(m.mode, $event)" />
              <span class="interrupteur__piste" aria-hidden="true"></span>
            </label>
          </li>
        }
      </ul>
    </shwo-panneau-section>
  `,
})
export class SectionPaiements {
  private readonly etat = inject(EtatParametres);
  private readonly notifications = inject(Notifications);
  protected readonly icones = { section: Wallet, alerte: CircleAlert };

  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);

  protected readonly moyens = computed(() => {
    const actifs = this.etat.centre()?.modesPaiement ?? [];
    return TOUS_LES_MODES.map((mode) => {
      const actif = actifs.includes(mode);
      const dernier = actif && actifs.length === 1;
      const reference = demandeReference(mode) ? 'Référence demandée, imprimée sur le reçu' : 'Sans référence';
      return { mode, actif, dernier, libelle: libelleMode(mode), detail: dernier ? 'Gardez au moins un moyen' : reference };
    });
  });

  protected async basculer(mode: ModePaiement, evenement: Event): Promise<void> {
    const interrupteur = evenement.target as HTMLInputElement;
    const actif = interrupteur.checked;
    const modes = this.moyens()
      .filter((m) => (m.mode === mode ? actif : m.actif))
      .map((m) => m.mode);

    this.erreur.set(null);
    this.envoi.set(true);
    try {
      await this.etat.choisirModesPaiement(modes);
      this.notifications.afficher(`${libelleMode(mode)} : ${actif ? 'activé' : 'désactivé'} au guichet.`);
    } catch (e) {
      // L'interrupteur revient à sa place : rien n'a changé.
      interrupteur.checked = !actif;
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }
}
