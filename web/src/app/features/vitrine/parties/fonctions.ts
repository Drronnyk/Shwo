import { ChangeDetectionStrategy, Component } from '@angular/core';
import { Check, X } from 'lucide';
import { Icone } from '../../../shared/ui/icone';
import { FAMILLES } from '../contenu';

/** Les fonctions de Shwo : sept vignettes animées, puis la liste complète. Les vignettes illustrent, le texte dit tout. */
@Component({
  selector: 'shwo-vitrine-fonctions',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icone],
  templateUrl: './fonctions.html',
  styleUrl: './fonctions.scss',
})
export class Fonctions {
  protected readonly icones = { oui: Check, non: X };
  protected readonly familles = FAMILLES;

  protected readonly etapesInscription = ['Apprenant', 'Cours et niveau', 'Premier paiement'];

  protected readonly jours = ['Lun', 'Mar', 'Mer', 'Jeu', 'Ven'];
  /** Jour et créneau comptés à partir de 1, comme les colonnes et les lignes de la grille. */
  protected readonly cours = [
    { jour: 1, creneau: 1, langue: 'Anglais', niveau: 'B1', drapeau: 'gb' },
    { jour: 3, creneau: 1, langue: 'Anglais', niveau: 'B1', drapeau: 'gb' },
    { jour: 5, creneau: 1, langue: 'Anglais', niveau: 'B1', drapeau: 'gb' },
    { jour: 2, creneau: 2, langue: 'Allemand', niveau: 'A1', drapeau: 'de' },
    { jour: 4, creneau: 2, langue: 'Allemand', niveau: 'A1', drapeau: 'de' },
    { jour: 1, creneau: 3, langue: 'Espagnol', niveau: 'A2', drapeau: 'es' },
    { jour: 3, creneau: 3, langue: 'Italien', niveau: 'A1', drapeau: 'it' },
    { jour: 5, creneau: 3, langue: 'Espagnol', niveau: 'A2', drapeau: 'es' },
  ];

  protected readonly classe = [
    { dessin: 'awa', fond: 'soleil', present: true },
    { dessin: 'jin', fond: 'prairie', present: true },
    { dessin: 'grace', fond: 'ciel', present: true },
    { dessin: 'lena', fond: 'corail', present: true },
    { dessin: 'kofi', fond: 'lagon', present: true },
    { dessin: 'mei', fond: 'lilas', present: false },
    { dessin: 'amina', fond: 'peche', present: true },
    { dessin: 'paul', fond: 'soleil', present: true },
  ];

  protected readonly niveaux = ['A1', 'A2', 'B1', 'B2', 'C1', 'C2'];

  protected readonly messages = [
    { canal: 'SMS', texte: 'Bonjour Awa, votre échéance est demain.', langue: 'fr' },
    { canal: 'WhatsApp', texte: 'Hello Jin, your payment is due today.', langue: 'en' },
    { canal: 'E-mail', texte: 'Bonjour Mei, votre reçu est en pièce jointe.', langue: 'fr' },
  ];
}
