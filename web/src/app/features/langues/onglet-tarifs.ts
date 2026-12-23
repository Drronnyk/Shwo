import { ChangeDetectionStrategy, Component, computed, effect, inject, input, output, signal } from '@angular/core';
import { CircleAlert, Copy, Save } from 'lucide';
import { LanguesApi } from '../../core/api/langues-api';
import { lireProbleme } from '../../core/api/problemes';
import { semaines, tarifDe } from '../../core/langues';
import { CaseGrille, Langue, Niveau, Site, Tarif } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { formaterFcfa } from '../../shared/format/fcfa';
import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';
import { Pastille } from '../../shared/ui/pastille';
import { SuiviSaisie } from '../../shared/ui/saisie-en-cours';

/** La grille en cours de saisie : « siteId|niveau » → montant tapé (vide : pas de prix). */
type Saisie = Record<string, string>;

const cle = (siteId: string, niveau: Niveau) => `${siteId}|${niveau}`;

/** Copier vers tous les autres sites. */
const TOUS = '*';

/**
 * L'onglet Prix et frais : le prix du niveau entier, un niveau par ligne et un site par colonne.
 * L'apprenant le paie librement jusqu'à la fin du niveau. Le directeur remplit la grille, peut copier
 * les prix d'un site vers un autre ou vers tous, puis enregistre d'un coup ; une case vide retire le prix.
 * En dessous : les frais d'inscription de la langue, payés une fois au début de chaque inscription.
 */
