import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { CircleAlert } from 'lucide';
import { InscriptionsApi } from '../../core/api/inscriptions-api';
import { lireProbleme } from '../../core/api/problemes';
import { languesPretes, semaines, tarifDe } from '../../core/langues';
import { Niveau } from '../../core/modeles';
import { Referentiel } from '../../core/referentiel';
import { ActionsPanneau } from '../../shared/ui/actions-panneau';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Icone } from '../../shared/ui/icone';
import { Montant } from '../../shared/ui/montant';
import { SuiviSaisie } from '../../shared/ui/saisie-en-cours';

/** Le niveau suivant à ouvrir : la langue et le niveau sont déjà choisis. */
export interface PassageAuNiveauSuivant {
  /** Le niveau fini et soldé, qui se terminera. */
  inscriptionId: string;
  langueId: string;
  niveau: Niveau;
}

/** La date du jour au format de l'API (« 2027-01-10 »), dans le fuseau du navigateur. */
export function aujourdhuiIso(): string {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

/** La date où le niveau se termine (début + durée) : le prix du niveau est dû ce jour-là. Au format « 2027-06-12 ». */
export function finDuNiveau(debutIso: string, semainesDeCours: number): string | null {
  const [a, m, j] = debutIso.split('-').map(Number);
  if (!a || !m || !j) {
    return null;
  }
  return new Date(Date.UTC(a, m - 1, j + 7 * semainesDeCours)).toISOString().slice(0, 10);
}

/**
 * Le formulaire d'inscription, le même partout : la fiche d'un apprenant, l'assistant « Nouvelle inscription »
 * de l'onglet Inscriptions, et « Débuter le niveau suivant ».
 * Il montre ce que coûtera le cours avant de valider : prix, frais, durée, date limite, total.
 * Pour le niveau suivant, la langue et le niveau sont fixés et les frais ne sont pas redemandés.
 */
@Component({
  selector: 'shwo-formulaire-inscription',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ActionsPanneau, Bouton, Champ, DatePipe, Icone, Montant, ReactiveFormsModule, SuiviSaisie],
  templateUrl: './formulaire-inscription.html',
  styleUrl: './formulaire-inscription.scss',
})
export class FormulaireInscription implements OnInit {
  readonly apprenantId = input.required<string>();
  /** Le site de l'apprenant : ses langues ouvertes et ses prix. */
  readonly siteId = input.required<string>();
  readonly suivant = input<PassageAuNiveauSuivant | null>(null);
  readonly titre = input<string | null>('Nouvelle inscription');
  readonly libelleAnnuler = input('Annuler');
  /** L'identifiant de la nouvelle inscription. */
  readonly inscrite = output<string>();
  readonly annuler = output<void>();

  private readonly api = inject(InscriptionsApi);
  protected readonly referentiel = inject(Referentiel);
  protected readonly icones = { alerte: CircleAlert };
  protected readonly semaines = semaines;

  protected readonly envoi = signal(false);
  protected readonly tentee = signal(false);
  protected readonly erreur = signal<string | null>(null);
  protected readonly formulaire = inject(FormBuilder).nonNullable.group({
    langueId: ['', Validators.required],
    niveau: ['' as Niveau | '', Validators.required],
    dateDebut: [aujourdhuiIso(), Validators.required],
  });

  // Les choix en cours, en signaux : le résumé se met à jour à chaque clic.
  protected readonly langueChoisie = signal('');
  protected readonly niveauChoisi = signal<Niveau | ''>('');
  private readonly debutChoisi = signal(aujourdhuiIso());

  /** Les langues ouvertes sur le site avec un prix pour chacun de leurs niveaux : on n'inscrit personne sans prix. */
  protected readonly languesProposees = computed(() =>
    languesPretes(this.referentiel.langues(), this.referentiel.tarifs(), this.siteId()),
  );
  protected readonly langue = computed(() => this.referentiel.langue(this.langueChoisie()));

  /** Ce que coûtera l'inscription, avant de la valider. */
  protected readonly resume = computed(() => {
    const langue = this.langue();
    const niveau = this.niveauChoisi();
    if (!langue || !niveau) {
      return null;
    }
    const tarif = tarifDe(this.referentiel.tarifs(), langue.id, this.siteId(), niveau);
    if (!tarif) {
      return null;
    }
    const duree = langue.niveaux.find((n) => n.niveau === niveau)?.dureeSemaines ?? null;
    // Les frais d'inscription ne se paient qu'une fois : le niveau suivant ne les redemande pas.
    const frais = this.suivant() ? 0 : langue.fraisInscription;
    return { prix: tarif.prix, frais, total: tarif.prix + frais, duree, fin: duree ? finDuNiveau(this.debutChoisi(), duree) : null };
  });

  /** Pour le niveau suivant : la langue ne le propose pas, ou il n'a pas de prix sur ce site. */
  protected readonly suivantImpossible = computed(() => !!this.suivant() && !this.resume());

  constructor() {
    this.formulaire.controls.dateDebut.valueChanges.subscribe((d) => this.debutChoisi.set(d));
  }

  ngOnInit(): void {
    const suivant = this.suivant();
    if (suivant) {
      this.choisirLangue(suivant.langueId);
      this.choisirNiveau(suivant.niveau);
    }
  }

  protected choisirLangue(id: string): void {
    this.langueChoisie.set(id);
    this.formulaire.controls.langueId.setValue(id);
    // Le niveau d'une autre langue n'a plus de sens : on garde le même seulement s'il est proposé.
    const niveaux = this.referentiel.langue(id)?.niveaux ?? [];
    const garde = niveaux.some((n) => n.niveau === this.niveauChoisi())
      ? this.niveauChoisi()
      : niveaux.length === 1 ? niveaux[0].niveau : '';
    this.choisirNiveau(garde);
  }

  protected choisirNiveau(niveau: Niveau | ''): void {
    this.niveauChoisi.set(niveau);
    this.formulaire.controls.niveau.setValue(niveau);
  }

  protected async inscrire(): Promise<void> {
    this.tentee.set(true);
    this.erreur.set(null);
    if (this.formulaire.invalid || this.suivantImpossible()) {
      return;
    }

    this.envoi.set(true);
    try {
      const { langueId, niveau, dateDebut } = this.formulaire.getRawValue();
      const suivant = this.suivant();
      const id = suivant
        ? await this.api.niveauSuivant(suivant.inscriptionId, dateDebut)
        : await this.api.inscrire(this.apprenantId(), langueId, niveau as Niveau, dateDebut);
      this.inscrite.emit(id);
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }
}
