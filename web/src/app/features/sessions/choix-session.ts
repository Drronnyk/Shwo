import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, input, model } from '@angular/core';
import { SessionFormation } from '../../core/modeles';
import { Referentiel } from '../../core/referentiel';
import { FcfaPipe } from '../../shared/format/pipes';
import { placesRestantes, resumeEmploiDuTemps } from './affichage';

/**
 * Choisir une session dans une liste : le cours, les dates, le créneau et les places, une ligne chacune.
 * Une session qu'on ne peut pas prendre reste visible, avec sa raison, pour que la secrétaire sache quoi répondre.
 */
@Component({
  selector: 'shwo-choix-session',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [DatePipe, FcfaPipe],
  template: `
    <fieldset class="choix">
      <legend>{{ legende() }}</legend>
      @for (s of sessions(); track s.id) {
        @let refuse = refus()(s);
        <label class="session" [class.session--refusee]="refuse">
          <input type="radio" name="session" [value]="s.id" [checked]="choisie() === s.id" [disabled]="refuse !== null"
                 (change)="choisie.set(s.id)" />
          <span class="session__textes">
            <strong>{{ referentiel.nomFormation(s) }}</strong>
            <span>Du {{ s.dateDebut | date: 'd MMM' }} au {{ s.dateFin | date: 'd MMM y' }}</span>
            @if (emploiDuTemps(s); as e) {
              <span>{{ e }}</span>
            }
            @if (s.enseignant) {
              <span>Avec {{ s.enseignant }}</span>
            }
            @if (refuse) {
              <span class="session__refus">{{ refuse }}</span>
            }
          </span>
          <span class="session__chiffres">
            @if (s.prix !== null) {
              <strong>{{ s.prix | fcfa }}</strong>
            }
            <span>{{ places(s) }}</span>
          </span>
        </label>
      }
    </fieldset>
  `,
  styles: `
    .choix { display: flex; flex-direction: column; gap: var(--e3); margin: 0; padding: 0; border: 0; }
    legend { margin-bottom: var(--e2); padding: 0; font-size: var(--taille-s); font-weight: 600; color: var(--encre); }
    .session {
      display: flex;
      align-items: flex-start;
      gap: var(--e3);
      padding: var(--e4);
      border: var(--filet) solid var(--trait);
      border-radius: var(--rayon-controle);
      background: var(--surface);
      font-size: var(--taille-s);
      color: var(--texte-doux);
      cursor: pointer;
      transition: border-color var(--duree), background-color var(--duree);
    }
    .session:hover { border-color: color-mix(in srgb, var(--amethyste) 45%, var(--trait)); }
    .session:has(input:checked) { border-color: var(--amethyste); background: var(--lavande); }
    .session:has(input:focus-visible) { box-shadow: var(--focus); }
    .session--refusee { cursor: not-allowed; background: var(--brume); }
    .session--refusee:hover { border-color: var(--trait); }
    input { flex: none; margin-top: 0.3em; accent-color: var(--amethyste); }
    strong { font-weight: 600; color: var(--encre); }
    .session__textes { display: flex; flex: 1; flex-direction: column; gap: 2px; min-width: 0; }
    .session__textes strong { font-size: var(--taille-m); overflow-wrap: anywhere; }
    .session__refus { margin-top: var(--e1); font-weight: 500; color: var(--rouge); }
    .session__chiffres { display: flex; flex: none; flex-direction: column; align-items: flex-end; gap: 2px; text-align: right; }
  `,
})
export class ChoixSession {
  readonly sessions = input.required<SessionFormation[]>();
  readonly legende = input('Session');
  /** Ce qui empêche de la prendre ; par défaut, la raison donnée par le serveur pour une nouvelle inscription. */
  readonly refus = input<(session: SessionFormation) => string | null>((s) => s.refus);
  /** L'identifiant de la session choisie. */
  readonly choisie = model<string | null>(null);

  protected readonly referentiel = inject(Referentiel);
  protected readonly emploiDuTemps = resumeEmploiDuTemps;
  protected readonly places = placesRestantes;
}
