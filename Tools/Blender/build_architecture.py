"""Arquitectura del Mundo 1: piedra clara, arcos apuntados, óculos y relieves de huellas."""
import math
import sys

from kit_lib import *  # noqa: F401,F403
import kit_lib as K


def pilar_alto():
    p = Part(11)
    column(p, 0, 0, 0, 0.42, 5.2, drums=6)
    p.to_object("Pilar_Alto")
    export("Pilar_Alto")


def pilar_roto():
    p = Part(12)
    column(p, 0, 0, 0, 0.42, 3.4, drums=5, broken=True)
    p.box((0.9, 0.5, 0.2), (0.75, 0.75, 0.42), STONE_DK, rot=(0.2, 0.1, 0.7), jitter=0.05)
    p.to_object("Pilar_Roto")
    export("Pilar_Roto")


def muro_a():
    p = Part(13)
    masonry_wall(p, 6, 4.2, 0.7, hole=lambda x, z: (x * x + (z - 2.6) ** 2) < 0.95)
    p.cyl((0, 0, 2.6), 1.05, 1.05, 0.82, GOLD, seg=14, rot=Matrix.Rotation(math.pi / 2, 4, "X"), emission=0.0) if False else None
    p.box((0, 0, 4.32), (6.2, 0.9, 0.24), STONE_DK)
    p.to_object("Muro_Oculo")
    export("Muro_Oculo")


def muro_b():
    p = Part(14)
    masonry_wall(p, 6, 4.2, 0.7, broken=lambda x: 1.6 + 2.2 * abs(math.sin(x * 0.9 + 1.1)))
    p.to_object("Muro_Roto")
    export("Muro_Roto")


def muro_c():
    """Muro macizo del laberinto del Archivo (4 m), con una franja dorada."""
    p = Part(15)
    masonry_wall(p, 4, 3.8, 0.8)
    p.box((0, 0, 3.92), (4.1, 1.0, 0.22), STONE_DK)
    p.box((0, -0.43, 2.1), (3.2, 0.05, 0.1), GOLD, emission=0.5)
    p.box((0, 0.43, 2.1), (3.2, 0.05, 0.1), GOLD, emission=0.5)
    p.to_object("Muro_Laberinto")
    export("Muro_Laberinto")


def arco():
    p = Part(16)
    for s in (-1, 1):
        masonry_wall(p, 1.2, 3.6, 1.0, center=(s * 2.1, 0, 0))
    arch(p, 3.4, 3.5, 2.4, 1.0)
    p.to_object("Arco_Ojival")
    export("Arco_Ojival")


def arco_roto():
    """Hito lejano: gran arco roto con solo una mitad."""
    p = Part(17)
    masonry_wall(p, 3, 15, 2.6, center=(-7.5, 0, 0), block=(1.5, 0.9))
    masonry_wall(p, 3, 8, 2.6, center=(7.5, 0, 0), block=(1.5, 0.9), broken=lambda x: 5 + x)
    pts = ogive_points(12, 8, 8)
    for i in range(5):
        a, b = pts[i], pts[i + 1]
        ang = math.atan2(b[1] - a[1], b[0] - a[0])
        p.box((-(a[0] + b[0]) * 0.5, 0, 15 + (a[1] + b[1]) * 0.5), (math.dist(a, b) + 0.2, 2.6, 1.5), STONE, rot=(0, ang, 0), jitter=0.04)
    p.to_object("Hito_Arco_Roto")
    export("Hito_Arco_Roto")


def escalera():
    p = Part(18)
    for i in range(10):
        p.box((0, i * 0.38 + 0.19, i * 0.2 + 0.1 - 0.5 * 0.2 * 0), (3, 0.4, 0.2 + i * 0.2), STONE if i % 2 else STONE_LT, jitter=0.012)
    p.box((1.62, 1.9, 1.1), (0.28, 3.9, 2.3), STONE_DK)
    p.box((-1.62, 1.9, 1.1), (0.28, 3.9, 2.3), STONE_DK)
    p.to_object("Escalera")
    export("Escalera")


