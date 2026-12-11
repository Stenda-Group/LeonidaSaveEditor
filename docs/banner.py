# Bannière du README de Leonida Save Editor, au design de l'app (écran d'accueil).
# Textes en tracés : GitHub affiche le SVG comme une image, sans police embarquée.
import sys
from fontTools.ttLib import TTFont
from fontTools.pens.svgPathPen import SVGPathPen
from fontTools.pens.transformPen import TransformPen
from fontTools.varLib.instancer import instantiateVariableFont

fonts, sortie = sys.argv[1], sys.argv[2]
W, H = 1280, 400


def trace(font, texte, taille, espacement=0.0):
    """Chemin SVG du texte, origine à gauche sur la ligne de base ; rend (d, largeur)."""
    gs = font.getGlyphSet()
    cmap = font.getBestCmap()
    k = taille / font['head'].unitsPerEm
    pen = SVGPathPen(gs)
    x = 0.0
    for i, c in enumerate(texte):
        nom = cmap[ord(c)]
        gs[nom].draw(TransformPen(pen, (k, 0, 0, -k, x, 0)))
        x += gs[nom].width * k + (espacement * taille if i < len(texte) - 1 else 0)
    return pen.getCommands(), x


script = TTFont(fonts + '/Yellowtail.ttf')
oswald = instantiateVariableFont(TTFont(fonts + '/Oswald.ttf'), {'wght': 500})

d_titre, l_titre = trace(script, 'Leonida', 150)
d_sous, l_sous = trace(oswald, 'SAVE EDITOR', 24, 0.7)

cx = W / 2
# Rayures du soleil (même masque que .soleil de app.css, en fractions de sa hauteur).
R, sy = 230, 372           # rayon et centre du soleil
# Rayures dans la partie visible du soleil, de plus en plus larges vers la mer (comme dans l'app).
raies = [(290, 3), (305, 5), (320, 7), (335, 9)]
masque = ''.join(f'<rect x="0" y="{y}" width="{W}" height="{h}" fill="#000"/>' for y, h in raies)
etoiles = [(12, 18, 1), (28, 8, 1), (44, 22, 1.5), (63, 12, 1), (78, 26, 1), (88, 6, 1.5), (6, 34, 1), (54, 4, 1),
           (36, 36, 1), (94, 32, 1), (20, 44, 1), (71, 40, 1.2), (84, 48, 1), (3, 10, 1.2)]
svg_etoiles = ''.join(f'<circle cx="{x * W / 100:.0f}" cy="{y * H / 100 * .7:.0f}" r="{r}"/>' for x, y, r in etoiles)

palme = 'M0 0 C 60 -30 130 -20 190 25 C 130 0 70 0 0 6Z'
palmier = ('<path d="M-6 600 C -2 450 10 300 40 170 L 50 172 C 22 300 12 450 10 600Z"/><g transform="translate(45 170)">'
           + ''.join(f'<path d="{palme}" transform="{t}"/>' for t in
                     ['rotate(-20)', 'rotate(25)', 'rotate(70) scale(.8)', 'scale(-1 1) rotate(-15)',
                      'scale(-1 1) rotate(30)', 'scale(-1 1) rotate(-55) scale(.75)'])
           + '</g>')

ty = 222                    # ligne de base du titre
sous_y = 276
trait = 90

