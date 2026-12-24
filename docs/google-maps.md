# La carte Google Maps des sites

L'onglet **Sites › Localisation** affiche Google Maps dès que l'API connaît une **clé**. Sans clé, ou si Google la
refuse, la carte est celle d'OpenStreetMap : l'onglet marche dans tous les cas.

## 1. À quoi sert la clé

C'est un identifiant que le navigateur envoie à Google avec chaque carte, pour que Google sache qui compter.
**Elle n'est pas secrète** : n'importe quel directeur connecté peut la lire dans son navigateur. On la garde quand
même hors du dépôt, qui est public, pour que personne n'use ton quota avec.

Google propose deux sortes de clés :

| | Clé de démonstration | Clé standard |
| --- | --- | --- |
| Pour quoi | essayer, montrer une version de test | accueillir de vrais centres |
| Carte bancaire | **non** | **oui**, et [pas de carte prépayée](https://docs.cloud.google.com/billing/docs/how-to/payment-methods) |
| Limite | 100 cartes par jour, puis pause jusqu'au lendemain | 10 000 cartes gratuites par mois, puis 7 $ les 1 000 |
| Risque de payer | aucun | aucun si la limite par jour est posée (partie 3) |

**Commence par la clé de démonstration.** Elle suffit pour la version de test, et passer à l'autre plus tard ne
demande que de remplacer une valeur. Une « carte » est comptée à chaque ouverture de l'onglet Localisation.

Sources : [clé de démonstration](https://developers.google.com/maps/documentation/javascript/demo-key),
[tarifs](https://developers.google.com/maps/billing-and-pricing/pricing), vus le 24 décembre 2026.

## 2. Obtenir la clé de démonstration

1. Ouvrir la page [Maps Demo Key](https://mapsplatform.google.com/maps-demo-key/) avec un compte Google **personnel**
   (une adresse d'entreprise Google Workspace est refusée).
2. Cliquer sur **Get a Demo Key** et accepter les conditions.
3. Copier la clé affichée. Google envoie aussi un e-mail qui explique comment la retrouver.

Passer ensuite à la partie 4.

## 3. Plus tard : la clé standard

À faire avant d'accueillir de vrais centres. Les noms des boutons peuvent changer un peu.

1. **Le projet.** Dans [Google Cloud](https://console.cloud.google.com), choisir le projet qui sert déjà à « Se connecter
   avec Google », ou en créer un.
2. **La facturation.** Associer un compte de facturation avec une carte bancaire. *Pourquoi ?* Google l'exige même si
   l'on reste dans la partie gratuite.
3. **L'API.** Ouvrir la [bibliothèque](https://console.cloud.google.com/google/maps-apis/api-list), choisir
   **Maps JavaScript API**, cliquer sur **Enable**.
4. **La clé.** Dans [Keys & Credentials](https://console.cloud.google.com/google/maps-apis/credentials) :
   **Create credentials › API key**.
5. **Restreindre l'API.** Sous *API restrictions*, ne garder que **Maps JavaScript API**. *Pourquoi ?* Une clé copiée
   ne pourra pas servir à un autre service de Google, facturé à part.
6. **Restreindre les adresses.** Sous *Application restrictions*, choisir **Websites** et ajouter :
   ```
   https://shwo-test.onrender.com/*
   http://localhost:4200/*
   ```
   *Pourquoi ?* Sur un autre site, la clé sera refusée. C'est une barrière, pas un coffre : un programme peut mentir
   sur son adresse. D'où l'étape suivante.
7. **La limite par jour, la plus importante.** Dans [Quotas](https://console.cloud.google.com/google/maps-apis/quotas),
   choisir **Maps JavaScript API**, ligne **Map loads per day**, menu ⋮, **Edit quota** : décocher *Unlimited* si besoin
   et mettre **300**. *Pourquoi 300 ?* 300 × 31 jours = 9 300, sous les 10 000 gratuits.
8. **L'alerte, en plus.** Créer un budget de 1 $ dans la facturation. Un budget **prévient par e-mail mais n'arrête
   rien** : seule la limite de l'étape 7 bloque.

## 4. Donner la clé à Shwo

**En ligne**, dans [Render](https://dashboard.render.com) : service **`shwo-test-api`** (l'API, pas le front), onglet
**Environment**, ajouter la variable puis enregistrer. L'API redémarre.

| Nom | Valeur |
| --- | --- |
| `Google__CleCartes` | la clé, sans guillemets |

**En local**, à la racine du dépôt, puis relancer l'API :

```powershell
dotnet user-secrets set "Google:CleCartes" "la-clé" --project src/Shwo.Api
```

Ouvrir ensuite **Sites**, un site, **Localisation** : le logo Google apparaît en bas à gauche de la carte.

## 5. Si ça ne marche pas

« Google Maps ne répond pas ou refuse la clé » s'affiche sous la carte : ouvrir la console du navigateur
(**F12**, onglet **Console**) et chercher `Google Maps JavaScript API error`.

| Code | Cause | Que faire |
| --- | --- | --- |
| `InvalidKeyMapError` | Clé mal copiée ou supprimée | La recoller |
| `RefererNotAllowedMapError` | L'adresse de Shwo n'est pas autorisée | Partie 3, étape 6 |
| `ApiNotActivatedMapError` | L'API n'est pas activée | Partie 3, étape 3 |
| `ApiTargetBlockedMapError` | La clé n'a pas droit à cette API | Partie 3, étape 5 |
| `BillingNotEnabledMapError` | Pas de facturation sur la clé standard | Partie 3, étape 2 |
| `OverQuotaMapError` | Limite du jour atteinte | Attendre le lendemain |

Aucun message et toujours OpenStreetMap : l'API n'a pas reçu la clé. Vérifier le nom de la variable (deux traits de
soulignement) et le service. Après une correction, recharger la page : un refus est retenu jusque-là. Google peut mettre
quelques minutes à appliquer un changement.

## 6. D'où viennent les pays et les villes

La carte s'ouvre sur la ville choisie juste au-dessus. Les villes ne viennent pas de Google : ce sont des fichiers
servis avec le front (`web/public/villes`, un par pays), tirés de [GeoNames](https://www.geonames.org), licence
[CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Ils ne coûtent rien et ne comptent pas dans le quota. Pour les
rafraîchir, voir `scripts/generer-villes.mjs`. Une ville absente de la liste peut s'écrire à la main.
