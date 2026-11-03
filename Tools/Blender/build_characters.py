"""Personajes del Mundo 1. Cada extremidad es un objeto con el pivote en su articulación,
para animarse por código sin esqueleto (ProceduralLimbs en Unity). Miran hacia -Y en Blender (+Z en Unity)."""
import math

from kit_lib import *  # noqa: F401,F403
import kit_lib as K

SOUL = (0.82, 0.90, 1.0)


def limb(name, pts, radii, color, origin, parent=None, sub=1):
    edges = [(i, i + 1) for i in range(len(pts) - 1)]
    p = skin_part(name, pts, edges, radii, color, subdiv=sub)
    return p.to_object(name, origin=origin, parent=parent)


def protagonista():
    """Hombre con capa de viajero; 1,8 m."""
    torso_pts = [(0, 0, 0.92), (0, 0, 1.15), (0, 0, 1.4)]
    torso = limb("Torso", torso_pts, [(0.19, 0.14), (0.2, 0.14), (0.23, 0.15)], CLOTH_LT, (0, 0, 0.95))
    head = Part(70)
    head.ico((0, 0, 1.6), 0.125, SKIN, sub=2, squash=(0.92, 1, 1.1), vary=0)
    head.ico((0, 0.02, 1.645), 0.133, (0.13, 0.09, 0.08), sub=2, squash=(1, 1, 0.82), vary=0)
    head.cyl((0, 0, 1.42), 0.06, 0.055, 0.12, SKIN, seg=8, vary=0)
    head.to_object("Cabeza", origin=(0, 0, 1.45), parent=torso)
    cloak = Part(71)
    cloak.cyl((0, 0.02, 1.34), 0.27, 0.17, 0.14, CLOTH, seg=10)
    for i in range(7):
        x = (i - 3) * 0.085
        pts = [(x * 0.9, 0.15, 1.4), (x * 1.0, 0.19, 1.05), (x * 1.08, 0.22, 0.72), (x * 1.1 + 0.01 * i, 0.23, 0.5 + (i % 3) * 0.06)]
        cloak.ribbon(pts, [0.095, 0.095, 0.09, 0.05], (0.08, 0.09, 0.14), normal=(0, 1, 0), sway_fn=lambda co: min(1, (1.4 - co.z) * 1.1))
    cloak.to_object("Capa", origin=(0, 0.16, 1.4), parent=torso)
    for s, n in ((-1, "I"), (1, "D")):
        limb("Brazo" + n, [(s * 0.27, 0, 1.38), (s * 0.3, 0, 1.12), (s * 0.3, -0.02, 0.86)], [0.065, 0.055, 0.05], CLOTH_LT, (s * 0.27, 0, 1.38), parent=torso)
        limb("Pierna" + n, [(s * 0.1, 0, 0.92), (s * 0.1, 0, 0.5), (s * 0.1, 0, 0.08), (s * 0.1, -0.12, 0.05)], [0.095, 0.075, 0.06, 0.05], (0.14, 0.13, 0.16), (s * 0.1, 0, 0.92))
    export("Protagonista")


