import { TestBed } from '@angular/core/testing';
import { BoiteConfirmation } from './confirmation';

/**
 * Pour les tests seulement : la boîte de confirmation vit dans le composant racine, absent quand on teste une page seule.
 * À appeler après TestBed.configureTestingModule ; imiterLesDialogues doit l'être aussi.
 */
export function monterConfirmation() {
  // Créer un second composant détache le premier du document : on remet la page, sinon ses formulaires et ses cases ne répondent plus.
  const page = Array.from(document.body.children);
  const fixture = TestBed.createComponent(BoiteConfirmation);
  document.body.append(...page.filter((e) => !e.isConnected));
  fixture.detectChanges();
  const element = () => (fixture.nativeElement as HTMLElement).querySelector('dialog')!;
  const attendre = async () => {
    await new Promise((r) => setTimeout(r));
    fixture.detectChanges();
    await new Promise((r) => setTimeout(r));
  };
  const cliquer = async (selecteur: string) => {
    element().querySelector<HTMLButtonElement>(selecteur)!.click();
    await attendre();
  };
  return {
    element,
    attendre,
    ouvert: () => element().hasAttribute('open'),
    texte: () => element().textContent!.replace(/\s+/g, ' '),
    valider: () => cliquer('.confirmation__valider'),
    annuler: () => cliquer('.confirmation__annuler'),
    saisir: async (valeur: string) => {
      const champ = element().querySelector('input')!;
      champ.value = valeur;
      champ.dispatchEvent(new Event('input'));
      await attendre();
    },
  };
}
