"""Naturaleza del Mundo 1: rocas, árboles, plantas y cristales."""
import math

from kit_lib import *  # noqa: F401,F403
import kit_lib as K


def rock(name, seed, size, squash, sub=3):
    p = Part(seed)
    faces = p.ico((0, 0, 0), size, ROCK, sub=sub, squash=squash, rough=0.55, seed=seed * 0.37)
    for f in p.bm.faces:
        n = f.normal
        t = max(0.0, n.z)
        c = tuple(ROCK[i] * (1 - t) + (ROCK[i] * 1.35 + 0.03) * t for i in range(3))
        p.paint([f], c, vary=0.08)
    p.to_object(name)
    export(name)


def branch(p, start, direction, length, radius, depth, rnd, color, tips, wind=0.0):
    pts, radii = [Vector(start)], [radius]
    d = Vector(direction).normalized()
    steps = 4
    for i in range(steps):
        d = (d + Vector((rnd.uniform(-0.28, 0.28), rnd.uniform(-0.28, 0.28), rnd.uniform(-0.08, 0.2)))).normalized()
        pts.append(pts[-1] + d * (length / steps))
        radii.append(radius * (1 - (i + 1) / steps * 0.6))
    sway = (lambda co: min(1.0, max(0.0, co.z * 0.02)) * wind) if wind else None
    p.tube([tuple(x) for x in pts], radii, color, seg=6 if depth > 1 else 4, sway_fn=sway)
    if depth == 0:
        tips.append((pts[-1], d))
        return
    n = 3 if depth >= 2 else 2
    for i in range(n):
        side = Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(0.15, 0.9)))
        branch(p, pts[-1 - (i % 2)], (d + side).normalized(), length * rnd.uniform(0.55, 0.75), radii[-1] * 0.9, depth - 1, rnd, color, tips, wind)


def arbol_muerto(name, seed, height):
    p = Part(seed)
    tips = []
    branch(p, (0, 0, -0.3), (0, 0, 1), height * 0.5, height * 0.05, 3, p.rnd, BARK_ASH, tips)
    p.to_object(name)
    export(name)


def arbol_vivo(name, seed, height):
    """Copa de hojas en grupos facetados; tronco claro."""
    p = Part(seed)
    tips = []
    branch(p, (0, 0, -0.3), (0, 0, 1), height * 0.45, height * 0.045, 2, p.rnd, BARK, tips, wind=0.3)
    for i, (t, d) in enumerate(tips):
        c = LEAF if i % 3 else LEAF_LT
        p.ico(tuple(t + d * height * 0.04), height * p.rnd.uniform(0.11, 0.17), c, sub=1, squash=(1, 1, 0.72), rough=0.5, sway=0.35, seed=i * 0.7)
    p.to_object(name)
    export(name)


def arbol_madre():
    """Árbol Madre: tronco colosal y raíces, hito del este. La copa va aparte para florecer."""
    p = Part(61)
    tips = []
    H = 34.0
    branch(p, (0, 0, -1), (0, 0, 1), H * 0.46, 2.4, 3, p.rnd, BARK_ASH, tips)
    for i in range(7):
        a = i / 7 * math.tau + 0.4
        pts = [(math.cos(a) * 1.4, math.sin(a) * 1.4, 3.2), (math.cos(a) * 3.0, math.sin(a) * 3.0, 1.2),
               (math.cos(a) * 5.4, math.sin(a) * 5.4, 0.2), (math.cos(a) * 7.6, math.sin(a) * 7.6, -0.8)]
        p.tube(pts, [1.0, 0.8, 0.5, 0.15], BARK_ASH, seg=6)
    p.to_object("Arbol_Madre")
    export("Arbol_Madre")

    q = Part(62)
    for i, (t, d) in enumerate(tips):
        for k in range(2):
            o = Vector((q.rnd.uniform(-2, 2), q.rnd.uniform(-2, 2), q.rnd.uniform(-1, 2)))
            q.ico(tuple(t + o), q.rnd.uniform(2.4, 3.8), BLOSSOM if (i + k) % 3 else (1.0, 0.75, 0.68), sub=1, squash=(1, 1, 0.68), rough=0.5, sway=0.2, emission=0.28, seed=i * 0.9)
    q.to_object("Arbol_Madre_Copa")
    export("Arbol_Madre_Copa")