def guardian():
    """Guardián: manto de cintas, jaula-farol por cabeza, anillo de piedras y bastón."""
    r = Part(72)
    # Manto: cono de cintas verticales que ondean, más alto que una persona.
    for i in range(22):
        a = i / 22 * math.tau
        pts = []
        for k in range(7):
            t = k / 6
            rad = 0.34 + t * t * 0.72 + r.rnd.uniform(-0.02, 0.02)
            pts.append((math.cos(a) * rad, math.sin(a) * rad, 2.75 - t * (2.75 - r.rnd.uniform(0.0, 0.25))))
        w = [0.3 + t * 0.12 for t in (0, .2, .4, .6, .8, 1, 1)]
        col = CLOTH if i % 3 else (0.14, 0.15, 0.24)
        r.ribbon(pts, w, col, normal=(math.cos(a), math.sin(a), 0), sway_fn=lambda co: min(1.0, max(0.0, (2.7 - co.z) / 2.7)) * 0.9)
    # Hombros y capucha alta y puntiaguda.
    r.cyl((0, 0, 2.62), 0.62, 0.22, 0.42, CLOTH, seg=12)
    for s in (-1, 1):
        r.tube([(s * 0.5, 0, 2.72), (s * 0.82, -0.12, 2.25), (s * 0.72, -0.34, 1.75)], [0.13, 0.16, 0.2], CLOTH, seg=7)
    r.to_object("Manto")

    c = Part(73)
    # Jaula-farol: aros y barrotes dorados; el núcleo de luz va aparte.
    for z, rad in ((3.0, 0.3), (3.5, 0.3)):
        c.cyl((0, 0, z), rad, rad, 0.05, GOLD, seg=14, emission=0.6)
    for i in range(8):
        a = i / 8 * math.tau
        c.box((math.cos(a) * 0.29, math.sin(a) * 0.29, 3.25), (0.035, 0.035, 0.52), GOLD, rot=(0, 0, a), emission=0.6)
    c.cyl((0, 0, 3.54), 0.31, 0.03, 0.34, GOLD, seg=8, emission=0.4)
    c.to_object("Jaula", origin=(0, 0, 3.0))

    n = Part(74)
    n.ico((0, 0, 3.26), 0.17, (1, 0.86, 0.6), sub=2, emission=5.0, vary=0)
    n.to_object("Nucleo", origin=(0, 0, 3.26))

    o = Part(75)
    for i in range(9):
        a = i / 9 * math.tau
        size = 0.16 + (i % 3) * 0.06
        o.ico((math.cos(a) * 1.5, math.sin(a) * 1.5, 2.1 + math.sin(a * 2) * 0.08), size, STONE_LT, sub=1, rough=0.4, seed=i, vary=0.05)
        o.box((math.cos(a) * 1.5, math.sin(a) * 1.5 , 2.1 + math.sin(a * 2) * 0.08 + size), (0.05, 0.05, 0.05), GOLD, emission=2.0)
    o.to_object("Anillo", origin=(0, 0, 2.1))

    b = Part(76)
    b.tube([(0.9, -0.42, 0.0), (0.92, -0.4, 1.6), (0.9, -0.42, 3.1)], [0.04, 0.035, 0.03], BARK, seg=6)
    b.cyl((0.9, -0.42, 3.1), 0.03, 0.2, 0.2, GOLD, seg=8, emission=0.5)
    b.ico((0.9, -0.42, 3.42), 0.14, CRYSTAL, sub=1, emission=3.0)
    b.to_object("Baston")
    export("Guardian")


def soul_color(z_low=0.0):
    return SOUL


def gato():
    pts = [(0, 0.26, 0.26), (0, 0.08, 0.3), (0, -0.14, 0.32), (0, -0.25, 0.42)]
    body = limb("Cuerpo", pts, [(0.1, 0.11), (0.11, 0.12), (0.095, 0.11), (0.1, 0.09)], SOUL, (0, 0, 0.3))
    h = Part(77)
    h.ico((0, -0.3, 0.52), 0.1, SOUL, sub=2, squash=(1.05, 1, 0.9), vary=0)
    for s in (-1, 1):
        h.cyl((s * 0.06, -0.3, 0.59), 0.042, 0.002, 0.1, SOUL, seg=4, vary=0)
        h.ico((s * 0.04, -0.385, 0.53), 0.013, (0.1, 0.3, 0.6), sub=1, emission=4.0, vary=0)
    h.to_object("Cabeza", origin=(0, -0.26, 0.44), parent=body)
    limb("Cola", [(0, 0.3, 0.32), (0, 0.44, 0.42), (0.05, 0.5, 0.58), (0.0, 0.46, 0.74)], [0.03, 0.03, 0.027, 0.018], SOUL, (0, 0.3, 0.32), parent=body)
    for n, x, y in (("PataDI", -0.07, -0.16), ("PataDD", 0.07, -0.16), ("PataTI", -0.07, 0.22), ("PataTD", 0.07, 0.22)):
        limb(n, [(x, y, 0.24), (x, y, 0.12), (x, y - 0.015, 0.015)], [0.036, 0.03, 0.028], SOUL, (x, y, 0.24))
    export("Alma_Gato")