@Component({
  selector: 'shwo-onglet-tarifs',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Bouton, Icone, Pastille, SuiviSaisie],
  template: `
    @if (erreur(); as message) {
      <p class="etat etat--erreur" role="alert">
        <shwo-icone [icone]="icones.alerte" taille="1.15em" />
        <span>{{ message }}</span>
      </p>
    }

    @if (langue().niveaux.length === 0) {
      <p class="etat">Cette langue ne propose encore aucun niveau : cochez-les d'abord dans l'onglet Niveaux.</p>
    } @else {
      <div class="grille__entete" [shwoSaisie]="modifiee()">
        <div>
          <h3 class="prix__titre">Prix du niveau, par site</h3>
          <p class="formulaire__aide">
            Le prix du niveau entier, en FCFA. Il se règle en un ou plusieurs versements, jusqu'à la fin du niveau.
          </p>
        </div>
        @if (peutModifier()) {
          <button shwoBouton type="button" [chargement]="envoi()" [desactive]="!modifiee()" (click)="enregistrer()">
            <shwo-icone [icone]="icones.enregistrer" taille="1.1em" />
            Enregistrer les prix
          </button>
        }
      </div>
      <div class="grille__defilement">
        <table class="tableau grille">
          <caption class="visuellement-cache">Prix du niveau en FCFA, par niveau et par site</caption>
          <thead>
            <tr>
              <th scope="col">Niveau</th>
              @for (s of sites(); track s.id) {
                <th scope="col" class="nombre">
                  <span class="grille__site">{{ s.nom }}</span>
                  @if (!langue().sitesActifs.includes(s.id)) {
                    <shwo-pastille>Non autorisée</shwo-pastille>
                  }
                </th>
              }
            </tr>
          </thead>
          <tbody>
            @for (n of langue().niveaux; track n.niveau) {
              <tr>
                <th scope="row">
                  <span class="grille__niveau">{{ n.niveau }}</span>
                  <span class="grille__duree">{{ semaines(n.dureeSemaines) }}</span>
                </th>
                @for (s of sites(); track s.id) {
                  <td class="nombre">
                    @if (peutModifier()) {
                      <input class="saisie-compacte grille__case" type="number" min="0" step="500" inputmode="numeric"
                        [class.grille__case--vide]="!saisie()[cle(s.id, n.niveau)]"
                        [value]="saisie()[cle(s.id, n.niveau)] ?? ''" placeholder="À fixer"
                        [attr.aria-label]="'Prix ' + n.niveau + ' à ' + s.nom"
                        (input)="taper(s.id, n.niveau, $event)" />
                    } @else if (prix(s.id, n.niveau); as t) {
                      {{ fcfa(t.prix) }} <span class="grille__devise">FCFA</span>
                    } @else {
                      <span class="grille__manque">À fixer</span>
                    }
                  </td>
                }
              </tr>
            }
          </tbody>
        </table>
      </div>

      @if (peutModifier()) {
        @if (sites().length > 1) {
          <div class="copie">
            <shwo-icone [icone]="icones.copier" taille="1.1em" />
            <label class="copie__champ">
              <span>Appliquer les prix de</span>
              <select class="saisie-compacte" (change)="choisirSource($any($event.target).value)"
                aria-label="Site dont on copie les prix">
                @for (s of sites(); track s.id) {
                  <option [value]="s.id" [selected]="s.id === source()">{{ s.nom }}</option>
                }
              </select>
            </label>
            <label class="copie__champ">
              <span>à</span>
              <select class="saisie-compacte" (change)="cible.set($any($event.target).value)"
                aria-label="Site qui reçoit les prix">
                <option [value]="tous" [selected]="cible() === tous">tous les autres sites</option>
                @for (s of sites(); track s.id) {
                  @if (s.id !== source()) {
                    <option [value]="s.id" [selected]="s.id === cible()">{{ s.nom }}</option>
                  }
                }
              </select>
            </label>
            <button shwoBouton variante="secondaire" type="button" (click)="copier()">Appliquer</button>
          </div>
        }

        <p class="formulaire__aide grille__note">Les inscriptions déjà faites gardent leur prix. Une case vide retire le prix de ce niveau sur ce site.</p>
      }
    }

    <section class="frais" [shwoSaisie]="peutModifier() && frais() !== fraisServeur()" aria-labelledby="titre-frais">
      <div class="grille__entete">
        <div>
          <h3 id="titre-frais" class="prix__titre">Frais d'inscription</h3>
          <p class="formulaire__aide">Payés une seule fois, au début de chaque inscription à {{ langue().nom }}.</p>
        </div>
        @if (peutModifier()) {
          <button shwoBouton type="button" [chargement]="envoiFrais()" [desactive]="frais() === fraisServeur()" (click)="enregistrerFrais()">
            <shwo-icone [icone]="icones.enregistrer" taille="1.1em" />
            Enregistrer les frais
          </button>
        }
      </div>
      @if (peutModifier()) {
        <div class="frais__saisie">
          <input class="saisie-compacte" type="number" min="0" step="500" inputmode="numeric" [value]="frais()"
            aria-label="Frais d'inscription en FCFA" (input)="frais.set($any($event.target).value)" />
          <span>FCFA</span>
        </div>
      } @else {
        <p class="frais__valeur">
          {{ langue().fraisInscription > 0 ? fcfa(langue().fraisInscription) + ' FCFA' : 'Aucuns' }}
        </p>
      }
    </section>
  `,
  styles: `
    .prix__titre { margin-bottom: var(--e1); font-size: var(--taille-m); color: var(--encre); }
    .grille__defilement { position: relative; overflow-x: auto; margin-top: var(--e3); }
    .grille th, .grille td { white-space: nowrap; }
    .grille thead th { vertical-align: bottom; }
    .grille__site { display: block; }
    .grille__niveau { display: block; font-weight: 600; color: var(--encre); }
    .grille__duree { font-size: var(--taille-xs); font-weight: 500; color: var(--texte-doux); }
    .grille__case { width: 8.5rem; text-align: right; }
    .grille__case--vide { border-style: dashed; }
    .grille__devise { font-size: var(--taille-xs); color: var(--texte-doux); }
    .grille__manque { font-size: var(--taille-s); font-weight: 600; color: var(--ocre); }
    .copie {
      display: flex; flex-wrap: wrap; align-items: center; gap: var(--e2) var(--e3); margin-top: var(--e4);
      padding: var(--e3) var(--e4); border-radius: var(--rayon-controle); background: var(--brume); color: var(--texte-doux);
    }
    .copie__champ { display: flex; align-items: center; gap: var(--e2); min-width: 0; }
    .copie__champ select { max-width: 12rem; }
    .grille__entete { display: flex; flex-wrap: wrap; justify-content: space-between; align-items: flex-start; gap: var(--e3); }
    .grille__entete > div { flex: 1 1 16rem; }
    .grille__entete > button { margin-left: auto; }
    .grille__note { margin-top: var(--e3); }
    .frais { margin-top: var(--e6); padding-top: var(--e5); border-top: 1px solid var(--trait); }
    .frais__saisie { display: flex; flex-wrap: wrap; align-items: center; gap: var(--e2); margin-top: var(--e3); }
    .frais__saisie input { width: 8.5rem; text-align: right; }
    .frais__valeur { margin-top: var(--e2); font-weight: 600; color: var(--encre); }
  `,
})
export class OngletTarifs {
  readonly langue = input.required<Langue>();
  readonly sites = input.required<Site[]>();
  readonly tarifs = input.required<Tarif[]>();
  readonly peutModifier = input(false);
  readonly change = output<void>();