def losas():
    """Suelo de 8 x 8 m: teselas hexagonales de nácar sobre un lecho de luz."""
    p = Part(19)
    p.box((0, 0, -0.13), (8.0, 8.0, 0.2), GOLD, emission=0.55, vary=0)
    # Hexágonos con vértice en X: columnas cada 1,5 r y filas cada raíz de 3 por r, con la junta justa para la luz.
    r, col = 0.8, 0
    x = -3.6
    while x <= 3.9:
        y = -3.7 + (0.69 if col % 2 else 0)
        while y <= 3.9:
            c = STONE_LT if p.rnd.random() > 0.35 else STONE
            p.cyl((x, y, -0.14), r * 0.95, r * 0.93, 0.14, c, seg=6, vary=0.015)
            y += 1.386
        x += 1.2
        col += 1
    p.to_object("Losas")
    export("Losas")


def puente():
    """Tramo de puente de 8 m con pretiles, sobre un arco inferior."""
    p = Part(20)
    for i in range(8):
        p.box((0, i + 0.5 - 4, -0.15), (3.2, 0.96, 0.3), STONE_LT if i % 2 else STONE, jitter=0.012)
    for s in (-1, 1):
        for i in range(8):
            if p.rnd.random() < 0.82:
                p.box((s * 1.72, i + 0.5 - 4, 0.28), (0.28, 0.9, 0.58), STONE_DK, jitter=0.02)
    pts = ogive_points(8, 2.2, 6)
    for sgn in (1, -1):
        for i in range(6):
            a, b = pts[i], pts[i + 1]
            ang = math.atan2(b[1] - a[1], b[0] - a[0])
            p.box((0, sgn * (a[0] + b[0]) * 0.5, -2.5 + (a[1] + b[1]) * 0.5), (2.8, math.dist(a, b) + 0.1, 0.7), STONE_DK, rot=(ang * sgn, 0, 0), jitter=0.02)
    p.to_object("Puente_Tramo")
    export("Puente_Tramo")


def tablon():
    """Losa suelta de puente, para los puentes que se reconstruyen."""
    p = Part(21)
    p.box((0, 0, -0.12), (3.0, 1.0, 0.26), STONE_LT, vary=0.02)
    for s in (-1, 1):
        p.box((s * 1.42, 0, -0.03), (0.09, 1.0, 0.1), GOLD, emission=1.1, vary=0)
    p.cyl((0, 0, -0.5), 0.05, 0.5, 0.25, CRYSTAL, seg=6, emission=0.6)
    p.to_object("Losa_Puente")
    export("Losa_Puente")


def round_tower(p, radius, height, block=(1.1, 0.6), taper=0.0, skip=None, flare=0.0, helix=True):
    """Torre lisa de nácar, con una espiral de luz que la recorre."""
    rows = int(height / block[1])
    for r in range(rows):
        z = (r + 0.5) * block[1]
        rad = radius * (1.0 - taper * z / height) + flare * math.exp(-z / 2.4)
        n = max(14, int(math.tau * rad / block[0]))
        for i in range(n):
            a = i / n * math.tau
            if skip and skip(a, z):
                continue
            x, y = math.cos(a) * rad, math.sin(a) * rad
            p.box((x, y, z), (0.62, math.tau * rad / n + 0.05, block[1] + 0.02), STONE, rot=(0, 0, a), vary=0.012)
        if helix:
            a = z * 0.62
            if not (skip and skip(a % math.tau, z)):
                p.box((math.cos(a) * (rad + 0.31), math.sin(a) * (rad + 0.31), z), (0.05, 0.42, block[1] + 0.06), GOLD, rot=(0, 0, a), emission=1.0, vary=0)


def torre_archivo():
    """Torre del Archivo: hito central, con ventana iluminada y corona."""
    p = Part(22)
    window = lambda a, z: abs(((a - 4.71) + math.pi) % math.tau - math.pi) < 0.34 and 15 < z < 18.6
    door = lambda a, z: abs(((a - 4.71) + math.pi) % math.tau - math.pi) < 0.36 and z < 3.2
    round_tower(p, 4.6, 24, skip=lambda a, z: window(a, z) or door(a, z), flare=0.5)
    p.cyl((0, 0, 0), 5.6, 5.3, 0.22, STONE_DK, seg=18)
    p.cyl((0, 0, 24), 5.3, 5.4, 0.5, STONE_DK, seg=18)
    for i in range(12):
        a = i / 12 * math.tau
        p.box((math.cos(a) * 5, math.sin(a) * 5, 25.0), (0.8, 0.8, 0.9), STONE, rot=(0, 0, a))
    p.cyl((0, 0, 24.5), 3.6, 0.2, 6.5, GOLD, seg=10, emission=0.12)
    p.cyl((0, -4.25, 15), 1.5, 1.5, 0.4, GOLD, seg=4) if False else None
    p.box((0, -4.7, 18.8), (1.9, 0.5, 0.25), GOLD, emission=0.6)
    p.box((0, -4.7, 14.8), (2.1, 1.1, 0.25), STONE_DK)
    p.to_object("Torre_Archivo")
    export("Torre_Archivo")


