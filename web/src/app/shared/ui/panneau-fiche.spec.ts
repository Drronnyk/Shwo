import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { IdCard, KeyRound, UserCog } from 'lucide';
import { OngletFiche, PanneauFiche } from './panneau-fiche';

@Component({
  imports: [PanneauFiche],
  template: `
    <shwo-panneau-fiche titre="Esther Ngo" sousTitre="Enseignant, site Akwa" initiales="EN"
                        [onglets]="onglets" [(onglet)]="onglet" (fermer)="fermetures = fermetures + 1">
      <p class="contenu">Onglet {{ onglet() }}</p>
    </shwo-panneau-fiche>
  `,
})
class Hote {
  readonly onglets: OngletFiche[] = [
    { cle: 'informations', libelle: 'Informations', icone: IdCard },
    { cle: 'poste', libelle: 'Poste', icone: UserCog },
    { cle: 'compte', libelle: 'Compte de connexion', icone: KeyRound, bientot: true },
  ];
  readonly onglet = signal('informations');
  fermetures = 0;
}

describe('Panneau d’une fiche', () => {
  beforeAll(() => {
    // jsdom ne sait pas ouvrir une boîte de dialogue modale : on imite le navigateur.
    HTMLDialogElement.prototype.showModal = function (this: HTMLDialogElement) {
      this.setAttribute('open', '');
    };
    HTMLDialogElement.prototype.close = function (this: HTMLDialogElement) {
      this.removeAttribute('open');
      this.dispatchEvent(new Event('close'));
    };
  });

  async function monter() {
    const fixture = TestBed.createComponent(Hote);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    const element: HTMLElement = fixture.nativeElement;
    const boite = element.querySelector('dialog')!;
    return { fixture, element, boite };
  }

  it('s’ouvre par-dessus la page avec l’en-tête et les onglets', async () => {
    const { boite } = await monter();
    expect(boite.hasAttribute('open')).toBe(true);
    expect(boite.querySelector('h2')!.textContent!.trim()).toBe('Esther Ngo');
    expect(boite.querySelector('.panneau__initiales')!.textContent).toBe('EN');
    const onglets = Array.from(boite.querySelectorAll<HTMLButtonElement>('.panneau__onglet'));
    expect(onglets.map((o) => o.querySelector('.panneau__libelle')!.textContent)).toEqual([
      'Informations', 'Poste', 'Compte de connexion',
    ]);
    expect(onglets[0].getAttribute('aria-current')).toBe('page');
    expect(onglets[2].disabled).toBe(true);
  });

  it('change d’onglet', async () => {
    const { fixture, boite } = await monter();
    boite.querySelectorAll<HTMLButtonElement>('.panneau__onglet')[1].click();
    fixture.detectChanges();
    expect(fixture.componentInstance.onglet()).toBe('poste');
    expect(boite.querySelector('.contenu')!.textContent).toBe('Onglet poste');
  });

  it('se ferme par la croix ou par un clic à côté, mais pas par un clic dans le panneau', async () => {
    const { fixture, boite } = await monter();
    boite.querySelector<HTMLElement>('.contenu')!.click();
    expect(fixture.componentInstance.fermetures).toBe(0);

    boite.click();
    expect(fixture.componentInstance.fermetures).toBe(1);

    boite.querySelector<HTMLButtonElement>('.panneau__fermer')!.click();
    expect(fixture.componentInstance.fermetures).toBe(2);
  });

  it('montre le drapeau, le badge et les actions d’une fiche de langue à la place des initiales', async () => {
    const fixture = TestBed.createComponent(HoteLangue);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    const boite: HTMLElement = fixture.nativeElement.querySelector('dialog');

    expect(boite.querySelector('.panneau__drapeau')!.getAttribute('src')).toBe('drapeaux/de.svg');
    expect(boite.querySelector('.panneau__initiales')).toBeNull();
    expect(boite.querySelector('.panneau__badge')!.textContent).toBe('DE');
    expect(boite.querySelector('.panneau__actions')!.textContent).toContain('Modifier');
    // Sans formulaire affiché, pas de pied vide sous la fiche.
    expect(boite.querySelector('.panneau__pied')).toBeNull();
    expect(boite.querySelector('.panneau__compteur')!.textContent).toBe('4');
  });
});

@Component({
  imports: [PanneauFiche],
  template: `
    <shwo-panneau-fiche titre="Allemand" badge="DE" drapeau="de" couleur="#b45309"
                        [onglets]="onglets" [(onglet)]="onglet">
      <button panneauAction type="button">Modifier</button>
      <p>Niveaux</p>
    </shwo-panneau-fiche>
  `,
})
class HoteLangue {
  readonly onglets: OngletFiche[] = [{ cle: 'niveaux', libelle: 'Niveaux', icone: IdCard, compteur: 4 }];
  readonly onglet = signal('niveaux');
}
