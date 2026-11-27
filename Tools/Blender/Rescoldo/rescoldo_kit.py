"""Kit artístico de El Rescoldo (rediseño 2026-11-25): arquitectura, geología y atrezo estilizados.

Todas las piezas escriben en una Obra (rescoldo_lib). Cada Obra termina en un objeto cuyo nombre acaba en el material
que recibirá en Unity: _Piedra, _Roca, _Metal, _Obsidiana, _Follaje, _Tela, _Luz, _Velo (y _Solido si lleva colisión).
Convención: +X este, +Y norte, Z arriba, en metros. Color de vértice = albedo lineal; alfa = oclusión horneada;
UV1.x = emisión.
"""
import math

import numpy as np

import rescoldo_lib as L
from rescoldo_lib import Obra, fbm

# ---------------------------------------------------------------- paleta (lineal) — dirección artística de la usuaria
CARBON = np.array((0.021, 0.019, 0.032))        # #282632
AZUL_CENIZA = np.array((0.053, 0.065, 0.112))   # #41485E
VIOLETA = np.array((0.122, 0.093, 0.159))       # #62566F
MALVA = np.array((0.246, 0.175, 0.235))         # #887485
BORGONA = np.array((0.141, 0.056, 0.074))       # #69434D
PERLA = np.array((0.445, 0.381, 0.451))         # #B2A6B3
AMBAR = np.array((0.658, 0.328, 0.162))         # #D49B70
CALIDA = np.array((0.823, 0.552, 0.361))        # #EAC4A2

PIEDRA = np.array((0.30, 0.27, 0.31))           # sillería: gris violáceo claro
PIEDRA_OSCURA = np.array((0.17, 0.15, 0.185))
ROCA = np.array((0.16, 0.145, 0.18))            # basalto de la caldera
HIERRO = np.array((0.09, 0.075, 0.08))
BRONCE = np.array((0.30, 0.18, 0.10))
MADERA = np.array((0.16, 0.10, 0.075))
CARMESI = np.array((0.36, 0.045, 0.06))
CARMESI_OSCURO = np.array((0.17, 0.025, 0.04))
TELA = np.array((0.20, 0.06, 0.085))
OBSIDIANA = np.array((0.035, 0.028, 0.05))
POMEZ = np.array((0.42, 0.38, 0.40))

FAROLES = []   # (x, y, z, fuerza): luces cálidas para Unity (FarolesRescoldo)
SUELO = [lambda x, y: 0.0]   # rescoldo_arte.py la sustituye por la altura real del suelo de la caldera


def suelo_z(x, y):
    return float(SUELO[0](x, y))


def unit(v):
    v = np.asarray(v, float)
    n = np.linalg.norm(v)
    return v / n if n > 1e-9 else v


def horiz(t):
    """Normal horizontal a la izquierda de una tangente horizontal."""
    return unit(np.array((-t[1], t[0], 0.0)))


Z = np.array((0.0, 0.0, 1.0))


class Grupo:
    """Una Obra por material, con el mismo prefijo: Grupo('Fragua').piedra → objeto 'Fragua_Piedra'."""

    MATERIALES = ("Piedra", "Roca", "Metal", "Obsidiana", "Follaje", "Tela", "Luz")

    def __init__(self, nombre, solido=False, solidos=("Piedra", "Roca", "Obsidiana")):
        """solido=True: todo con colisión. Si no, solo los materiales de `solidos` (lo que se pisa o bloquea)."""
        for m in self.MATERIALES:
            sufijo = "_Solido" if (solido or m in solidos) else ""
            setattr(self, m.lower(), Obra(f"{nombre}_{m}{sufijo}"))
        self.velo = Velo(f"{nombre}_Velo")

    def crear(self):
        objs = [getattr(self, m.lower()).crear() for m in self.MATERIALES]
        objs.append(self.velo.crear())
        return [o for o in objs if o is not None]


# ---------------------------------------------------------------- primitivas

def bloque(ob, c, ex, ey, ez, color, vis=1.0, emision=0.0):
    ob.caja_orientada(np.asarray(c, float), ex, ey, ez, color, vis, emision)