def campanario():
    """Campanario del Viento: torre esbelta y abierta."""
    p = Part(23)
    for x, y in ((-2, -2), (2, -2), (2, 2), (-2, 2)):
        masonry_wall(p, 1.1, 13, 1.1, center=(x, y, 0), block=(1.1, 0.55))
    for ang, off in ((0, (0, -2.0)), (0, (0, 2.0))):
        arch(p, 2.8, 9.8, 1.7, 0.7, center=(0, off[1], 0), color=STONE_LT)
    for z in (5, 9.4):
        p.box((0, 0, z), (5.4, 5.4, 0.35), STONE_DK)
    p.box((0, 0, 13.2), (5.8, 5.8, 0.4), STONE_DK)
    p.cyl((0, 0, 13.4), 3.6, 0.1, 6, CRYSTAL, seg=4, emission=0.08)
    p.to_object("Campanario")
    export("Campanario")


def faro():
    """Faro de las Huellas: fuste cónico, rampa exterior en espiral y terraza."""
    p = Part(24)
    H, R0, R1 = 46.0, 11.0, 7.0
    p.cyl((0, 0, 0), R0, R1, H, STONE, seg=48, vary=0.01)
    # Bandas doradas.
    for z in (12, 24, 36):
        rad = R0 + (R1 - R0) * z / H + 0.3
        p.cyl((0, 0, z), rad, rad - 0.05, 0.3, GOLD, seg=28, emission=0.35)
    p.cyl((0, 0, 0), R0 + 1.0, R0 + 0.8, 0.22, STONE_DK, seg=28)
    p.to_object("Faro_Fuste")

    # Terraza: suelo circular, pretil con aberturas y linterna.
    t = Part(25)
    # Suelo por sectores, con una abertura donde llega la rampa (último tramo antes de a = 3*pi).
    bm = t.bm
    segs = 48
    arrive = math.pi
    for i in range(segs):
        a0, a1 = i / segs * math.tau, (i + 1) / segs * math.tau
        mid = (a0 + a1) * 0.5
        gap = ((arrive - mid) % math.tau) < 1.0
        # La abertura solo interrumpe la franja por la que sube la rampa; el centro siempre tiene suelo.
        spans = [(0.4, 6.5), (11.0, 15.0)] if gap else [(0.4, 15.0)]
        for r_in, r_out in spans:
            ring = []
            for (a, r, z) in ((a0, r_in, H), (a1, r_in, H), (a1, r_out, H), (a0, r_out, H)):
                ring.append(bm.verts.new((math.cos(a) * r, math.sin(a) * r, z)))
            low = [bm.verts.new((v.co.x, v.co.y, H - 0.55)) for v in ring]
            faces = [bm.faces.new(ring)]
            for k in range(4):
                faces.append(bm.faces.new((ring[k], low[k], low[(k + 1) % 4], ring[(k + 1) % 4])))
            faces.append(bm.faces.new(list(reversed(low))))
            bm.normal_update()
            t.paint(faces, STONE_LT if i % 2 else STONE, vary=0.04)
    for i in range(32):
        a = i / 32 * math.tau
        if abs(((a - 1.57) + math.pi) % math.tau - math.pi) < 0.26:
            continue
        t.box((math.cos(a) * 14.6, math.sin(a) * 14.6, H + 0.55), (0.42, 2.7, 1.05), STONE, rot=(0, 0, a))
    t.to_object("Faro_Terraza")

    # Linterna: pedestal, costillas y cúpula apuntada.
    l = Part(26)
    l.cyl((0, 0, H + 0.2), 5.0, 4.4, 1.4, STONE, seg=20)
    l.cyl((0, 0, H + 1.6), 4.1, 4.1, 0.3, GOLD, seg=20, emission=0.3)
    for i in range(8):
        a = i / 8 * math.tau
        l.box((math.cos(a) * 3.9, math.sin(a) * 3.9, H + 4.4), (0.34, 0.34, 5.4), STONE_DK, rot=(0, 0, a))
    l.cyl((0, 0, H + 7.1), 4.6, 4.2, 0.4, STONE_DK, seg=20)
    l.cyl((0, 0, H + 7.5), 4.2, 0.15, 5.5, GOLD, seg=12, emission=0.2)
    l.to_object("Faro_Linterna")
    export("Faro")


