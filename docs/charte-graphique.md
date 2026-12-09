# Charte graphique de Shwo

Le front de Shwo est sobre, violet et soigné dans le détail. Tous les jetons (couleurs, tailles, espacements,
rayons, ombres) vivent dans `web/src/styles.scss` : un composant n'écrit jamais une couleur en dur.

## Couleurs

| Rôle | Jeton | Clair | Sombre |
| --- | --- | --- | --- |
| Barre latérale, panneaux de marque | `--nuit` | `#1b1427` | `#110d19` |
| Accent sur fond de nuit | `--lilas` | `#c4b0f2` | `#c4b0f2` |
| Fond de page | `--brume` | `#f6f4f9` | `#17121f` |
| Cartes, feuilles, champs | `--surface` | `#ffffff` | `#201a2b` |
| Action principale | `--amethyste` | `#6a4fa0` | `#b9a1f0` |
| Texte sur un bouton principal | `--sur-action` | `#ffffff` | `#1b1427` |
| Titres | `--encre` | `#221a30` | `#f1ecf9` |
| Montant dû, retard, soldé | `--ocre`, `--rouge`, `--vert` | tons AA | tons éclaircis |

Le thème sombre redéfinit les mêmes noms sous `:root[data-theme='sombre']`. Un écran qui n'utilise que
les jetons passe en sombre sans une ligne de plus. À l'impression, le thème clair revient toujours.

## Typographie

- **Plus Jakarta Sans** pour tout le texte de travail (menus, tableaux, formulaires).
- **Gloock**, un serif à fort contraste, seulement pour les grands moments : la connexion et la
  bienvenue (classe `.titre-scene`). Les écrans du guichet gardent des titres en Plus Jakarta Sans.

## Signature

Le motif ndop (losanges et damiers des étoffes des Grassfields) est la signature de Shwo : dans le logo,
derrière la connexion et en tenture dans la bannière d'accueil. Pas de photo pour l'instant ; si l'on en
ajoute une, elle remplace le motif dans la scène de connexion, jamais les deux à la fois.

## Composants de la coque

| Composant | Rôle |
| --- | --- |
| `shwo-logo` | Le losange ndop et le nom en serif |
| `shwo-avatar` | Le rond aux initiales, tirées de l'e-mail |
| `shwo-deroulant` | Le panneau sous un bouton : site, relances, compte. Échap et clic extérieur le ferment |
| `shwo-barre-haute` | Recherche (Ctrl K), site affiché, thème, relances, compte |
| `layout/navigation.ts` | Le menu, décrit comme une donnée : sections, rôles, écrans « bientôt » |

## Règles

- Icônes Lucide uniquement, jamais d'emoji.
- Une seule ombre (`--ombre-flottante`), pour ce qui flotte : menus, carte de connexion.
- Les libellés en minuscules (casse de phrase), jamais en capitales espacées.
- Toute cible cliquable fait au moins 44 px de haut.
