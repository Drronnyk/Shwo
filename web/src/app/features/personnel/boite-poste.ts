import { ChangeDetectionStrategy, Component, ElementRef, inject, output, signal, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, FormGroup, ReactiveFormsModule, ValidationErrors } from '@angular/forms';
import { CircleAlert } from 'lucide';
import { PersonnelApi } from '../../core/api/personnel-api';
import { lireProbleme } from '../../core/api/problemes';
import { UtilisateursApi } from '../../core/api/utilisateurs-api';
import { MembrePersonnel, Role, Utilisateur } from '../../core/modeles';
import { Referentiel } from '../../core/referentiel';
import { libelleRole } from '../../shared/format/libelles';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Confirmation } from '../../shared/ui/confirmation';
import { Icone } from '../../shared/ui/icone';
import { AlerteSaisie, SaisieEnCours, SuiviSaisie } from '../../shared/ui/saisie-en-cours';
import { ChoixLangues } from './choix-langues';
import { ROLES } from './formulaire-membre';

/** Ce que la boîte modifie : le poste d'une fiche du personnel, ou le rôle d'un compte qui n'a pas de fiche. */
interface Cible {
  nom: string;
  role: Role;
  siteId: string | null;
  enregistrer: (poste: { role: Role; siteId: string | null; langues: string[] }) => Promise<void>;
}

/** Ce que le poste exige : un site sauf pour un directeur, une langue au moins pour la fiche d'un enseignant. */
function posteComplet(groupe: AbstractControl): ValidationErrors | null {
  const { role, siteId, langues, avecLangues } = (groupe as FormGroup).getRawValue() as {
    role: Role; siteId: string; langues: string[]; avecLangues: boolean;
  };
  if (role !== 'Directeur' && !siteId) {
    return { site: true };
  }
  return avecLangues && role === 'Enseignant' && langues.length === 0 ? { langues: true } : null;
}

/**
 * « Changer le rôle ou le site » : une boîte modale ouverte depuis le menu de la liste.
 * Une mutation (Akwa → Bastos), une promotion (enseignant → directeur)… Les langues suivent le poste.
 * Elle sert aussi aux comptes sans fiche (Paramètres › Utilisateurs et accès) : le rôle et le site, sans les langues.
 */
