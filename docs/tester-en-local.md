# Tester Shwo en local (Windows, PowerShell)

Toutes les commandes se lancent à la racine du dépôt, sauf mention contraire.

## Une seule fois

1. **PostgreSQL** : une base `shwo`, utilisateur `shwo`, mot de passe `shwo_dev`, sur le port 5432.
   Avec Docker : `docker compose up -d`. Avec un PostgreSQL installé, créer l'utilisateur et la base à la main.
2. **Les secrets de l'API**, rangés hors du dépôt par `dotnet user-secrets` :
   ```powershell
   dotnet user-secrets set "Jwt:Cle" "une-longue-phrase-secrete-de-plus-de-32-caracteres" --project src/Shwo.Api
   dotnet user-secrets set "PremierDirecteur:Email" "directeur@shwo.cm" --project src/Shwo.Api
   dotnet user-secrets set "PremierDirecteur:MotDePasse" "Directeur2026" --project src/Shwo.Api
   ```
   Le directeur est créé au premier démarrage de l'API, seulement si la base n'a encore aucun compte.
3. **Les dépendances du front** : `cd web; npm install; cd ..`

## Après chaque fusion

```powershell
git switch main; git pull
dotnet tool restore
dotnet ef database update --project src/Shwo.Infrastructure --startup-project src/Shwo.Infrastructure
cd web; npm install; cd ..
```

La mise à jour de la base ne fait rien si aucune migration n'est nouvelle : on peut la lancer à chaque fois.

## Lancer l'application

| Terminal | Commande | Adresse |
| --- | --- | --- |
| 1, l'API | `dotnet run --project src/Shwo.Api --launch-profile http` | http://localhost:5226/scalar (documentation) |
| 2, le front | `cd web; npm start` | **http://localhost:4200** |

Le front relaie `/api` vers l'API (`web/proxy.conf.json`) : il faut donc que les deux tournent.

## Données de démonstration

L'API tournant, dans un troisième terminal :

```powershell
powershell -ExecutionPolicy Bypass -File scripts\donnees-demo.ps1
```

`-ExecutionPolicy Bypass` autorise ce script-là sans changer le réglage de Windows. Si le mot de passe du
directeur n'est pas `Directeur2026`, l'ajouter : `... -File scripts\donnees-demo.ps1 -MotDePasse "le-vôtre"`.

Le script crée, en passant par l'API :
- les sites Akwa et Bonapriso (Douala), l'anglais et l'allemand, quatre tarifs ;
- huit apprenants inscrits à des dates passées, avec des paiements en espèces, Orange Money et MTN MoMo :
  six sont en retard, un est à jour avec une avance, une vient de commencer.

Il s'arrête sans rien toucher si le site Akwa existe déjà. Pour repartir de zéro, supprimer la base
puis relancer la mise à jour de la base et l'API :

```powershell
dotnet ef database drop --force --project src/Shwo.Infrastructure --startup-project src/Shwo.Infrastructure
```

## Comptes de test

| Rôle | E-mail | Mot de passe | Voit |
| --- | --- | --- | --- |
| Directeur | celui des user-secrets | celui des user-secrets | tous les sites, les impayés de chaque site |
| Secrétaire | `secretaire@shwo.cm` | `Secretaire2026` | le site Akwa : recherche, inscription, encaissement, impayés |
| Enseignant | `enseignant@shwo.cm` | `Enseignant2026` | le site Akwa, en lecture, sans les impayés |

Ces mots de passe ne servent qu'à une base de développement. Ils ne doivent jamais exister en production.

## Les tests automatiques

```powershell
dotnet test                       # le back (PostgreSQL doit tourner)
cd web; npx ng test --watch=false # le front
```
