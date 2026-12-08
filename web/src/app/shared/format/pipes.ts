import { Pipe, PipeTransform } from '@angular/core';
import { formaterFcfa, formaterTelephone } from './fcfa';

/** {{ 25000 | fcfa }} → « 25 000 FCFA » */
@Pipe({ name: 'fcfa' })
export class FcfaPipe implements PipeTransform {
  transform(valeur: number | null | undefined): string {
    return valeur == null ? '' : `${formaterFcfa(valeur)} FCFA`;
  }
}

/** {{ '+237677123456' | telephone }} → « 6 77 12 34 56 » */
@Pipe({ name: 'telephone' })
export class TelephonePipe implements PipeTransform {
  transform(numero: string | null | undefined): string {
    return numero ? formaterTelephone(numero) : '';
  }
}
