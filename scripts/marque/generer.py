"""Génère les fichiers de la marque Shwo (logo, favicon, icônes d'application) dans web/public/.

Une seule source de vérité : la géométrie de l'icône et la palette ci-dessous. Le nom « Shwo » est
vectorisé depuis Plus Jakarta Sans (graisse 800) : les SVG s'affichent pareil sans la police installée.

Prérequis : pip install fonttools brotli cairosvg pillow, puis `npm ci` dans web/ (pour la police).
Lancement, depuis la racine du dépôt : python scripts/marque/generer.py
"""
from io import BytesIO
from pathlib import Path

import cairosvg
from fontTools.pens.boundsPen import BoundsPen
from fontTools.pens.svgPathPen import SVGPathPen
from fontTools.pens.transformPen import TransformPen
from fontTools.ttLib import TTFont
from fontTools.varLib import instancer
from PIL import Image

RACINE = Path(__file__).resolve().parents[2]
PUBLIC = RACINE / "web" / "public"
MARQUE = PUBLIC / "marque"
POLICE = RACINE / "web/node_modules/@fontsource-variable/plus-jakarta-sans/files/plus-jakarta-sans-latin-wght-normal.woff2"

# ─── La palette tirée du logo ────────────────────────────────────────────────────────────────
VIOLET_700 = "#3f1d82"  # le coin haut gauche de l'icône
VIOLET_500 = "#6439d2"  # le cœur du dégradé
VIOLET_200 = "#ddd1f9"  # le coin bas droit, lavande
NUIT = "#1c1236"        # le fond de marque sombre
BLANC = "#ffffff"

# ─── L'icône, sur une grille de 120 ─────────────────────────────────────────────────────────
# Deux bulles de dialogue de 44 × 44 qui se chevauchent : un cercle dont un coin reste carré, la queue.
# La bulle de devant (blanche) parle vers le bas à gauche, celle de derrière (voilée) lui répond.
BULLE_AVANT = "M24 76V54a22 22 0 0 1 44 0a22 22 0 0 1-22 22Z"
BULLE_ARRIERE = "M96 88V66a22 22 0 0 0-44 0a22 22 0 0 0 22 22Z"
RAYON = 28  # rayon du carré arrondi (≈ 23 % du côté, comme une icône d'application)


def degrade(id_: str) -> str:
    return (
        f'<linearGradient id="{id_}" x1="30" y1="0" x2="90" y2="120" gradientUnits="userSpaceOnUse">'
        f'<stop offset="0" stop-color="{VIOLET_700}"/><stop offset=".55" stop-color="{VIOLET_500}"/>'
        f'<stop offset="1" stop-color="{VIOLET_200}"/></linearGradient>'
    )


def bulles(avant: str = BLANC, arriere: str = BLANC, opacite: float = 0.6) -> str:
    return (
        f'<path d="{BULLE_ARRIERE}" fill="{arriere}" fill-opacity="{opacite}"/>'
        f'<path d="{BULLE_AVANT}" fill="{avant}"/>'
    )


def icone(rayon: int = RAYON, marge: float = 0) -> str:
    """L'icône couleur. `marge` réduit les bulles (icône « maskable » d'Android : zone sûre de 80 %)."""
    echelle = 1 - marge
    decalage = 60 * marge
    return (
        f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 120 120">'
        f"<defs>{degrade('shwo-degrade')}</defs>"
        f'<rect width="120" height="120" rx="{rayon}" fill="url(#shwo-degrade)"/>'
        f'<g transform="translate({decalage} {decalage}) scale({echelle})">{bulles()}</g></svg>'
    )


def icone_mono(couleur: str) -> str:
    """Les bulles seules, d'une couleur : tampon, reçu imprimé, gravure. La bulle de derrière est évidée."""
    return (
        f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="20 28 80 64">'
        f'<path d="{BULLE_ARRIERE}" fill="none" stroke="{couleur}" stroke-width="6"/>'
        f'<path d="{BULLE_AVANT}" fill="{couleur}"/></svg>'
    )


