import { ChangeDetectionStrategy, Component } from '@angular/core';

/**
 * Une petite histoire en boucle : un retard est relancé, puis payé, et le total baisse.
 * Les états se superposent et se relaient en CSS ; sans animation, on voit le début de l'histoire.
 * Personnes et montants inventés, donc des dessins : jamais une vraie photo à côté d'une dette (docs/photos.md).
 */
@Component({
  selector: 'shwo-vitrine-histoire-impaye',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="vit-cadre vit-section vit-duo">
      <div class="vit-texte">
        <h2 class="vit-titre">Qui a payé&nbsp;? Qui doit encore&nbsp;? Shwo sait.</h2>
        <p>
          Fini le cahier qu’on feuillette et le tableau qu’on ne retrouve plus. Chaque retard remonte tout seul, la relance
          part, le paiement tombe, la liste se vide.
        </p>
      </div>
      <div class="carte" role="img" aria-label="Exemple : deux retards sont relancés puis payés, le total à recouvrer passe de 165 000 à 40 000 FCFA.">
        <span>À recouvrer</span>
        <div class="total vit-chiffre">
          <span class="total__un">165&nbsp;000&nbsp;FCFA</span>
          <span class="total__deux">75&nbsp;000&nbsp;FCFA</span>
          <span class="total__trois">40&nbsp;000&nbsp;FCFA</span>
        </div>
        @for (ligne of lignes; track ligne.nom) {
          <div class="ligne">
            <img [src]="'/images/vitrine/dessin-' + ligne.dessin + '.webp'" [style.background]="ligne.fond" alt="" width="50" height="50" />
            <div class="ligne__qui"><strong>{{ ligne.nom }}</strong><br /><small>{{ ligne.detail }}</small></div>
            <div class="etats" [class.etats--premier]="$index === 0" [class.etats--second]="$index === 1">
              <span class="etat-un" [class.grave]="$index === 0">{{ ligne.retard }}</span>
              @if ($index < 2) {
                <span class="etat-deux">Relance envoyée</span>
                <span class="etat-trois">Payé</span>
              }
            </div>
          </div>
        }
      </div>
    </div>
  `,
  styles: `
    :host { display: block; background: var(--brume); }
    .carte {
      min-width: 0; padding: 1.75rem clamp(1.1rem, 2.4vw, 1.9rem) 0.75rem; border-radius: 26px; background: var(--surface);
      box-shadow: 0 30px 70px rgb(63 29 130 / 0.16);
    }
    .total { display: grid; margin-bottom: 1.2rem; font-size: clamp(2.6rem, 5vw, 4rem); color: var(--rouge); }
    .total > *, .etats > * { grid-area: 1 / 1; }
    .total .total__trois { color: var(--vert); }
    .ligne { display: flex; align-items: center; gap: 0.9rem; padding-block: 0.95rem; border-top: 1px solid var(--lavande); }
    .ligne img { flex: none; border-radius: var(--bulle); }
    .ligne__qui { flex: 1; min-width: 0; line-height: 1.35; }
    .ligne small { font-size: 0.875rem; color: var(--texte-doux); }
    .etats { display: grid; justify-items: end; font-size: 0.875rem; font-weight: 600; white-space: nowrap; }
    .etats > * { padding: 0.35rem 0.75rem; border-radius: 99px; background: var(--ocre-fond); color: var(--ocre); }
    .etats .grave { background: var(--rouge-fond); color: var(--rouge); }
    .etats .etat-deux { background: var(--lavande); color: var(--amethyste-fonce); }
    .etats .etat-trois { background: var(--vert); color: var(--blanc); }

    .total__deux, .total__trois, .etat-deux, .etat-trois { opacity: 0; }
    .total > *, .etats--premier > *, .etats--second > * { animation: 14s infinite; }
    .etats--premier .etat-un { animation-name: a-un; } .etats--premier .etat-deux { animation-name: a-deux; } .etats--premier .etat-trois { animation-name: a-trois; }
    .etats--second .etat-un { animation-name: b-un; } .etats--second .etat-deux { animation-name: b-deux; } .etats--second .etat-trois { animation-name: b-trois; }
    .total .total__un { animation-name: t-un; } .total .total__deux { animation-name: t-deux; } .total .total__trois { animation-name: t-trois; }
    @keyframes a-un { 0%, 14% { opacity: 1; } 16%, 97% { opacity: 0; } }
    @keyframes a-deux { 0%, 14% { opacity: 0; } 17%, 30% { opacity: 1; } 32%, 100% { opacity: 0; } }
    @keyframes a-trois { 0%, 31% { opacity: 0; } 34%, 96% { opacity: 1; } 98% { opacity: 0; } }
    @keyframes b-un { 0%, 44% { opacity: 1; } 46%, 97% { opacity: 0; } }
    @keyframes b-deux { 0%, 44% { opacity: 0; } 47%, 60% { opacity: 1; } 62%, 100% { opacity: 0; } }
    @keyframes b-trois { 0%, 61% { opacity: 0; } 64%, 96% { opacity: 1; } 98% { opacity: 0; } }
    @keyframes t-un { 0%, 33% { opacity: 1; } 34%, 97% { opacity: 0; } }
    @keyframes t-deux { 0%, 33% { opacity: 0; } 34%, 63% { opacity: 1; } 64%, 100% { opacity: 0; } }
    @keyframes t-trois { 0%, 63% { opacity: 0; } 64%, 96% { opacity: 1; } 97% { opacity: 0; } }
  `,
})
export class HistoireImpaye {
  protected readonly lignes = [
    { dessin: 'grace', fond: 'var(--ciel)', nom: 'Aïcha Mbarga', detail: 'Anglais B1, 90\u00a0000\u00a0FCFA', retard: '69 jours' },
    { dessin: 'amina', fond: 'var(--peche)', nom: 'Lydie Ngo Bassa', detail: 'Allemand A1, 35\u00a0000\u00a0FCFA', retard: '24 jours' },
    { dessin: 'kofi', fond: 'var(--lagon)', nom: 'Junior Essomba', detail: 'Anglais A1, 25\u00a0000\u00a0FCFA', retard: '19 jours' },
    { dessin: 'paul', fond: 'var(--soleil)', nom: 'Brice Fotso', detail: 'Allemand A2, 15\u00a0000\u00a0FCFA', retard: '8 jours' },
  ];
}
