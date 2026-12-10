import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Logo } from '../../shared/ui/logo';
import { Montant } from '../../shared/ui/montant';
import { Onglet, Onglets } from '../../shared/ui/onglets';
import { Pastille } from '../../shared/ui/pastille';
import { Icone } from '../../shared/ui/icone';
import {
  CalendarClock, ClipboardList, GraduationCap, Languages, MapPin, Printer, Receipt, Search, Smartphone,
  UserRound, UsersRound, Wallet,
} from 'lucide';
import { TelephonePipe } from '../../shared/format/pipes';

interface EcheanceExemple {
  libelle: string;
  date: string;
  du: number;
  paye: number;
  enRetard: boolean;
}

/**
 * La vitrine des composants réutilisables, avec de vraies données de centre de langues.
 * Elle sert de référence : avant de créer un nouvel élément d'interface, on regarde ici s'il existe déjà.
 */
@Component({
  selector: 'shwo-atelier',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Bouton, Champ, Icone, Logo, Montant, Onglet, Onglets, Pastille, TelephonePipe, DatePipe],
  templateUrl: './atelier.html',
  styleUrl: './atelier.scss',
})
export class Atelier {
  protected readonly ongletActif = signal(0);
  /** Les nuances de la gamme violette, de la plus claire à la plus sombre. */
  protected readonly gamme = [50, 100, 200, 300, 400, 500, 600, 700, 800, 900, 950];
  protected readonly icones = { situation: ClipboardList, echeances: CalendarClock, paiements: Receipt, apprenant: UserRound,
    encaisser: Wallet, imprimer: Printer };

  /** Le vocabulaire d'icônes de Shwo : une icône = un sens, partout dans l'application. */
  protected readonly exemplesIcones = [
    { nom: 'Apprenant', icone: UserRound },
    { nom: 'Apprenants', icone: UsersRound },
    { nom: 'Session de cours', icone: GraduationCap },
    { nom: 'Langue', icone: Languages },
    { nom: 'Site', icone: MapPin },
    { nom: 'Échéance', icone: CalendarClock },
    { nom: 'Paiement', icone: Wallet },
    { nom: 'Mobile money', icone: Smartphone },
    { nom: 'Reçu', icone: Receipt },
    { nom: 'Imprimer', icone: Printer },
    { nom: 'Rechercher', icone: Search },
  ];
  protected readonly chargement = signal(false);

  protected readonly echeances: EcheanceExemple[] = [
    { libelle: "Frais d'inscription", date: '2026-10-01', du: 10_000, paye: 10_000, enRetard: false },
    { libelle: 'Mensualité 1', date: '2026-10-01', du: 25_000, paye: 25_000, enRetard: false },
    { libelle: 'Mensualité 2', date: '2026-11-01', du: 25_000, paye: 5_000, enRetard: true },
    { libelle: 'Mensualité 3', date: '2026-12-01', du: 25_000, paye: 0, enRetard: false },
  ];

  protected simulerChargement(): void {
    this.chargement.set(true);
    setTimeout(() => this.chargement.set(false), 1500);
  }
}
