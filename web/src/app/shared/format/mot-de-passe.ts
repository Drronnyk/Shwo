/** Une règle du mot de passe, telle que la page la coche au fil de la saisie. */
export interface RegleMotDePasse {
  libelle: string;
  respectee: boolean;
}

/**
 * Les règles de l'API (ASP.NET Core Identity, voir AddIdentite) : au moins 10 caractères, une majuscule,
 * une minuscule, un chiffre et un caractère spécial. L'API reste juge : ce contrôle ne sert qu'à guider la saisie.
 */
export function reglesMotDePasse(motDePasse: string): RegleMotDePasse[] {
  return [
    { libelle: 'Au moins 10 caractères', respectee: motDePasse.length >= 10 },
    { libelle: 'Une lettre majuscule', respectee: /[A-Z]/.test(motDePasse) },
    { libelle: 'Une lettre minuscule', respectee: /[a-z]/.test(motDePasse) },
    { libelle: 'Un chiffre', respectee: /[0-9]/.test(motDePasse) },
    { libelle: 'Un caractère spécial (! ? @ # …)', respectee: /[^A-Za-z0-9]/.test(motDePasse) },
  ];
}

export function motDePasseConforme(motDePasse: string): boolean {
  return reglesMotDePasse(motDePasse).every((r) => r.respectee);
}