  private readonly api = inject(LanguesApi);
  private readonly notifications = inject(Notifications);
  protected readonly icones = { alerte: CircleAlert, enregistrer: Save, copier: Copy };
  protected readonly cle = cle;
  protected readonly tous = TOUS;
  protected readonly fcfa = formaterFcfa;
  protected readonly semaines = semaines;

  protected readonly saisie = signal<Saisie>({});
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);

  private readonly depart = computed<Saisie>(() => {
    const grille: Saisie = {};
    for (const n of this.langue().niveaux) {
      for (const s of this.sites()) {
        const t = tarifDe(this.tarifs(), this.langue().id, s.id, n.niveau);
        grille[cle(s.id, n.niveau)] = t ? String(t.prix) : '';
      }
    }
    return grille;
    // Un rechargement du référentiel qui ne change aucun prix ne doit pas effacer la saisie en cours.
  }, { equal: (a, b) => JSON.stringify(a) === JSON.stringify(b) });
  protected readonly modifiee = computed(() => JSON.stringify(this.saisie()) !== JSON.stringify(this.depart()));

  /** Le site dont on copie les prix, et celui (ou tous) qui les reçoit. */
  protected readonly source = signal('');
  protected readonly cible = signal(TOUS);

  protected readonly fraisServeur = computed(() => String(this.langue().fraisInscription));
  protected readonly frais = signal('');
  protected readonly envoiFrais = signal(false);

  constructor() {
    effect(() => this.saisie.set(this.depart()));
    effect(() => this.frais.set(this.fraisServeur()));
    effect(() => {
      const premier = this.sites()[0]?.id ?? '';
      if (!this.sites().some((s) => s.id === this.source())) {
        this.source.set(premier);
      }
    });
  }

  protected prix(siteId: string, niveau: Niveau): Tarif | undefined {
    return tarifDe(this.tarifs(), this.langue().id, siteId, niveau);
  }

  protected taper(siteId: string, niveau: Niveau, evenement: Event): void {
    const valeur = (evenement.target as HTMLInputElement).value;
    this.saisie.update((g) => ({ ...g, [cle(siteId, niveau)]: valeur }));
  }

  protected choisirSource(siteId: string): void {
    this.source.set(siteId);
    if (this.cible() === siteId) {
      this.cible.set(TOUS);
    }
  }

  /** Recopie, dans la grille à l'écran, les prix du site choisi vers un autre site ou vers tous les autres. */
  protected copier(): void {
    const source = this.source();
    const cibles = this.cible() === TOUS ? this.sites().map((s) => s.id).filter((id) => id !== source) : [this.cible()];
    this.saisie.update((g) => {
      const copie = { ...g };
      for (const n of this.langue().niveaux) {
        for (const siteId of cibles) {
          copie[cle(siteId, n.niveau)] = g[cle(source, n.niveau)] ?? '';
        }
      }
      return copie;
    });
  }

  protected async enregistrer(): Promise<void> {
    this.erreur.set(null);
    const depart = this.depart();
    const cases: CaseGrille[] = [];
    for (const [k, valeur] of Object.entries(this.saisie())) {
      if (valeur === depart[k]) {
        continue;
      }
      const [siteId, niveau] = k.split('|') as [string, Niveau];
      const montant = valeur.trim() === '' ? null : Number(valeur);
      if (montant !== null && (!Number.isInteger(montant) || montant < 0)) {
        this.erreur.set(`Le prix du niveau ${niveau} doit être un nombre entier de FCFA.`);
        return;
      }
      cases.push({ siteId, niveau, prix: montant || null });
    }

    this.envoi.set(true);
    try {
      await this.api.definirGrille(this.langue().id, cases);
      this.notifications.afficher(`Les prix de ${this.langue().nom} sont enregistrés.`);
      this.change.emit();
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }

  protected async enregistrerFrais(): Promise<void> {
    this.erreur.set(null);
    const montant = Number(this.frais());
    if (this.frais().trim() === '' || !Number.isInteger(montant) || montant < 0) {
      this.erreur.set('Les frais d’inscription sont un nombre entier de FCFA, zéro pour aucuns.');
      return;
    }
    const l = this.langue();
    this.envoiFrais.set(true);
    try {
      await this.api.modifier(l.id, {
        nom: l.nom, drapeau: l.drapeau, couleur: l.couleur, description: l.description, fraisInscription: montant,
      });
      this.notifications.afficher(`Frais d’inscription de ${l.nom} : ${formaterFcfa(montant)} FCFA.`);
      this.change.emit();
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoiFrais.set(false);
    }
  }
}
