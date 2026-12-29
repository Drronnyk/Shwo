import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { CircleAlert } from 'lucide';
import { ImpayesApi } from '../../core/api/impayes-api';
import { lireProbleme } from '../../core/api/problemes';
import { Impaye, Relance } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { TelephonePipe } from '../../shared/format/pipes';
import { ActionsPanneau } from '../../shared/ui/actions-panneau';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { PanneauFiche } from '../../shared/ui/panneau-fiche';
import { SuiviSaisie } from '../../shared/ui/saisie-en-cours';

/**
 * La relance d'un impayé, déjà rédigée par le serveur : on la relit, on la corrige au besoin, puis on l'envoie
 * par e-mail, ou par WhatsApp depuis son propre téléphone.
 */
@Component({
  selector: 'shwo-boite-relance',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ActionsPanneau, Bouton, Champ, Chargement, DatePipe, Icone, PanneauFiche, ReactiveFormsModule, SuiviSaisie, TelephonePipe],
  template: `
    <shwo-panneau-fiche [titre]="'Relancer ' + dossier().prenom + ' ' + dossier().nom" [sousTitre]="relance()?.destinataire ?? (dossier().telephone | telephone)"
                        [initiales]="dossier().prenom.charAt(0) + dossier().nom.charAt(0)" (fermer)="fermer.emit()">
      <ng-template shwoActionsPanneau>
        <button shwoBouton variante="secondaire" type="button" (click)="fermer.emit()">Annuler</button>
        @if (relance(); as r) {
          <a shwoBouton [variante]="r.destinataire ? 'secondaire' : 'principal'" [href]="lienWhatsApp()" target="_blank" rel="noopener"
             (click)="ouvrirWhatsApp($event)">WhatsApp</a>
          @if (r.destinataire) {
            <button shwoBouton type="submit" form="formulaire-relance" [chargement]="envoi()">Envoyer par e-mail</button>
          }
        }
      </ng-template>

      @if (erreur(); as message) {
        <p class="etat etat--erreur" role="alert">
          <shwo-icone [icone]="icones.alerte" taille="1.15em" />
          <span>{{ message }}</span>
        </p>
      }
      @if (relance(); as r) {
        <form id="formulaire-relance" class="formulaire" [formGroup]="formulaire" [shwoSaisie]="formulaire" (ngSubmit)="envoyer()" novalidate>
          @if (r.relanceLe) {
            <p class="etat">Déjà relancé le {{ r.relanceLe | date: 'd MMMM y' }}.</p>
          }
          @if (r.destinataire) {
            <p class="objet"><span>Objet</span> {{ r.objet }}</p>
          }
          <shwo-champ libelle="Message" pour="message" [erreur]="erreurMessage()">
            <textarea id="message" formControlName="message" rows="14" aria-describedby="message-message"></textarea>
          </shwo-champ>
        </form>
      } @else if (!erreur()) {
        <shwo-chargement libelle="Préparation du message…" />
      }
    </shwo-panneau-fiche>
  `,
  styles: `
    .objet { overflow-wrap: anywhere; color: var(--encre); }
    .objet span { margin-right: var(--e2); font-size: var(--taille-s); color: var(--texte-doux); }
  `,
})
export class BoiteRelance implements OnInit {
  readonly dossier = input.required<Impaye>();
  readonly fermer = output<void>();
  /** La relance est notée : la liste peut afficher la date. */
  readonly envoyee = output<void>();

  private readonly api = inject(ImpayesApi);
  private readonly notifications = inject(Notifications);
  protected readonly icones = { alerte: CircleAlert };

  protected readonly relance = signal<Relance | null>(null);
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);
  protected readonly erreurMessage = signal<string | null>(null);
  protected readonly formulaire = inject(FormBuilder).nonNullable.group({
    message: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(2000)]],
  });

  private readonly message = toSignal(this.formulaire.controls.message.valueChanges, { initialValue: '' });
  /** https://faq.whatsapp.com : le numéro international sans « + », et le message à la suite. */
  protected readonly lienWhatsApp = computed(() => {
    const numero = (this.relance()?.telephone ?? '').replace(/\D/g, '');
    return `https://wa.me/${numero}?text=${encodeURIComponent(this.message().trim())}`;
  });

  async ngOnInit(): Promise<void> {
    try {
      const relance = await this.api.preparerRelance(this.dossier().inscriptionId);
      this.formulaire.reset({ message: relance.message });
      this.relance.set(relance);
    } catch (e) {
      this.montrer(e);
    }
  }

  protected async envoyer(): Promise<void> {
    if (!this.messageValide() || this.envoi()) return;
    await this.relancer(
      () => this.api.envoyerRelance(this.dossier().inscriptionId, this.formulaire.getRawValue().message.trim()),
      'Relance envoyée à',
    );
  }

  /** Le lien ouvre la conversation dans un autre onglet ; ici, on note la relance sur le dossier. */
  protected async ouvrirWhatsApp(evenement: Event): Promise<void> {
    if (!this.messageValide() || this.envoi()) {
      evenement.preventDefault();
      return;
    }
    await this.relancer(() => this.api.noterRelanceWhatsApp(this.dossier().inscriptionId), 'Relance WhatsApp notée pour');
  }

  private messageValide(): boolean {
    this.erreur.set(null);
    this.erreurMessage.set(this.formulaire.valid ? null : 'Écrivez un message de 2 000 caractères au plus.');
    return this.formulaire.valid;
  }

  private async relancer(appel: () => Promise<unknown>, annonce: string): Promise<void> {
    this.envoi.set(true);
    try {
      await appel();
      this.notifications.afficher(`${annonce} ${this.dossier().prenom} ${this.dossier().nom}.`);
      this.envoyee.emit();
    } catch (e) {
      this.montrer(e);
    } finally {
      this.envoi.set(false);
    }
  }

  private montrer(e: unknown): void {
    const probleme = lireProbleme(e);
    this.erreur.set(probleme.detail ?? probleme.title);
  }
}
