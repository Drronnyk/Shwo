import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormControl, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { DemoApi } from '../../../core/api/demo-api';
import { lireProbleme } from '../../../core/api/problemes';

/** Le formulaire de démo, sur la photo de deux mains levées : l'adresse part à l'équipe, qui répond par e-mail. */
@Component({
  selector: 'shwo-vitrine-demo',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, ReactiveFormsModule],
  template: `
    <img class="photo" src="/images/fond/participation-lagos.webp" alt="" loading="lazy" />
    <div class="vit-cadre contenu">
      <h2 class="vit-titre">Besoin d’un coup de main&nbsp;? On est là.</h2>
      @if (demandePour(); as adresse) {
        <p class="merci" role="status">C’est noté. Nous vous écrivons à <strong>{{ adresse }}</strong> pour convenir d’un moment.</p>
      } @else {
        <p>Laissez votre e-mail, nous convenons d’un moment pour la démo.</p>
        <form (ngSubmit)="demander()" novalidate>
          <label class="visuellement-cache" for="demo-email">Votre e-mail</label>
          <input
            id="demo-email"
            type="email"
            autocomplete="email"
            placeholder="Votre e-mail"
            [formControl]="email"
            [attr.aria-invalid]="erreur() ? 'true' : null"
            [attr.aria-describedby]="erreur() ? 'demo-erreur' : null"
          />
          <button class="vit-bouton vit-bouton--lilas" type="submit" [disabled]="envoi()">
            {{ envoi() ? 'Envoi en cours…' : 'Demander une démo' }}
          </button>
        </form>
        @if (erreur(); as message) {
          <p id="demo-erreur" class="erreur" role="alert">{{ message }}</p>
        }
      }
    </div>
  `,
  styles: `
    :host { position: relative; display: block; overflow: hidden; background: var(--violet-900); color: var(--blanc); }
    .photo { position: absolute; inset: 0; width: 100%; height: 100%; object-fit: cover; object-position: 70% 40%; }
    /* Le voile de nuit : dense sous le texte, il s'ouvre sur les visages. */
    :host::after {
      content: ''; position: absolute; inset: 0;
      background: linear-gradient(90deg, var(--violet-900) 18%, rgb(42 28 77 / 0.86) 46%, rgb(63 29 130 / 0.25));
    }
    .contenu {
      position: relative; z-index: 1; display: grid; justify-items: start; gap: 1.5rem;
      padding-block: clamp(5.5rem, 9vw, 8.5rem);
    }
    h2 { max-width: 14ch; font-size: clamp(2.3rem, 4.4vw, 3.9rem); }
    p { font-size: 1.125rem; }
    form { display: flex; flex-wrap: wrap; gap: 0.75rem; width: 100%; max-width: 36rem; }
    input {
      flex: 1 1 16rem; min-width: 0; min-height: 3.25rem; padding-inline: 1.1rem; border: 0; border-radius: 12px;
      background: var(--blanc); color: var(--encre); font: inherit;
    }
    input::placeholder { color: var(--texte-doux); opacity: 1; }
    .erreur, .merci { padding: 0.75rem 1rem; border-radius: 12px; font-size: 1rem; }
    .erreur { background: var(--rouge-fond); color: var(--rouge); }
    .merci { background: var(--blanc); color: var(--encre); font-size: 1.125rem; overflow-wrap: anywhere; }
    @media (max-width: 820px) {
      :host::after { background: linear-gradient(0deg, var(--violet-900) 45%, rgb(42 28 77 / 0.8) 62%, rgb(63 29 130 / 0.1)); }
      .photo { height: 60%; object-position: 72% 50%; }
      .contenu { padding-block: 17rem 5rem; }
    }
  `,
})
export class Demo {
  private readonly api = inject(DemoApi);

  protected readonly email = new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.email] });
  protected readonly erreur = signal<string | null>(null);
  protected readonly envoi = signal(false);
  /** L'adresse de la demande partie : le formulaire laisse alors place à la confirmation. */
  protected readonly demandePour = signal<string | null>(null);

  protected async demander(): Promise<void> {
    if (this.envoi()) {
      return;
    }
    this.email.setValue(this.email.value.trim());
    this.erreur.set(
      this.email.valid
        ? null
        : this.email.hasError('required') ? 'Saisissez votre adresse e-mail.' : 'Cette adresse e-mail n’est pas valide.',
    );
    if (this.email.invalid) {
      return;
    }

    this.envoi.set(true);
    try {
      await this.api.demander(this.email.value);
      this.demandePour.set(this.email.value);
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }
}
