# Charte graphique de Shwo

Shwo est violet, rond et calme. Le logo donne tout le reste : la palette vient de son dégradé, la police de
ses formes rondes, les arrondis de son carré. Tous les jetons (couleurs, tailles, espacements, rayons,
ombres) vivent dans `web/src/styles.scss` : un composant n'écrit jamais une couleur en dur.

## Le logo

![Le logo sur fond clair](../web/public/marque/logo-clair.svg)

Deux bulles de dialogue qui se répondent, dans un carré arrondi en dégradé violet. La bulle blanche parle,
la bulle voilée lui répond : une langue, c'est d'abord une conversation.

### Construction

Sur une grille de 120 × 120 :

| Élément | Valeur |
| --- | --- |
| Carré | 120 × 120, rayon 28 (23 % du côté, l'arrondi des icônes d'application) |
| Dégradé | de `#3f1d82` (haut gauche) à `#6439d2` (55 %) puis `#ddd1f9` (bas droit), à 160° |
| Bulle de devant | 44 × 44 en (24, 32), blanche, queue en bas à gauche |
| Bulle de derrière | 44 × 44 en (52, 44), blanche à 60 %, queue en bas à droite |
| Nom | « Shwo », Plus Jakarta Sans 800, interlettrage −3 %, hauteur de capitale = 46 % de l'icône |
| Espace icône-nom | 30 % du côté de l'icône |

Une bulle est un cercle de 44 dont un coin reste carré : c'est la queue.

### Déclinaisons

Tous les fichiers sont générés par `scripts/marque/generer.py` (une seule source de vérité pour la géométrie
et la palette) et rangés dans `web/public/` :

| Fichier | Usage |
| --- | --- |
| `marque/icone.svg` | L'icône seule, en couleur |
| `marque/logo-clair.svg` | Icône et nom, nom en nuit `#1c1236`, sur fond clair |
| `marque/logo-sombre.svg` | Icône et nom, nom en blanc, sur fond sombre |
| `marque/icone-mono-violet.svg`, `marque/icone-mono-blanc.svg` | Bulles seules, d'une couleur : tampon, gravure, impression une couleur |
| `favicon.svg`, `favicon.ico` (16, 32, 48) | L'onglet du navigateur |
| `apple-touch-icon.png` (180) | L'écran d'accueil d'iOS, carré plein (iOS arrondit lui-même) |
| `icone-192.png`, `icone-512.png`, `icone-maskable-512.png` | Le manifeste `site.webmanifest` (Android, installation) |

Dans l'application, le composant `shwo-logo` dessine le logo en SVG, sans fichier à charger :

```html
<shwo-logo />                                  <!-- icône, nom, « Centre de langues » -->
<shwo-logo [sousTitre]="null" />               <!-- icône et nom -->
<shwo-logo [avecNom]="false" taille="4.5rem" /> <!-- icône seule -->
```

Le nom prend la couleur du texte autour (`currentColor`) : il passe du clair au sombre sans variante.

### Règles

- Zone de protection : autour du logo, laisser au moins la moitié du côté de l'icône.
- Taille minimale : 16 px pour l'icône seule, 24 px pour l'icône avec le nom.
- Ne pas déformer, recolorer, tourner (sauf l'emblème décoratif de l'accueil et les chargements), ni ajouter d'ombre au logo.
- Ne pas poser l'icône sur un fond violet moyen (`--violet-400` à `--violet-600`) : elle s'y perd.
  Sur une photo, toujours un voile de nuit dessous.

## Couleurs

### La gamme violette

Tirée du dégradé de l'icône, de la plus claire à la plus sombre. Les écrans n'utilisent pas la gamme
directement, mais les jetons de rôle qui puisent dedans.

| Jeton | Valeur | D'où elle vient |
| --- | --- | --- |
| `--violet-50` | `#f7f5fd` | Fond de page clair |
| `--violet-100` | `#eee8fc` | Fonds doux, survol |
| `--violet-200` | `#ddd1f9` | Arrivée du dégradé, la bulle lavande |
| `--violet-300` | `#b8a2f4` | Action en thème sombre |
| `--violet-400` | `#8b67e2` | |
| `--violet-500` | `#6439d2` | Cœur du dégradé : l'action principale |
| `--violet-600` | `#4e27ad` | Survol de l'action |
| `--violet-700` | `#3f1d82` | Départ du dégradé |
| `--violet-800` | `#2a1c4d` | Survol dans la barre latérale |
| `--violet-900` | `#1c1236` | La nuit : barre latérale, panneaux de marque |
| `--violet-950` | `#110a20` | La nuit en thème sombre |

`--degrade-marque` reprend le dégradé du logo. Il est réservé aux emblèmes, jamais à un bouton ni à un fond
de page. `--lueur-marque` est la lueur violette des scènes de connexion et d'accueil.

### Les rôles

