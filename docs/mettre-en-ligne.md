# Mettre Shwo en ligne (version de test)

Ce guide explique comment la version de **test** arrive sur Internet, à quoi sert chaque morceau, et quoi faire
quand quelque chose casse. **Données fictives seulement** : ni vrai apprenant, ni vrai paiement, car les offres
gratuites n'ont pas de vraie sauvegarde.

## 1. L'idée générale

En local, trois programmes tournent sur ton PC. En ligne, ce sont les mêmes, sur des machines louées :

| Morceau | En local | En ligne | Son rôle |
| --- | --- | --- | --- |
| Le front (Angular) | `npm start` | Render, « site statique » `shwo-test` | envoyer au navigateur les fichiers HTML, CSS et JavaScript |
| L'API (.NET) | `dotnet run` | Render, « service web » `shwo-test-api`, dans Docker | appliquer les règles métier, vérifier qui a le droit |
| La base (PostgreSQL) | Docker ou PostgreSQL installé | Neon | garder les données |

```
Navigateur ──► https://shwo-test.onrender.com
                 ├─ /apprenants, /impayes…  → les fichiers d'Angular
                 └─ /api/…                  → relayé vers https://shwo-test-api.onrender.com/api/…
                                                └─► la base PostgreSQL chez Neon
```

**Pourquoi séparer ?** Chaque morceau se remplace sans toucher aux autres : changer de base ou d'hébergeur
revient à changer une adresse.

**Pourquoi l'API est relayée par le front ?** Un navigateur interdit par défaut à une page de lire les réponses d'une
autre adresse que la sienne ; l'autorisation à donner s'appelle le **CORS**. Ici, le navigateur ne voit que `shwo-test` : la question ne se pose
pas. C'est le rôle que `web/proxy.conf.json` joue déjà en local.

## 2. Les mots à connaître

- **Image Docker** : un paquet qui contient l'API et tout ce qu'il lui faut pour tourner. Le même paquet marche partout.
- **Conteneur** : une image en train de tourner. Il est jetable : ce qu'on écrit dedans disparaît au redémarrage.
  Voilà pourquoi toutes les données, photos comprises, sont dans la base.
- **Variable d'environnement** : un réglage donné au programme par la machine, hors du code. .NET lit `Front__Url`
  comme `Front:Url` : les deux traits de soulignement remplacent les deux-points.
- **Migration** : un changement de structure de la base (nouvelle table, nouvelle colonne).
- **Déploiement** : construire une nouvelle version et la mettre à la place de l'ancienne.

## 3. Les fichiers du dépôt

| Fichier | À quoi il sert |
| --- | --- |
| `Dockerfile` | La recette de l'image de l'API. Étape 1 : compiler avec le SDK complet. Étape 2 : ne garder que le résultat, pour une image plus légère et moins exposée. L'API y tourne sans droits d'administrateur. |
| `.dockerignore` | Ce qui n'entre pas dans l'image : tout, sauf le code de l'API. |
| `render.yaml` | Le « Blueprint » : la liste des services que Render doit créer. L'hébergement est ainsi écrit et relu comme du code. |
| `.github/workflows/ci.yml` | Les tests GitHub. La tâche `image` vérifie que l'image se construit, avant que Render n'essaie. |
| `ChaineConnexion.cs` | Traduit l'adresse donnée par Neon (`postgresql://…`) dans le format attendu par .NET. |
| `/api/sante` (dans `Program.cs`) | Une route qui répond « Healthy ». Render l'appelle pour savoir si l'API est prête. |

Les polices et bibliothèques des reçus PDF sont livrées avec QuestPDF : rien à installer dans l'image.

## 4. Les variables d'environnement

Toutes sont sur le service `shwo-test-api`, onglet **Environment** de Render.

| Variable | Qui la remplit | À quoi elle sert |
| --- | --- | --- |
| `ConnectionStrings__Shwo` | **toi** (secret) | L'adresse de la base Neon, avec son mot de passe. |
| `PremierDirecteur__Email` | **toi** | L'e-mail du premier compte directeur, aussi administrateur de la plateforme. |
| `PremierDirecteur__MotDePasse` | Render, au hasard (secret) | Son mot de passe. Lu une seule fois, quand la base n'a encore aucun compte. |
| `PremierDirecteur__Centre` | `render.yaml` | Le nom du premier centre. |
| `Jwt__Cle` | Render, au hasard (secret) | Signe les jetons de connexion. Qui la connaît peut se faire passer pour n'importe qui. La changer déconnecte tout le monde. |
| `Base__MigrerAuDemarrage` | `render.yaml` | `true` : l'API met la base à jour toute seule en démarrant. |
| `Front__Url` | `render.yaml` | L'adresse du front, pour les liens des e-mails. |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | `render.yaml` | Render reçoit le HTTPS et parle en HTTP à l'API : elle retrouve ainsi l'adresse d'origine. |
| `Google__ClientId` | toi, facultatif | Affiche le bouton « Se connecter avec Google ». |
| `Google__CleCartes` | toi, facultatif | Affiche Google Maps au lieu d'OpenStreetMap. Voir `docs/google-maps.md`. |
| `Email__CleApiBrevo` | toi, facultatif (secret) | Envoie vraiment les e-mails. |
| `Email__ExpediteurEmail` | toi, obligatoire avec la clé Brevo | L'adresse d'expédition vérifiée dans Brevo. |