def caja_eje(ob, a, b, ancho, alto, color, vis=1.0, emision=0.0, arriba=Z):
    """Viga de a a b, de sección ancho × alto."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    d = b - a
    largo = np.linalg.norm(d)
    if largo < 1e-6:
        return
    t = d / largo
    lado = np.cross(arriba, t)
    if np.linalg.norm(lado) < 1e-4:
        lado = np.cross((1.0, 0.0, 0.0), t)
    lado = unit(lado)
    up = unit(np.cross(t, lado))
    ob.caja_orientada((a + b) / 2, t * largo / 2, lado * ancho / 2, up * alto / 2, color, vis, emision)


def prisma(ob, base, radio, alto, color, lados=6, giro=0.0, estrecha=1.0, vis=(0.55, 1.0), emision=0.0, punta=0.0, eje=Z):
    """Prisma de n lados a lo largo de `eje`, con punta piramidal opcional (cristales, agujas)."""
    eje = unit(eje)
    u = unit(np.cross(eje, (0.31, 0.77, 0.13)))
    w = np.cross(eje, u)
    base = np.asarray(base, float)
    pts, vv = [], []
    for k, (r, h, v) in enumerate(((radio, 0.0, vis[0]), (radio * estrecha, alto, vis[1]))):
        for i in range(lados):
            a = giro + 2 * math.pi * i / lados
            pts.append(base + eje * h + (u * math.cos(a) + w * math.sin(a)) * r)
            vv.append(v)
    caras = [(i, (i + 1) % lados, lados + (i + 1) % lados, lados + i) for i in range(lados)]
    caras.append(tuple(range(lados - 1, -1, -1)))
    if punta > 0:
        pts.append(base + eje * (alto + punta))
        vv.append(vis[1])
        tip = len(pts) - 1
        caras += [(lados + i, lados + (i + 1) % lados, tip) for i in range(lados)]
    else:
        caras.append(tuple(range(lados, 2 * lados)))
    ob.malla(pts, caras, color, vv, emision)


def roca(ob, c, tam, color, rng, aplastar=0.65, rugosidad=0.28, vis=(0.5, 1.0), emision=0.0, poros=0.0):
    """Roca facetada: icosaedro subdividido con ruido radial y base aplanada."""
    t = (1 + 5 ** 0.5) / 2
    v = [(-1, t, 0), (1, t, 0), (-1, -t, 0), (1, -t, 0), (0, -1, t), (0, 1, t), (0, -1, -t), (0, 1, -t),
         (t, 0, -1), (t, 0, 1), (-t, 0, -1), (-t, 0, 1)]
    f = [(0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11), (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6), (7, 1, 8),
         (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9), (4, 9, 5), (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1)]
    v = [np.array(p, float) / np.linalg.norm(p) for p in v]
    medios = {}

    def medio(a, b):
        k = (min(a, b), max(a, b))
        if k not in medios:
            v.append(unit(v[a] + v[b]))
            medios[k] = len(v) - 1
        return medios[k]

    nf = []
    for a, b, cc in f:
        ab, bc, ca = medio(a, b), medio(b, cc), medio(cc, a)
        nf += [(a, ab, ca), (b, bc, ab), (cc, ca, bc), (ab, bc, ca)]
    tam = np.broadcast_to(np.asarray(tam, float), (3,))
    pts, vv, cols = [], [], []
    giro = rng.uniform(0, 2 * math.pi)
    cg, sg = math.cos(giro), math.sin(giro)
    for p in v:
        r = 1.0 + rugosidad * (rng.random() - 0.5) * 2
        q = p * r
        q[2] = q[2] if q[2] > -0.35 else -0.35 + (q[2] + 0.35) * 0.2
        q[2] *= aplastar
        q = q * tam
        x, y = q[0] * cg - q[1] * sg, q[0] * sg + q[1] * cg
        pts.append(np.asarray(c, float) + (x, y, q[2]))
        vv.append(vis[0] + (vis[1] - vis[0]) * (p[2] * 0.5 + 0.5))
        k = 1.0 - (poros * rng.random() if poros > 0 else 0.0)
        cols.append(color * (0.85 + 0.3 * rng.random()) * k)
    ob.malla(pts, nf, np.array(cols), vv, emision)


# ---------------------------------------------------------------- arquitectura

def arco(ob, c, t, ancho, alto_pie, grosor, prof, color, rng=None, roto=0.0, apuntado=1.0, dovelas=11, capitel=True,
         dintel=0.0, vis=1.0):
    """Arco de medio punto (o apuntado si apuntado > 1) con pilares, dovelas y clave.

    c: centro del vano a ras de suelo; t: dirección del vano (horizontal); ancho: luz libre; alto_pie: altura de los
    arranques; grosor: ancho de pilar y canto de las dovelas; prof: fondo del muro. roto: 0-1, cuánto falta."""
    c = np.asarray(c, float)
    t = unit(np.array((t[0], t[1], 0.0)))
    n = horiz(t)
    rng = rng or np.random.default_rng(1)
    r_in = ancho / 2
    r_out = r_in + grosor * 0.85
    for lado in (-1, 1):
        base = c + t * lado * (r_in + grosor / 2)
        h = alto_pie
        if roto > 0 and rng.random() < roto * 0.5:
            h *= rng.uniform(0.35, 0.85)
        bloque(ob, base + Z * 0.35, t * grosor * 0.62, n * prof * 0.6, Z * 0.35, color * 0.92, vis * 0.6)
        bloque(ob, base - Z * 1.6, t * grosor * 0.6, n * prof * 0.58, Z * 1.6, color * 0.8, vis * 0.4)   # cimiento enterrado
        bloque(ob, base + Z * (h / 2), t * grosor / 2, n * prof / 2, Z * h / 2, color, vis)
        if h < alto_pie:
            continue
        if capitel:
            bloque(ob, base + Z * (h - 0.2), t * grosor * 0.6, n * prof * 0.58, Z * 0.22, color * 1.08, vis)
    arranque = c + Z * alto_pie
    faltan = int(round(roto * dovelas * rng.uniform(0.3, 1.0))) if roto > 0 else 0
    centro_falta = rng.integers(0, dovelas)
    for i in range(dovelas):
        if faltan and abs(i - centro_falta) <= faltan // 2:
            continue
        a0, a1 = math.pi * i / dovelas, math.pi * (i + 1) / dovelas
        am = (a0 + a1) / 2
        rm = (r_in + r_out) / 2
        radial = t * math.cos(am) + Z * math.sin(am) * apuntado
        tang = -t * math.sin(am) + Z * math.cos(am) * apuntado
        larg = rm * (a1 - a0) / 2 * 0.97 * np.linalg.norm(tang)
        p = arranque + t * math.cos(am) * rm + Z * math.sin(am) * rm * apuntado
        clave = 1.12 if i == dovelas // 2 else 1.0
        bloque(ob, p, unit(tang) * larg, n * prof / 2 * clave, unit(radial) * (r_out - r_in) / 2 * clave,
               color * (0.95 + 0.1 * rng.random()), vis)
    if dintel > 0:
        tope = arranque + Z * (r_out * apuntado + dintel / 2)
        bloque(ob, tope, t * (r_out + grosor * 0.6), n * prof * 0.55, Z * dintel / 2, color * 1.04, vis)
        # Enjutas: rellenan entre el arco y el dintel para que se lea como muro.
        for lado in (-1, 1):
            e = arranque + t * lado * (r_in + grosor * 0.25) + Z * (r_out * apuntado * 0.72)
            bloque(ob, e, t * grosor * 0.5, n * prof * 0.48, Z * r_out * apuntado * 0.32, color * 0.97, vis * 0.9)


def arcada(ob, puntos, ancho, alto_pie, grosor, prof, color, rng, roto=0.0, dintel=1.0, apuntado=1.0, cada=1):
    """Arcos seguidos a lo largo de una polilínea horizontal (z de cada punto = suelo)."""
    p = np.asarray(puntos, float)
    paso = ancho + grosor
    largos = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p[:, :2], axis=0), axis=1))]
    s = paso / 2
    k = 0
    while s < largos[-1] - paso / 2 + 0.01:
        q = np.array([np.interp(s, largos, p[:, j]) for j in range(3)])
        q2 = np.array([np.interp(min(s + 0.5, largos[-1]), largos, p[:, j]) for j in range(3)])
        q1 = np.array([np.interp(max(s - 0.5, 0), largos, p[:, j]) for j in range(3)])
        if k % cada == 0:
            arco(ob, q, q2 - q1, ancho, alto_pie, grosor, prof, color, rng, roto=roto, dintel=dintel, apuntado=apuntado)
        s += paso
        k += 1


def columna(ob, base, radio, alto, color, rng, rota=False, lados=10):
    base = np.asarray(base, float)
    h = alto * (rng.uniform(0.3, 0.8) if rota else 1.0)
    prisma(ob, base - Z * 2.0, radio * 1.35, 2.6, color * 0.9, lados=lados, vis=(0.5, 0.8))
    prisma(ob, base + Z * 0.6, radio, h - 0.6, color, lados=lados, estrecha=0.92, vis=(0.6, 1.0))
    if not rota:
        prisma(ob, base + Z * h, radio * 1.4, 0.55, color * 1.08, lados=lados, vis=(0.9, 1.0))
    else:
        # Fuste partido: el tambor de arriba caído al lado.
        d = unit((rng.uniform(-1, 1), rng.uniform(-1, 1), 0.0))
        prisma(ob, base + d * (alto * 0.3) + Z * radio * 0.9, radio, alto * 0.25, color * 0.92, lados=lados, eje=d, vis=(0.6, 0.9))


def torre(ob, c, ancho, alto, color, rng, ventanas=True, rota=0.3, giro=0.0):
    """Torre de planta cuadrada con contrafuertes, vanos oscuros y coronación rota."""
    c = np.asarray(c, float)
    t = np.array((math.cos(giro), math.sin(giro), 0.0))
    n = horiz(t)
    h = alto * (1 - rota * rng.uniform(0.0, 0.4))
    bloque(ob, c + Z * (h / 2), t * ancho / 2, n * ancho / 2, Z * h / 2, color, 0.9)
    bloque(ob, c + Z * 1.0, t * ancho * 0.62, n * ancho * 0.62, Z * 1.0, color * 0.9, 0.6)
    for k in range(1, int(h // 9)):
        bloque(ob, c + Z * (k * 9.0), t * ancho * 0.56, n * ancho * 0.56, Z * 0.35, color * 1.08, 1.0)
    if ventanas:
        for k in range(1, int(h // 9)):
            for s, d in ((1, n), (-1, n), (1, t), (-1, t)):
                bloque(ob, c + d * s * (ancho / 2 + 0.02) + Z * (k * 9.0 - 4.0), np.cross(Z, d) * ancho * 0.12, d * 0.12,
                       Z * 2.2, CARBON * 0.6, 0.3)
    # Almenas rotas.
    for i in range(4):
        for j in range(3):
            if rng.random() < rota:
                continue
            esq = c + t * (i % 2 * 2 - 1) * (ancho / 2 - 0.5) * (j / 2 if i < 2 else 1) + n * ((i // 2) * 2 - 1) * (ancho / 2 - 0.5) * (1 if i < 2 else j / 2)
            bloque(ob, esq + Z * (h + 0.9), t * 0.5, n * 0.5, Z * 0.9, color * 1.05, 1.0)


def escalera(ob, a, b, ancho, color, peldano=0.25, vis=1.0):
    """Escalera recta de a (abajo) a b (arriba), con zancas."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    dz = b[2] - a[2]
    n_p = max(1, int(abs(dz) / peldano))
    d = b - a
    t = unit((d[0], d[1], 0.0))
    lado = horiz(t)
    huella = np.linalg.norm(d[:2]) / n_p
    for i in range(n_p):
        p = a + d * (i + 0.5) / n_p
        bloque(ob, p - Z * (peldano * 0.5), t * huella * 0.52, lado * ancho / 2, Z * peldano * 0.55 + Z * (dz / n_p) * 0, color * (0.95 + 0.05 * (i % 2)), vis)
    for s in (-1, 1):
        caja_eje(ob, a + lado * s * (ancho / 2 + 0.3) - Z * 0.4, b + lado * s * (ancho / 2 + 0.3) - Z * 0.4, 0.6, 1.4, color * 0.88, vis)