| Rôle | Jeton | Clair | Sombre |
| --- | --- | --- | --- |
| Barre latérale, panneaux de marque | `--nuit` | `#1c1236` | `#110a20` |
| Accent sur fond de nuit | `--lilas` | `#c6b3f7` | `#c6b3f7` |
| Fond de page | `--brume` | `#f7f5fd` | `#150e26` |
| Cartes, feuilles, champs | `--surface` | `#ffffff` | `#1e1633` |
| Action principale | `--amethyste` | `#6439d2` (6,9:1 sur blanc) | `#b8a2f4` (7,5:1) |
| Texte sur un bouton principal | `--sur-action` | `#ffffff` | `#1c1236` |
| Titres | `--encre` | `#1f1638` | `#f2eefc` |
| Texte secondaire | `--texte-doux` | `#615778` (6,2:1 sur la brume) | `#a99dc4` |
| Montant dû, retard, soldé | `--ocre`, `--rouge`, `--vert` | tons AA | tons éclaircis |

Les couleurs d'état (ocre, rouge, vert) ne changent pas avec la marque : elles disent quelque chose,
elles ne décorent pas. Tous les textes respectent au moins le contraste AA (4,5:1).

Le thème sombre redéfinit les mêmes noms sous `:root[data-theme='sombre']`. Un écran qui n'utilise que
les jetons passe en sombre sans une ligne de plus. À l'impression, le thème clair revient toujours.

## Typographie

Une seule famille dans l'application, **Plus Jakarta Sans**, embarquée. Géométrique et ronde, elle a la
même douceur que les bulles du logo.

La page d'accueil publique ajoute **Bricolage Grotesque** (licence SIL OFL 1.1) pour ses grands titres et ses montants : elle
donne du caractère sans crier. Graisse 700, largeur 92 %, interlettrage −2 %, interligne 1,1 ; 72 px au plus pour le titre
du haut, 48 px pour les titres de partie. Le texte de la page reste en Plus Jakarta Sans, et la police n'est téléchargée
que par cette page (`web/src/app/features/vitrine/vitrine.scss`).

| Usage | Graisse | Réglage |
| --- | --- | --- |
| Le nom « Shwo », les grands titres de scène (`.titre-scene`) | 800 | interlettrage −3 à −3,5 %, interligne 1,05 |
| Titres de page et de section (`h1`, `h2`, `h3`) | 600 au plus | interlettrage −1 à −2 % |
| Boutons | 550 | |
| Texte de travail : menus, tableaux, formulaires | 400 à 500 | chiffres tabulaires |

L'échelle est resserrée, sur une base de travail de 14 px (`--taille-xs` à `--taille-titre`) : la hiérarchie vient
de la graisse et de l'espace, pas de la grosseur. Les pages d'entrée (connexion, verrouillage, mot de passe) gardent
leurs propres mesures, plus grandes, dans `web/src/styles/_entree.scss`.
Le jeton `--police-marque` porte la police des titres de marque : s'il faut un jour une police de titre
distincte, c'est le seul endroit à changer.

## Formes et images

- Rayons : 8 px pour ce qu'on manipule, 12 px pour ce qui contient, 22 px pour les panneaux de marque.
- La bulle du logo (`--bulle` : un rond dont le coin bas gauche est presque droit) habille les avatars et les
  pictogrammes des indicateurs.
- Les traits font 1 px (`--filet`), ceux des icônes 1,5 (`--trait-icone`).
- Une seule ombre (`--ombre-flottante`), pour ce qui flotte : menus, carte de connexion.
- Les photos de la connexion et de l'accueil (`docs/photos.md`) passent toujours sous un voile de nuit
  violet : le texte blanc reste lisible et les photos prennent la couleur de la marque.
- Sans photo, l'accueil montre l'icône en grand, inclinée, dans sa lueur.

## Composants de la coque

| Composant | Rôle |
| --- | --- |
| `shwo-logo` | L'icône aux deux bulles et le nom |
| `shwo-avatar` | Le rond aux initiales, tirées de l'e-mail |
| `shwo-deroulant` | Le panneau sous un bouton : site, relances, compte. Échap et clic extérieur le ferment |
| `shwo-bouton-filtres` | Dans « .filtres », juste après la recherche : sur téléphone, replie les choix de la liste |
| `shwo-barre-haute` | Recherche (Ctrl K), site affiché, thème, relances, compte |
| `layout/navigation.ts` | Le menu, décrit comme une donnée : sections, rôles, écrans « bientôt » |

L'atelier des composants (`/atelier`) ouvre sur une section « La marque » : le logo sur clair et sur nuit,
l'icône à quatre tailles et la gamme violette.

## Chargements

Dès qu'une réponse se fait attendre, le logo tourne : c'est l'indicateur de chargement (*spinner*) de Shwo.

