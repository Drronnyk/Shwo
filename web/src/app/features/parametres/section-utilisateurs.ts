import { ChangeDetectionStrategy, Component, computed, inject, resource, signal, viewChild } from '@angular/core';
import { CircleAlert, CircleUserRound, Eye, KeyRound, Power, PowerOff, Search, Send, ShieldCheck, UserCog, UserRoundPlus } from 'lucide';
import { AuthApi } from '../../core/api/auth-api';
import { PersonnelApi } from '../../core/api/personnel-api';
import { lireProbleme } from '../../core/api/problemes';
import { UtilisateursApi } from '../../core/api/utilisateurs-api';
import { FicheOuverte } from '../../core/fiche-ouverte';
import { Role, Utilisateur } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { Referentiel } from '../../core/referentiel';
import { Session } from '../../core/session';
import { SiteCourant } from '../../core/site-courant';
import { libelleRole } from '../../shared/format/libelles';
import { Bouton } from '../../shared/ui/bouton';
import { Chargement } from '../../shared/ui/chargement';
import { Confirmation } from '../../shared/ui/confirmation';
import { Icone } from '../../shared/ui/icone';
import { MenuLigne } from '../../shared/ui/menu-ligne';
import { Pastille, TonPastille } from '../../shared/ui/pastille';
import { Visage } from '../../shared/ui/visage';
import { BoitePoste } from '../personnel/boite-poste';
import { PanneauSection } from './panneau-section';

const STATUTS: Record<Utilisateur['statut'], { libelle: string; ton: TonPastille }> = {
  Actif: { libelle: 'Actif', ton: 'actif' },
  InvitationEnvoyee: { libelle: 'Invitation envoyée', ton: 'attente' },
  InvitationExpiree: { libelle: 'Invitation expirée', ton: 'alerte' },
  Desactive: { libelle: 'Désactivé', ton: 'neutre' },
};

const ROLES: Utilisateur['role'][] = ['Directeur', 'Secretaire', 'Enseignant', 'Apprenant'];

/** Sans accents ni majuscules : « aicha » trouve « Aïcha ». */
const simplifier = (texte: string): string => texte.normalize('NFD').replace(/\p{Diacritic}/gu, '').toLowerCase();

/**
 * Paramètres › Utilisateurs et accès : qui a un compte, avec quel rôle, et si la personne peut se connecter.
 * Quand la personne a une fiche du personnel, on passe par sa fiche (la fiche décide, le compte suit) ;
 * sinon, on agit sur le compte. Le directeur ne connaît jamais un mot de passe : il envoie un lien.
 */
@Component({
  selector: 'shwo-section-utilisateurs',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [BoitePoste, Bouton, Chargement, Icone, MenuLigne, PanneauSection, Pastille, Visage],
  templateUrl: './section-utilisateurs.html',
  styleUrl: './section-utilisateurs.scss',
})
export class SectionUtilisateurs {
  private readonly api = inject(UtilisateursApi);
  private readonly personnel = inject(PersonnelApi);
  private readonly auth = inject(AuthApi);
  private readonly fiche = inject(FicheOuverte);
  private readonly notifications = inject(Notifications);
  private readonly confirmation = inject(Confirmation);
  private readonly site = inject(SiteCourant);
  private readonly moi = inject(Session).utilisateur;
  protected readonly referentiel = inject(Referentiel);

  protected readonly icones = {
    section: ShieldCheck, alerte: CircleAlert, nouveau: UserRoundPlus, recherche: Search, sansFiche: CircleUserRound,
    voir: Eye, poste: UserCog, inviter: Send, motDePasse: KeyRound, desactiver: PowerOff, reactiver: Power,
  };
  protected readonly statuts = STATUTS;

  protected readonly utilisateurs = resource({
    // Relue quand une fiche ouverte par-dessus a été modifiée : une invitation, un nom corrigé…
    params: () => this.fiche.version(),
    loader: () => this.api.lister(),
  });
  private readonly tous = computed(() => (this.utilisateurs.hasValue() ? this.utilisateurs.value() : []));

  protected readonly texte = signal('');
  protected readonly role = signal('');
  /** Seulement les rôles présents : pas de filtre « Apprenant » dans un centre où aucun n'a de compte. */
  protected readonly roles = computed(() => ROLES.filter((r) => this.tous().some((u) => u.role === r)));
  protected readonly lignes = computed(() => {
    const cherche = simplifier(this.texte().trim());
    return this.tous().filter(
      (u) => (!this.role() || u.role === this.role())
        && simplifier(`${u.prenom ?? ''} ${u.nom ?? ''} ${u.prenom ?? ''} ${u.email}`).includes(cherche),
    );
  });

