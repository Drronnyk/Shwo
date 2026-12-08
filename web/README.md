# Shwo Web

Le front Angular de Shwo. Il parle à l'API .NET du dossier `src/Shwo.Api`.

## Lancer en développement

1. Démarrer l'API (dans un premier terminal, à la racine du dépôt) :
   `dotnet run --project src/Shwo.Api --launch-profile http`
2. Démarrer le front (dans un second terminal) :
   ```
   cd web
   npm install
   npm start
   ```
3. Ouvrir http://localhost:4200 et se connecter avec le compte du premier directeur.

Le fichier `proxy.conf.json` redirige les appels `/api` vers l'API sur le port 5226 : le navigateur ne voit
qu'une seule adresse, donc pas de réglage CORS à faire.

## Tests

`npm test` lance les tests unitaires (Vitest).

## Où trouver quoi

- `src/styles.scss` : les jetons de design (couleurs, tailles, espacements). Voir la charte des interfaces.
- `src/app/shared/ui` : les composants réutilisables (bouton, champ, onglets, montant, pastille, motif ndop).
- `src/app/shared/format` : la mise en forme des montants en FCFA et des numéros de téléphone.
- `src/app/core` : la session, le jeton et la protection des pages.
- `src/app/features` : un dossier par écran.
