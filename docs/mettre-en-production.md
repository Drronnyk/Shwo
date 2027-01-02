# Mettre Shwo en production, gratuitement pour commencer

La version de test (`docs/mettre-en-ligne.md`) reste en place, avec ses données fictives. La production est une
**deuxième copie**, séparée, pour les vraies données. Elle démarre chez Render et Neon en gratuit, puis déménagera
chez ton hébergeur.

## 1. Ce qui change par rapport au test

| | Test | Production | Pourquoi |
| --- | --- | --- | --- |
| Configuration | `render.yaml` | `render.production.yaml` | Deux listes de services, aucune confusion possible |
| Adresse | `shwo-test.onrender.com` | `shwo-app.onrender.com` | Le nom de domaine viendra plus tard |
| Base | projet Neon `shwo-test` | projet Neon `shwo-production` | Une erreur dans le test ne touche jamais un vrai dossier |
| Secrets | les siens | d'autres | Un secret du test qui fuit n'ouvre pas la production |
| Publication | à chaque fusion | à la main | Tu choisis l'heure, après une sauvegarde |
| E-mails | facultatifs | obligatoires | Sans eux, les liens d'invitation restent dans les journaux |

## 2. Ce que le gratuit ne garantit pas

Vérifié le 2 janvier 2027 ([Render](https://render.com/docs/free), [Neon](https://neon.com/docs/introduction/plans)) :

- **Render déconseille son offre gratuite pour la production** et peut redémarrer l'API à tout moment.
- **L'API dort** après 15 minutes sans visite ; la première ouverture prend environ une minute.
- **750 heures par mois, partagées entre le test et la production.** Au-delà, les deux s'arrêtent jusqu'au mois
  suivant. Un écran Shwo laissé ouvert empêche l'API de dormir : fermer ceux du test.
- **5 Go de trafic par mois** chez Render, partagés aussi. Sans carte enregistrée, tout s'arrête au-delà.
- **Neon : 1 Go et 100 heures-unités de calcul par mois**, et un retour en arrière de **6 heures seulement**.
  D'où la sauvegarde de la partie 4.

C'est acceptable pour un centre pilote prévenu de ces limites. Pour des centres qui paient, il faut l'hébergeur.

## 3. La première mise en production

### Étape 1 : créer la base

*Pourquoi un nouveau projet ?* Chaque projet Neon a son mot de passe et son propre quota.

1. Dans Neon, créer le projet `shwo-production`, région **AWS Europe (Frankfurt)**, **PostgreSQL 17**.
   *Pourquoi 17 ?* C'est la version des tests et des scripts de sauvegarde.
2. Bouton **Connect**, désactiver **Connection pooling**, copier l'adresse `postgresql://…`.
3. La ranger dans un gestionnaire de mots de passe : elle servira à chaque sauvegarde.

### Étape 2 : préparer les e-mails

*Pourquoi avant Render ?* La clé est demandée à la création des services.

1. Dans [Brevo](https://www.brevo.com), vérifier une adresse d'expédition et créer une clé d'API **réservée à la production**.
2. Sans nom de domaine, Brevo
   [remplace l'adresse Gmail](https://help.brevo.com/hc/en-us/articles/14925263522578-Prepare-for-Gmail-and-Yahoo-s-new-sender-requirements)
   par une des siennes : les messages partent, mais peuvent arriver dans les indésirables. Le domaine réglera ce point.

### Étape 3 : créer les services

1. Dans Render, **New > Blueprint**, dépôt `shwo`, branche `main`.
2. **Blueprint Path** : remplacer `render.yaml` par `render.production.yaml`.
   *Pourquoi ?* Sinon Render relirait la configuration du test.
3. Remplir les valeurs demandées :

| Variable | Valeur |
| --- | --- |
| `ConnectionStrings__Shwo` | l'adresse Neon de l'étape 1, **pas celle du test** |
| `PremierDirecteur__Email` | ton e-mail |
| `PremierDirecteur__Centre` | le vrai nom du premier centre |
| `Email__CleApiBrevo` | la clé de l'étape 2 |
| `Email__ExpediteurEmail` | l'adresse vérifiée dans Brevo |

4. Lancer et attendre que les deux services soient « Live ».
5. Si Render a donné une autre adresse que `shwo-app` ou `shwo-app-api`, corriger `render.production.yaml` par une
   pull request : `Front__Url` pour le front, `destination` pour l'API.

### Étape 4 : vérifier

1. `https://shwo-app-api.onrender.com/api/sante` affiche « Healthy ».
2. Récupérer `PremierDirecteur__MotDePasse` dans l'onglet **Environment** de `shwo-app-api`, se connecter, puis changer
   ce mot de passe.
3. Inviter une deuxième adresse à toi et ouvrir le lien reçu. Si rien n'arrive, chercher « Brevo » dans **Logs**.
4. **Ne pas lancer `donnees-demo.ps1`** ici : il remplirait la production de faux apprenants.
5. Faire une sauvegarde et la vérifier (partie 4) **avant** de saisir le premier vrai apprenant.

## 4. Sauvegarder, et vérifier la sauvegarde

Sur ton PC, Docker lancé, à la racine du dépôt :

```powershell
powershell -ExecutionPolicy Bypass -File scripts\sauvegarder-base.ps1
```

Le script demande l'adresse Neon et écrit un fichier dans `Sauvegardes-Shwo`, dans ton dossier personnel. Il contient
toute la base, photos et logos compris : rien n'est gardé sur le disque de Render.

- **Quand ?** Chaque soir de saisie, et avant chaque mise à jour.
- **Où ?** Une copie sur un autre support : une seule copie sur un PC disparaît avec lui.
- **Attention** : ce fichier contient de vrais noms et téléphones. Jamais dans le dépôt, qui est public.

*Pourquoi vérifier ?* Une sauvegarde jamais restaurée est un espoir, pas une sauvegarde. Une fois par mois, la remettre
dans une base locale vide :

```powershell
docker compose up -d
docker compose exec postgres createdb -U shwo shwo_verif
powershell -ExecutionPolicy Bypass -File scripts\restaurer-base.ps1 -Fichier "chemin\de\la\sauvegarde.dump"
docker compose exec postgres dropdb -U shwo shwo_verif
```

Adresse à donner : `postgresql://shwo:shwo_dev@host.docker.internal:5432/shwo_verif`. Le script refuse une base qui
contient déjà des tables : il n'écrase jamais rien.

## 5. Publier une mise à jour

1. Fusionner la pull request. Le test se met à jour, pas la production.
2. Essayer la nouveauté sur `shwo-test`.
3. **Sauvegarder la production.** *Pourquoi ?* L'API applique les migrations en démarrant, et revenir à l'ancien code
   ne les annule pas.
4. Dans Render, `shwo-app-api`, **Manual Deploy > Deploy latest commit**, et attendre « Live ».
5. Faire de même sur `shwo-app`. *Pourquoi l'API d'abord ?* Un nouvel écran peut appeler une route que l'ancienne API n'a pas.
6. Se connecter et ouvrir un dossier.

**En cas de panne** : **Rollback** sur les deux services. Si la base est abîmée, restaurer la sauvegarde dans un
**nouveau** projet Neon et changer `ConnectionStrings__Shwo`.

## 6. Déménager chez ton hébergeur

**Avant de payer, vérifier qu'il accepte Docker et PostgreSQL.** Un hébergement web classique (PHP, MySQL, cPanel) ne
fait en général pas tourner l'API .NET. Il faut un **VPS** (un serveur loué, avec tous les droits) ou un service qui lance des conteneurs.

Rien dans Shwo n'est propre à Render ou Neon, le déménagement se fait donc en copiant :

1. Installer l'API (`Dockerfile`) et le front (`web/`) chez le nouvel hébergeur, avec les mêmes variables.
   Garder la même `Jwt__Cle` évite de déconnecter tout le monde.
2. Arrêter l'API chez Render (**Suspend**). *Pourquoi ?* Un paiement saisi pendant la copie serait perdu.
3. `sauvegarder-base.ps1` avec l'ancienne adresse, puis `restaurer-base.ps1` avec la nouvelle. Pour PostgreSQL 18 ou plus récent, la
   restauration passe, mais il faudra changer l'image `postgres:17` des scripts pour les sauvegardes suivantes.
4. Mettre la nouvelle adresse du front dans `Front__Url`, et dans Google Cloud si Google est activé.
5. Vérifier, puis garder Render et Neon arrêtés une semaine ou deux avant de les supprimer.

## 7. Les vraies données et la loi

La loi camerounaise n° 2024/017 sur les données personnelles
[s'applique depuis le 23 juin 2026](https://droitmediasfinance.com/index.php/actualites/droit-tech-fintech/1297-cameroun-la-loi-sur-la-protection-des-donnees-a-caractere-personnel-entre-en-vigueur-ce-23-juin-2026).
D'après ce [résumé juridique](https://www.dlapiperdataprotection.com/?c=CM&t=law), elle demande le consentement des personnes et une
autorisation avant d'envoyer leurs données à l'étranger. Or la base est à Francfort, et Shwo enregistre des mineurs.
À faire confirmer par un juriste avant d'ouvrir à de vrais centres ; c'est aussi un critère pour choisir l'hébergeur.