  private readonly echec = signal<string | null>(null);
  protected readonly erreur = computed(() => {
    const chargement = this.utilisateurs.error();
    return this.echec() ?? (chargement ? lireProbleme(chargement).title : null);
  });
  /** Le compte dont une action est en cours : son menu attend la réponse. */
  protected readonly envoi = signal<string | null>(null);

  private readonly boitePoste = viewChild.required(BoitePoste);

  constructor() {
    void this.referentiel.charger().catch(() => undefined);
  }

  protected nom(u: Utilisateur): string {
    return u.nom ? `${u.prenom} ${u.nom}` : u.email;
  }

  protected personne(u: Utilisateur) {
    return { nom: u.nom ?? '', prenom: u.prenom ?? '', photoModifieeLe: u.photoModifieeLe };
  }

  protected libelleRole(role: string): string {
    return role === 'Apprenant' ? 'Apprenant' : libelleRole(role as Role);
  }

  protected acces(u: Utilisateur): string {
    return `${this.libelleRole(u.role)} · ${u.siteId ? this.referentiel.nomSite(u.siteId) : 'Tous les sites'}`;
  }

  /** Le serveur refuse au directeur de changer son propre rôle ou de se désactiver : on ne le propose pas. */
  protected estMoi(u: Utilisateur): boolean {
    return u.id === this.moi()?.id;
  }

  protected ajouter(): void {
    this.fiche.creer('membre');
  }

  protected voirFiche(u: Utilisateur): void {
    if (u.membreId) {
      this.fiche.ouvrir('membre', u.membreId);
    } else if (u.apprenantId) {
      this.fiche.ouvrir('apprenant', u.apprenantId);
    }
  }

  protected async changerRole(u: Utilisateur): Promise<void> {
    const { membreId, role } = u;
    if (role === 'Apprenant') {
      return;
    }
    if (membreId) {
      await this.agir(u, async () => this.boitePoste().ouvrir(await this.personnel.obtenir(membreId), this.site.id()));
    } else {
      this.boitePoste().ouvrirCompte({ ...u, role }, this.site.id());
    }
  }

  protected roleChange(): void {
    this.notifications.afficher('Accès modifié. La personne devra se reconnecter.');
    this.utilisateurs.reload();
  }

  protected async renvoyerInvitation(u: Utilisateur): Promise<void> {
    await this.confirmation.demander({
      operation: `renvoyer l’invitation à ${u.email}`,
      consequence: 'Le lien déjà reçu ne marchera plus.',
      bouton: 'Renvoyer',
      faire: async () => {
        const compte = await this.personnel.inviter(u.membreId!, u.email);
        if (compte.emailEnvoye === false) {
          this.notifications.afficher('L’e-mail n’est pas parti. Réessayez dans un instant.', 'erreur');
        } else {
          this.notifications.afficher(`Invitation envoyée à ${u.email}.`);
        }
        this.utilisateurs.reload();
      },
    });
  }

  protected async envoyerLienMotDePasse(u: Utilisateur): Promise<void> {
    await this.confirmation.demander({
      operation: `envoyer un lien de mot de passe à ${u.email}`,
      bouton: 'Envoyer',
      faire: async () => {
        await this.auth.demanderReinitialisation(u.email);
        this.notifications.afficher(`Un lien pour changer de mot de passe part à ${u.email}.`);
      },
    });
  }

  protected async changerActivation(u: Utilisateur, actif: boolean): Promise<void> {
    const acces = actif ? 'Cette personne pourra de nouveau se connecter' : 'Cette personne ne pourra plus se connecter';
    const fiche = u.membreId ? `, et sa fiche du personnel sera ${actif ? 'réactivée' : 'désactivée'}` : '';
    await this.confirmation.demander({
      operation: `${actif ? 'réactiver' : 'désactiver'} le compte de ${this.nom(u)}`,
      consequence: `${acces}${fiche}.`,
      bouton: actif ? 'Réactiver' : 'Désactiver',
      danger: !actif,
      faire: async () => {
        await (u.membreId ? this.personnel.changerActivation(u.membreId, actif) : this.api.changerActivation(u.id, actif));
        this.notifications.afficher(actif ? `${this.nom(u)} peut de nouveau se connecter.` : `${this.nom(u)} ne peut plus se connecter.`);
        this.utilisateurs.reload();
      },
    });
  }

  private async agir(u: Utilisateur, action: () => Promise<void>): Promise<void> {
    this.echec.set(null);
    this.envoi.set(u.id);
    try {
      await action();
    } catch (e) {
      const probleme = lireProbleme(e);
      this.echec.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(null);
    }
  }
}