| Situation | Ce qui tourne |
| --- | --- |
| L'application démarre | Le logo au centre de l'écran, écrit dans `index.html` |
| Une page arrive | `shwo-chargement-page`, au centre de l'écran |
| Une zone attend ses données | `<shwo-chargement libelle="Chargement des impayés…" />` |
| Une ligne dans un panneau ou un menu | `<shwo-chargement forme="ligne" … />` |
| Un contenu déjà affiché s'actualise | `<shwo-chargement forme="superpose" … />`, par-dessus le contenu estompé |
| Un bouton envoie | `[chargement]="envoi()"` : les deux bulles, dans la couleur du libellé |

- Le libellé dit ce qu'on attend. Il est toujours lu par les lecteurs d'écran, même quand seul le logo se voit.
- Le logo n'apparaît qu'après 200 à 300 ms : une réponse rapide ne fait rien clignoter.
- Si le système demande de réduire les animations, le logo reste immobile.

## Connexion coupée

`shwo-bandeau-connexion`, en bas de l'écran, par-dessus tout, tant que dure la situation. Il part seul.

| Situation | Message | Couleur |
| --- | --- | --- |
| Le navigateur n'a plus de réseau | « Connexion Internet coupée » | Rouge |
| Le réseau est là, pas le serveur | « Le serveur ne répond plus » | Rouge |
| Une réponse tarde depuis 8 secondes | « Le serveur met du temps à répondre » | Ocre |

- Au retour, une notification dit « Connexion rétablie. » et les lectures interrompues repartent seules.
- Un envoi n'est jamais rejoué sans l'utilisateur. Un encaissement ou une vente interrompus sont d'abord cherchés dans le dossier (`EnvoiVerifie`).

## Règles

- Icônes Lucide uniquement, jamais d'emoji.
- Les libellés en minuscules (casse de phrase), jamais en capitales espacées.
- Dans une page (`.actions`) et dans l'en-tête d'une fiche (`panneauAction`), les actions sont en haut à droite, la principale au bout.
- Un formulaire se confirme en bas à droite, « Annuler » puis l'action principale : dans un panneau, `shwoActionsPanneau` place
  les boutons dans un pied qui reste visible ; dans les Paramètres, c'est l'emplacement `confirmation`.
- Les actions d'une ligne (Modifier, Retirer…) se rangent dans le menu ⋮ (`shwo-menu-ligne`), jamais en boutons exposés.
- Une page qui a deux actions principales les réunit dans un seul bouton « Actions » : `<shwo-menu-ligne libelle="Actions" texte="Actions">`.
- Un formulaire ne prend jamais une page : il s'ouvre dans `shwo-panneau-fiche`. Il déclare `shwoSaisie`, pour que
  quitter le panneau avec des modifications non enregistrées demande d'abord d'abandonner ou de continuer.
- Une action délicate passe par `Confirmation` (`shared/ui/confirmation.ts`), jamais par une boîte à elle : « Êtes-vous sûr de vouloir… ? », la conséquence
  si la question ne la dit pas, « Annuler » puis le verbe de l'action. Est délicat ce qui ouvre ou retire un accès, ferme, retire, efface, envoie un e-mail
  d'un seul clic ou ne se corrige pas ensuite. Un formulaire qui a son bouton « Enregistrer » ne demande rien de plus : trop de questions, et on clique sans lire.
- Une collection se présente en liste (`styles/_listes.scss`) : indicateurs cliquables, filtres, tableau, menu ⋮.
  Sites et Langues, courtes et visuelles, s'ouvrent en cartes et proposent le tableau par une bascule (`.bascule-vue`).
- Dans une fiche, les onglets sont à la verticale, à gauche (`styles/_panneaux.scss`). Ils ne passent en bande horizontale
  que sous 760 px, faute de place.
- Un formulaire tient en peu de mots : un titre d'un ou deux mots par chapitre (« Identité », « Contact », « Site »), sans phrase
  d'explication. L'astérisque marque l'obligatoire ; le reste est facultatif, sans l'écrire. Une aide n'est là que si elle évite une erreur.
- Les phrases sont courtes, neutres et professionnelles : dire ce qui se passe et où agir, sans renvoyer à une personne.
- Toute cible cliquable fait au moins 44 px de haut au doigt (38 px à la souris).

### Les textes à l'écran

Seulement les messages essentiels. Avant d'écrire une phrase, une question : sans elle, est-ce qu'on se trompe ? Sinon, elle n'y est pas.

- On garde : les messages d'erreur, une règle qu'on ne peut pas deviner (longueur du mot de passe, format d'une image),
  l'avertissement avant une action définitive ou qui touche à l'argent, et ce que lisent les lecteurs d'écran.
- On n'écrit pas : une phrase sous le titre d'une page ou d'un réglage qui redit ce titre, une aide sous un champ que son
  libellé explique déjà, le mode d'emploi d'un bouton ou d'un graphique, un texte grisé qui répète le libellé.
- Une donnée n'est pas une aide : « Situation au 24 décembre », « 2 sites, dont 1 ouvert » restent.
- Une liste vide dit qu'elle est vide, et propose le bouton utile.
