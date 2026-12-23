import { ChangeDetectionStrategy, Component, ElementRef, inject, output, signal, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, FormGroup, ReactiveFormsModule, ValidationErrors } from '@angular/forms';
import { CircleAlert } from 'lucide';
import { PersonnelApi } from '../../core/api/personnel-api';
import { lireProbleme } from '../../core/api/problemes';
import { MembrePersonnel, Role } from '../../core/modeles';
import { Referentiel } from '../../core/referentiel';
import { libelleRole } from '../../shared/format/libelles';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Icone } from '../../shared/ui/icone';
import { AlerteSaisie, SaisieEnCours, SuiviSaisie } from '../../shared/ui/saisie-en-cours';
import { ChoixLangues } from './choix-langues';
import { ROLES } from './formulaire-membre';

/** Ce que le poste exige : un site sauf pour un directeur, une langue au moins pour un enseignant. */
function posteComplet(groupe: AbstractControl): ValidationErrors | null {
  const { role, siteId, langues } = (groupe as FormGroup).getRawValue() as { role: Role; siteId: string; langues: string[] };
  if (role !== 'Directeur' && !siteId) {
    return { site: true };
  }
  return role === 'Enseignant' && langues.length === 0 ? { langues: true } : null;
}

/**
 * « Changer le rôle ou le site » : une boîte modale ouverte depuis le menu de la liste.
 * Une mutation (Akwa → Bastos), une promotion (enseignant → directeur)… Les langues suivent le poste.
 */
@Component({
  selector: 'shwo-boite-poste',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AlerteSaisie, Bouton, Champ, ChoixLangues, Icone, ReactiveFormsModule, SuiviSaisie],
  providers: [SaisieEnCours],
  template: `
    <dialog #boite class="confirmation boite-poste" aria-labelledby="poste-titre" (cancel)="echap($event)" (close)="fermee($event)" (click)="clic($event)">
      @if (membre(); as m) {
        <form [formGroup]="formulaire" [shwoSaisie]="formulaire" (ngSubmit)="enregistrer(m)" novalidate>
          <h2 id="poste-titre" class="confirmation__titre">Poste de {{ m.prenom }} {{ m.nom }}</h2>
          <p class="confirmation__texte">Actuellement {{ libelleRole(m.role).toLowerCase() }}, {{ m.siteId ? 'site ' + referentiel.nomSite(m.siteId) : 'tous les sites' }}.</p>

          <div class="boite-poste__champs">
            <shwo-champ libelle="Poste" pour="poste-role">
              <select id="poste-role" formControlName="role">
                @for (r of roles; track r) {
                  <option [value]="r">{{ libelleRole(r) }}</option>
                }
              </select>
            </shwo-champ>

            @if (role() === 'Directeur') {
              <p class="formulaire__aide">Un directeur travaille sur tous les sites.</p>
            } @else {
              <shwo-champ libelle="Site" pour="poste-site">
                <select id="poste-site" formControlName="siteId">
                  @for (s of referentiel.sites(); track s.id) {
                    <option [value]="s.id">{{ s.nom }}</option>
                  }
                </select>
              </shwo-champ>
            }

            @if (role() === 'Enseignant') {
              <shwo-choix-langues
                formControlName="langues"
                identifiant="poste-langues"
                [erreur]="formulaire.hasError('langues') ? 'Cochez au moins une langue enseignée.' : null"
              />
            }
          </div>

          @if (erreur(); as message) {
            <p class="etat etat--erreur" role="alert">
              <shwo-icone [icone]="icones.alerte" taille="1.15em" />
              <span>{{ message }}</span>
            </p>
          }

          <div class="confirmation__actions">
            <button shwoBouton variante="discret" type="button" (click)="fermer()">Annuler</button>
            <button shwoBouton type="submit" [chargement]="envoi()" [desactive]="formulaire.invalid">Enregistrer le poste</button>
          </div>
        </form>
      }
      <shwo-alerte-saisie />
    </dialog>
  `,
  styles: `
    .boite-poste {
      width: min(32rem, calc(100vw - 2 * var(--e4)));
    }

    .boite-poste__champs {
      display: flex;
      flex-direction: column;
      gap: var(--e4);
    }
  `,
})
export class BoitePoste {
  /** Le membre mis à jour par le serveur, après l'enregistrement. */
  readonly change = output<MembrePersonnel>();

  private readonly api = inject(PersonnelApi);
  private readonly saisie = inject(SaisieEnCours);
  protected readonly referentiel = inject(Referentiel);
  protected readonly roles = ROLES;
  protected readonly libelleRole = libelleRole;
  protected readonly icones = { alerte: CircleAlert };

  private readonly boite = viewChild.required<ElementRef<HTMLDialogElement>>('boite');
  protected readonly membre = signal<MembrePersonnel | null>(null);
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);

  protected readonly formulaire = inject(FormBuilder).nonNullable.group(
    { role: ['Enseignant' as Role], siteId: [''], langues: [[] as string[]] },
    { validators: posteComplet },
  );
  protected readonly role = toSignal(this.formulaire.controls.role.valueChanges, { initialValue: 'Enseignant' as Role });

  ouvrir(membre: MembrePersonnel, siteParDefaut: string | null): void {
    this.erreur.set(null);
    this.formulaire.reset({
      role: membre.role,
      // Un directeur qui redevient secrétaire : on propose le site affiché en haut.
      siteId: membre.siteId ?? siteParDefaut ?? '',
      langues: membre.languesEnseignees,
    });
    this.membre.set(membre);
    this.boite().nativeElement.showModal();
  }

  protected fermer(): void {
    this.boite().nativeElement.close();
  }

  /** Échap ou un clic à côté : comme dans un panneau, on demande avant de perdre une saisie. */
  protected quitter(): void {
    this.saisie.quitter(() => this.fermer());
  }

  protected echap(evenement: Event): void {
    if (evenement.target === this.boite().nativeElement) {
      evenement.preventDefault();
      this.quitter();
    }
  }

  protected clic(evenement: MouseEvent): void {
    if (evenement.target === this.boite().nativeElement) {
      this.quitter();
    }
  }

  protected fermee(evenement: Event): void {
    if (evenement.target === this.boite().nativeElement) {
      this.membre.set(null);
    }
  }

  protected async enregistrer(membre: MembrePersonnel): Promise<void> {
    if (this.formulaire.invalid) {
      return;
    }
    const v = this.formulaire.getRawValue();
    this.envoi.set(true);
    this.erreur.set(null);
    try {
      const misAJour = await this.api.changerDePoste(membre.id, {
        role: v.role,
        siteId: v.role === 'Directeur' ? null : v.siteId,
        languesEnseignees: v.role === 'Enseignant' ? v.langues : [],
      });
      this.change.emit(misAJour);
      this.fermer();
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }
}
