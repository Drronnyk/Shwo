import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { Jeton, Role, UtilisateurConnecte } from './modeles';

const CLE_STOCKAGE = 'shwo.session';

interface SessionStockee {
  jeton: Jeton;
  utilisateur: UtilisateurConnecte;
}

/**
 * Qui est connecté, et avec quel jeton. Tout est en signaux : le menu, l'en-tête et les gardes
 * se mettent à jour seuls à la connexion et à la déconnexion.
 *
 * Le jeton est rangé dans le sessionStorage, et non le localStorage : il disparaît quand on ferme
 * l'onglet. Au guichet, l'ordinateur est partagé : la secrétaire suivante ne doit pas hériter du compte.
 */
@Injectable({ providedIn: 'root' })
export class Session {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly etat = signal<SessionStockee | null>(Session.lire());

  readonly utilisateur = computed(() => this.etat()?.utilisateur ?? null);
  readonly jeton = computed(() => {
    const etat = this.etat();
    return etat && new Date(etat.jeton.expiration) > new Date() ? etat.jeton.valeur : null;
  });
  readonly estConnecte = computed(() => this.jeton() !== null);

  /** Lance une erreur HTTP si l'e-mail ou le mot de passe est faux (401). */
  async connecter(email: string, motDePasse: string): Promise<void> {
    const jeton = await firstValueFrom(this.http.post<Jeton>('/api/auth/connexion', { email, motDePasse }));

    // Le jeton est passé à la main ici : l'intercepteur ne le connaît pas encore.
    const utilisateur = await firstValueFrom(
      this.http.get<UtilisateurConnecte>('/api/auth/moi', {
        headers: { Authorization: `Bearer ${jeton.valeur}` },
      }),
    );

    const session: SessionStockee = { jeton, utilisateur };
    sessionStorage.setItem(CLE_STOCKAGE, JSON.stringify(session));
    this.etat.set(session);
  }

  deconnecter(): void {
    sessionStorage.removeItem(CLE_STOCKAGE);
    this.etat.set(null);
    void this.router.navigate(['/connexion']);
  }

  aLeRole(...roles: Role[]): boolean {
    const role = this.utilisateur()?.role;
    return role !== undefined && roles.includes(role);
  }

  private static lire(): SessionStockee | null {
    try {
      const brut = sessionStorage.getItem(CLE_STOCKAGE);
      return brut ? (JSON.parse(brut) as SessionStockee) : null;
    } catch {
      return null;
    }
  }
}
