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

Le guide complet (secrets, base, données de démo, comptes de test) est dans [`docs/tester-en-local.md`](../docs/tester-en-local.md).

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

## Comment le front parle au back

| Couche | Fichier | Rôle |
| --- | --- | --- |
| Adresse de l'API | `core/api/configuration.ts` (`URL_API`) | `/api` par défaut, même origine. Une seule valeur à changer si l'API change de domaine. |
| Un service par contrôleur | `core/api/auth-api.ts`, puis `apprenants-api.ts`… | Les seuls fichiers qui appellent `HttpClient`. Les écrans n'écrivent jamais d'URL. |
| Jeton | `core/authentification.ts` | L'intercepteur ajoute le JWT aux appels vers `URL_API` uniquement, et déconnecte sur 401. |
| Erreurs | `core/api/problemes.ts` (`lireProbleme`) | Toute erreur (ProblemDetails du back, réseau coupé, bug) devient un `Probleme` unique à afficher. |
| Types | `core/modeles.ts` | Les formes JSON de l'API, alignées sur les DTO C#. |

Le back décide (règles métier, droits, périmètre par site) ; le front affiche et guide la saisie.
Les rôles côté front ne servent qu'à masquer ce qui n'a pas de sens pour l'utilisateur : la sécurité
réelle reste dans les politiques de l'API.

En développement, `proxy.conf.json` relaie `/api` vers `http://localhost:5226` : le navigateur ne voit
qu'une origine, donc pas de CORS. En production, le serveur web jouera ce même rôle.
