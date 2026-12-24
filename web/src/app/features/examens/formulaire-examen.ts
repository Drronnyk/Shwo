import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, output, signal, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { CircleAlert } from 'lucide';
import { ExamensApi } from '../../core/api/examens-api';
import { lireProbleme } from '../../core/api/problemes';
import { Examen, Niveau } from '../../core/modeles';
import { Referentiel } from '../../core/referentiel';
import { ActionsPanneau } from '../../shared/ui/actions-panneau';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { ChampPhoto } from '../../shared/ui/champ-photo';
import { Icone } from '../../shared/ui/icone';
import { SuiviSaisie } from '../../shared/ui/saisie-en-cours';

/**
 * Un examen du catalogue, pour l'ajouter ou le corriger. La langue et le niveau visé se choisissent à la création
 * seulement : les sessions de préparation les reprennent.
 */
@Component({
  selector: 'shwo-formulaire-examen',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ActionsPanneau, Bouton, Champ, ChampPhoto, Icone, ReactiveFormsModule, SuiviSaisie],
  template: `
    <ng-template shwoActionsPanneau>
      <button shwoBouton variante="secondaire" type="button" (click)="annuler.emit()">Annuler</button>
      <button shwoBouton type="submit" form="formulaire-examen" [chargement]="envoi()">{{ examen() ? 'Enregistrer' : 'Ajouter au catalogue' }}</button>
    </ng-template>

    <form id="formulaire-examen" [formGroup]="formulaire" [shwoSaisie]="formulaire" (ngSubmit)="enregistrer()" novalidate>
      @if (erreur(); as message) {
        <p class="etat etat--erreur formulaire__erreur" role="alert">
          <shwo-icone [icone]="icones.alerte" taille="1.15em" />
          <span>{{ message }}</span>
        </p>
      }

      <p class="formulaire__legende"><span aria-hidden="true">*</span> Champ obligatoire</p>

      <section class="chapitre" aria-labelledby="chapitre-examen">
        <h3 id="chapitre-examen" class="chapitre__titre">Examen</h3>
        <div class="formulaire__colonne">
          <shwo-champ-photo sujet="examens" [id]="examen()?.id" [version]="examen()?.photoModifieeLe" />
          <shwo-champ libelle="Nom" pour="examen-nom" [obligatoire]="true"
                      [erreur]="invalide('nom') ? 'Saisissez le nom de l’examen, en 100 caractères au plus.' : null">
            <input id="examen-nom" formControlName="nom" placeholder="Ex. Goethe-Zertifikat B1" aria-required="true" aria-describedby="examen-nom-message" />
          </shwo-champ>
          <shwo-champ libelle="Organisme" pour="examen-organisme"
                      [erreur]="invalide('organisme') ? 'Le nom de l’organisme ne peut pas dépasser 100 caractères.' : null">
            <input id="examen-organisme" formControlName="organisme" placeholder="Ex. Goethe-Institut" aria-describedby="examen-organisme-message" />
          </shwo-champ>
        </div>
      </section>

      @if (!examen()) {
        <section class="chapitre" aria-labelledby="chapitre-niveau">
          <h3 id="chapitre-niveau" class="chapitre__titre">Niveau visé</h3>
          <div class="formulaire__ligne">
            <shwo-champ libelle="Langue" pour="examen-langue" [obligatoire]="true" [erreur]="invalide('langueId') ? 'Choisissez la langue.' : null">
              <select id="examen-langue" formControlName="langueId" aria-required="true" aria-describedby="examen-langue-message">
                <option value="">Choisir…</option>
                @for (l of referentiel.langues(); track l.id) {
                  <option [value]="l.id">{{ l.nom }}</option>
                }
              </select>
            </shwo-champ>
            <shwo-champ libelle="Niveau" pour="examen-niveau" [obligatoire]="true" [erreur]="invalide('niveau') ? 'Choisissez le niveau visé.' : null">
              <select id="examen-niveau" formControlName="niveau" aria-required="true" aria-describedby="examen-niveau-message">
                <option value="">Choisir…</option>
                @for (n of niveaux(); track n) {
                  <option [value]="n">{{ n }}</option>
                }
              </select>
            </shwo-champ>
          </div>
        </section>
      }
    </form>
  `,
})
export class FormulaireExamen implements OnInit {
  /** L'examen à corriger ; null pour en ajouter un. */
  readonly examen = input<Examen | null>(null);
  readonly enregistre = output<Examen>();
  readonly annuler = output<void>();

  private readonly api = inject(ExamensApi);
  protected readonly referentiel = inject(Referentiel);
  protected readonly icones = { alerte: CircleAlert };

  protected readonly formulaire = inject(FormBuilder).nonNullable.group({
    nom: ['', [Validators.required, Validators.maxLength(100)]],
    organisme: ['', Validators.maxLength(100)],
    langueId: ['', Validators.required],
    niveau: ['', Validators.required],
  });
  private readonly langueId = toSignal(this.formulaire.controls.langueId.valueChanges, { initialValue: '' });
  /** Les niveaux que la langue propose : préparer un B2 qu'on n'enseigne pas n'aurait pas de sens. */
  protected readonly niveaux = computed(() => this.referentiel.langue(this.langueId())?.niveaux.map((n) => n.niveau) ?? []);

  private readonly photo = viewChild.required(ChampPhoto);
  protected readonly tentee = signal(false);
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);

  constructor() {
    this.formulaire.controls.langueId.valueChanges.subscribe(() => this.formulaire.controls.niveau.setValue(''));
  }

  ngOnInit(): void {
    const e = this.examen();
    if (e) {
      this.formulaire.patchValue({ nom: e.nom, organisme: e.organisme ?? '', langueId: e.langueId });
      this.formulaire.controls.niveau.setValue(e.niveau);
    }
  }

  protected invalide(nom: 'nom' | 'organisme' | 'langueId' | 'niveau'): boolean {
    const champ = this.formulaire.controls[nom];
    return champ.invalid && (this.tentee() || champ.touched);
  }

  protected async enregistrer(): Promise<void> {
    this.tentee.set(true);
    this.erreur.set(null);
    if (this.formulaire.invalid) {
      return;
    }

    const v = this.formulaire.getRawValue();
    const identite = { nom: v.nom.trim(), organisme: v.organisme.trim() || null };
    this.envoi.set(true);
    try {
      const examen = this.examen();
      const apres = examen
        ? await this.api.modifier(examen.id, identite)
        : await this.api.creer({ ...identite, langueId: v.langueId, niveau: v.niveau as Niveau });
      this.enregistre.emit({ ...apres, photoModifieeLe: await this.photo().enregistrer(apres.id) });
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }
}