def hierba(name, seed, color, tall=0.5, n=9):
    """Mata de hojas estrechas."""
    p = Part(seed)
    for i in range(n):
        a = p.rnd.uniform(0, math.tau)
        r = p.rnd.uniform(0, 0.22)
        base = Vector((math.cos(a) * r, math.sin(a) * r, 0))
        h = tall * p.rnd.uniform(0.6, 1.2)
        lean = Vector((math.cos(a), math.sin(a), 0)) * h * 0.4
        pts = [tuple(base), tuple(base + lean * 0.3 + Vector((0, 0, h * 0.55))), tuple(base + lean + Vector((0, 0, h)))]
        p.ribbon(pts, [0.09, 0.06, 0.005], color, normal=(math.sin(a), -math.cos(a), 0), sway_fn=lambda co: min(1, co.z / tall) * 0.9)
    p.to_object(name)
    export(name)


def flor(name, seed, color, emission=1.2):
    p = Part(seed)
    for i in range(3):
        a = i / 3 * math.tau + 0.5
        base = Vector((math.cos(a) * 0.13, math.sin(a) * 0.13, 0))
        h = p.rnd.uniform(0.35, 0.6)
        top = base + Vector((math.cos(a) * 0.08, math.sin(a) * 0.08, h))
        p.tube([tuple(base), tuple(top)], [0.012, 0.008], LEAF, seg=3, sway_fn=lambda co: min(1, co.z / 0.6) * 0.8)
        p.cyl(tuple(top), 0.02, 0.12, 0.06, color, seg=5, emission=emission, sway=0.7, vary=0.02)
        p.cyl(tuple(top + Vector((0, 0, 0.05))), 0.05, 0.01, 0.03, GOLD, seg=4, emission=emission * 1.5, sway=0.7, vary=0)
    p.to_object(name)
    export(name)


def seta(seed):
    p = Part(seed)
    for i in range(3):
        a = i * 2.2
        x, y = math.cos(a) * 0.14 * i, math.sin(a) * 0.14 * i
        h = 0.26 - i * 0.05
        p.cyl((x, y, 0), 0.03, 0.022, h, WHITE, seg=5)
        p.ico((x, y, h), 0.11 - i * 0.02, CRYSTAL, sub=1, squash=(1, 1, 0.55), emission=1.3)
    p.to_object("Seta_Luz")
    export("Seta_Luz")


def cristales(name, seed, n, size, color, emission):
    p = Part(seed)
    for i in range(n):
        a = i / n * math.tau + p.rnd.uniform(-0.3, 0.3)
        r = 0 if i == 0 else size * 0.33
        h = size * (1.45 if i == 0 else p.rnd.uniform(0.6, 1.1))
        tilt = Matrix.Rotation(0 if i == 0 else 0.34, 4, Vector((-math.sin(a), math.cos(a), 0)))
        c = (math.cos(a) * r, math.sin(a) * r, h * 0.3)
        w = size * 0.18
        p.cyl(c, w, w * 0.72, h * 0.6, color, seg=5, rot=None, emission=emission)
        p.cyl((c[0], c[1], c[2] + h * 0.6), w * 0.72, 0.004, h * 0.34, color, seg=5, emission=emission * 1.3)
    p.to_object(name)
    export(name)


def run(out_dir):
    K.OUT_DIR = out_dir
    clear_scene()
    rock("Roca_A", 51, 1.0, (1.2, 0.9, 0.7))
    rock("Roca_B", 52, 1.0, (0.8, 0.8, 1.3))
    rock("Roca_C", 53, 1.0, (1.5, 0.7, 0.5))
    rock("Roca_Grande", 54, 4.0, (1.0, 0.8, 1.8), sub=3)
    arbol_muerto("Arbol_Ceniza_A", 55, 9.0)
    arbol_muerto("Arbol_Ceniza_B", 56, 7.0)
    arbol_vivo("Arbol_Vivo_A", 57, 8.0)
    arbol_vivo("Arbol_Vivo_B", 58, 6.0)
    arbol_madre()
    hierba("Hierba_Seca", 63, (0.34, 0.31, 0.26))
    hierba("Hierba_Viva", 64, LEAF_LT, tall=0.6, n=11)
    flor("Flor_Dorada", 65, (1.0, 0.72, 0.28))
    flor("Flor_Rosa", 66, BLOSSOM)
    flor("Flor_Celeste", 67, (0.45, 0.8, 1.0))
    seta(68)
    cristales("Cristales_Frios", 69, 5, 1.2, CRYSTAL, 1.3)
    cristales("Cristal_Alto", 70, 3, 2.8, CRYSTAL, 0.9)