def cierva(name="Alma_Cierva", s=1.0):
    def P(v):
        return (v[0] * s, v[1] * s, v[2] * s)

    pts = [P((0, 0.52, 0.92)), P((0, 0.1, 0.96)), P((0, -0.32, 0.98)), P((0, -0.48, 1.3))]
    body = limb("Cuerpo", pts, [(0.15 * s, 0.2 * s), (0.17 * s, 0.22 * s), (0.15 * s, 0.2 * s), (0.08 * s, 0.09 * s)], SOUL, P((0, 0, 0.96)))
    h = Part(78)
    h.ico(P((0, -0.6, 1.42)), 0.095 * s, SOUL, sub=2, squash=(0.9, 1.5, 0.92), vary=0)
    for k in (-1, 1):
        h.cyl(P((k * 0.09, -0.52, 1.47)), 0.035 * s, 0.003, 0.17 * s, SOUL, seg=4, rot=Matrix.Rotation(k * 1.1, 4, "Y"), vary=0)
        h.ico(P((k * 0.055, -0.66, 1.44)), 0.012 * s, (0.1, 0.3, 0.6), sub=1, emission=4.0, vary=0)
    h.to_object("Cabeza", origin=P((0, -0.46, 1.32)), parent=body)
    for n, x, y in (("PataDI", -0.09, -0.3), ("PataDD", 0.09, -0.3), ("PataTI", -0.09, 0.46), ("PataTD", 0.09, 0.46)):
        limb(n, [P((x, y, 0.84)), P((x, y, 0.42)), P((x, y - 0.03, 0.02))], [0.055 * s, 0.03 * s, 0.024 * s], SOUL, P((x, y, 0.84)))
    export(name)


def garza():
    pts = [(0, 0.36, 0.86), (0, 0.1, 0.92), (0, -0.14, 1.02)]
    body = limb("Cuerpo", pts, [(0.03, 0.04), (0.14, 0.16), (0.1, 0.1)], SOUL, (0, 0, 0.92))
    n = limb("Cuello", [(0, -0.16, 1.05), (0, -0.28, 1.25), (0, -0.18, 1.46), (0, -0.28, 1.62)], [0.05, 0.036, 0.03, 0.04], SOUL, (0, -0.16, 1.05), parent=body)
    h = Part(79)
    h.cyl((0, -0.34, 1.64), 0.04, 0.03, 0.04, SOUL, seg=6, vary=0)
    h.tube([(0, -0.3, 1.66), (0, -0.42, 1.65), (0, -0.62, 1.6)], [0.03, 0.022, 0.002], GOLD, seg=4, emission=1.2)
    h.tube([(0, -0.24, 1.7), (0, -0.1, 1.72), (0, 0.04, 1.62)], [0.012, 0.01, 0.002], SOUL, seg=3)
    h.to_object("Cabeza", origin=(0, -0.3, 1.62), parent=n)
    for s, nm in ((-1, "AlaI"), (1, "AlaD")):
        w = Part(80 + s)
        for i in range(7):
            t = i / 6
            x = s * (0.12 + t * 0.8)
            pts = [(x, -0.1 + t * 0.1, 1.03), (x, 0.25 + t * 0.1, 0.97), (x * 1.02, 0.52 - t * 0.2, 0.9)]
            w.ribbon(pts, [0.15, 0.14, 0.04], SOUL, normal=(0, 0, 1))
        w.to_object(nm, origin=(s * 0.1, 0, 1.02), parent=body)
    for s, nm in ((-1, "PataI"), (1, "PataD")):
        limb(nm, [(s * 0.06, 0.08, 0.86), (s * 0.06, 0.09, 0.45), (s * 0.06, 0.03, 0.02)], [0.02, 0.012, 0.012], GOLD, (s * 0.06, 0.08, 0.86), sub=0)
    export("Alma_Garza")


