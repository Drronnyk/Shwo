import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { CircleAlert, History, IconNode, ShieldCheck, SlidersHorizontal, Wallet } from 'lucide';
import { JournalApi } from '../../core/api/journal-api';
import { lireProbleme } from '../../core/api/problemes';
import { CategorieJournal, EntreeJournal } from '../../core/modeles';
import { Bouton } from '../../shared/ui/bouton';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { PanneauSection } from './panneau-section';

const ICONES: Record<CategorieJournal, IconNode> = { Argent: Wallet, Reglages: SlidersHorizontal, Acces: ShieldCheck };

/** Paramètres › Journal d'activité : qui a fait quoi, jour par jour. On le lit, on ne le modifie pas. */
@Component({
  selector: 'shwo-section-journal',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Bouton, Chargement, DatePipe, Icone, PanneauSection],
  templateUrl: './section-journal.html',
  styleUrl: './section-journal.scss',
})
export class SectionJournal {
  private readonly api = inject(JournalApi);
  protected readonly icones = { section: History, alerte: CircleAlert };
  protected readonly iconesCategories = ICONES;
  protected readonly filtres: { valeur: CategorieJournal | null; libelle: string }[] = [
    { valeur: null, libelle: 'Tout' },
    { valeur: 'Argent', libelle: 'Argent' },
    { valeur: 'Reglages', libelle: 'Réglages' },
    { valeur: 'Acces', libelle: 'Accès' },
  ];

  protected readonly categorie = signal<CategorieJournal | null>(null);
  private readonly entrees = signal<EntreeJournal[]>([]);
  protected readonly suite = signal(false);
  protected readonly charge = signal(false);
  protected readonly erreur = signal<string | null>(null);
  private page = 0;
  /** Change à chaque filtre : la réponse d'un filtre quitté entre-temps est ignorée. */
  private lecture = 0;

  protected readonly jours = computed(() => {
    const jours: { date: string; entrees: EntreeJournal[] }[] = [];
    for (const e of this.entrees()) {
      const dernier = jours.at(-1);
      if (dernier && new Date(dernier.date).toDateString() === new Date(e.le).toDateString()) {
        dernier.entrees.push(e);
      } else {
        jours.push({ date: e.le, entrees: [e] });
      }
    }
    return jours;
  });

  constructor() {
    void this.lirePlus();
  }

  protected filtrer(categorie: CategorieJournal | null): void {
    this.categorie.set(categorie);
    this.entrees.set([]);
    this.suite.set(false);
    this.page = 0;
    this.lecture++;
    void this.lirePlus();
  }

  protected async lirePlus(): Promise<void> {
    const lecture = this.lecture;
    this.charge.set(true);
    this.erreur.set(null);
    try {
      const lue = await this.api.lister(this.categorie(), this.page + 1);
      if (lecture !== this.lecture) return;
      this.page++;
      // Une action faite entre deux pages décale la suivante : on écarte les lignes déjà affichées.
      const connues = new Set(this.entrees().map((e) => e.id));
      this.entrees.update((e) => [...e, ...lue.entrees.filter((n) => !connues.has(n.id))]);
      this.suite.set(lue.suite);
    } catch (e) {
      if (lecture === this.lecture) this.erreur.set(lireProbleme(e).title);
    } finally {
      if (lecture === this.lecture) this.charge.set(false);
    }
  }
}