@Component({
  selector: 'shwo-boite-poste',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AlerteSaisie, Bouton, Champ, ChoixLangues, Icone, ReactiveFormsModule, SuiviSaisie],
  providers: [SaisieEnCours],
  template: `
    <dialog #boite class="confirmation boite-poste" aria-labelledby="poste-titre" (cancel)="echap($event)" (close)="fermee($event)" (click)="clic($event)">
      @if (cible(); as c) {
        <form [formGroup]="formulaire" [shwoSaisie]="formulaire" (ngSubmit)="enregistrer(c)" novalidate>
          <h2 id="poste-titre" class="confirmation__titre">Poste de {{ c.nom }}</h2>
          <p class="confirmation__texte">Actuellement {{ libelleRole(c.role).toLowerCase() }}, {{ c.siteId ? 'site ' + referentiel.nomSite(c.siteId) : 'tous les sites' }}.</p>

          <div class="boite-poste__champs">
            <shwo-champ libelle="Poste" pour="poste-role">
              <select id="poste-role" formControlName="role">
                @for (r of roles; track r) {
                  <option [value]="r">{{ libelleRole(r) }}</option>
                }
              </select>
            </shwo-champ>

            @if (role() === 'Directeur') {
              <p class="formulaire__aide">Tous les sites</p>
            } @else {
              <shwo-champ libelle="Site" pour="poste-site">
                <select id="poste-site" formControlName="siteId">
                  @for (s of referentiel.sites(); track s.id) {
                    <option [value]="s.id">{{ s.nom }}</option>
                  }
                </select>
              </shwo-champ>
            }

            @if (role() === 'Enseignant' && formulaire.controls.avecLangues.value) {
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
            <button shwoBouton type="submit" [chargement]="envoi()" [desactive]="formulaire.invalid">Enregistrer</button>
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
  /** Le membre mis à jour par le serveur. Pas « change » : ce nom capterait aussi l’événement natif des listes déroulantes. */
  readonly posteChange = output<MembrePersonnel>();
  /** Après le changement de rôle d'un compte sans fiche. */
  readonly compteChange = output<void>();

  private readonly utilisateurs = inject(UtilisateursApi);
  private readonly api = inject(PersonnelApi);
  private readonly saisie = inject(SaisieEnCours);
  private readonly confirmation = inject(Confirmation);
  protected readonly referentiel = inject(Referentiel);
  protected readonly roles = ROLES;
  protected readonly libelleRole = libelleRole;
  protected readonly icones = { alerte: CircleAlert };

  private readonly boite = viewChild.required<ElementRef<HTMLDialogElement>>('boite');
  protected readonly cible = signal<Cible | null>(null);
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);

  protected readonly formulaire = inject(FormBuilder).nonNullable.group(
    { role: ['Enseignant' as Role], siteId: [''], langues: [[] as string[]], avecLangues: [true] },
    { validators: posteComplet },
  );
  protected readonly role = toSignal(this.formulaire.controls.role.valueChanges, { initialValue: 'Enseignant' as Role });

  ouvrir(membre: MembrePersonnel, siteParDefaut: string | null): void {
    this.montrer(
      {
        nom: `${membre.prenom} ${membre.nom}`,
        role: membre.role,
        siteId: membre.siteId,
        enregistrer: async ({ role, siteId, langues }) =>
          this.posteChange.emit(await this.api.changerDePoste(membre.id, { role, siteId, languesEnseignees: langues })),
      },
      siteParDefaut,
      membre.languesEnseignees,
    );
  }

  /** Un compte sans fiche du personnel : on change ses droits directement. */
  ouvrirCompte(compte: Utilisateur & { role: Role }, siteParDefaut: string | null): void {
    this.montrer(
      {
        nom: compte.email,
        role: compte.role,
        siteId: compte.siteId,
        enregistrer: async ({ role, siteId }) => {
          await this.utilisateurs.changerRole(compte.id, role, siteId);
          this.compteChange.emit();
        },
      },
      siteParDefaut,
      null,
    );
  }

  /** @param langues Null : pas de fiche, donc pas de langues à choisir. */
  private montrer(cible: Cible, siteParDefaut: string | null, langues: string[] | null): void {
    this.erreur.set(null);
    this.formulaire.reset({
      role: cible.role,
      // Un directeur qui redevient secrétaire : on propose le site affiché en haut.
      siteId: cible.siteId ?? siteParDefaut ?? '',
      langues: langues ?? [],
      avecLangues: langues !== null,
    });
    this.cible.set(cible);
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
      this.cible.set(null);
    }
  }

  protected async enregistrer(cible: Cible): Promise<void> {
    if (this.formulaire.invalid) {
      return;
    }
    const v = this.formulaire.getRawValue();
    const poste = {
      role: v.role,
      siteId: v.role === 'Directeur' ? null : v.siteId,
      langues: v.role === 'Enseignant' ? v.langues : [],
    };
    this.erreur.set(null);

    // Le rôle et le site décident de ce que la personne voit et peut faire ; les langues seules, non.
    if (poste.role !== cible.role || poste.siteId !== cible.siteId) {
      const fait = await this.confirmation.demander({
        operation: `changer le poste de ${cible.nom}`,
        consequence: `Nouveau poste : ${libelleRole(poste.role).toLowerCase()}, ${poste.siteId ? 'site ' + this.referentiel.nomSite(poste.siteId) : 'tous les sites'}. Ses droits changent aussitôt.`,
        bouton: 'Changer le poste',
        faire: () => cible.enregistrer(poste),
      });
      if (fait) {
        this.fermer();
      }
      return;
    }

    this.envoi.set(true);
    try {
      await cible.enregistrer(poste);
      this.fermer();
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }
}