svg = f'''<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {W} {H}" width="{W}" height="{H}" role="img" aria-label="Leonida Save Editor">
  <!-- Bannière du README : le décor et le titre de l'écran d'accueil de l'app (refaite par : py docs/banner.py wwwroot/fonts docs/banner.svg). -->
  <style>
    .etoiles {{ animation: scintille 5s ease-in-out infinite alternate; }}
    @keyframes scintille {{ to {{ opacity: .25; }} }}
    .halo {{ animation: pulse 7s ease-in-out infinite alternate; }}
    @keyframes pulse {{ to {{ opacity: 1; }} }}
    .neon {{ animation: neon 5s ease-in-out infinite; }}
    @keyframes neon {{ 0%, 46%, 48%, 51%, 100% {{ opacity: 1; }} 47% {{ opacity: .78; }} 50% {{ opacity: .85; }} }}
    .vague {{ animation: vague 4s ease-in-out infinite; transform-box: fill-box; transform-origin: center; }}
    @keyframes vague {{ 50% {{ transform: scaleX(1.25); opacity: .35; }} }}
    .p {{ transform-box: fill-box; transform-origin: 50% 100%; animation: balance 7s ease-in-out infinite alternate; }}
    .p2 {{ animation-duration: 9s; animation-delay: -2s; }} .p3 {{ animation-duration: 8s; animation-delay: -4s; }}
    @keyframes balance {{ from {{ transform: rotate(-1.2deg); }} to {{ transform: rotate(1.4deg); }} }}
  </style>
  <defs>
    <linearGradient id="ciel" x1="0" y1="0" x2="0" y2="1">
      <stop offset="0" stop-color="#0d0818"/><stop offset=".38" stop-color="#2a1145"/><stop offset=".6" stop-color="#6a1d5e"/>
      <stop offset=".74" stop-color="#c2335f"/><stop offset=".86" stop-color="#ff7a45"/><stop offset="1" stop-color="#ffb35c"/>
    </linearGradient>
    <radialGradient id="lueur" cx=".5" cy=".85" r=".6"><stop offset="0" stop-color="#ff8a3d" stop-opacity=".5"/><stop offset="1" stop-color="#ff3d8b" stop-opacity="0"/></radialGradient>
    <linearGradient id="soleil" gradientUnits="userSpaceOnUse" x1="0" y1="{sy - R}" x2="0" y2="{H - 54}">
      <stop offset="0" stop-color="#ffe08a"/><stop offset=".4" stop-color="#ffb04a"/><stop offset=".78" stop-color="#ff5a7a"/><stop offset="1" stop-color="#ff3d8b"/>
    </linearGradient>
    <mask id="raies"><rect width="{W}" height="{H}" fill="#fff"/>{masque}</mask>
    <filter id="flou" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="40"/></filter>
    <linearGradient id="mer" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#3a1250"/><stop offset=".6" stop-color="#1a0b2a"/><stop offset="1" stop-color="#0e0717"/></linearGradient>
    <linearGradient id="reflet" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#ffbe78" stop-opacity="0"/><stop offset=".5" stop-color="#ffbe78" stop-opacity=".85"/><stop offset="1" stop-color="#ffbe78" stop-opacity="0"/></linearGradient>
    <linearGradient id="chrome" x1="0" y1="0" x2="0" y2="1">
      <stop offset="0" stop-color="#ffffff"/><stop offset=".38" stop-color="#ffe9d2"/><stop offset=".62" stop-color="#ff9f6e"/><stop offset="1" stop-color="#ff3d8b"/>
    </linearGradient>
    <linearGradient id="degrade" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#ff3d8b"/><stop offset=".55" stop-color="#ff8a3d"/><stop offset="1" stop-color="#ffd166"/></linearGradient>
    <filter id="neon" x="-20%" y="-40%" width="140%" height="180%">
      <feGaussianBlur in="SourceAlpha" stdDeviation="9" result="b1"/><feFlood flood-color="#ff3d8b" flood-opacity=".8"/><feComposite in2="b1" operator="in" result="g1"/>
      <feGaussianBlur in="SourceAlpha" stdDeviation="2" result="b2"/><feFlood flood-color="#fff" flood-opacity=".55"/><feComposite in2="b2" operator="in" result="g2"/>
      <feMerge><feMergeNode in="g1"/><feMergeNode in="g2"/><feMergeNode in="SourceGraphic"/></feMerge>
    </filter>
    <filter id="lueur-or" x="-20%" y="-100%" width="140%" height="300%">
      <feGaussianBlur in="SourceAlpha" stdDeviation="5" result="b"/><feFlood flood-color="#ff8a3d" flood-opacity=".8"/><feComposite in2="b" operator="in" result="g"/>
      <feMerge><feMergeNode in="g"/><feMergeNode in="SourceGraphic"/></feMerge>
    </filter>
  </defs>

  <rect width="{W}" height="{H}" fill="url(#ciel)"/>
  <rect width="{W}" height="{H}" fill="url(#lueur)"/>
  <g class="etoiles" fill="#fff" opacity=".7">{svg_etoiles}</g>

  <circle class="halo" cx="{cx}" cy="{sy}" r="{R + 20}" fill="#ff6a5a" opacity=".55" filter="url(#flou)"/>
  <circle cx="{cx}" cy="{sy}" r="{R}" fill="url(#soleil)" mask="url(#raies)"/>

  <rect y="{H - 54}" width="{W}" height="54" fill="url(#mer)"/>
  <rect y="{H - 54}" width="{W}" height="1" fill="#ffaa78" opacity=".5"/>
  <g fill="url(#reflet)">
    <rect class="vague" x="{cx - 200}" y="{H - 48}" width="400" height="3" rx="1.5"/>
    <rect class="vague" x="{cx - 150}" y="{H - 38}" width="300" height="3" rx="1.5" style="animation-delay:-1.4s" opacity=".7"/>
    <rect class="vague" x="{cx - 110}" y="{H - 26}" width="220" height="3" rx="1.5" style="animation-delay:-2.8s" opacity=".5"/>
    <rect class="vague" x="{cx - 60}" y="{H - 14}" width="120" height="2" rx="1" style="animation-delay:-.7s" opacity=".35"/>
  </g>

  <g fill="#0b0613">
    <g class="p"><g transform="translate(40 {H - 380}) scale(.62)">{palmier}</g></g>
    <g class="p p2"><g transform="translate(170 {H - 270}) scale(.45)">{palmier}</g></g>
    <g class="p p3"><g transform="translate({W - 40} {H - 395}) scale(-.65 .65)">{palmier}</g></g>
    <g class="p p2"><g transform="translate({W - 175} {H - 260}) scale(-.42 .42)">{palmier}</g></g>
  </g>

  <g class="neon" filter="url(#neon)">
    <path d="{d_titre}" fill="url(#chrome)" transform="rotate(-4 {cx} {ty - 40}) translate({cx - l_titre / 2:.1f} {ty})"/>
  </g>
  <g filter="url(#lueur-or)">
    <path d="{d_sous}" fill="#ffe2c4" transform="translate({cx - l_sous / 2:.1f} {sous_y})"/>
    <rect x="{cx - l_sous / 2 - 18 - trait:.1f}" y="{sous_y - 10}" width="{trait}" height="2" rx="1" fill="url(#degrade)" transform="rotate(180 {cx - l_sous / 2 - 18 - trait / 2:.1f} {sous_y - 9})"/>
    <rect x="{cx + l_sous / 2 + 18:.1f}" y="{sous_y - 10}" width="{trait}" height="2" rx="1" fill="url(#degrade)"/>
  </g>
</svg>
'''
open(sortie, 'w', encoding='utf-8', newline='\n').write(svg)
print(len(svg), 'octets ; titre', round(l_titre), 'px ; sous-titre', round(l_sous), 'px')