def liebre():
    pts = [(0, 0.18, 0.2), (0, 0.0, 0.25), (0, -0.14, 0.32)]
    body = limb("Cuerpo", pts, [(0.11, 0.13), (0.12, 0.14), (0.085, 0.1)], SOUL, (0, 0, 0.24))
    h = Part(82)
    h.ico((0, -0.2, 0.42), 0.085, SOUL, sub=2, squash=(0.9, 1.15, 0.95), vary=0)
    for s in (-1, 1):
        h.ico((s * 0.04, -0.27, 0.44), 0.011, (0.1, 0.3, 0.6), sub=1, emission=4.0, vary=0)
        h.tube([(s * 0.04, -0.18, 0.49), (s * 0.06, -0.14, 0.66), (s * 0.08, -0.1, 0.8)], [0.02, 0.034, 0.01], SOUL, seg=5)
    h.to_object("Cabeza", origin=(0, -0.15, 0.36), parent=body)
    limb("Cola", [(0, 0.3, 0.26), (0, 0.33, 0.28)], [0.05, 0.05], SOUL, (0, 0.3, 0.26), parent=body)
    for n, x, y, l in (("PataDI", -0.06, -0.12, 0.2), ("PataDD", 0.06, -0.12, 0.2), ("PataTI", -0.09, 0.16, 0.2), ("PataTD", 0.09, 0.16, 0.2)):
        limb(n, [(x, y, l), (x, y, 0.1), (x, y - 0.05, 0.02)], [0.04, 0.03, 0.028], SOUL, (x, y, l))
    export("Alma_Liebre")


def tortuga():
    """Tortuga enorme y antigua, con un jardín de piedra en el caparazón."""
    p = Part(83)
    p.ico((0, 0, 0.72), 1.1, SOUL, sub=2, squash=(1, 1.25, 0.62), rough=0.08, vary=0.03)
    for i in range(6):
        a = i / 6 * math.tau
        p.cyl((math.cos(a) * 0.5, math.sin(a) * 0.6, 1.2), 0.12, 0.002, 0.42, CRYSTAL, seg=5, emission=1.6)
    body = p.to_object("Cuerpo", origin=(0, 0, 0.72))
    h = Part(84)
    h.tube([(0, -1.1, 0.72), (0, -1.5, 0.92), (0, -1.76, 1.02)], [0.26, 0.22, 0.24], SOUL, seg=8)
    h.ico((0, -1.84, 1.05), 0.27, SOUL, sub=2, squash=(0.9, 1.2, 0.8), vary=0)
    for s in (-1, 1):
        h.ico((s * 0.15, -2.03, 1.1), 0.03, (0.1, 0.3, 0.6), sub=1, emission=4.0, vary=0)
    h.to_object("Cabeza", origin=(0, -1.1, 0.75), parent=body)
    for n, x, y in (("PataDI", -0.8, -0.8), ("PataDD", 0.8, -0.8), ("PataTI", -0.8, 0.8), ("PataTD", 0.8, 0.8)):
        limb(n, [(x, y, 0.5), (x * 1.15, y * 1.1, 0.26), (x * 1.2, y * 1.15, 0.05)], [0.2, 0.2, 0.22], SOUL, (x, y, 0.5))
    export("Alma_Tortuga")


def run(out_dir):
    K.OUT_DIR = out_dir
    clear_scene()
    protagonista()
    guardian()
    gato()
    cierva()
    cierva("Alma_Cervatillo", 0.55)
    garza()
    liebre()
    tortuga()
