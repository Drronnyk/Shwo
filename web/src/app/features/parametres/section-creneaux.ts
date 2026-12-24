import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, resource, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { CircleAlert, Clock, Pencil, Plus, RotateCcw, Trash2 } from 'lucide';
import { CreneauxApi } from '../../core/api/creneaux-api';
import { lireProbleme } from '../../core/api/problemes';
import { Creneau } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { MenuLigne } from '../../shared/ui/menu-ligne';
import { Pastille } from '../../shared/ui/pastille';
import { heuresCreneau } from '../sessions/affichage';
import { PanneauSection } from './panneau-section';

/** « 08:00 » et « 10:30 » se comparent comme des textes. */
function finApresDebut(groupe: AbstractControl): ValidationErrors | null {
  const { heureDebut, heureFin } = groupe.value as { heureDebut: string; heureFin: string };
  return heureDebut && heureFin && heureFin <= heureDebut ? { ordre: true } : null;
}

/**
 * Paramètres › Créneaux : les plages horaires du centre (« Matin, 8 h – 10 h 30 »), que chaque session choisit.
 * Un créneau ne s'efface pas : retiré, il reste sur les sessions qui l'utilisent.
 */
@Component({
  selector: 'shwo-section-creneaux',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Chargement, NgTemplateOutlet, ReactiveFormsModule, Bouton, Champ, Icone, MenuLigne, PanneauSection, Pastille],
  templateUrl: './section-creneaux.html',
  styleUrl: './section-creneaux.scss',
})
export class SectionCreneaux {
  private readonly api = inject(CreneauxApi);
  private readonly notifications = inject(Notifications);
  protected readonly icones = { section: Clock, alerte: CircleAlert, nouveau: Plus, modifier: Pencil, retirer: Trash2, remettre: RotateCcw };
  protected readonly heures = heuresCreneau;

  protected readonly creneaux = resource({ loader: () => this.api.lister() });
  /** Dans l'ordre de la journée, les retirés à la fin. */
  protected readonly lignes = computed(() =>
    [...(this.creneaux.hasValue() ? this.creneaux.value() : [])].sort(
      (a, b) => Number(b.actif) - Number(a.actif) || a.heureDebut.localeCompare(b.heureDebut) || a.nom.localeCompare(b.nom, 'fr'),
    ),
  );

  /** Le créneau en cours de saisie : « nouveau », ou l'identifiant de celui qu'on modifie. */
  protected readonly enSaisie = signal<string | null>(null);
  protected readonly formulaire = inject(FormBuilder).nonNullable.group(
    {
      nom: ['', [Validators.required, Validators.maxLength(50)]],
      heureDebut: ['', Validators.required],
      heureFin: ['', Validators.required],
    },
    { validators: [finApresDebut] },
  );
  protected readonly tentee = signal(false);
  protected readonly envoi = signal<string | null>(null);
  private readonly echec = signal<string | null>(null);
  protected readonly erreur = computed(() => {
    const chargement = this.creneaux.error();
    return this.echec() ?? (chargement ? lireProbleme(chargement).title : null);
  });

  protected saisir(creneau: Creneau | null): void {
    this.echec.set(null);
    this.tentee.set(false);
    this.formulaire.reset({
      nom: creneau?.nom ?? '',
      heureDebut: creneau?.heureDebut.slice(0, 5) ?? '',
      heureFin: creneau?.heureFin.slice(0, 5) ?? '',
    });
    this.enSaisie.set(creneau?.id ?? 'nouveau');
  }

  protected erreurChamp(nom: 'nom' | 'heureDebut' | 'heureFin'): string | null {
    const champ = this.formulaire.controls[nom];
    const ordre = nom === 'heureFin' && this.formulaire.hasError('ordre');
    if (!(this.tentee() || champ.touched) || (champ.valid && !ordre)) {
      return null;
    }
    return {
      nom: champ.hasError('required') ? 'Saisissez le nom du créneau.' : 'Le nom ne peut pas dépasser 50 caractères.',
      heureDebut: 'Saisissez l’heure de début.',
      heureFin: ordre ? 'Le créneau doit finir après avoir commencé.' : 'Saisissez l’heure de fin.',
    }[nom];
  }

  protected async enregistrer(): Promise<void> {
    this.tentee.set(true);
    const id = this.enSaisie();
    if (this.formulaire.invalid || !id) {
      return;
    }
    const v = this.formulaire.getRawValue();
    const saisie = { nom: v.nom.trim(), heureDebut: `${v.heureDebut}:00`, heureFin: `${v.heureFin}:00` };
    await this.envoyer('formulaire', async () => {
      const creneau = await (id === 'nouveau' ? this.api.creer(saisie) : this.api.modifier(id, saisie));
      this.enSaisie.set(null);
      this.notifications.afficher(`Créneau « ${creneau.nom} » enregistré.`);
      return creneau;
    });
  }

  protected async changerEtat(creneau: Creneau): Promise<void> {
    await this.envoyer(creneau.id, async () => {
      const apres = await (creneau.actif ? this.api.retirer(creneau.id) : this.api.remettre(creneau.id));
      this.notifications.afficher(apres.actif ? `Le créneau « ${apres.nom} » se choisit de nouveau.` : `Le créneau « ${apres.nom} » est retiré.`);
      return apres;
    });
  }

  private async envoyer(quoi: string, action: () => Promise<Creneau>): Promise<void> {
    this.envoi.set(quoi);
    this.echec.set(null);
    try {
      const creneau = await action();
      this.creneaux.set([...this.lignes().filter((c) => c.id !== creneau.id), creneau]);
    } catch (e) {
      const probleme = lireProbleme(e);
      this.echec.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(null);
    }
  }
}
