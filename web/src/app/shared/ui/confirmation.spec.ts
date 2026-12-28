import { HttpErrorResponse } from '@angular/common/http';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { Confirmation, DemandeConfirmation } from './confirmation';
import { monterConfirmation } from './confirmation-essais';
import { imiterLesDialogues } from './dialogue-essais';

@Component({ template: '' })
class PageFactice {}

const refus = new HttpErrorResponse({ status: 409, error: { title: 'conflit', status: 409, detail: 'Ce compte est déjà actif.' } });

describe('Confirmation avant une action délicate', () => {
  beforeAll(imiterLesDialogues);

  async function demander(demande: Partial<DemandeConfirmation> = {}) {
    TestBed.configureTestingModule({ providers: [provideRouter([{ path: 'ailleurs', component: PageFactice }])] });
    const popup = monterConfirmation();
    const faire = vi.fn(demande.faire ?? (() => Promise.resolve()));
    const reponse = TestBed.inject(Confirmation).demander({ operation: 'réactiver Paul Fouda', bouton: 'Réactiver', ...demande, faire });
    await popup.attendre();
    return { popup, faire, reponse };
  }

  it('pose la même question partout, avec l’action et ses suites, sans rien faire', async () => {
    const { popup, faire } = await demander({ consequence: 'Cette personne pourra de nouveau se connecter.' });

    expect(popup.ouvert()).toBe(true);
    expect(popup.texte()).toContain('Êtes-vous sûr de vouloir réactiver Paul Fouda ?');
    expect(popup.texte()).toContain('Cette personne pourra de nouveau se connecter.');
    expect(faire).not.toHaveBeenCalled();
  });

  it('ne fait rien si l’on annule, par le bouton ou par Échap', async () => {
    const { popup, faire, reponse } = await demander();
    await popup.annuler();
    expect(await reponse).toBe(false);
    expect(popup.ouvert()).toBe(false);

    const seconde = TestBed.inject(Confirmation).demander({ operation: 'réactiver Paul Fouda', bouton: 'Réactiver', faire });
    await popup.attendre();
    popup.element().close(); // Échap : le navigateur ferme la boîte.
    expect(await seconde).toBe(false);
    expect(faire).not.toHaveBeenCalled();
  });

  it('fait l’action une seule fois, puis se ferme', async () => {
    let finir = (): void => undefined;
    const { popup, faire, reponse } = await demander({ faire: () => new Promise<void>((r) => (finir = r)) });

    await popup.valider();
    await popup.valider();
    popup.element().close(); // Pendant l'envoi, Échap ne ferme pas : on attend la réponse.
    await popup.attendre();
    expect(popup.ouvert()).toBe(true);
    finir();

    expect(await reponse).toBe(true);
    await popup.attendre();
    expect(popup.ouvert()).toBe(false);
    expect(faire).toHaveBeenCalledOnce();
  });

  it('montre le refus du serveur dans la boîte, qui reste ouverte pour réessayer', async () => {
    let refuse = true;
    const { popup, reponse } = await demander({ faire: () => (refuse ? Promise.reject(refus) : Promise.resolve()) });

    await popup.valider();
    expect(popup.ouvert()).toBe(true);
    expect(popup.element().querySelector('[role="alert"]')!.textContent).toContain('Ce compte est déjà actif.');

    refuse = false;
    await popup.valider();
    expect(await reponse).toBe(true);
  });

  it('demande un motif quand il en faut un, et le transmet', async () => {
    const { popup, faire } = await demander({
      saisie: { libelle: 'Motif', type: 'text', obligatoire: 'Indiquez le motif.' },
    });

    await popup.valider();
    expect(popup.texte()).toContain('Indiquez le motif.');
    expect(faire).not.toHaveBeenCalled();

    await popup.saisir('  Manuel rendu ');
    await popup.valider();
    expect(faire).toHaveBeenCalledWith('Manuel rendu');
  });

  it('se ferme sans rien faire quand on change de page', async () => {
    const { popup, faire, reponse } = await demander();
    await TestBed.inject(Router).navigateByUrl('/ailleurs');
    await popup.attendre();

    expect(await reponse).toBe(false);
    expect(popup.ouvert()).toBe(false);
    expect(faire).not.toHaveBeenCalled();
  });
});
