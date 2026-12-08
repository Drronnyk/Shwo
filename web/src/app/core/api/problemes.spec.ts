import { HttpErrorResponse } from '@angular/common/http';
import { lireProbleme } from './problemes';

describe('lireProbleme', () => {
  it('reprend le ProblemDetails renvoyé par l’API', () => {
    const erreur = new HttpErrorResponse({
      status: 400,
      error: { title: 'Requête invalide', status: 400, detail: 'Le téléphone est invalide.', errors: { telephone: ['Format attendu : +237…'] } },
    });
    expect(lireProbleme(erreur)).toEqual({
      title: 'Requête invalide',
      status: 400,
      detail: 'Le téléphone est invalide.',
      errors: { telephone: ['Format attendu : +237…'] },
    });
  });

  it('explique une coupure réseau (statut 0) en mots simples', () => {
    const probleme = lireProbleme(new HttpErrorResponse({ status: 0 }));
    expect(probleme.status).toBe(0);
    expect(probleme.title).toContain('connexion');
  });

  it('donne un titre lisible quand le serveur ne renvoie pas de ProblemDetails', () => {
    const probleme = lireProbleme(new HttpErrorResponse({ status: 502, error: '<html>Bad gateway</html>' }));
    expect(probleme).toEqual({ title: 'Le serveur n’a pas pu répondre. Réessayez dans un instant.', status: 502 });
  });

  it('accepte aussi une erreur qui ne vient pas du réseau', () => {
    expect(lireProbleme(new Error('boum')).status).toBe(-1);
  });
});