def cadena(ob, a, b, eslabon, color, comba=0.0, vis=1.0, grosor=None):
    """Cadena de eslabones alternos entre a y b, con comba (catenaria aproximada por parábola)."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    largo = np.linalg.norm(b - a) + comba * 1.2
    n = max(2, int(largo / (eslabon * 0.78)))
    g = grosor or eslabon * 0.16
    pts = [a + (b - a) * (i / n) - Z * comba * 4 * (i / n) * (1 - i / n) for i in range(n + 1)]
    for i in range(n):
        p0, p1 = pts[i], pts[i + 1]
        t = unit(p1 - p0)
        lado = unit(np.cross(t, Z)) if abs(t[2]) < 0.98 else np.array((1.0, 0.0, 0.0))
        up = unit(np.cross(lado, t))
        if i % 2:
            lado, up = up, lado
        c = (p0 + p1) / 2
        l2 = eslabon / 2
        w2 = eslabon * 0.3
        for s in (-1, 1):
            bloque(ob, c + lado * s * w2, t * l2, lado * g, up * g, color, vis)
            bloque(ob, c + t * s * (l2 - g), t * g, lado * w2, up * g, color, vis)


def reja(ob, c, t, ancho, alto, color, barra=0.07, paso=0.32, vis=1.0, arco_arriba=True):
    """Reja de hierro en un vano: barrotes verticales, dos travesaños y remate en arco."""
    c = np.asarray(c, float)
    t = unit((t[0], t[1], 0.0))
    n = horiz(t)
    nb = max(2, int(ancho / paso))
    for i in range(nb + 1):
        u = -ancho / 2 + ancho * i / nb
        h = alto
        if arco_arriba:
            h = alto - ancho / 2 + math.sqrt(max((ancho / 2) ** 2 - u * u, 0.0))
        bloque(ob, c + t * u + Z * h / 2, t * barra, n * barra, Z * h / 2, color, vis)
    for zz in (alto * 0.18, alto * 0.62):
        bloque(ob, c + Z * zz, t * ancho / 2, n * barra * 1.3, Z * barra * 1.2, color * 1.1, vis)


def estandarte(tela, luz, arriba, mira, ancho, largo, rng, color=TELA, emblema=True, viento=0.0):
    """Estandarte rasgado con cola de golondrina y un rombo ámbar tenue. mira: normal horizontal de la cara."""
    arriba = np.asarray(arriba, float)
    n = unit((mira[0], mira[1], 0.0))
    t = horiz(n)
    filas, cols = 10, 4
    pts, caras, cs = [], [], []
    for i in range(filas + 1):
        v = i / filas
        for j in range(cols + 1):
            u = j / cols - 0.5
            cola = 0.0
            if i == filas:
                cola = 0.22 * largo * (1 - abs(u) * 2) * -1  # muesca central
            ondula = 0.12 * math.sin(v * 5.0 + j * 0.7) * v + viento * v * v
            pts.append(arriba + t * u * ancho - Z * (v * largo + cola) + n * ondula)
            borde = abs(u) > 0.38 or v < 0.06
            cs.append(AMBAR * 0.45 if borde else color * (0.85 + 0.25 * rng.random()))
    for i in range(filas):
        for j in range(cols):
            a = i * (cols + 1) + j
            caras.append((a, a + 1, a + cols + 2, a + cols + 1))
    tela.malla(pts, caras, np.array(cs), 0.85)
    caja_eje(tela, arriba + t * (ancho * 0.6) + Z * 0.05, arriba - t * (ancho * 0.6) + Z * 0.05, 0.12, 0.12, MADERA, 0.9)
    if emblema:
        c = arriba - Z * largo * 0.42 + n * 0.04
        r = ancho * 0.2
        rom = [c + Z * r * 1.3, c + t * r, c - Z * r * 1.3, c - t * r]
        luz.malla(rom, [(0, 1, 2, 3)], AMBAR, 1.0, 0.35)


def farol(piedra, luz, base, alto=1.1, fuerza=1.0, cristal=0.32, encendido=True, pedestal=0.36):
    """Pedestal de piedra con un cristal octaédrico que da luz cálida (los faroles de Amparo)."""
    base = np.asarray(base, float)
    bloque(piedra, base + Z * alto / 2, (pedestal, 0, 0), (0, pedestal, 0), Z * alto / 2, PIEDRA * 0.95, 0.85)
    bloque(piedra, base + Z * (alto + 0.06), (pedestal * 1.2, 0, 0), (0, pedestal * 1.2, 0), Z * 0.06, PIEDRA * 1.05, 1.0)
    c = base + Z * (alto + 0.12 + cristal * 1.3)
    p = [c + Z * cristal * 1.3, c - Z * cristal * 1.3, c + (cristal, 0, 0), c + (0, cristal, 0), c - (cristal, 0, 0), c - (0, cristal, 0)]
    caras = [(0, 2, 3), (0, 3, 4), (0, 4, 5), (0, 5, 2), (1, 3, 2), (1, 4, 3), (1, 5, 4), (1, 2, 5)]
    luz.malla(p, caras, (CALIDA * 0.55 + AMBAR * 0.45) if encendido else PERLA * 0.4, 1.0, (1.3 * fuerza) if encendido else 0.0)
    if encendido:
        FAROLES.append((float(c[0]), float(c[1]), float(c[2]), float(fuerza)))


def punto_de_luz(luz, c, tam=0.45, fuerza=1.0, registrar=False):
    """Luz lejana (un farol visto a 300 m): un octaedro emisivo sin pedestal."""
    c = np.asarray(c, float)
    p = [c + Z * tam * 1.4, c - Z * tam * 0.6, c + (tam, 0, 0), c + (0, tam, 0), c - (tam, 0, 0), c - (0, tam, 0)]
    caras = [(0, 2, 3), (0, 3, 4), (0, 4, 5), (0, 5, 2), (1, 3, 2), (1, 4, 3), (1, 5, 4), (1, 2, 5)]
    luz.malla(p, caras, CALIDA * 0.55 + AMBAR * 0.45, 1.0, 1.5 * fuerza)
    if registrar:
        FAROLES.append((float(c[0]), float(c[1]), float(c[2]), float(fuerza)))


def flor(luz, c, rng, tam=0.16, fuerza=0.7):
    """Flor de brasa: cinco pétalos pálidos y cálidos, a ras de suelo."""
    c = np.asarray(c, float)
    g0 = rng.uniform(0, 2 * math.pi)
    for k in range(5):
        a = g0 + 2 * math.pi * k / 5
        d = np.array((math.cos(a), math.sin(a), 0.0))
        s = horiz(d)
        p = [c, c + d * tam * 0.5 + s * tam * 0.28 + Z * tam * 0.35, c + d * tam * 1.05 + Z * tam * 0.55, c + d * tam * 0.5 - s * tam * 0.28 + Z * tam * 0.35]
        luz.malla(p, [(0, 1, 2, 3)], CALIDA * 0.7 + AMBAR * 0.3, 1.0, fuerza * 0.6)
    tallo = c - Z * 0.05
    luz.malla([tallo, tallo + Z * 0.1 + (0.02, 0, 0), tallo + Z * 0.1 - (0.02, 0, 0)], [(0, 1, 2)], CARMESI_OSCURO, 1.0, 0.0)


def arbol(madera, follaje, base, alto, rng, hojas=1.0, color_hojas=CARMESI, inclina=None):
    """Árbol carmesí, marchito: tronco retorcido, ramas que se abren y copas facetadas sueltas."""
    base = np.asarray(base, float)
    hacia = unit(inclina if inclina is not None else (rng.uniform(-1, 1), rng.uniform(-1, 1), 0.0))
    radio = 0.22 + alto * 0.03
    p = base - Z * 0.3
    dir_ = Z.copy()
    puntas = []
    for tramo in range(4):
        largo = alto / 4 * rng.uniform(0.85, 1.15)
        dir_ = unit(dir_ + hacia * 0.18 + np.array((rng.uniform(-0.18, 0.18), rng.uniform(-0.18, 0.18), 0.0)))
        q = p + dir_ * largo
        caja_eje(madera, p, q, radio * 2, radio * 2, MADERA * (0.9 + 0.1 * tramo), 0.6 + 0.12 * tramo)
        radio *= 0.74
        p = q
        if tramo >= 1:
            for b in range(2 if tramo < 3 else 3):
                a = rng.uniform(0, 2 * math.pi)
                d = unit((math.cos(a), math.sin(a), rng.uniform(0.15, 0.7)))
                l = alto * rng.uniform(0.18, 0.32)
                q0 = p - dir_ * largo * rng.uniform(0.0, 0.4)
                q1 = q0 + d * l
                caja_eje(madera, q0, q1, max(radio, 0.05) * 1.3, max(radio, 0.05) * 1.3, MADERA, 0.9)
                d2 = unit(d + np.array((rng.uniform(-0.5, 0.5), rng.uniform(-0.5, 0.5), rng.uniform(-0.3, 0.3))))
                q2 = q1 + d2 * l * 0.6
                caja_eje(madera, q1, q2, max(radio * 0.6, 0.04), max(radio * 0.6, 0.04), MADERA * 1.05, 1.0)
                puntas += [q1, q2]
    puntas.append(p)
    for q in puntas:
        if rng.random() > hojas:
            continue
        tam = alto * rng.uniform(0.07, 0.13)
        col = color_hojas * rng.uniform(0.75, 1.2)
        roca(follaje, q + Z * tam * 0.2, (tam * 1.5, tam * 1.3, tam), col, rng, aplastar=0.75, rugosidad=0.35, vis=(0.55, 1.0))


def cristal(ob, luz, base, eje, largo, radio, rng, veta=0.0):
    """Esquirla de obsidiana: prisma de 5-6 caras con punta, inclinado; a veces una veta cálida muy fina."""
    base = np.asarray(base, float)
    lados = int(rng.integers(5, 7))
    prisma(ob, base, radio, largo, OBSIDIANA * rng.uniform(0.8, 1.3), lados=lados, giro=rng.uniform(0, 6.28),
           estrecha=rng.uniform(0.55, 0.85), punta=radio * rng.uniform(1.2, 2.6), eje=eje, vis=(0.5, 1.0))
    if veta > 0 and rng.random() < veta:
        e = unit(eje)
        u = unit(np.cross(e, (0.3, 0.9, 0.1)))
        a = base + u * radio * 0.98 + e * largo * 0.1
        b = base + u * radio * 0.7 + e * largo * rng.uniform(0.5, 0.85)
        caja_eje(luz, a, b, 0.07 + radio * 0.015, 0.05, AMBAR, 1.0, 0.9)


def estatua_encapuchada(ob, c, mira, escala, rng, color=PIEDRA * 0.85):
    """Figura humana colosal, sentada en el suelo, encapuchada y doblada sobre las rodillas: la culpa hecha piedra.
    Espalda curvada por anillos que avanzan al subir; capucha apuntada hacia atrás; cabeza vencida hacia el regazo."""
    c = np.asarray(c, float)
    cg, sg = math.cos(math.radians(mira)), math.sin(math.radians(mira))
    fwd, lat = np.array((cg, sg, 0.0)), np.array((-sg, cg, 0.0))

    def P(dx, dy, dz):
        return c + (fwd * dx + lat * dy + Z * dz) * escala

    def tubo(anillos, lados=16, col=color):
        """anillos: [(dx, dz, radio_lateral, radio_frontal, vis)] de abajo arriba."""
        pts, vv = [], []
        for dx, dz, rl, rf, v in anillos:
            for i in range(lados):
                a = 2 * math.pi * i / lados
                pts.append(P(dx + math.cos(a) * rf, math.sin(a) * rl, dz))
                vv.append(v)
        caras = []
        for k in range(len(anillos) - 1):
            for i in range(lados):
                j = (i + 1) % lados
                caras.append((k * lados + i, k * lados + j, (k + 1) * lados + j, (k + 1) * lados + i))
        caras.append(tuple(range(len(anillos) * lados - 1, (len(anillos) - 1) * lados - 1, -1)))
        ob.malla(pts, caras, col, vv)

    # Zócalo bajo, hundido en la ceniza.
    bloque(ob, P(0.15, 0, -0.1), fwd * 0.95 * escala, lat * 0.8 * escala, Z * 0.18 * escala, color * 0.7, 0.5)
    # Manto: base ancha, espalda que se curva hacia delante, hombros caídos.
    tubo([(-0.05, -0.3, 0.72, 0.62, 0.35), (-0.05, 0.05, 0.72, 0.62, 0.5), (-0.02, 0.35, 0.62, 0.5, 0.65), (0.05, 0.75, 0.52, 0.4, 0.8),
          (0.14, 1.05, 0.48, 0.36, 0.9), (0.24, 1.25, 0.42, 0.3, 0.95), (0.33, 1.36, 0.26, 0.2, 1.0)])
    # Rodillas levantadas y brazos que las abrazan.
    for s_ in (-1, 1):
        caja_eje(ob, P(0.05, s_ * 0.26, 0.25), P(0.68, s_ * 0.22, 0.62), 0.34 * escala, 0.36 * escala, color * 0.95, 0.85)
        caja_eje(ob, P(0.68, s_ * 0.22, 0.62), P(0.78, s_ * 0.2, 0.0), 0.28 * escala, 0.3 * escala, color * 0.9, 0.6)
        caja_eje(ob, P(0.2, s_ * 0.36, 1.12), P(0.62, s_ * 0.2, 0.78), 0.2 * escala, 0.22 * escala, color * 1.02, 0.9)
        caja_eje(ob, P(0.62, s_ * 0.2, 0.78), P(0.7, -s_ * 0.05, 0.72), 0.17 * escala, 0.19 * escala, color * 1.02, 0.95)
    # Capucha: cabeza vencida entre los hombros, la punta de la capucha cae hacia atrás.
    tubo([(0.42, 1.1, 0.2, 0.18, 0.6), (0.48, 1.22, 0.23, 0.22, 0.85), (0.45, 1.38, 0.22, 0.22, 1.0), (0.36, 1.5, 0.17, 0.17, 1.0),
          (0.22, 1.58, 0.09, 0.09, 1.0), (0.1, 1.6, 0.02, 0.02, 1.0)], lados=12)
    bloque(ob, P(0.6, 0, 1.24), fwd * 0.05 * escala, lat * 0.13 * escala, Z * 0.13 * escala, CARBON * 0.6, 0.25)
    # La cadena: de las manos al suelo, y un tramo que se pierde en la ceniza.
    cadena(ob, P(0.72, 0.0, 0.72), P(1.2, 0.3, 0.02), 0.08 * escala, HIERRO * 1.5, comba=0.1 * escala)
    cadena(ob, P(1.2, 0.3, 0.02), P(1.9, 0.9, -0.02), 0.08 * escala, HIERRO * 1.5)


def puente_de_arcos(piedra, metal, luz, puntos, ancho, _suelo, rng, vano=15.0, libre=None, herida=(42.0, 97.0), surco=False,
                    faroles_cada=26.0):
    """Puente-acueducto sobre una polilínea (x, y, z del tablero): tablero, pretiles, pilas hasta el suelo y arcos.
    Si el puente es alto, arcos en varios pisos. Sobre la Herida, un solo arco grande que nace de su labio."""
    p = np.asarray(puntos, float)
    largos = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p[:, :2], axis=0), axis=1))]
    total = largos[-1]

    def en(s):
        return np.array([np.interp(s, largos, p[:, j]) for j in range(3)])

    def tang(s):
        return unit(en(min(s + 0.6, total)) - en(max(s - 0.6, 0)))

    # Tablero y pretiles.
    s = 0.0
    paso = 3.0
    while s < total - 0.01:
        a, b = en(s), en(min(s + paso, total))
        t = unit(b - a)
        lado = horiz(t)
        c = (a + b) / 2
        bloque(piedra, c - Z * 0.55, (b - a) / 2 * 1.02, lado * ancho / 2, Z * 0.55, PIEDRA * (0.92 + 0.08 * rng.random()), 0.9)
        bloque(piedra, c - Z * 1.25, (b - a) / 2, lado * (ancho / 2 + 0.35), Z * 0.18, PIEDRA * 1.06, 0.8)   # cornisa
        for sg in (-1, 1):
            bloque(piedra, c + lado * sg * (ancho / 2 - 0.22) + Z * 0.55, (b - a) / 2 * 1.01, lado * 0.22, Z * 0.55, PIEDRA * 0.98, 1.0)
            bloque(piedra, c + lado * sg * (ancho / 2 - 0.22) + Z * 1.15, (b - a) / 2 * 1.01, lado * 0.3, Z * 0.06, PIEDRA * 1.1, 1.0)
        if surco:
            bloque(piedra, c + Z * 0.02, (b - a) / 2, lado * 0.45, Z * 0.03, CARBON * 0.7, 0.5)
        s += paso
    # Faroles sobre el pretil.
    s = faroles_cada / 2
    while s < total - 6:
        q = en(s)
        lado = horiz(tang(s))
        for sg in (-1, 1):
            punto_de_luz(luz, q + lado * sg * (ancho / 2 - 0.22) + Z * 1.6, 0.22, 0.8, registrar=False)
            bloque(piedra, q + lado * sg * (ancho / 2 - 0.22) + Z * 1.4, (0.25, 0, 0), (0, 0.25, 0), Z * 0.2, PIEDRA, 1.0)
        s += faroles_cada
    # Pilas y arcos.
    pilas = []
    s = 0.0
    while s <= total + 0.01:
        q = en(min(s, total))
        r = math.hypot(q[0], q[1])
        if not (herida[0] - 1 < r < herida[1] + 2):
            if libre is None or libre(q[0], q[1]):
                pilas.append(min(s, total))
        s += vano
    for s0, s1 in zip(pilas[:-1], pilas[1:]):
        a, b = en(s0), en(s1)
        ga, gb = suelo_z(a[0], a[1]), suelo_z(b[0], b[1])
        t = unit(b - a)
        lado = horiz(t)
        luz_vano = np.linalg.norm((b - a)[:2])
        sobre_herida = luz_vano > vano * 1.5
        grosor = 3.6 if not sobre_herida else 4.0
        # Pilas (la de s0; la última se pone al final).
        for q, g in ((a, ga),):
            h = q[2] - 1.3 - g
            if h > 1.0:
                bloque(piedra, np.array((q[0], q[1], g + h / 2)), t * grosor / 2, lado * (ancho / 2 + 0.6), Z * h / 2, PIEDRA * 0.9, 0.75)
                bloque(piedra, np.array((q[0], q[1], g + 1.2)), t * (grosor / 2 + 0.6), lado * (ancho / 2 + 1.1), Z * 1.2, PIEDRA * 0.85, 0.5)
        # Arco del vano bajo el tablero (enjutas en rodajas) y pisos inferiores si es alto.
        bajo = min(a[2], b[2]) - 1.3
        suelo = max(ga, gb) if not sobre_herida else max(ga, gb, -4.0)
        alto_total = bajo - suelo
        pisos = [bajo]
        radio_arco = max(luz_vano / 2 - grosor / 2, 2.0)
        while pisos[-1] - suelo > radio_arco * 2 + 8.0:
            pisos.append(pisos[-1] - (radio_arco + 7.0))
        for k, z_piso in enumerate(pisos):
            flecha = min(radio_arco, (z_piso - suelo) * 0.8) if not sobre_herida else min(luz_vano * 0.5, (z_piso - suelo) * 0.8)
            if flecha < 1.5:
                continue
            n_r = max(10, int(luz_vano / 0.7))
            for i in range(n_r):
                u0, u1 = i / n_r, (i + 1) / n_r
                um = (u0 + u1) / 2
                x = (um - 0.5) * 2
                curva = flecha * math.sqrt(max(1 - x * x, 0.0)) if not sobre_herida else flecha * (1 - x * x) ** 0.6
                q = a + (b - a) * um
                zt = (a[2] + (b[2] - a[2]) * um) - 1.3 if k == 0 else z_piso
                z_arco = z_piso - flecha + curva
                alto_r = max(zt - z_arco, 0.4) if k == 0 else max(z_piso + 1.6 - z_arco, 0.4)
                zc = z_arco + alto_r / 2
                prof = ancho / 2 + (0.4 if k == 0 else 0.2)
                bloque(piedra, np.array((q[0], q[1], zc)), (b - a) / 2 * (u1 - u0) * 1.03, lado * prof, Z * alto_r / 2,
                       PIEDRA * (0.88 + 0.08 * ((i // 2) % 2)), 0.85)
                # Dovelas que sobresalen en el intradós: se lee el arco.
                bloque(piedra, np.array((q[0], q[1], z_arco + 0.35)), (b - a) / 2 * (u1 - u0) * 0.96, lado * (prof + 0.18), Z * 0.38,
                       PIEDRA * 1.08, 0.7)
    # Última pila.
    if pilas:
        q = en(pilas[-1])
        g = suelo_z(q[0], q[1])
        t = tang(pilas[-1])
        h = q[2] - 1.3 - g
        if h > 1.0:
            bloque(piedra, np.array((q[0], q[1], g + h / 2)), t * 1.2, horiz(t) * (ancho / 2 + 0.6), Z * h / 2, PIEDRA * 0.9, 0.75)


class Velo:
    """Cintas aditivas (material de luz de El Rescoldo): cascadas de ceniza y haces. UV0 en metros; UV1.x = 1 si cae."""

    def __init__(self, nombre):
        self.nombre = nombre
        self.v, self.c, self.uv, self.cae, self.f = [], [], [], [], []

    def cinta(self, arriba, abajo, color, filas, columnas, alfa, cae=1.0):
        base = len(self.v)
        for i in range(filas + 1):
            v = i / filas
            for j in range(columnas + 1):
                u = j / columnas
                p = arriba(u) * (1 - v) + abajo(u) * v
                self.v.append(tuple(p))
                self.c.append((*color, alfa(u, v)))
                ancho = np.linalg.norm(arriba(1.0) - arriba(0.0))
                alto = np.linalg.norm(arriba(0.5) - abajo(0.5))
                self.uv.append((u * ancho, v * alto))
                self.cae.append(cae)
        for i in range(filas):
            for j in range(columnas):
                a = base + i * (columnas + 1) + j
                self.f.append((a, a + 1, a + columnas + 2, a + columnas + 1))

    def cascada(self, lab, haciafuera, tang, ancho, caida, color=(0.80, 0.76, 0.86), fuerza=0.9, separa=0.03):
        """Cae desde el labio `lab` (punto) por delante de un acantilado, abriéndose y deshaciéndose abajo."""
        lab, haciafuera, tang = (np.asarray(x, float) for x in (lab, haciafuera, tang))

        def arriba(u):
            return lab + tang * (u - 0.5) * ancho + haciafuera * 0.6

        def abajo(u):
            return lab + tang * (u - 0.5) * ancho * 1.5 + haciafuera * (0.6 + separa * caida + 2.0) - Z * caida

        def alfa(u, v):
            return float(math.sin(math.pi * u) ** 0.8 * L.suave(0.0, 0.06, v) * (1 - L.suave(0.6, 1.0, v)) * fuerza)

        self.cinta(arriba, abajo, color, max(8, int(caida / 6)), 5, alfa)

    def crear(self):
        if not self.v:
            return None
        import bpy
        me = bpy.data.meshes.new(self.nombre)
        me.from_pydata(self.v, [], self.f)
        capa = me.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
        capa.data.foreach_set("color", np.asarray(self.c, np.float32).ravel())
        idx = np.zeros(len(me.loops), dtype=np.int64)
        me.loops.foreach_get("vertex_index", idx)
        l0 = me.uv_layers.new(name="UV0")
        l0.data.foreach_set("uv", np.asarray(self.uv, np.float32)[idx].ravel())
        l1 = me.uv_layers.new(name="Emision")
        cae = np.asarray(self.cae, np.float32)[idx]
        l1.data.foreach_set("uv", np.c_[cae, np.zeros_like(cae)].astype(np.float32).ravel())
        me.update()
        o = bpy.data.objects.new(self.nombre, me)
        bpy.context.scene.collection.objects.link(o)
        print("RESCOLDO", self.nombre, len(self.v), "vértices")
        return o
