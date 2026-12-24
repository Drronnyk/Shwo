import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { JourSemaine } from '../../core/modeles';
import { NIVEAUX_ETUDES } from '../../shared/format/etat-civil';
import { TYPES_CONTRAT, libelleContrat } from '../../shared/format/libelles';
import { Champ } from '../../shared/ui/champ';
import { SelecteurIndicatif } from '../../shared/ui/selecteur-indicatif';
import { JOURS } from '../sites/horaires';
import { ChampDossier, GroupeDossier, erreurDossier } from './dossier-membre';

/** Les chapitres Contrat, Parcours, Enseignement, Paie et Urgence du formulaire d'un membre. */
@Component({
  selector: 'shwo-champs-dossier',
  // Les valeurs viennent du groupe, pas de signaux : le composant se redessine avec le formulaire qui l'entoure.
  changeDetection: ChangeDetectionStrategy.Eager,
  imports: [Champ, ReactiveFormsModule, SelecteurIndicatif],
  templateUrl: './champs-dossier.html',
})
export class ChampsDossier {
  readonly groupe = input.required<GroupeDossier>();
  readonly enseignant = input(false);
  /** Vrai après un essai d'enregistrement : toutes les erreurs se montrent. */
  readonly tentee = input(false);

  protected readonly types = TYPES_CONTRAT;
  protected readonly libelleContrat = libelleContrat;
  protected readonly jours = JOURS;
  protected readonly niveauxEtudes = NIVEAUX_ETUDES;

  protected erreur(champ: ChampDossier): string | null {
    return erreurDossier(this.groupe(), champ, this.tentee());
  }

  protected basculerJour(jour: JourSemaine): void {
    const controle = this.groupe().controls.jours;
    const actuels = controle.value;
    controle.setValue(actuels.includes(jour) ? actuels.filter((j) => j !== jour) : [...actuels, jour]);
    controle.markAsDirty();
  }
}
