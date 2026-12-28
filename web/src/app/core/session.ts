import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { AuthApi } from './api/auth-api';
import { Jeton, Role, UtilisateurConnecte } from './modeles';

const CLE_STOCKAGE = 'shwo.session';

/** Au-delà, un poste verrouillé est considéré comme abandonné : on repart de la page de connexion. */
export const DUREE_DU_VERROU_MS = 10 * 60 * 1000;

/** Verrouillée : le jeton est oublié, seul le compte reste connu pour redemander son mot de passe. */
interface SessionStockee {
  jeton: Jeton | null;
  utilisateur: UtilisateurConnecte;
  verrouillee?: boolean;
  /** Le moment du verrouillage (ISO 8601), pour faire expirer le verrou. */
  verrouilleeLe?: string;
}

/**
 * Qui est connecté, et avec quel jeton. Tout est en signaux : le menu, l'en-tête et les gardes
 * se mettent à jour seuls à la connexion et à la déconnexion.
 *
 * Le jeton est rangé dans le sessionStorage, et non le localStorage : il disparaît quand on ferme
 * l'onglet. Au guichet, l'ordinateur est partagé : la secrétaire suivante ne doit pas hériter du compte.
 *
 * Deux façons de quitter son poste :
 * - verrouiller : on s'absente un instant. Le jeton est jeté, mais le compte reste affiché ; le mot de passe
 *   seul suffit pour reprendre là où l'on était. Recharger la page garde le verrou (sinon F5 le contournerait),
 *   mais seulement 10 minutes : passé ce délai, le rechargement ferme la session et mène à la connexion ;
 * - se déconnecter : on rend le poste. Tout est oublié, on revient à la page de connexion.
 */
@Injectable({ providedIn: 'root' })
export class Session {
  private readonly api = inject(AuthApi);
  private readonly router = inject(Router);
  private readonly etat = signal<SessionStockee | null>(Session.lire());

  readonly utilisateur = computed(() => this.etat()?.utilisateur ?? null);
  readonly jeton = computed(() => {
    const etat = this.etat();
    return etat?.jeton && new Date(etat.jeton.expiration) > new Date() ? etat.jeton.valeur : null;
  });
  readonly estConnecte = computed(() => this.jeton() !== null);
  readonly estVerrouillee = computed(() => this.etat()?.verrouillee === true);

  private readonly blocage = signal<string | null>(null);
  /** Le message de l'API quand l'abonnement du centre est terminé : le cadenas s'affiche. Null : tout va bien. */
  readonly abonnementTermine = this.blocage.asReadonly();

  /** L'API vient de refuser un appel faute d'abonnement. Sans session ouverte, il n'y a rien à bloquer. */
  signalerAbonnementTermine(message: string): void {
    if (this.estConnecte()) {
      this.blocage.set(message);
    }
  }

  /** Lance une erreur HTTP si l'e-mail ou le mot de passe est faux (401), ou s'il faut choisir un centre (409). */
  async connecter(email: string, motDePasse: string, centreId?: string): Promise<void> {
    await this.ouvrir(await this.api.connecter(email, motDePasse, centreId));
  }

  /** Avec le jeton d'identité du bouton Google. Erreur HTTP 401 ou 403 si Google n'ouvre pas ce compte, 409 s'il faut choisir un centre. */
  async connecterAvecGoogle(jetonGoogle: string, centreId?: string): Promise<void> {
    await this.ouvrir(await this.api.connecterAvecGoogle(jetonGoogle, centreId));
  }

  private async ouvrir(jeton: Jeton): Promise<void> {
    const utilisateur = await this.api.moi(jeton.valeur);
    this.enregistrer({ jeton, utilisateur });
  }

  /** Met le poste en pause : le jeton est oublié, on n'en garde que le compte. */
  verrouiller(retour: string): void {
    const utilisateur = this.utilisateur();
    if (!utilisateur) {
      return;
    }
    this.enregistrer({ jeton: null, utilisateur, verrouillee: true, verrouilleeLe: new Date().toISOString() });
    void this.router.navigate(['/verrouillage'], { queryParams: { retour } });
  }

  /** Reprend la session verrouillée avec le mot de passe du même compte. Erreur HTTP 401 s'il est faux. */
  async deverrouiller(motDePasse: string): Promise<void> {
    const utilisateur = this.utilisateur();
    if (!utilisateur || !this.estVerrouillee()) {
      throw new Error('Aucune session verrouillée.');
    }
    // Le centre du poste verrouillé : la même adresse peut en ouvrir un autre.
    await this.connecter(utilisateur.email, motDePasse, utilisateur.centreId ?? undefined);
  }

  deconnecter(): void {
    sessionStorage.removeItem(CLE_STOCKAGE);
    this.etat.set(null);
    this.blocage.set(null);
    void this.router.navigate(['/connexion']);
  }

  aLeRole(...roles: Role[]): boolean {
    const role = this.utilisateur()?.role;
    return role !== undefined && roles.includes(role);
  }

  private enregistrer(session: SessionStockee): void {
    sessionStorage.setItem(CLE_STOCKAGE, JSON.stringify(session));
    this.etat.set(session);
  }

  /** Relit la session au chargement de la page. Un verrou expiré (ou sans date) est oublié. */
  private static lire(): SessionStockee | null {
    try {
      const brut = sessionStorage.getItem(CLE_STOCKAGE);
      const session = brut ? (JSON.parse(brut) as SessionStockee) : null;
      if (session?.verrouillee && Session.verrouExpire(session.verrouilleeLe)) {
        sessionStorage.removeItem(CLE_STOCKAGE);
        return null;
      }
      return session;
    } catch {
      return null;
    }
  }

  private static verrouExpire(verrouilleeLe: string | undefined): boolean {
    const depuis = verrouilleeLe ? Date.parse(verrouilleeLe) : Number.NaN;
    return Number.isNaN(depuis) || Date.now() - depuis > DUREE_DU_VERROU_MS;
  }
}
