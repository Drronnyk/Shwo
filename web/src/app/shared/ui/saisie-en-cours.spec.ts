import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { IdCard, UserCog } from 'lucide';
import { imiterLesDialogues } from './dialogue-essais';
import { ActionsPanneau } from './actions-panneau';
import { OngletFiche, PanneauFiche } from './panneau-fiche';
import { SuiviSaisie } from './saisie-en-cours';

@Component({
  imports: [ActionsPanneau, PanneauFiche, ReactiveFormsModule, SuiviSaisie],
  template: `
    <shwo-panneau-fiche titre="Nouveau site" [onglets]="onglets" [(onglet)]="onglet" (fermer)="fermetures = fermetures + 1">
      @if (onglet() === 'saisie' && saisie()) {
        <ng-template shwoActionsPanneau>
          <button type="submit" form="essai" class="enregistrer">Enregistrer</button>
        </ng-template>
        <form id="essai" [formGroup]="formulaire" [shwoSaisie]="formulaire" (ngSubmit)="envois = envois + 1">
          <input formControlName="nom" />
        </form>
      }
    </shwo-panneau-fiche>
  `,
})
class Hote {
  readonly onglets: OngletFiche[] = [
    { cle: 'saisie', libelle: 'Saisie', icone: IdCard },
    { cle: 'autre', libelle: 'Autre', icone: UserCog },
  ];
  readonly onglet = signal('saisie');
  readonly saisie = signal(true);
  readonly formulaire = new FormGroup({ nom: new FormControl('') });
  fermetures = 0;
  envois = 0;
}

describe('Panneau avec un formulaire en cours de saisie', () => {
  beforeAll(imiterLesDialogues);

  async function monter() {
    const fixture = TestBed.createComponent(Hote);
    const attendre = async () => {
      fixture.detectChanges();
      await fixture.whenStable();
      fixture.detectChanges();
    };
    await attendre();
    const element: HTMLElement = fixture.nativeElement;
    const panneau = element.querySelector<HTMLDialogElement>('dialog.panneau')!;
    const alerte = element.querySelector<HTMLDialogElement>('dialog.alerte-saisie')!;
    const saisir = async () => {
      const champ = element.querySelector('input')!;
      champ.value = 'Bonabéri';
      champ.dispatchEvent(new Event('input'));
      await attendre();
    };
    const cliquer = async (selecteur: string) => {
      element.querySelector<HTMLElement>(selecteur)!.click();
      await attendre();
    };
    return { hote: fixture.componentInstance, element, panneau, alerte, saisir, cliquer, attendre };
  }

  it('se ferme sans rien demander tant que rien n’est saisi', async () => {
    const { hote, panneau, alerte } = await monter();
    panneau.click();
    expect(alerte.open).toBe(false);
    expect(hote.fermetures).toBe(1);
  });

  it('alerte au clic à côté, par la croix et par Échap, sans fermer', async () => {
    const { hote, panneau, alerte, saisir, cliquer, attendre } = await monter();
    await saisir();
    const quitter: (() => void)[] = [
      () => panneau.click(),
      () => panneau.querySelector<HTMLButtonElement>('.panneau__fermer')!.click(),
      () => panneau.dispatchEvent(new Event('cancel', { cancelable: true })),
      // Le navigateur a fermé de lui-même (deux Échap de suite) : le panneau se rouvre.
      () => panneau.close(),
    ];
    for (const geste of quitter) {
      geste();
      await attendre();
      expect(alerte.open).toBe(true);
      expect(alerte.textContent).toContain('Modifications non enregistrées');
      expect(panneau.open).toBe(true);
      expect(hote.fermetures).toBe(0);
      await cliquer('.alerte-saisie__continuer');
      expect(alerte.open).toBe(false);
    }
    expect(hote.formulaire.value.nom).toBe('Bonabéri');
  });

  it('ferme le panneau quand on abandonne', async () => {
    const { hote, panneau, saisir, cliquer, attendre } = await monter();
    await saisir();
    panneau.click();
    await attendre();
    await cliquer('.alerte-saisie__abandonner');
    expect(hote.fermetures).toBe(1);
  });

  it('revient à la saisie si l’on fait Échap dans l’alerte', async () => {
    const { hote, panneau, alerte, saisir, attendre } = await monter();
    await saisir();
    panneau.click();
    await attendre();
    alerte.close();
    await attendre();
    expect(hote.fermetures).toBe(0);
    expect(panneau.open).toBe(true);

    panneau.click();
    await attendre();
    expect(alerte.open).toBe(true);
  });

  it('demande aussi avant de changer d’onglet, puis oublie le formulaire abandonné', async () => {
    const { hote, panneau, alerte, saisir, cliquer, attendre } = await monter();
    await saisir();
    const autre = panneau.querySelectorAll<HTMLButtonElement>('.panneau__onglet')[1];
    autre.click();
    await attendre();
    expect(hote.onglet()).toBe('saisie');
    await cliquer('.alerte-saisie__abandonner');
    expect(hote.onglet()).toBe('autre');

    panneau.click();
    await attendre();
    expect(alerte.open).toBe(false);
    expect(hote.fermetures).toBe(1);
  });

  it('place les boutons du formulaire dans l’en-tête, reliés à lui, et les retire avec lui', async () => {
    const { hote, element, cliquer, attendre } = await monter();
    expect(element.querySelector('.panneau__actions .enregistrer')).not.toBeNull();
    await cliquer('.enregistrer');
    expect(hote.envois).toBe(1);

    hote.saisie.set(false);
    await attendre();
    expect(element.querySelector('.enregistrer')).toBeNull();
  });
});
