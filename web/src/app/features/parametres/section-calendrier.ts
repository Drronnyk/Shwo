import { DatePipe, NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, resource, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { CalendarOff, ChevronLeft, ChevronRight, CircleAlert, Pencil, Plus, Trash2 } from 'lucide';
import { JoursFermesApi } from '../../core/api/jours-fermes-api';
import { lireProbleme } from '../../core/api/problemes';
import { JourFerme } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Chargement } from '../../shared/ui/chargement';
import { Confirmation } from '../../shared/ui/confirmation';
import { Icone } from '../../shared/ui/icone';
import { MenuLigne } from '../../shared/ui/menu-ligne';
import { PanneauSection } from './panneau-section';

/** Deux dates « 2027-02-11 » se comparent comme des textes. */
function finApresDebut(groupe: AbstractControl): ValidationErrors | null {
  const { debut, fin } = groupe.value as { debut: string; fin: string };
  return debut && fin && fin < debut ? { ordre: true } : null;
}

/** Paramètres › Calendrier : les jours fériés et les fermetures du centre, année par année. */
@Component({
  selector: 'shwo-section-calendrier',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Bouton, Champ, Chargement, DatePipe, Icone, MenuLigne, NgTemplateOutlet, PanneauSection, ReactiveFormsModule],
  templateUrl: './section-calendrier.html',
  styleUrl: './section-calendrier.scss',
})
export class SectionCalendrier {
  private readonly api = inject(JoursFermesApi);
  private readonly notifications = inject(Notifications);
  private readonly confirmation = inject(Confirmation);
  protected readonly icones = {
    section: CalendarOff, alerte: CircleAlert, nouveau: Plus, modifier: Pencil, supprimer: Trash2, avant: ChevronLeft, apres: ChevronRight,
  };

  protected readonly annee = signal(new Date().getFullYear());
  protected readonly jours = resource({ loader: () => this.api.lister() });
  /** Les fermetures qui touchent l'année affichée : des congés de Noël se voient dans les deux années. */
  protected readonly lignes = computed(() =>
    (this.jours.hasValue() ? this.jours.value() : [])
      .filter((j) => j.debut.slice(0, 4) <= `${this.annee()}` && j.fin.slice(0, 4) >= `${this.annee()}`)
      .sort((a, b) => a.debut.localeCompare(b.debut) || a.fin.localeCompare(b.fin)),
  );

  /** Le jour en cours de saisie : « nouveau », ou l'identifiant de celui qu'on modifie. */
  protected readonly enSaisie = signal<string | null>(null);
  protected readonly formulaire = inject(FormBuilder).nonNullable.group(
    { nom: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(80)]], debut: ['', Validators.required], fin: [''] },
    { validators: [finApresDebut] },
  );
  protected readonly tentee = signal(false);
  protected readonly envoi = signal<string | null>(null);
  private readonly echec = signal<string | null>(null);
  protected readonly erreur = computed(() => {
    const chargement = this.jours.error();
    return this.echec() ?? (chargement ? lireProbleme(chargement).title : null);
  });

  protected saisir(jour: JourFerme | null): void {
    this.echec.set(null);
    this.tentee.set(false);
    this.formulaire.reset({ nom: jour?.nom ?? '', debut: jour?.debut ?? '', fin: jour && jour.fin !== jour.debut ? jour.fin : '' });
    this.enSaisie.set(jour?.id ?? 'nouveau');
  }

  protected erreurChamp(nom: 'nom' | 'debut' | 'fin'): string | null {
    if (!this.tentee()) return null;
    if (nom === 'fin') return this.formulaire.hasError('ordre') ? 'La fin est avant le début.' : null;
    const champ = this.formulaire.controls[nom];
    if (champ.valid) return null;
    if (nom === 'debut') return 'Choisissez la date.';
    return champ.hasError('maxlength') ? 'Le nom ne peut pas dépasser 80 caractères.' : 'Saisissez le nom.';
  }

  protected async enregistrer(): Promise<void> {
    this.tentee.set(true);
    const id = this.enSaisie();
    if (this.formulaire.invalid || !id) return;

    const v = this.formulaire.getRawValue();
    const saisie = { nom: v.nom.trim(), debut: v.debut, fin: v.fin || null };
    await this.envoyer('formulaire', async () => {
      const jour = await (id === 'nouveau' ? this.api.creer(saisie) : this.api.modifier(id, saisie));
      this.enSaisie.set(null);
      this.annee.set(Number(jour.debut.slice(0, 4)));
      this.notifications.afficher(`« ${jour.nom} » enregistré.`);
      return [...this.autresQue(jour.id), jour];
    });
  }

  protected async supprimer(jour: JourFerme): Promise<void> {
    await this.confirmation.demander({
      operation: `supprimer « ${jour.nom} » du calendrier`,
      bouton: 'Supprimer',
      danger: true,
      faire: async () => {
        await this.api.supprimer(jour.id);
        this.jours.set(this.autresQue(jour.id));
        this.notifications.afficher(`« ${jour.nom} » retiré du calendrier.`);
      },
    });
  }

  protected async ajouterFeries(): Promise<void> {
    await this.envoyer('feries', async () => {
      const avant = this.jours.hasValue() ? this.jours.value().length : 0;
      const tous = await this.api.ajouterFeries(this.annee());
      const ajoutes = tous.length - avant;
      this.notifications.afficher(
        ajoutes <= 0 ? `Les jours fériés de ${this.annee()} y sont déjà.` : ajoutes === 1 ? '1 jour férié ajouté.' : `${ajoutes} jours fériés ajoutés.`,
      );
      return tous;
    });
  }

  private autresQue(id: string): JourFerme[] {
    return (this.jours.hasValue() ? this.jours.value() : []).filter((j) => j.id !== id);
  }

  private async envoyer(quoi: string, action: () => Promise<JourFerme[]>): Promise<void> {
    this.envoi.set(quoi);
    this.echec.set(null);
    try {
      this.jours.set(await action());
    } catch (e) {
      const probleme = lireProbleme(e);
      this.echec.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(null);
    }
  }
}