**Règle des secrets** : ils se saisissent chez l'hébergeur, jamais dans le dépôt (il est public), ni dans une
pull request, ni dans une conversation. Un secret montré par erreur se remplace, même si on l'a vite effacé.

## 5. La première mise en ligne

### Étape 1 : créer la base chez Neon

*Pourquoi d'abord ?* L'API refuse de démarrer sans base.

1. Créer un compte sur [neon.com](https://neon.com), puis un projet `shwo-test`.
2. Région : **AWS Europe (Frankfurt)**. L'API sera aussi à Francfort, et chaque requête SQL fait l'aller-retour.
   La région ne se change plus ensuite.
3. Bouton **Connect**, désactiver **Connection pooling**, puis copier l'adresse qui commence par `postgresql://`.
   Seulement l'adresse : sans `psql` devant ni guillemets autour.
   *Pourquoi désactiver ?* .NET réutilise déjà ses connexions, et les migrations demandent une connexion directe.

### Étape 2 : créer les services chez Render

*Pourquoi un Blueprint ?* Render lit `render.yaml` et règle tout, sans oubli possible.

1. Créer un compte sur [render.com](https://render.com) avec GitHub, et autoriser seulement le dépôt `shwo`.
2. **New > Blueprint**, choisir `shwo`, branche `main`.
3. Render demande deux valeurs : coller l'adresse Neon dans `ConnectionStrings__Shwo`, et ton e-mail dans
   `PremierDirecteur__Email`.
4. Lancer (**Deploy Blueprint**) et attendre que les deux services soient en ligne (« Live »).

### Étape 3 : vérifier les adresses

*Pourquoi ?* Si un nom est déjà pris, l'adresse réelle peut être différente de celle écrite dans `render.yaml`.

1. Lire l'adresse affichée en haut de chaque service. Attendu : `https://shwo-test.onrender.com` et
   `https://shwo-test-api.onrender.com`.
2. Si l'une diffère, corriger `render.yaml` par une pull request : `Front__Url` pour le front, `destination` pour l'API.
3. Ouvrir `https://shwo-test-api.onrender.com/api/sante` : la page doit afficher « Healthy ».

### Étape 4 : se connecter

1. Dans `shwo-test-api`, onglet **Environment**, afficher `PremierDirecteur__MotDePasse` et le ranger dans un
   gestionnaire de mots de passe.
2. Ouvrir `https://shwo-test.onrender.com` et se connecter avec ton e-mail et ce mot de passe.

### Étape 5 : ajouter les données de démonstration

Depuis ton PC, à la racine du dépôt :

```powershell
powershell -ExecutionPolicy Bypass -File scripts\donnees-demo.ps1 -Api "https://shwo-test-api.onrender.com/api" -Email "ton-adresse"
```

Le mot de passe est demandé à l'écran. En ligne, le script tire au sort ceux de la secrétaire et de l'enseignant et
les affiche **une seule fois**, à la fin. *Pourquoi ?* Ceux de la version locale sont dans le dépôt public : n'importe
qui pourrait entrer avec.

### Étape 6, facultative : Google et les e-mails

- **Google** : dans Google Cloud, ouvrir le client « Application Web » et ajouter `https://shwo-test.onrender.com` aux
  **Origines JavaScript autorisées**. Pas d'« URI de redirection » : Shwo ouvre Google dans une petite fenêtre et
  reçoit la réponse dans la page. Puis ajouter `Google__ClientId` dans l'onglet Environment.
- **E-mails** : ajouter `Email__CleApiBrevo` et `Email__ExpediteurEmail` **ensemble** (avec la clé seule, l'API refuse
  de démarrer). Sans elles, chaque e-mail s'écrit dans les journaux de l'API : on y trouve les liens d'invitation.

## 6. Ce qui se passe à chaque mise en ligne

1. Tu fusionnes une pull request dans `main`.
2. GitHub relance tous les tests. S'ils échouent, Render ne fait rien : l'ancienne version reste en ligne.
3. S'ils passent, Render reconstruit ce qui a changé : l'API si `src/` a bougé, le front si `web/` a bougé.
4. La nouvelle API démarre et applique les migrations manquantes.
5. Render interroge `/api/sante`. Dès que la réponse est bonne, il envoie les visiteurs vers la nouvelle version.
   Si elle ne démarre pas, l'ancienne continue de répondre.

Pendant quelques instants, l'ancienne API peut donc tourner sur la base déjà mise à jour. Ajouter une colonne ne la
gêne pas ; en supprimer ou en renommer une peut la casser. En production, la migration deviendra une étape séparée,
après une sauvegarde.

## 7. Lire les journaux

Dans Render, ouvrir le service :
- **Events** ou **Deploys** : l'histoire des mises en ligne. Cliquer sur l'une d'elles montre sa construction.
- **Logs** : ce que l'API écrit en tournant. Une ligne par requête : méthode, chemin, code, durée, personne.

Lire d'abord les lignes `ERR` et `FTL` : `INF` est normal, `WRN` est un avertissement. Au démarrage, trois messages sont
sans conséquence ici : `Cannot load library libgssapi_krb5` (une connexion à la base que Shwo n'utilise pas) et les
deux lignes sur `DataProtection` ou `XML encryptor`.

Les journaux contiennent des e-mails et, sans Brevo, des liens pour choisir un mot de passe : ne pas les publier.

## 8. Revenir en arrière

- **Le code, tout de suite** : service, page **Deploys**, bouton **Rollback** sur une version qui marchait. Render
  désactive alors les mises en ligne automatiques : penser à les réactiver dans **Settings** après la correction.
  En gratuit, une ancienne version de l'API n'est gardée que 7 jours.
- **Le code, proprement** : sur GitHub, bouton **Revert** de la pull request, puis fusionner. L'historique dit ce qui
  s'est passé.
- **La base** : un retour du code **n'annule pas** les migrations ni les données. Neon peut ramener la base à un
  moment des 6 dernières heures. Au-delà, sur cette version de test, on repart d'une base vide.

## 9. Les pannes courantes

| Ce qu'on voit | Cause probable | Que faire |
| --- | --- | --- |
| Première ouverture très lente, ou erreur de connexion | L'API gratuite dort après 15 minutes sans visite et met environ une minute à se réveiller | Ouvrir `/api/sante` de l'API, attendre « Healthy », puis recharger Shwo |
| Le front s'affiche mais rien ne se charge | L'adresse de l'API diffère de celle de `render.yaml` | Voir l'étape 3 |
| « ConnectionStrings:Shwo est absente » ou « incomplète » | Adresse Neon oubliée ou mal copiée | La recoller, sans guillemets ni `psql` |
| « Format of the initialization string » | Du texte en trop devant l'adresse | Garder seulement ce qui commence par `postgresql://` |
| « password authentication failed » | Mot de passe Neon changé ou mal copié | Recopier l'adresse depuis Neon |
| « Email:CleApiBrevo est renseignée mais pas… » | Une seule des deux variables Brevo | Ajouter `Email__ExpediteurEmail` |
| « E-mail ou mot de passe incorrect » pour le directeur | Le compte a été créé avec les valeurs du premier démarrage : les changer ensuite n'a aucun effet | Utiliser le mot de passe d'origine, ou « Mot de passe oublié ». Après 5 essais, attendre 15 minutes |
| Google affiche `origin_mismatch` | L'adresse du front manque dans Google Cloud | L'ajouter sans `/` final, puis patienter un peu |
| La fusion n'apparaît pas en ligne | Tests en échec sur `main`, ou mises en ligne désactivées après un Rollback | Voir l'onglet Actions de GitHub, puis **Settings** dans Render |
| Tout est arrêté jusqu'au mois suivant | Quota gratuit dépassé | Voir ci-dessous |

## 10. Les limites du gratuit

Vérifiées le 24 décembre 2026 :

| | Limite |
| --- | --- |
| [Render](https://render.com/docs/free) | L'API dort après 15 minutes sans écran Shwo affiché (un onglet caché ne la tient pas éveillée) ; 750 heures par mois ; bande passante et minutes de construction limitées ; ports e-mail (SMTP) fermés, sans effet ici car Brevo passe par le web |
| [Neon](https://neon.com/docs/introduction/plans) | 1 Go ; 100 heures-unités de calcul et 5 Go de trafic par mois ; veille après 5 minutes ; retour en arrière de 6 heures |

## 11. Et la production, plus tard ?

Avant la première vraie donnée, il faudra : un hébergement payant (l'API ne dort plus, la base est sauvegardée), un nom de
domaine, une base et des secrets **différents** de ceux du test, une publication déclenchée à la main, et la
migration comme étape séparée après une sauvegarde.
