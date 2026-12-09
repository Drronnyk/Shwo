import { formaterFcfa, formaterTelephone } from './fcfa';

describe('formaterFcfa', () => {
  it('groupe les milliers avec une espace fine insécable', () => {
    expect(formaterFcfa(1250000)).toBe('1 250 000');
  });

  it('laisse les petits montants intacts', () => {
    expect(formaterFcfa(0)).toBe('0');
    expect(formaterFcfa(500)).toBe('500');
  });

  it('arrondit, car le FCFA n’a pas de centimes', () => {
    expect(formaterFcfa(2500.6)).toBe('2 501');
  });

  it('écrit un montant négatif avec un vrai signe moins', () => {
    expect(formaterFcfa(-5000)).toBe('−5 000');
  });
});

describe('formaterTelephone', () => {
  it('découpe un mobile camerounais comme on le dicte', () => {
    expect(formaterTelephone('+237677123456')).toBe('6 77 12 34 56');
  });

  it('découpe aussi un fixe', () => {
    expect(formaterTelephone('+237222334455')).toBe('2 22 33 44 55');
  });

  it('écrit un numéro étranger avec son indicatif, puis par paires', () => {
    expect(formaterTelephone('+33612345678')).toBe('+33 6 12 34 56 78');
    expect(formaterTelephone('+2348031234567')).toBe('+234 80 31 23 45 67');
  });

  it('rend un numéro inattendu tel quel', () => {
    expect(formaterTelephone('677123')).toBe('677123');
  });
});