def faro_rampa():
    """Rampa en espiral del faro: geometría transitable independiente (colisión limpia)."""
    p = Part(27)
    H, R0, R1 = 46.0, 11.0, 7.0
    turns, width = 1.75, 3.2
    steps = 150
    z0, z1 = 0.25, H
    ring_prev = None
    bm = p.bm
    for i in range(steps + 1):
        t = i / steps
        a = -math.pi / 2 + t * turns * math.tau
        z = z0 + (z1 - z0) * t
        inner = R0 + (R1 - R0) * z / H - 0.4
        outer = inner + width
        c, s = math.cos(a), math.sin(a)
        ring = [bm.verts.new((c * inner, s * inner, z)), bm.verts.new((c * outer, s * outer, z)),
                bm.verts.new((c * outer, s * outer, z - 0.5)), bm.verts.new((c * inner, s * inner, z - 0.5))]
        if ring_prev:
            faces = []
            for k in range(4):
                faces.append(bm.faces.new((ring_prev[k], ring_prev[(k + 1) % 4], ring[(k + 1) % 4], ring[k])))
            bm.normal_update()
            p.paint(faces, STONE_LT if (i // 3) % 2 else STONE, vary=0.03)
        ring_prev = ring
        if i % 6 == 3 and t < 0.985 and t > 0.01:
            p.box((c * (outer - 0.1), s * (outer - 0.1), z + 0.42), (0.3, 1.5, 0.85), STONE_DK, rot=(0, 0, a))
    p.to_object("Faro_Rampa")
    export("Faro_Rampa")


def espejo():
    """Espejo del rito: pie fijo y cabezal giratorio."""
    b = Part(28)
    b.cyl((0, 0, 0), 1.1, 0.9, 0.3, STONE_DK, seg=12)
    b.cyl((0, 0, 0.3), 0.32, 0.26, 1.3, STONE, seg=8)
    b.to_object("Espejo_Base")
    h = Part(29)
    h.box((0, 0, 1.75), (0.6, 0.3, 0.2), GOLD, emission=0.2)
    for s in (-1, 1):
        h.box((s * 0.8, 0, 2.5), (0.14, 0.22, 1.7), GOLD, emission=0.2)
    h.box((0, 0, 1.68), (1.75, 0.22, 0.14), GOLD, emission=0.2)
    h.cyl((0, -0.03, 2.5), 0.72, 0.72, 0.1, WHITE, seg=16, rot=Matrix.Rotation(math.pi / 2, 4, "X"), emission=0.9)
    h.to_object("Espejo_Cabezal", origin=(0, 0, 1.6))
    export("Espejo")


def brasero():
    p = Part(30)
    p.cyl((0, 0, 0), 0.62, 0.42, 0.2, STONE_DK, seg=10)
    p.cyl((0, 0, 0.2), 0.2, 0.17, 0.95, STONE, seg=8)
    p.cyl((0, 0, 1.15), 0.2, 0.68, 0.32, GOLD, seg=12, emission=0.15)
    p.to_object("Brasero")
    export("Brasero")


def santuario():
    """Piedra de Luz (checkpoint): monolito tallado con huella y núcleo."""
    p = Part(31)
    p.cyl((0, 0, 0), 1.25, 1.0, 0.25, STONE_DK, seg=10)
    p.box((0, 0, 1.25), (0.75, 0.42, 2.1), STONE, rot=(0, 0, 0.1), jitter=0.05)
    p.cyl((0, 0, 2.3), 0.42, 0.08, 0.5, STONE_DK, seg=4)
    paw(p, (0, -0.25, 1.5), 0.26)
    p.to_object("Piedra_Luz")
    export("Piedra_Luz")


def campana():
    p = Part(32)
    p.box((0, 0, 3.0), (1.9, 0.3, 0.26), STONE_DK)
    for s in (-1, 1):
        p.box((s * 0.85, 0, 1.5), (0.24, 0.3, 3.0), STONE, jitter=0.02)
    p.to_object("Campana_Soporte")
    b = Part(33)
    pts = [(0.5, 0), (0.46, 0.08), (0.34, 0.3), (0.3, 0.55), (0.24, 0.75), (0.1, 0.85), (0.0, 0.88)]
    for i in range(len(pts) - 1):
        r1, z1 = pts[i]
        r2, z2 = pts[i + 1]
        b.cyl((0, 0, 2.0 + z1), r1, r2, z2 - z1, GOLD, seg=12, emission=0.15)
    b.ico((0, 0, 1.98), 0.09, STONE_DK, sub=1)
    b.to_object("Campana_Cuerpo", origin=(0, 0, 2.86))
    export("Campana_Viento")


def mural():
    """Mural de los Tres Glifos: ojo cerrado, huella y ala, sin nombres."""
    p = Part(34)
    masonry_wall(p, 7, 4.2, 0.6, color=STONE_LT)
    p.box((0, -0.34, 2.2), (6.4, 0.08, 2.5), STONE_DK)
    # Ojo cerrado.
    for i in range(9):
        t = i / 8
        x = -2.15 + (t - 0.5) * 1.3
        p.box((x, -0.4, 2.45 - math.sin(t * math.pi) * 0.32), (0.2, 0.06, 0.09), GOLD, emission=1.4)
    for x in (-2.5, -2.15, -1.8):
        p.box((x, -0.4, 1.98), (0.06, 0.06, 0.24), GOLD, emission=1.4)
    # Huella.
    paw(p, (0, -0.4, 2.2), 0.5, emission=1.4)
    # Ala.
    for i in range(5):
        p.box((2.15 + i * 0.1 - 0.35, -0.4, 2.0 + i * 0.13), (0.14 + (4 - i) * 0.15 + 0.2, 0.06, 0.09), GOLD, rot=(0, 0.55, 0), emission=1.4)
    p.to_object("Mural_Glifos")
    export("Mural_Glifos")


def reloj():
    """Reloj de sol nocturno: disco con gnomon y tres marcas de la noche."""
    p = Part(35)
    p.cyl((0, 0, 0), 4.2, 4.0, 0.3, STONE_DK, seg=24)
    p.cyl((0, 0, 0.3), 3.8, 3.8, 0.08, STONE_LT, seg=24)
    p.box((0, 0.5, 1.0), (0.2, 2.0, 0.1), GOLD, rot=(0.6, 0, 0), emission=0.2)
    for ang, kind in ((2.4, 0), (1.57, 1), (0.74, 2)):
        c = (math.cos(ang) * 2.9, math.sin(ang) * 2.9, 0.42)
        if kind == 0:  # primera estrella: cuatro puntas
            p.box(c, (0.72, 0.1, 0.05), GOLD, emission=1.6)
            p.box(c, (0.1, 0.72, 0.05), GOLD, emission=1.6)
        elif kind == 1:  # luna alta: creciente
            for i in range(9):
                a = 0.5 + i / 8 * 5.3
                p.box((c[0] + math.cos(a) * 0.32, c[1] + math.sin(a) * 0.32, c[2]), (0.15, 0.15, 0.05), GOLD, emission=1.6)
        else:  # lucero: estrella con halo
            p.ico(c, 0.14, GOLD, sub=1, emission=1.8)
            for i in range(8):
                a = i / 8 * math.tau
                p.box((c[0] + math.cos(a) * 0.38, c[1] + math.sin(a) * 0.38, c[2]), (0.2, 0.05, 0.05), GOLD, rot=(0, 0, a), emission=1.6)
    p.to_object("Reloj_Noche")
    export("Reloj_Noche")


def glifo(name, seed, draw):
    p = Part(seed)
    p.box((0, 0, 0.55), (1.1, 0.18, 1.1), STONE_DK)
    draw(p)
    p.to_object(name)
    export(name)


def glifos():
    def ojo(p):
        for i in range(9):
            t = i / 8
            p.box(((t - 0.5) * 0.76, -0.12, 0.66 - math.sin(t * math.pi) * 0.2), (0.12, 0.06, 0.06), GOLD, emission=1.6)
        for x in (-0.22, 0, 0.22):
            p.box((x, -0.12, 0.38), (0.05, 0.06, 0.16), GOLD, emission=1.6)

    def huella(p):
        paw(p, (0, -0.12, 0.54), 0.3, emission=1.6)

    def ala(p):
        for i in range(5):
            p.box((i * 0.06 - 0.12, -0.12, 0.38 + i * 0.08), (0.1 + (4 - i) * 0.1 + 0.14, 0.06, 0.06), GOLD, rot=(0, 0.55, 0), emission=1.6)

    def perro(p):
        paw(p, (0, -0.12, 0.54), 0.36, color=(0.75, 0.9, 1.0), emission=2.2)

    glifo("Glifo_Espera", 40, ojo)
    glifo("Glifo_Vuelve", 41, huella)
    glifo("Glifo_Parte", 42, ala)
    glifo("Glifo_Busca", 43, perro)


def puerta():
    """Puerta del Umbral: gran arco con hoja de luz."""
    p = Part(44)
    for s in (-1, 1):
        masonry_wall(p, 2.2, 9, 1.8, center=(s * 4.6, 0, 0), block=(1.1, 0.75), color=STONE_LT)
        p.box((s * 3.42, -0.95, 4.5), (0.1, 0.1, 8.4), GOLD, emission=1.2)
    arch(p, 7, 8.8, 5.5, 1.8, n=8, color=STONE_LT)
    paw(p, (0, -1.0, 16.4), 0.9, emission=2.0)
    p.to_object("Puerta_Umbral")
    export("Puerta_Umbral")


def monolito():
    p = Part(45)
    p.box((0, 0, 7), (3.2, 2.2, 14), STONE_DK, rot=(0.03, 0.04, 0.2), jitter=0.3)
    p.box((0.2, 0, 15.2), (2.3, 1.7, 3), STONE_DK, rot=(0.15, 0.1, 0.5), jitter=0.3)
    p.box((0, -1.2, 9), (0.4, 0.1, 6), GOLD, emission=0.35)
    p.to_object("Hito_Monolito")
    export("Hito_Monolito")


def ruina_casa():
    """Casa en ruinas del Archivo, con azotea transitable."""
    p = Part(46)
    masonry_wall(p, 8, 5, 0.6, center=(0, -3.5, 0), hole=lambda x, z: abs(x) < 0.9 and z < 3.1)
    masonry_wall(p, 8, 5, 0.6, center=(0, 3.5, 0), hole=lambda x, z: (x * x + (z - 3) ** 2) < 0.9)
    q = Part(47)
    masonry_wall(q, 7, 5, 0.6, broken=lambda x: 3.2 + 1.7 * abs(math.sin(x + 2)))
    q.to_object("tmp")
    obj = bpy.data.objects["tmp"]
    bpy.data.objects.remove(obj)
    for s in (-1, 1):
        p.box((s * 3.7, 0, 2.5), (0.6, 7.0, 5.0), STONE, vary=0.012)
        p.box((s * 3.7, 0, 3.1), (0.65, 7.0, 0.07), GOLD, emission=0.9, vary=0)
    p.box((0, 0, 5.1), (8.4, 7.8, 0.3), STONE_DK)
    p.to_object("Casa_Ruina")
    export("Casa_Ruina")


def anillo_astral():
    """Aro de oro con cristales engastados: orbita sobre los hitos. Radio 1."""
    p = Part(48)
    n = 56
    pts = [(math.cos(i / n * math.tau), math.sin(i / n * math.tau), 0.0) for i in range(n + 1)]
    p.tube(pts, [0.012] * (n + 1), GOLD, seg=5, emission=1.3)
    for i in range(6):
        a = i / 6 * math.tau
        crystal_tip(p, math.cos(a), math.sin(a), -0.05, 0.1)
    p.to_object("Anillo_Astral")
    export("Anillo_Astral")


def run(out_dir):
    K.OUT_DIR = out_dir
    clear_scene()
    for fn in (anillo_astral, pilar_alto, pilar_roto, muro_a, muro_b, muro_c, arco, arco_roto, escalera, losas, puente, tablon,
               torre_archivo, campanario, faro, faro_rampa, espejo, brasero, santuario, campana, mural, reloj,
               glifos, puerta, monolito, ruina_casa):
        fn()