def nom_vectorise() -> tuple[str, float, float]:
    """Le mot « Shwo » en chemins SVG, Plus Jakarta Sans 800, ramené à une hauteur de capitale de 1."""
    police = TTFont(POLICE)
    police = instancer.instantiateVariableFont(police, {"wght": 800})
    glyphes = police.getGlyphSet()
    cmap = police.getBestCmap()
    capitale = police["OS/2"].sCapHeight
    approche = -0.02 * police["head"].unitsPerEm  # interlettrage serré, comme dans l'application
    stylo = SVGPathPen(glyphes)
    x = 0.0
    for lettre in "Shwo":
        nom = cmap[ord(lettre)]
        glyphes[nom].draw(TransformPen(stylo, (1, 0, 0, -1, x, capitale)))
        x += glyphes[nom].width + approche
    bornes = BoundsPen(glyphes)
    x = 0.0
    for lettre in "Shwo":
        nom = cmap[ord(lettre)]
        glyphes[nom].draw(TransformPen(bornes, (1, 0, 0, 1, x, 0)))
        x += glyphes[nom].width + approche
    _, _, xmax, _ = bornes.bounds
    return stylo.getCommands(), capitale, xmax


def logo(couleur_nom: str) -> str:
    """L'icône puis le nom, alignés : la hauteur de capitale fait 46 % de l'icône."""
    chemin, capitale, largeur = nom_vectorise()
    echelle = 120 * 0.46 / capitale
    x_nom = 120 + 30
    y_nom = (120 - capitale * echelle) / 2
    largeur_totale = x_nom + largeur * echelle + 2
    return (
        f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {largeur_totale:.0f} 120">'
        f"<defs>{degrade('shwo-degrade')}</defs>"
        f'<rect width="120" height="120" rx="{RAYON}" fill="url(#shwo-degrade)"/>{bulles()}'
        f'<path transform="translate({x_nom} {y_nom:.2f}) scale({echelle:.5f})" d="{chemin}" fill="{couleur_nom}"/></svg>'
    )


def png(svg: str, taille: int, fond: str | None = None) -> Image.Image:
    donnees = cairosvg.svg2png(bytestring=svg.encode(), output_width=taille, output_height=taille, background_color=fond)
    return Image.open(BytesIO(donnees)).convert("RGBA")


def ecrire(chemin: Path, contenu: str) -> None:
    chemin.parent.mkdir(parents=True, exist_ok=True)
    chemin.write_text(contenu + "\n", encoding="utf-8")
    print("écrit", chemin.relative_to(RACINE))


def main() -> None:
    ecrire(MARQUE / "icone.svg", icone())
    ecrire(MARQUE / "icone-mono-violet.svg", icone_mono(VIOLET_500))
    ecrire(MARQUE / "icone-mono-blanc.svg", icone_mono(BLANC))
    ecrire(MARQUE / "logo-clair.svg", logo(NUIT))   # sur fond clair
    ecrire(MARQUE / "logo-sombre.svg", logo(BLANC))  # sur fond sombre

    # Favicon : SVG pour les navigateurs récents, ICO multi-tailles pour les autres.
    ecrire(PUBLIC / "favicon.svg", icone())
    petite = icone(rayon=30)
    png(petite, 256).save(PUBLIC / "favicon.ico", sizes=[(16, 16), (32, 32), (48, 48)])
    print("écrit web/public/favicon.ico")

    # Icônes d'application : iOS remplit lui-même les coins, donc un carré plein sans arrondi.
    png(icone(rayon=0), 180).save(PUBLIC / "apple-touch-icon.png")
    for taille in (192, 512):
        png(icone(), taille).save(PUBLIC / f"icone-{taille}.png")
    png(icone(rayon=0, marge=0.2), 512).save(PUBLIC / "icone-maskable-512.png")
    print("écrit apple-touch-icon.png, icone-192.png, icone-512.png, icone-maskable-512.png")


if __name__ == "__main__":
    main()
