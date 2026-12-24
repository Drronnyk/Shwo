/** Propose au navigateur d'enregistrer un fichier reçu de l'API, qui exige le jeton : un simple lien ne suffirait pas. */
export function enregistrerFichier(contenu: Blob, nom: string): void {
  const url = URL.createObjectURL(contenu);
  const lien = document.createElement('a');
  lien.href = url;
  lien.download = nom;
  lien.click();
  // Le navigateur a besoin d'un instant pour lire l'adresse avant qu'on la libère.
  setTimeout(() => URL.revokeObjectURL(url), 10_000);
}
