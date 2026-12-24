import { ChangeDetectionStrategy, Component } from '@angular/core';

/** « Au guichet, en classe, dans la poche » : l'espace de l'apprenant sur un téléphone, devant une grande bulle. */
@Component({
  selector: 'shwo-vitrine-partout',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="anneau" aria-hidden="true"></div>
    <div class="vit-cadre vit-section vit-duo contenu">
      <div class="vit-texte">
        <h2 class="vit-titre">Au guichet, en classe, dans la poche</h2>
        <p>
          Sur ordinateur, sur tablette ou dans l’application mobile, Shwo parle français et anglais, et suit votre centre
          partout.
        </p>
        <a class="vit-bouton vit-bouton--lilas" href="#demo">Demander une démo</a>
      </div>
      <div class="appareil" role="img" aria-label="L’espace d’une apprenante sur téléphone : son prochain cours, sa progression, ce qu’il lui reste à payer.">
        <div class="affichage">
          <div class="bonjour">
            <img src="/images/vitrine/dessin-awa.webp" alt="" width="50" height="50" />
            <span>Bonjour<br /><strong>Awa</strong></span>
          </div>
          <div class="cours">Prochain cours<strong>Allemand A2</strong>Lundi, 17 h 30, salle 3</div>
          <div class="bloc">
            <div class="rang"><strong>Ma progression</strong><strong>A2</strong></div>
            <div class="barre"><div></div></div>
          </div>
          <div class="bloc rang"><span>Reste à payer<br /><strong>25&nbsp;000&nbsp;FCFA</strong></span><span class="payer">Payer</span></div>
        </div>
      </div>
    </div>
  `,
  styles: `
    :host { position: relative; display: block; overflow: hidden; background: var(--violet-900); color: var(--blanc); }
    .anneau {
      position: absolute; top: -4rem; right: -8rem; width: 48rem; height: 48rem; border: 10.5rem solid var(--violet-500);
      border-radius: 50% 50% 50% 9%;
    }
    .contenu { position: relative; }
    .appareil {
      width: min(100%, 19rem); margin-inline: auto; padding: 13px; border-radius: 44px; background: var(--violet-950);
      box-shadow: 0 40px 80px rgb(0 0 0 / 0.45), 0 0 0 1px var(--violet-700);
    }
    .affichage {
      display: grid; gap: 0.9rem; padding: 1.6rem 1.25rem; border-radius: 32px; background: var(--brume); color: var(--encre);
      font-size: 0.875rem; line-height: 1.4;
    }
    .bonjour { display: flex; align-items: center; gap: 0.75rem; }
    .bonjour img { border-radius: var(--bulle); background: var(--soleil); }
    .bonjour strong { font-size: 1.2rem; }
    .cours { display: grid; padding: 1.1rem; border-radius: 20px 20px 20px 5px; background: var(--violet-500); color: var(--blanc); }
    .cours strong { font-size: 1.3rem; }
    .bloc { padding: 1rem; border-radius: 16px; background: var(--blanc); }
    .rang { display: flex; align-items: center; justify-content: space-between; }
    .barre { overflow: hidden; height: 10px; margin-top: 0.6rem; border-radius: 9px; background: var(--lavande); }
    .barre div { width: 68%; height: 100%; border-radius: 9px; background: var(--violet-500); transform-origin: 0 50%; animation: jauge 8s infinite; }
    @keyframes jauge { 0% { transform: scaleX(0); } 18%, 100% { transform: none; } }
    .payer { padding: 0.6rem 0.9rem; border-radius: 10px; background: var(--lavande); color: var(--amethyste-fonce); font-weight: 700; }
    @media (max-width: 1000px) { .anneau { display: none; } }
  `,
})
export class Partout {}
