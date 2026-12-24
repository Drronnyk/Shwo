# Tester Shwo en local (Windows, PowerShell)

Toutes les commandes se lancent à la racine du dépôt, sauf mention contraire.

## Une seule fois

1. **PostgreSQL** : une base `shwo`, utilisateur `shwo`, mot de passe `shwo_dev`, sur le port 5432.
   Avec Docker : `docker compose up -d`. Avec un PostgreSQL installé, créer l'utilisateur et la base à la main.
2. **Les secrets de l'API**, rangés hors du dépôt par `dotnet user-secrets` :
   ```powershell
   dotnet user-secrets set "Jwt:Cle" "une-longue-phrase-secrete-de-plus-de-32-caracteres" --project src/Shwo.Api
   dotnet user-secrets set "PremierDirecteur:Email" "directeur@shwo.cm" --project src/Shwo.Api
   dotnet user-secrets set "PremierDirecteur:MotDePasse" "Directeur2026!" --project src/Shwo.Api
   dotnet user-secrets set "PremierDirecteur:Centre" "BingDeutsch" --project src/Shwo.Api
   ```
   Le premier centre de langues et son directeur sont créés au premier démarrage de l'API, seulement si la base
   n'a encore aucun compte. Sans « PremierDirecteur:Centre », le centre s'appelle « Mon centre de langues ».
   Une base remplie avant l'arrivée des centres voit toutes ses données rattachées au centre « BingDeutsch ».
3. **La connexion avec Google (facultatif)** : l'« ID client » créé dans Google Cloud (Google Auth Platform,
   client « Application Web », origines `http://localhost:4200` et `http://localhost`). Ce n'est pas un secret,
   mais il reste hors du dépôt comme le reste :
   ```powershell
   dotnet user-secrets set "Google:ClientId" "123456789-xxxx.apps.googleusercontent.com" --project src/Shwo.Api
   ```
   Sans lui, le bouton « Se connecter avec Google » n'apparaît pas. Il ne connecte que les comptes Directeur et
   Secrétaire qui existent déjà (même adresse e-mail), jamais l'administrateur de la plateforme.
4. **L'envoi des e-mails avec Brevo (facultatif)** : la clé API créée dans Brevo (*SMTP & API* > *Clés API*)
   et l'adresse d'expédition vérifiée dans Brevo (*Expéditeurs, domaines et IP dédiées*) :
   ```powershell
   dotnet user-secrets set "Email:CleApiBrevo" "xkeysib-..." --project src/Shwo.Api
   dotnet user-secrets set "Email:ExpediteurEmail" "noreply@votre-domaine" --project src/Shwo.Api
   ```
   Sans clé, aucun e-mail ne part : l'API écrit chaque e-mail (destinataire, objet, texte) dans sa console.
   C'est là qu'on trouve le lien d'une invitation ou d'un « mot de passe oublié ».
5. **La carte Google Maps (facultatif)** : sans clé, la carte des sites est celle d'OpenStreetMap.
   Pour créer la clé, gratuite et sans carte bancaire : `docs/google-maps.md`.
   ```powershell
   dotnet user-secrets set "Google:CleCartes" "la-clé" --project src/Shwo.Api
   ```
6. **Les dépendances du front** : `cd web; npm install; cd ..`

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
directeur n'est pas `Directeur2026!`, l'ajouter : `... -File scripts\donnees-demo.ps1 -MotDePasse "le-vôtre"`.
Pour un autre compte directeur, ajouter aussi `-Email "son-adresse"`.

Si la connexion échoue, le script dit pourquoi :

| Message | Cause | Que faire |
| --- | --- | --- |
| « L'API ne répond pas » | API arrêtée, ou lancée sur un autre port | la lancer (terminal 1), ou ajouter `-Api "http://localhost:PORT/api"` |
| « refuse le compte » | mauvais e-mail ou mot de passe, ou compte bloqué 15 minutes après 5 essais | passer `-Email` et `-MotDePasse` du compte qui ouvre http://localhost:4200 |
| « erreur 500 » ou « il manque sans doute une migration » | PostgreSQL arrêté, ou base pas à jour | démarrer PostgreSQL, puis `dotnet ef database update` (voir « Après chaque fusion ») |

Changer les user-secrets ne change pas un compte déjà créé : ils ne servent qu'au premier démarrage, sur une base vide.

Le script crée, en passant par l'API :
- les sites Akwa et Bonapriso (Douala) et Bastos (Yaoundé), l'anglais et l'allemand, six tarifs (A1 à B1) ;
- trois créneaux (matin, après-midi, soir), trois examens (Goethe A1 et B1, IELTS) et une enseignante ;
- des sessions déjà commencées sur chaque site, et cinq à venir à Akwa : deux d'allemand A1 aux mêmes dates
  (matin et soir, pour essayer le changement de créneau), une d'anglais A2 sans limite de places, et deux
  préparations, dont une sans prix, où personne ne peut s'inscrire tant que le directeur ne l'a pas fixé ;
- 35 apprenants inscrits à ces sessions à des dates passées, avec des paiements en espèces, Orange Money et MTN MoMo :
  certains sont en retard, d'autres à jour ou en avance, quelques-uns n'ont encore rien payé ou viennent
  de commencer. Les anglophones ont l'anglais comme langue d'interface, et quelques-uns ont un e-mail
  fictif en `@exemple.cm` ;
- quatre documents en vente, et des images pour onze apprenants, l'enseignante, les examens et les documents :
  ce sont des dessins libres de droits (voir [photos.md](photos.md)), jamais de vraies personnes ni de vrais logos.

On peut le relancer sans risque, même sur une base où l'on a déjà saisi des données : il réutilise les
sites, langues et tarifs existants, garde les comptes déjà créés et saute les apprenants déjà connus.
Lire ce qu'il affiche : une ligne jaune dit pourquoi un compte n'a pas été créé.

Pour repartir de zéro, supprimer la base, relancer la mise à jour de la base, redémarrer l'API, puis le script :

```powershell
dotnet ef database drop --force --project src/Shwo.Infrastructure --startup-project src/Shwo.Infrastructure
```

## Comptes de test

| Rôle | E-mail | Mot de passe | Voit |
| --- | --- | --- | --- |
| Directeur | celui des user-secrets | celui des user-secrets | tous les sites, les impayés de chaque site |
| Secrétaire | `secretaire@shwo.cm` | `Secretaire2026!` | le site Akwa : recherche, inscription, encaissement, impayés |
| Enseignant | `enseignant@shwo.cm` | `Enseignant2026!` | le site Akwa, en lecture, sans les impayés |

Si la connexion échoue avec « E-mail ou mot de passe incorrect » :
1. Relancer le script et lire sa sortie. « non créé » en jaune pour un compte veut dire qu'il existait déjà
   avec un autre mot de passe : utiliser celui d'origine, ou repartir d'une base vide.
2. Après 5 essais ratés, le compte est bloqué 15 minutes, même avec le bon mot de passe ensuite.

Ces mots de passe ne servent qu'à une base de développement. Ils ne doivent jamais exister en production.
Pour la version en ligne, voir [mettre-en-ligne.md](mettre-en-ligne.md).

## Les tests automatiques

```powershell
dotnet test                       # le back (PostgreSQL doit tourner)
cd web; npx ng test --watch=false # le front
```
