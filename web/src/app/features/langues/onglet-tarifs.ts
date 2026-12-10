import { ChangeDetectionStrategy, Component, computed, effect, inject, input, output, resource, signal } from '@angular/core';
import { CircleAlert, Save } from 'lucide';
import { LanguesApi } from '../../core/api/langues-api';
import { lireProbleme } from '../../core/api/problemes';
import { tarifDe } from '../../core/langues';
import { CaseGrille, Langue, Niveau, Site, Tarif } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { formaterFcfa } from '../../shared/format/fcfa';
import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';
import { Pastille } from '../../shared/ui/pastille';

/** La grille en cours de saisie : « siteId|niveau » → montant tapé (vide : pas de prix). */
type Saisie = Record<string, string>;

const cle = (siteId: string, niveau: Niveau) => `${siteId}|${niveau}`;

/**
 * L'onglet Tarifs : la grille des mensualités, un niveau par ligne et un site par colonne.
 * Le directeur la remplit et l'enregistre d'un coup ; une case vide retire le prix.
 * En dessous : le nombre d'échéances de la langue et les frais d'inscription, communs au centre.
 */
@Component({
  selector: 'shwo-onglet-tarifs',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Bouton, Icone, Pastille],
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
      <div class="grille__defilement">
        <table class="tableau grille">
          <caption class="visuellement-cache">Mensualité en FCFA, par niveau et par site</caption>
          <thead>
            <tr>
              <th scope="col">Niveau</th>
              @for (s of sites(); track s.id) {
                <th scope="col" class="nombre">
                  <span class="grille__site">{{ s.nom }}</span>
                  @if (!langue().sitesActifs.includes(s.id)) {
                    <shwo-pastille>Fermée</shwo-pastille>
                  }
                </th>
              }
            </tr>
          </thead>
          <tbody>
            @for (n of langue().niveaux; track n.niveau) {
              <tr>
                <th scope="row"><span class="grille__niveau">{{ n.niveau }}</span></th>
                @for (s of sites(); track s.id) {
                  <td class="nombre">
                    @if (peutModifier()) {
                      <input class="saisie-compacte grille__case" type="number" min="0" step="500" inputmode="numeric"
                        [class.grille__case--vide]="!saisie()[cle(s.id, n.niveau)]"
                        [value]="saisie()[cle(s.id, n.niveau)] ?? ''" placeholder="À fixer"
                        [attr.aria-label]="'Mensualité ' + n.niveau + ' à ' + s.nom"
                        (input)="taper(s.id, n.niveau, $event)" />
                    } @else if (prix(s.id, n.niveau); as t) {
                      {{ fcfa(t.mensualite) }} <span class="grille__devise">FCFA</span>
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
        <div class="grille__actions">
          <p class="formulaire__aide">Les inscriptions déjà faites gardent leur prix. Une case vide retire le prix de ce niveau sur ce site.</p>
          <button shwoBouton type="button" [chargement]="envoi()" [desactive]="!modifiee()" (click)="enregistrer()">
            <shwo-icone [icone]="icones.enregistrer" taille="1.1em" />
            Enregistrer la grille
          </button>
        </div>
      }
    }

    <dl class="conditions">
      <div>
        <dt>Échéances par niveau</dt>
        <dd>{{ langue().nombreEcheances }} mensualité{{ langue().nombreEcheances > 1 ? 's' : '' }}</dd>
      </div>
      <div>
        <dt>Frais d'inscription du centre</dt>
        <dd>
          @if (peutModifier()) {
            <span class="conditions__frais">
              <input class="saisie-compacte" type="number" min="0" step="500" [value]="frais()" aria-label="Frais d'inscription en FCFA"
                (input)="frais.set($any($event.target).value)" />
              FCFA
              <button shwoBouton variante="secondaire" type="button" [chargement]="envoiFrais()"
                [desactive]="frais() === fraisServeur()" (click)="enregistrerFrais()">Enregistrer</button>
            </span>
          } @else {
            {{ parametres.value() ? fcfa(parametres.value()!.fraisInscription) + ' FCFA' : '…' }}
          }
          <span class="formulaire__aide">Les mêmes pour toutes les langues, payés une fois à chaque inscription.</span>
        </dd>
      </div>
    </dl>
  `,
  styles: `
    .grille__defilement { overflow-x: auto; }
    .grille th, .grille td { white-space: nowrap; }
    .grille thead th { vertical-align: bottom; }
    .grille__site { display: block; }
    .grille__niveau { font-weight: 700; color: var(--encre); }
    .grille__case { width: 8rem; text-align: right; }
    .grille__case--vide { border-style: dashed; }
    .grille__devise { font-size: var(--taille-xs); color: var(--texte-doux); }
    .grille__manque { font-size: var(--taille-s); font-weight: 600; color: var(--ocre); }
    .grille__actions { display: flex; flex-wrap: wrap; justify-content: space-between; align-items: center; gap: var(--e3); margin-top: var(--e4); }
    .grille__actions p { flex: 1 1 16rem; }
    .conditions { display: flex; flex-wrap: wrap; gap: var(--e4) var(--e7); margin: var(--e5) 0 0; padding: var(--e4) var(--e5); border-radius: var(--rayon-controle); background: var(--brume); }
    .conditions dt { font-size: var(--taille-xs); font-weight: 600; color: var(--texte-doux); }
    .conditions dd { display: flex; flex-direction: column; gap: var(--e1); margin: 0; font-weight: 600; color: var(--encre); }
    .conditions__frais { display: flex; align-items: center; gap: var(--e2); }
    .conditions__frais input { width: 7rem; text-align: right; }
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
  protected readonly icones = { alerte: CircleAlert, enregistrer: Save };
  protected readonly cle = cle;
  protected readonly fcfa = formaterFcfa;

  protected readonly saisie = signal<Saisie>({});
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);

  private readonly depart = computed<Saisie>(() => {
    const grille: Saisie = {};
    for (const n of this.langue().niveaux) {
      for (const s of this.sites()) {
        const t = tarifDe(this.tarifs(), this.langue().id, s.id, n.niveau);
        grille[cle(s.id, n.niveau)] = t ? String(t.mensualite) : '';
      }
    }
    return grille;
  });
  protected readonly modifiee = computed(() => JSON.stringify(this.saisie()) !== JSON.stringify(this.depart()));

  protected readonly parametres = resource({ loader: () => this.api.parametres() });
  protected readonly fraisServeur = computed(() => String(this.parametres.value()?.fraisInscription ?? ''));
  protected readonly frais = signal('');
  protected readonly envoiFrais = signal(false);

  constructor() {
    effect(() => this.saisie.set(this.depart()));
    effect(() => this.frais.set(this.fraisServeur()));
  }

  protected prix(siteId: string, niveau: Niveau): Tarif | undefined {
    return tarifDe(this.tarifs(), this.langue().id, siteId, niveau);
  }

  protected taper(siteId: string, niveau: Niveau, evenement: Event): void {
    const valeur = (evenement.target as HTMLInputElement).value;
    this.saisie.update((g) => ({ ...g, [cle(siteId, niveau)]: valeur }));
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
        this.erreur.set(`La mensualité ${niveau} doit être un nombre entier de FCFA.`);
        return;
      }
      cases.push({ siteId, niveau, mensualite: montant || null });
    }

    this.envoi.set(true);
    try {
      await this.api.definirGrille(this.langue().id, cases);
      this.notifications.afficher(`La grille de ${this.langue().nom} est enregistrée.`);
      this.change.emit();
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }

  protected async enregistrerFrais(): Promise<void> {
    const montant = Number(this.frais());
    if (!Number.isInteger(montant) || montant < 0) {
      this.erreur.set('Les frais d’inscription sont un nombre entier de FCFA, zéro pour aucun.');
      return;
    }
    this.envoiFrais.set(true);
    try {
      await this.api.modifierFraisInscription(montant);
      this.parametres.reload();
      this.notifications.afficher(`Frais d’inscription du centre : ${formaterFcfa(montant)} FCFA.`);
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoiFrais.set(false);
    }
  }
}
