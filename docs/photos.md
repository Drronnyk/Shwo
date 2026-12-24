# Photos de Shwo

Les photos de fond des scènes de connexion et d'accueil sont rangées dans `web/public/images/fond/`
et déclarées dans `web/src/app/shared/photos-fond.ts`.

Règles :
- Uniquement des photos sous **licence Unsplash** (https://unsplash.com/license) : usage commercial
  permis, sans attribution obligatoire. Les photos ne sont donc pas créditées sur la scène ; l'auteur
  et la page source de chacune restent notés ci-dessous et dans `photos-fond.ts`.
- Jamais de photo « Unsplash+ » (payante) ni de photo trouvée ailleurs sans licence claire.
- Format WebP, 1920 px de large au plus, autour de 200 Ko.

| Fichier | Auteur | Page source | Licence |
| --- | --- | --- | --- |
| `groupe-lagos.webp` | [Ninthgrid](https://unsplash.com/@ninthgrid_) | [AekHsx1SxXQ](https://unsplash.com/photos/a-group-of-people-sitting-around-a-white-table-AekHsx1SxXQ) | Unsplash |
| `participation-lagos.webp` | [Ninthgrid](https://unsplash.com/@ninthgrid_) | [-f8T1PHM0L4](https://unsplash.com/photos/a-group-of-people-sitting-around-a-table--f8T1PHM0L4) | Unsplash |
| `formation-abuja.webp` | [Code Ninja](https://unsplash.com/@ogelamar) | [DThlV4dYlnE](https://unsplash.com/photos/two-men-using-laptop-computes-DThlV4dYlnE) | Unsplash |
| `tutorat-lagos.webp` | [Francis Odeyemi](https://unsplash.com/@cutinamoment) | [T4QfHGrqT5k](https://unsplash.com/photos/a-couple-of-people-sitting-at-a-table-with-a-laptop-T4QfHGrqT5k) | Unsplash |
| `amphitheatre.webp` | [Vitaly Gariev](https://unsplash.com/@silverkblack) | [9faEJgSvmjc](https://unsplash.com/photos/students-talking-in-a-lecture-hall-during-class-9faEJgSvmjc) | Unsplash |

Licence vérifiée sur chaque page source le 9 décembre 2026 : « Free to use under the Unsplash License »,
sans badge Unsplash+. Les fichiers viennent du CDN Unsplash (`images.unsplash.com`), en WebP de 1920 px
de large, entre 140 et 225 Ko.

Connexion : `groupe-lagos`, `participation-lagos`. Accueil : `formation-abuja`, `tutorat-lagos`, `amphitheatre`.

## Images de la page d'accueil publique

Rangées dans `web/public/images/vitrine/` et déclarées dans `web/src/app/features/vitrine/contenu.ts`.

| Fichiers | Origine | Licence |
| --- | --- | --- |
| `amphi-boucles.webp`, `amphi-brune.webp` | Recadrages de `amphitheatre.webp` | Unsplash |
| `chemise-blanche.webp`, `corail.webp` | Recadrages de `participation-lagos.webp` | Unsplash |
| `costume.webp`, `profil.webp` | Recadrages de `groupe-lagos.webp` | Unsplash |
| `chapeau.webp` | Recadrage de [ft2uNDDP0HU](https://unsplash.com/photos/ft2uNDDP0HU), par [Jaunt and Joy](https://unsplash.com/@jauntandjoy) | Unsplash |
| `foulard.webp` | Recadrage de [tWFf49D_Ol4](https://unsplash.com/photos/woman-in-brown-hijab-smiling-tWFf49D_Ol4), par [Adi Probo](https://unsplash.com/@adiprobo) | Unsplash |
| `wax.webp` | Recadrage de [Q_OZvYusj0w](https://unsplash.com/photos/a-man-with-a-beard-and-glasses-smiling-Q_OZvYusj0w), par [Chuxie Daniels](https://unsplash.com/@chuxiedaniels) | Unsplash |
| `cheveux-blancs.webp` | Recadrage de [SDfkKh7MSbs](https://unsplash.com/photos/smiling-older-woman-with-grey-hair-and-floral-dress-SDfkKh7MSbs), par [Susanna Marsiglia](https://unsplash.com/@sushimi) | Unsplash |
| `turban.webp` | Recadrage de [vKlY5TzTV1s](https://unsplash.com/photos/vKlY5TzTV1s), par [Gursimrat Ganda](https://unsplash.com/@gurysimrat) | Unsplash |
| `lunettes.webp` | Recadrage de [ZOPIJ2m7cPY](https://unsplash.com/photos/young-man-with-glasses-smiles-warmly-at-the-camera-ZOPIJ2m7cPY), par [Vitaly Gariev](https://unsplash.com/@silverkblack) | Unsplash |
| `dessin-*.webp` | Dessins [Open Peeps](https://www.openpeeps.com/) de Pablo Stanley | CC0 1.0 (domaine public) |
| `ecran-apprenants.webp` | Capture de Shwo avec les données de démonstration | Propre au projet |

Licence des six portraits lue sur leur page source le 24 décembre 2026 : « Free to use under the Unsplash License », sans
badge Unsplash+. Tous les visages du défilé sont des photos ; les dessins servent aux exemples.

La page montre aussi `groupe-lagos`, `amphitheatre`, `tutorat-lagos` et `participation-lagos` en entier.

Une vraie personne y illustre un cours ou un salut, rien d'autre : jamais de nom, de dette ni de témoignage à côté de sa
photo. La licence Unsplash ne permet pas de laisser croire qu'elle recommande Shwo. Les exemples avec un nom ou un montant
utilisent les dessins.

## Photos des fiches

Le visage d'un apprenant ou d'un membre du personnel, le logo d'un examen et la couverture d'un document s'ajoutent
dans leur formulaire. Le champ est toujours facultatif. Les règles sont celles du logo du centre : PNG, JPEG ou WebP,
500 × 500 pixels au moins, 1 Mo au plus (une photo plus lourde est réduite par le navigateur avant l'envoi).
Ces images vivent dans la base (table `photos`), pas dans le dépôt.

Sur tous les écrans, le composant `<shwo-visage>` montre la photo d'une personne ou, à défaut, ses initiales. Les photos
du personnel ne sont visibles que par la direction : une secrétaire voit les initiales.

## Images de démonstration

Rangées dans `scripts/images-demo/` et importées par `scripts/donnees-demo.ps1`.

| Fichiers | Origine | Licence |
| --- | --- | --- |
| `visage-*.webp` | Dessins [Open Peeps](https://www.openpeeps.com/) de Pablo Stanley, assemblés avec [DiceBear](https://www.npmjs.com/package/@dicebear/open-peeps) | CC0 1.0 (domaine public) |
| `examen-*.webp` | Emblèmes neutres dessinés pour Shwo | Propres au projet |
| `document-*.webp` | Couvertures inventées, dessinées pour Shwo | Propres au projet |

Jamais ici :
- la photo d'une vraie personne : une fiche de démonstration lui prêterait un nom, un numéro et des dettes ;
- le logo officiel d'un examen ou la couverture d'un manuel du commerce : ils appartiennent à leurs éditeurs.
  Le [guide de marque IELTS du British Council](https://www.britishcouncil.vn/sites/default/files/ielts_registration_partner_brand_guidelines_overview_-_march_2025.pdf),
  par exemple, réserve son logo aux centres d'inscription, après accord, et l'interdit sur la promotion de cours d'anglais.
  Un centre qui a cet accord importe le logo lui-même, depuis la fiche de l'examen.
