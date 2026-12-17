"""Bake the academy's distant archipelago from three closed, triangulated mountain ranges."""
from math import cos, pi, sin, sqrt
from pathlib import Path

from PIL import Image, ImageDraw

WIDTH, HEIGHT = 2048, 256
SUPERSAMPLE = 3
RANGES = (
    # Distance, relief, sunlit stone, rock in shadow, snow and air at the foot.
    (1.00, .86, (169, 188, 205), (132, 154, 185), (218, 226, 231), (189, 211, 217)),
    (.79, 1.04, (155, 174, 186), (101, 134, 159), (231, 227, 212), (165, 197, 202)),
    (.58, .63, (122, 162, 154), (80, 127, 137), (194, 203, 177), (154, 193, 190)),
)
# Bearing, half-width and height of each characteristic summit around the archipelago.
PEAKS = ((.016,.050,.19),(.087,.029,.13),(.171,.069,.22),(.215,.019,.18),
         (.315,.043,.14),(.405,.073,.23),(.446,.024,.18),(.57,.055,.09),
         (.661,.061,.24),(.704,.027,.18),(.794,.060,.13),(.90,.037,.23),(.94,.023,.15))


def mix(a, b, t):
    t = min(1, max(0, t))
    return tuple(x + (y - x) * t for x, y in zip(a, b))


def ridge(u, layer):
    # The saddle between each pair stays visible even after mipmapping.
    shift = (.027, 0, -.042)[layer]
    crest = 0
    for i, (center, width, height) in enumerate(PEAKS):
        delta = (u - center - shift + .5) % 1 - .5
        width *= 1 + .19 * sin(i * 2.4 + layer)
        spine = max(0, 1 - abs(delta) / (width * (1.19 if delta < 0 else .88)))
        crest = max(crest, height * spine ** .82)
    a = u * 2 * pi
    broken = .010 * sin(19*a + layer) + .006 * sin(43*a + layer*1.7) + .0025 * sin(99*a)
    return (crest + broken) * RANGES[layer][1] + (.044, .015, -.020)[layer]


def vertex(col, row, layer):
    columns, rows = 420, 14
    i = col % columns
    t = row / rows
    u = (col + .32 * sin(i*2.07 + row*1.59 + layer)) / columns
    a = (u % 1) * 2 * pi
    flank = (1-t) ** 1.38
    gully = sin(33*a + 1.7*sin(6*a) + 3*t) + .45*sin(71*a + 4*t)
    h = ridge(u, layer) * flank - .115*t + gully * .022 * sin(pi*t)
    distance = RANGES[layer][0] * (1 - .29*t)
    return u, h, (distance*sin(a), h*distance, distance*cos(a))


def paint():
    w, h = WIDTH*SUPERSAMPLE, HEIGHT*SUPERSAMPLE
    image = Image.new("RGBA", (w, h))
    draw = ImageDraw.Draw(image)
    for layer, (_, _, light, shade, snow, mist) in enumerate(RANGES):
        rows = [[vertex(i, j, layer) for i in range(-1, 422)] for j in range(15)]
        for j in range(14):
            for i in range(422):
                a,b = rows[j][i:i+2]
                c,d = rows[j+1][i:i+2]
                for tri in (((a,b,c),(c,b,d)) if (i+j)%2 else ((a,b,d),(a,d,c))):
                    (p,q,r) = (v[2] for v in tri)
                    e = [q[k]-p[k] for k in range(3)]
                    f = [r[k]-p[k] for k in range(3)]
                    nx,ny,nz = e[1]*f[2]-e[2]*f[1],e[2]*f[0]-e[0]*f[2],e[0]*f[1]-e[1]*f[0]
                    length = max(1e-8, sqrt(nx*nx + ny*ny + nz*nz))
                    if ny < 0: length = -length
                    nx,ny,nz = nx/length,ny/length,nz/length
                    sun = max(0, -.52*nx + .60*ny - .61*nz)
                    y = sum(v[1] for v in tri)/3
                    tone = mix(shade, light, .12 + .84*sun)
                    snowline = (.15, .145, .28)[layer] + .022*sin(2*pi*(i%420)/420*11) + .038*(1-ny)
                    if y > snowline:
                        tone = mix(tone, mix((170,188,207),snow,sun), min(1,(y-snowline)*65))
                    # Valleys disappear slowly into sea mist instead of ending at a hard seam.
                    tone = mix(tone, mist, .79*min(1,max(0,(.062-y)/.152)))
                    alpha = round(255 * min(1, max(0, (y+.111)/.067)))
                    points = [(round(v[0]*w), round((.32-v[1])/.51*h)) for v in tri]
                    if alpha:
                        draw.polygon(points, fill=(*map(round,tone),alpha))
    return image.resize((WIDTH,HEIGHT),Image.Resampling.LANCZOS)


if __name__ == "__main__":
    dest = Path(__file__).resolve().parents[1] / "Assets/Lumen/Resources/Textures/ArchipelagoHorizon.png"
    paint().save(dest, optimize=True)
