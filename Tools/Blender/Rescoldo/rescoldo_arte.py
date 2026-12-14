"""El Rescoldo — rediseño artístico integral (2026-11-25): «una catedral de ceniza en un crepúsculo eterno».

Genera la capa visual nueva de la caldera sin tocar el terreno que se pisa (Rescoldo_Suelo, Rescoldo_Ojo) ni ninguna
medida funcional: todo sale de rescoldo_mapa.py y respeta sendas, costras de A0, saltos, toboganes, corrientes,
puntos de control y personajes. Referencias: Docs/Mundo2/Referencias_Visuales.

Uso: blender -b --factory-startup --python Tools/Blender/Rescoldo/rescoldo_arte.py [-- --solo Caldera,Fragua,...]
Salida: Assets/04_Models/Rescoldo/Arte/Rescoldo_Arte_*.fbx y Rescoldo_Arte_Faroles.json
"""
import json
import math
import os
import sys

import numpy as np

AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, AQUI)
import rescoldo_lib as L  # noqa: E402
import rescoldo_mapa as M  # noqa: E402
import rescoldo_kit as K  # noqa: E402
from rescoldo_kit import Z, unit, horiz  # noqa: E402
from rescoldo_lib import fbm, suave  # noqa: E402

SALIDA = os.path.join(L.SALIDA, "Arte")
L.SALIDA = SALIDA

# El modelo de la llegada se carga como módulo sin ejecutar su main(): así se usan exactamente las mismas funciones
# de suelo, pared, costras y almas, sin duplicar fórmulas.
_ruta_ojo = os.path.join(AQUI, "rescoldo_ojo.py")
with open(_ruta_ojo, encoding="utf-8") as _f:
    _src = _f.read().rsplit("\nmain()", 1)[0]
OJ = {"__file__": _ruta_ojo, "__name__": "rescoldo_ojo_modulo"}
exec(compile(_src, _ruta_ojo, "exec"), OJ)

OX, OY = M.S["Ojo"][:2]
R_CERCA = OJ["R_CERCA"]
SENDA = OJ["SENDA"]


# ---------------------------------------------------------------- suelo real (el de las mallas que se pisan)

def suelo_np(x, y):
    x, y = np.atleast_1d(np.asarray(x, float)), np.atleast_1d(np.asarray(y, float))
    z, *_ = OJ["suelo_base"](x, y)
    cerca = np.hypot(x - OX, y - OY)
    z_lejos = z - 0.6 * (1 - suave(R_CERCA - 8, R_CERCA - 2, cerca))
    for cx, cy, r in M.COSTRAS_A0:
        z_lejos = z_lejos - 1.0 * (1 - suave(r + 1.0, r + 3.6, np.hypot(x - cx, y - cy)))
    # Detalle cercano del Ojo: misma cuenta que cerca_del_ojo().
    rho = cerca
    ondas = 0.05 * np.sin(x * 0.9 + 2.0 * fbm(x, y, 9, 23)) * fbm(x, y, 18, 29)
    zc = z + ondas + 0.12 * (fbm(x, y, 3.0, 31) - 0.5)
    ds = OJ["dist_polilinea"](x, y, SENDA)
    zc = zc - 0.07 * (1 - suave(2.0, 2.9, ds))
    hueco, _ = OJ["huecos_costras"](x, y)
    zc = zc - M.PROFUNDIDAD_COSTRA * hueco
    labio = 0.45 * np.exp(-((rho - 4.6) / 1.1) ** 2)
    crater = -0.55 * (1 - suave(0.0, 4.0, rho))
    k_ojo = 1 - suave(14.0, 20.0, rho)
    zc = zc * (1 - k_ojo) + (labio + crater + 0.03 * (fbm(x, y, 1.5, 53) - 0.5)) * k_ojo
    cheb = np.maximum(np.abs(x - OX), np.abs(y - OY))
    zc = zc - 1.2 * suave(R_CERCA - 6, R_CERCA, cheb)
    # Donde hay dos mallas, se ve la más alta.
    dentro = cheb <= R_CERCA + 4
    return np.where(dentro, np.maximum(zc, z_lejos), z_lejos)


def suelo(x, y):
    return float(suelo_np(x, y)[0])


K.SUELO[0] = suelo


# ---------------------------------------------------------------- zonas libres (nada sólido ni denso encima)

def _polis():
    p = [pts for n, a, pts in M.CAMINOS if n in ("Senda_Amparo", "Borde_Herida")]
    p += [pts for n, pts in M.TOBOGANES]
    p += [pts for n, pts in M.ASCENSOS]
    return p


POLIS = _polis()
PUNTOS_LIBRES = [(M.S[n][0], M.S[n][1], 7.0) for n in ("Ojo", "Guardian_Llegada", "Amparo", "Fermin", "Vera", "Jardin_Vidrio",
                                                        "Obsidiana_Entrada", "Obsidiana_Alta", "Damian", "Pie_Escala", "Bastian")]
PUNTOS_LIBRES += [(x, y, 5.0) for n, x, y, z in M.CHECKPOINTS]
PUNTOS_LIBRES += [(x, y, r + 2.5) for x, y, r in M.COSTRAS_A0]


def _registrar_almas():
    """Posiciones exactas de los Sentados (misma semilla que rescoldo_ojo.almas)."""
    puestos = []
    original = OJ["figura_sentada"]
    OJ["figura_sentada"] = lambda obra, x, y, *a, **k: puestos.append((x, y))
    OJ["almas"](None)
    OJ["figura_sentada"] = original
    return puestos


ALMAS = _registrar_almas()


def _registrar_arboles():
    arboles = []
    original_arbol, original_cil, original_caja = OJ["arbol"], L.Obra.cilindro, L.Obra.caja
    OJ["arbol"] = lambda obra, rng, x, y, alto, semilla: (arboles.append((x, y, alto)), original_arbol(obra, rng, x, y, alto, semilla))
    falsa = L.Obra("_registro")
    OJ["atrezo"](falsa, L.Obra("_registro2"))
    OJ["arbol"] = original_arbol
    return arboles


ARBOLES_OJO = _registrar_arboles()


def libre(x, y, margen=4.0, almas=2.5):
    """True si (x, y) no pisa sendas, rutas guiadas, costras, personajes, puntos de control ni Sentados."""
    for pts in POLIS:
        if float(OJ["dist_polilinea"](np.array([x]), np.array([y]), pts)[0]) < margen:
            return False
    for px, py, r in PUNTOS_LIBRES:
        if math.hypot(x - px, y - py) < r + margen * 0.5:
            return False
    for px, py in ALMAS:
        if math.hypot(x - px, y - py) < almas:
            return False
    return True


# ---------------------------------------------------------------- 1. geología: la caldera en terrazas

def ventana(g, a, b, borde=5.0):
    """1 entre los ángulos a y b (grados, circular), con transición suave."""
    g = np.asarray(g) % 360.0
    if a <= b:
        return suave(a - borde, a, g) * (1 - suave(b, b + borde, g))
    return np.maximum(suave(a - borde, a, g), 1 - suave(b, b + borde, g))


def hash2(a, b):
    v = np.sin(a * 127.1 + b * 311.7) * 43758.5453
    return v - np.floor(v)


NT = 1440
TERRAZAS = []     # (g, k, x, y, z del suelo de la repisa, ancho, radio interior)


def caldera(g_obra):
    """Pared de la caldera: acantilados escalonados de basalto, nunca hacia dentro de la cara funcional (pared()).

    Donde hay obras pegadas a la pared (Gran Escala, Celdas, Cornisa, Fuelles, Senda de la Brecha, Cantera) la cara
    queda intacta hasta por encima de ellas; las terrazas solo aparecen más arriba."""
    t = np.linspace(0, 2 * np.pi, NT, endpoint=False)
    g = np.degrees(t)
    R0 = OJ["pared_np"](t)
    tope = OJ["borde_np"](t) - OJ["dientes_np"](t)
    escala = ventana(g, 33.0, 99.0)
    oeste = ventana(g, 118.0, 266.0)
    cantera = ventana(g, 328.0, 34.0)
    zp = np.maximum.reduce([escala * tope, oeste * 158.0, cantera * 160.0, 48.0 + 18.0 * fbm(g * 3.0, 0.0, 40.0, 5, 2)])
    alto_libre = np.maximum(tope - zp, 0.0)
    hay = suave(45.0, 80.0, alto_libre)
    fr = [0.24, 0.52, 0.78]
    H, W = [], []
    for k in range(3):
        f = fr[k] + 0.07 * (fbm(g * 2.0, k * 50.0, 25.0, 11 + k, 2) - 0.5)
        H.append(zp + alto_libre * f)
        ancho = (24.0, 17.0, 11.0)[k] * suave(0.32, 0.62, fbm(g * 1.6, k * 90.0, 30.0, 21 + k, 3)) * hay
        W.append(ancho)
    # Filas del perfil: (tipo, k, u). Acantilado k: de la repisa k-1 a la k; repisa k: del labio al fondo.
    filas = []
    for k in range(4):
        n = 14 if k == 0 else 9
        for i in range(n):
            filas.append(("pared", k, i / n))
        if k < 3:
            for u in (0.0, 0.3, 1.0):
                filas.append(("repisa", k, u))
        else:
            filas.append(("pared", k, 1.0))
    CORONA = [2.6, 6.0, 14.0, 28.0, 46.0, 64.0, 74.0]
    P = len(filas) + len(CORONA)
    S = np.zeros((NT, P))
    Zs = np.zeros((NT, P))
    tipo = np.zeros((NT, P))         # 0 pared, 1 repisa, 2 corona
    arco = t * 310.0
    acum = np.zeros(NT)
    for j, (tp, k, u) in enumerate(filas):
        z0 = -3.0 if k == 0 else H[k - 1] + 0.6
        z1 = tope if k == 3 else H[k]
        if tp == "pared":
            z = z0 + (z1 - z0) * u
            # Columnas de basalto: bloques de 4-9 m que avanzan o retroceden, en tramos de 10-22 m de alto.
            # Columnas verticales enteras (sin cortes horizontales): el basalto se lee como órgano, no como estratos.
            celda = np.floor(arco / 4.2)
            prof = 3.6 * hash2(celda, 17.0 * k) ** 1.3 + 1.2 * hash2(np.floor(arco / 1.7), 5.0 + k)
            masa = 7.0 * fbm(g * 1.2, z * 0.003, 18.0, 31, 2)
            sobra = prof + masa * (1 - escala * 0.6)
            S[:, j] = acum + sobra
            Zs[:, j] = z
        else:
            S[:, j] = acum + 2.0 + W[k] * u
            Zs[:, j] = H[k] + 0.6 * u
            tipo[:, j] = 1
            if u == 1.0:
                acum = acum + W[k] + 2.0
    for c, d in enumerate(CORONA):
        j = len(filas) + c
        S[:, j] = acum + d + 2.0
        Zs[:, j] = tope + 1.5 * (fbm(g * 8.0, d, 12, 71) - 0.5) - (d - 46) * 2.2 * (d > 46) + 1.2
        tipo[:, j] = 2
    T = np.repeat(t[:, None], P, axis=1)
    G = np.degrees(T)
    # Los términos funcionales de la pared original: roza de la Escala, la Brecha y el pie tendido.
    roza = OJ["roza_mascara"](T, Zs)
    brecha = (1 - suave(5.0, 9.0, np.abs(G - 258.7))) * (1 - suave(10.0, 15.0, np.abs(Zs - 122.0)))
    pie = 6.0 * (1 - suave(0, 22, Zs))
    S = S + 1.4 * roza + 72.0 * brecha * (tipo == 0) + pie
    R = R0[:, None] + S
    X, Y = R * np.cos(T), R * np.sin(T)
    # Color: basalto violáceo; columnas de tonos distintos; repisas con ceniza perla y líquen carmesí; la pared se
    # aclara al subir; bajo cada labio, regueros de ceniza.
    tono = fbm(G * 2.0, Zs * 0.012, 9, 101, 2)[..., None]
    base = K.ROCA[None, None, :] * (1 - tono) + K.AZUL_CENIZA[None, None, :] * 1.6 * tono
    vari = 0.72 + 0.56 * hash2(np.floor(T * 310.0 / 4.2), 3.0)[..., None]
    color = base * vari * (0.62 + 0.45 * suave(0.0, 320.0, Zs)[..., None])
    regueros = suave(0.55, 0.72, fbm(G * 16.0, Zs * 0.02, 5, 79, 2)) * (tipo == 0)
    color = color * (1 - 0.5 * regueros[..., None]) + K.PERLA[None, None, :] * 0.35 * regueros[..., None]
    liquen = suave(0.55, 0.75, fbm(X * 0.2, Y * 0.2, 6, 151, 2))
    ceniza = K.PERLA * 0.62
    color = np.where((tipo == 1)[..., None], ceniza[None, None, :] * (1 - 0.6 * liquen[..., None]) + K.CARMESI[None, None, :] * 0.9 * liquen[..., None], color)
    color = np.where((tipo == 2)[..., None], K.ROCA[None, None, :] * 1.25, color)
    color = color * (1 - roza[..., None] * 0.35)
    vis = np.clip(0.4 + 0.6 * suave(0.0, 300.0, Zs), 0, 1) * (1 - 0.25 * roza) * (1 - 0.55 * brecha)
    vis = np.where(tipo == 1, np.minimum(vis + 0.3, 1.0), vis)
    o = L.rejilla("Caldera_Pared_Acantilado", X, Y, Zs, color, vis, np.zeros_like(vis), suavizar=False)  # emisión 0 explícita: una capa UV nueva trae UVs por defecto
    # Repisas para las ruinas y las cascadas.
    for k in range(3):
        for i in range(0, NT, 6):
            if W[k][i] < 7.0:
                continue
            j_labio = [jj for jj, (tp, kk, u) in enumerate(filas) if tp == "repisa" and kk == k and u == 0.0][0]
            r_in = R[i, j_labio]
            r_mid = r_in + W[k][i] * 0.55
            TERRAZAS.append((g[i], k, r_mid * math.cos(t[i]), r_mid * math.sin(t[i]), float(H[k][i] + 0.4), float(W[k][i]), float(r_in)))
    return o, tope, H, W, R, filas


def ruinas_de_terrazas(gr, rng):
    """Ruinas en las repisas: arcadas, torres, columnas, árboles carmesí y luces lejanas. Intención, no relleno."""
    ultimo = {}
    for (g, k, x, y, z, w, r_in) in TERRAZAS:
        if abs(((g - 90.0 + 180) % 360) - 180) < 12 or abs(((g - 258.7 + 180) % 360) - 180) < 9:
            continue
        clave = (k, int(g // 7))
        if clave in ultimo:
            continue
        ultimo[clave] = True
        t = np.array((-math.sin(math.radians(g)), math.cos(math.radians(g)), 0.0))
        radial = np.array((math.cos(math.radians(g)), math.sin(math.radians(g)), 0.0))
        c = np.array((x, y, z))
        tipo = rng.random()
        if tipo < 0.42:
            n = int(rng.integers(3, 7))
            vano = rng.uniform(5.5, 8.0)
            pts = [c + t * (i - n / 2) * (vano + 1.6) for i in range(n + 1)]
            K.arcada(gr.piedra, pts, vano, rng.uniform(6, 10), 1.6, 2.2, K.PIEDRA * 0.85, rng, roto=0.45, dintel=1.2)
        elif tipo < 0.62:
            K.torre(gr.piedra, c + radial * w * 0.15, rng.uniform(6, 9), rng.uniform(22, 44), K.PIEDRA * 0.8, rng, giro=math.radians(g))
        elif tipo < 0.78:
            for i in range(int(rng.integers(3, 7))):
                K.columna(gr.piedra, c + t * (i - 2) * 4.0, 0.9, rng.uniform(8, 14), K.PIEDRA * 0.85, rng, rota=rng.random() < 0.5)
        for _ in range(int(rng.integers(0, 3))):
            q = c + t * rng.uniform(-14, 14) + radial * rng.uniform(-w * 0.3, w * 0.3)
            K.arbol(gr.metal if False else gr.piedra, gr.follaje, q, rng.uniform(7, 13), rng, hojas=0.85)
        for _ in range(int(rng.integers(1, 4))):
            q = c + t * rng.uniform(-12, 12) - radial * (w * 0.35) + Z * 1.4
            K.punto_de_luz(gr.luz, q, 0.5, rng.uniform(0.7, 1.1))


def corona_de_ruinas(gr, tope_fn, rng):
    """Horizonte del borde: ruinas recortadas contra el cielo. Nunca junto a la Puerta ni la Brecha."""
    g = 0.0
    while g < 360.0:
        g += rng.uniform(5.0, 11.0)
        if abs(g - 90.0) < 15.0 or abs(g - 258.7) < 10.0:
            continue
        tt = math.radians(g)
        R = float(OJ["pared_np"](np.array([tt]))[0])
        acum = _acum_terrazas(g)
        r = R + acum + rng.uniform(12.0, 30.0)
        zt = float(tope_fn(np.array([tt]))[0]) + 1.0
        c = np.array((r * math.cos(tt), r * math.sin(tt), zt - 1.0))
        tg = np.array((-math.sin(tt), math.cos(tt), 0.0))
        x = rng.random()
        if x < 0.4:
            n = int(rng.integers(2, 6))
            vano = rng.uniform(8, 12)
            K.arcada(gr.piedra, [c + tg * (i - n / 2) * (vano + 2.2) for i in range(n + 1)], vano, rng.uniform(10, 18), 2.2, 3.0,
                     K.PIEDRA * 0.75, rng, roto=0.5, dintel=1.6, apuntado=1.25)
        elif x < 0.75:
            K.torre(gr.piedra, c, rng.uniform(7, 11), rng.uniform(26, 58), K.PIEDRA * 0.72, rng, giro=tt, rota=0.5)
        else:
            K.prisma(gr.roca, c - Z * 3, rng.uniform(3, 6), rng.uniform(18, 46), K.ROCA * 0.9, lados=5, estrecha=0.15, punta=4.0)
        if rng.random() < 0.5:
            K.arbol(gr.piedra, gr.follaje, c + tg * rng.uniform(-14, 14), rng.uniform(8, 14), rng, hojas=0.9)


_ACUM = None


def _acum_terrazas(g):
    return float(np.interp(g % 360.0, _ACUM[0], _ACUM[1]))


def cascadas(gr, tope, H, W, R, filas, rng):
    """Cascadas de ceniza que caen de los labios de las repisas y del borde, nunca delante de obras ni rutas."""
    t = np.linspace(0, 2 * np.pi, NT, endpoint=False)
    g = np.degrees(t)
    prohibido = [(30.0, 100.0), (118.0, 205.0), (240.0, 266.0)]
    for k in range(3, -1, -1):
        i = int(rng.integers(0, 40))
        while i < NT:
            gi = g[i]
            if any(a <= gi <= b for a, b in prohibido):
                i += 25
                continue
            # Labio del que cae: el borde (k = 3) o la repisa k; cae hasta la repisa de abajo o el suelo.
            if k == 3:
                z_lab = float(tope[i]) - 1.0
                j = [jj for jj, f in enumerate(filas) if f == ("pared", 3, 1.0)][0]
            else:
                if W[k][i] < 9.0:
                    i += 17
                    continue
                z_lab = float(H[k][i]) + 0.6
                j = [jj for jj, f in enumerate(filas) if f[0] == "repisa" and f[1] == k and f[2] == 0.0][0]
            z_bajo = float(H[k - 1][i]) + 0.6 if k > 0 else 4.0
            caida = z_lab - z_bajo
            if caida < 20:
                i += 30
                continue
            r = float(R[i, j]) - 1.0
            radial = np.array((math.cos(t[i]), math.sin(t[i]), 0.0))
            tg = np.array((-math.sin(t[i]), math.cos(t[i]), 0.0))
            lab = radial * r + Z * z_lab
            gr.velo.cascada(lab, -radial, tg, rng.uniform(6.0, 16.0), caida, fuerza=rng.uniform(0.55, 0.95))
            i += int(rng.integers(45, 110))


def haces(gr):
    """Haces pálidos de la franja: entran por encima de la Puerta y bajan hacia el sur, casi invisibles."""
    franja = unit((0.0, -0.86, -0.5))
    for g, ancho, largo, f in ((72.0, 26.0, 330.0, 0.11), (86.0, 14.0, 380.0, 0.13), (97.0, 34.0, 300.0, 0.10), (112.0, 18.0, 260.0, 0.08)):
        t = math.radians(g)
        ini = np.array((math.cos(t), math.sin(t), 0.0)) * 300.0 + Z * 335.0
        lado = np.array((1.0, 0.0, 0.0))
        fin = ini + franja * largo
        gr.velo.cinta(lambda u, ini=ini, ancho=ancho: ini + lado * (u - 0.5) * ancho,
                      lambda u, fin=fin, ancho=ancho: fin + lado * (u - 0.5) * ancho * 1.8,
                      (0.70, 0.62, 0.72), 12, 4, lambda u, v, f=f: float(math.sin(math.pi * u) * math.sin(math.pi * v) ** 1.5 * f), cae=0.0)


# ---------------------------------------------------------------- 2. La Fragua Mayor

def fragua(gr, rng):
    zf = M.Z_FRAGUA
    piedra, roca, metal, luz, tela = gr.piedra, gr.roca, gr.metal, gr.luz, gr.tela
    # Órgano de basalto: la columna sale de la Herida en prismas de alturas distintas (como en la llegada).
    for k in range(96):
        a = 2 * math.pi * k / 96 + rng.uniform(-0.02, 0.02)
        gk = math.degrees(a) % 360.0
        r = rng.uniform(40.8, 45.5)
        top = zf - rng.uniform(1.5, 24.0)
        if min(abs(gk), abs(gk - 360), abs(gk - 180), abs(gk - 90)) < 7.0:
            top = min(top, zf - 8.0)
        rad = rng.uniform(1.5, 2.9)
        K.prisma(roca, (r * math.cos(a), r * math.sin(a), -34.0), rad, top + 34.0, K.ROCA * rng.uniform(0.9, 1.4), lados=6,
                 giro=rng.uniform(0, 1), estrecha=0.96)
    # Suelo de la plataforma: anillos de losas concéntricas.
    for anillo, (r0, r1) in enumerate(((3.0, 9.0), (9.0, 16.0), (23.5, 30.0), (30.0, 36.0), (36.0, 40.5))):
        n = int(2 * math.pi * (r0 + r1) / 2 / 3.2)
        for i in range(n):
            a = 2 * math.pi * (i + 0.5 * (anillo % 2)) / n
            rm = (r0 + r1) / 2
            tg = np.array((-math.sin(a), math.cos(a), 0.0))
            rd = np.array((math.cos(a), math.sin(a), 0.0))
            K.bloque(piedra, rd * rm + Z * (zf + 0.04), tg * (math.pi * rm / n * 0.95), rd * (r1 - r0) / 2 * 0.95, Z * 0.06,
                     K.PIEDRA * rng.uniform(0.78, 0.95), 1.0)
    # Pretil del anillo exterior con aberturas al oeste, este y norte (puentes y corriente).
    for i in range(72):
        a = 2 * math.pi * (i + 0.5) / 72
        gk = math.degrees(a)
        if min(abs(gk - 0), abs(gk - 360), abs(gk - 90), abs(gk - 180)) < 6.5:
            continue
        rd = np.array((math.cos(a), math.sin(a), 0.0))
        tg = horiz(rd) * -1
        K.bloque(piedra, rd * 41.2 + Z * (zf + 0.55), tg * (2 * math.pi * 41.2 / 72 / 2 * 0.98), rd * 0.45, Z * 0.55, K.PIEDRA * 0.9, 0.9)
    # Columnata circular (el anillo de arcos de la referencia), con las mismas aberturas.
    n_arcos = 28
    for i in range(n_arcos):
        a = 2 * math.pi * (i + 0.5) / n_arcos
        gk = math.degrees(a)
        if min(abs(gk - 0), abs(gk - 360), abs(gk - 90), abs(gk - 180)) < 8.0:
            continue
        rd = np.array((math.cos(a), math.sin(a), 0.0))
        tg = np.array((-math.sin(a), math.cos(a), 0.0))
        K.arco(piedra, rd * 37.5 + Z * zf, tg, 6.0, 5.5, 1.3, 1.6, K.PIEDRA * 0.92, rng, roto=0.25 if i % 5 == 2 else 0.0, dintel=1.0)
        if i % 3 == 0:
            K.farol(piedra, luz, rd * 39.8 + Z * zf, alto=1.0, fuerza=0.55)
    # Salón: tambor de 16 lados con portones apuntados (oeste, este, norte) y un ventanal al sur con el núcleo cálido.
    lados = 16
    r_in, r_out = 16.0, 17.6
    portones = {180.0: "o", 0.0: "e", 90.0: "n", 270.0: "s"}
    for i in range(lados):
        a0, a1 = 2 * math.pi * (i - 0.5) / lados, 2 * math.pi * (i + 0.5) / lados   # un lado centrado en cada portón
        am = (a0 + a1) / 2
        gk = math.degrees(am) % 360
        rd = np.array((math.cos(am), math.sin(am), 0.0))
        tg = np.array((-math.sin(am), math.cos(am), 0.0))
        media = math.pi * (r_in + r_out) / lados * 0.5
        hueco = None
        for ga, tipo in portones.items():
            if abs(((gk - ga + 180) % 360) - 180) < 360 / lados / 2:
                hueco = tipo
        rm = (r_in + r_out) / 2
        if hueco is None:
            K.bloque(piedra, rd * rm + Z * (zf + 9.0), tg * media * 1.02, rd * (r_out - r_in) / 2, Z * 9.0, K.PIEDRA * 0.86, 0.85)
        else:
            bajo = 0.0 if hueco != "s" else 6.0
            alto_h = 13.0 if hueco != "s" else 9.0
            ancho_h = 5.6
            for lado in (-1, 1):
                K.bloque(piedra, rd * rm + tg * lado * (ancho_h / 2 + (media - ancho_h / 2) / 2) + Z * (zf + 9.0), tg * (media - ancho_h / 2) / 2,
                         rd * (r_out - r_in) / 2, Z * 9.0, K.PIEDRA * 0.86, 0.85)
            if bajo > 0:
                K.bloque(piedra, rd * rm + Z * (zf + bajo / 2), tg * ancho_h / 2, rd * (r_out - r_in) / 2, Z * bajo / 2, K.PIEDRA * 0.86, 0.85)
            K.bloque(piedra, rd * rm + Z * (zf + bajo + alto_h + (18.0 - bajo - alto_h) / 2), tg * ancho_h / 2, rd * (r_out - r_in) / 2,
                     Z * (18.0 - bajo - alto_h) / 2, K.PIEDRA * 0.86, 0.85)
            K.arco(piedra, rd * (r_out + 0.4) + Z * (zf + bajo), tg, ancho_h, alto_h - ancho_h * 0.62, 1.1, 1.4, K.PIEDRA * 1.02, rng,
                   apuntado=1.25, dintel=0.0)
            # El núcleo: brasa tenue al fondo del vano (la forja no está encendida todavía).
            K.bloque(luz, rd * (r_in - 1.5) + Z * (zf + bajo + alto_h * 0.45), tg * ancho_h * 0.45, rd * 0.1, Z * alto_h * 0.45,
                     K.AMBAR * 0.9, 1.0, 1.0 if hueco == "s" else 0.8)
            K.FAROLES.append((float((rd * (r_in - 3.0))[0]), float((rd * (r_in - 3.0))[1]), zf + bajo + 3.0, 1.6))
        # Contrafuertes (nunca delante de un portón).
        if hueco is not None:
            continue
        p = rd * (r_out + 1.4) * math.cos(math.pi / lados) + Z * zf
        K.bloque(piedra, p + Z * 8.0, tg * 0.9, rd * 1.6, Z * 8.0, K.PIEDRA * 0.8, 0.8)
        K.bloque(piedra, p + rd * -0.5 + Z * 17.0, tg * 0.8, rd * 1.0, Z * 1.0, K.PIEDRA * 0.9, 0.9)
        K.prisma(piedra, p - rd * 0.5 + Z * 18.0, 0.8, 3.2, K.PIEDRA * 0.95, lados=4, estrecha=0.4, punta=1.6, giro=am)
    # Cornisa y cubierta escalonada del salón.
    piedra.perfil_revolucion((0, 0, zf), [(18.6, 18.0, 0.9), (18.6, 19.0, 1.0), (16.8, 19.4, 1.0), (15.6, 21.5, 1.0), (14.6, 22.0, 1.0),
                                           (13.9, 24.5, 1.0), (13.2, 25.0, 1.0)], K.PIEDRA * 0.8, lados=lados)
    # Interior: yunque y hogar apagado con un rescoldo.
    K.bloque(metal, (6.0, 4.0, zf + 0.9), (2.4, 0, 0), (0, 1.0, 0), Z * 0.9, K.HIERRO * 1.3, 0.9)
    K.bloque(metal, (6.0, 4.0, zf + 2.0), (3.2, 0, 0), (0, 1.2, 0), Z * 0.25, K.HIERRO * 1.6, 1.0)
    piedra.perfil_revolucion((0, 0, zf), [(5.5, 0.0, 0.6), (5.8, 0.9, 0.8), (5.0, 1.0, 0.8), (4.4, 0.6, 0.5)], K.PIEDRA * 0.7, lados=20)
    luz.perfil_revolucion((0, 0, zf + 0.55), [(4.4, 0.0, 1.0), (0.0, 0.05, 1.0)], K.AMBAR, lados=20, emision=0.9)
    K.FAROLES.append((0.0, 0.0, zf + 2.0, 2.0))
    # Chimenea: aguja gótica de tramos octogonales con pináculos y ventanas ojivales; la boca, rota, a 210 m.
    tramos = [(25.0, 12.6), (44.0, 11.8), (63.0, 11.0), (82.0, 10.4), (101.0, 9.9), (120.0, 9.6)]
    z_prev, r_prev = 22.0, 13.4
    rng2 = np.random.default_rng(7)
    for i, (zt, rt) in enumerate(tramos):
        roca_col = K.PIEDRA * (0.78 + 0.03 * i)
        piedra.perfil_revolucion((0, 0, zf), [(r_prev, z_prev, 0.8), (rt, zt - 1.2, 0.95), (rt + 1.0, zt - 1.0, 1.0), (rt + 1.0, zt, 1.0), (rt, zt + 0.2, 1.0)],
                                 roca_col, lados=8)
        for k in range(8):
            a = 2 * math.pi * k / 8 + math.pi / 8
            rd = np.array((math.cos(a), math.sin(a), 0.0))
            K.prisma(piedra, rd * (rt + 0.9) + Z * (zf + zt), 0.6, 2.8, roca_col * 1.1, lados=4, estrecha=0.3, punta=1.8, giro=a)
            if i < 5:
                a2 = a + math.pi / 8
                rd2 = np.array((math.cos(a2), math.sin(a2), 0.0))
                tg2 = horiz(rd2)
                zc = zf + (z_prev + zt) / 2
                K.bloque(piedra, rd2 * (rt * 0.98) + Z * zc, tg2 * 0.9, rd2 * 0.25, Z * 4.2, K.CARBON * 0.6, 0.3)
                K.bloque(luz, rd2 * (rt * 0.98 + 0.05) + Z * (zc - 1.0), tg2 * 0.55, rd2 * 0.05, Z * 2.0, K.AMBAR * 0.6, 1.0, 0.25 * (1 - i / 5))
        z_prev, r_prev = zt + 0.2, rt
    piedra.perfil_revolucion((0, 0, zf), [(9.6, 120.2, 1.0), (10.2, 120.0, 1.0), (8.4, 120.2, 1.0), (7.0, 110.0, 0.3)], K.PIEDRA * 0.9, lados=20)
    for k in range(11):
        a = 2 * math.pi * k / 11 + rng2.uniform(-0.12, 0.12)
        alto = rng2.uniform(1.0, 6.5) if k != 3 else 11.0
        K.bloque(piedra, (9.4 * math.cos(a), 9.4 * math.sin(a), zf + 120.0 + alto / 2), (math.cos(a) * 0.9, math.sin(a) * 0.9, 0),
                 (-math.sin(a) * 1.4, math.cos(a) * 1.4, 0), Z * alto / 2, K.PIEDRA * 0.95, 1.0)
    # Gran arco roto detrás de la aguja (plano y = 18) con cadenas colgando de sus cabos.
    centro = np.array((0.0, 18.0, zf))
    R_a = 64.0
    for i in range(48):
        a0, a1 = math.pi * i / 48, math.pi * (i + 1) / 48
        am = (a0 + a1) / 2
        if 0.43 * math.pi < am < 0.58 * math.pi:
            continue
        d = np.array((math.cos(am), 0.0, math.sin(am)))
        tg = np.array((-math.sin(am), 0.0, math.cos(am)))
        p = centro + d * (R_a + 2.5)
        K.bloque(piedra, p, tg * (R_a * (a1 - a0) / 2 * 0.98), np.array((0, 1.0, 0)) * 2.4, d * 3.0, K.PIEDRA * (0.82 + 0.06 * (i % 2)), 1.0)
        K.bloque(piedra, centro + d * (R_a + 5.8), tg * (R_a * (a1 - a0) / 2 * 0.9), np.array((0, 1.0, 0)) * 2.8, d * 0.4, K.PIEDRA, 1.0)
    for s in (-1, 1):
        pie = centro + np.array((s * (R_a + 2.5), 0, 0))
        K.bloque(piedra, (pie[0], pie[1], (zf - 36.0) / 2 + 1.0), (4.0, 0, 0), (0, 3.6, 0), Z * (zf + 36.0) / 2, K.PIEDRA * 0.78, 0.7)
        K.bloque(piedra, (pie[0], pie[1], zf + 1.2), (4.8, 0, 0), (0, 4.2, 0), Z * 1.2, K.PIEDRA * 0.9, 0.9)
        cabo_a = 0.43 * math.pi if s > 0 else 0.58 * math.pi
        cabo = centro + np.array((math.cos(cabo_a), 0, math.sin(cabo_a))) * (R_a + 1.0)
        K.cadena(metal, cabo, cabo - Z * rng.uniform(26, 38) + np.array((s * 2.0, 0, 0)), 2.2, K.HIERRO * 1.4, comba=0.0)
        mid = centro + np.array((math.cos(math.radians(90 - s * 50)), 0, math.sin(math.radians(90 - s * 50)))) * (R_a - 0.5)
        K.cadena(metal, mid, np.array((s * 22.0, 6.0, zf + 19.0)), 1.6, K.HIERRO * 1.3, comba=8.0)
    # Cadenas colosales de la Fragua al labio de la Herida, sobre bolardos.
    for gk in (135.0, 225.0, 262.0, 300.0, 330.0):
        a = math.radians(gk)
        rd = np.array((math.cos(a), math.sin(a), 0.0))
        ancla = rd * 103.0
        z_a = suelo(ancla[0], ancla[1])
        K.bloque(piedra, ancla + Z * (z_a + 2.0), rd * 2.2, horiz(rd) * 2.2, Z * 2.6, K.PIEDRA * 0.8, 0.8)
        K.cadena(metal, rd * 41.0 + Z * (zf + 2.0), ancla + Z * (z_a + 4.4), 2.0, K.HIERRO * 1.3, comba=14.0)
    # Estandartes en los portones.
    for gk in (180.0, 0.0, 90.0):
        a = math.radians(gk)
        rd = np.array((math.cos(a), math.sin(a), 0.0))
        tg = horiz(rd)
        for lado in (-1, 1):
            K.estandarte(tela, luz, rd * (r_out + 0.6) + tg * lado * 5.2 + Z * (zf + 16.5), rd, 2.4, 9.0, rng)


# ---------------------------------------------------------------- 3. Gran Escala, Rellano, Puerta del Alba, Pie

def tangente_escala(s):
    return OJ["tangente_escala"](s)


def escala(gr, rng):
    piedra, metal, luz, tela = gr.piedra, gr.metal, gr.luz, gr.tela
    paso = M.HUELLA
    roto = M.S_ESCALON_ROTO
    s = 0.0
    while s < roto - paso * 0.5:
        x, y, z = M.escala(s + paso / 2)
        tng, nrm = tangente_escala(s + paso / 2)
        # Peldaño macizo hasta la zanca: contrahuella cerrada, sin huecos donde se enganche el controlador.
        c = np.array((x, y, z - 0.35))
        K.bloque(piedra, c, tng * (paso / 2 + 0.01), nrm * (M.ANCHO_ESCALA / 2), Z * 0.35, K.PIEDRA * (0.84 + 0.06 * (int(s / paso) % 3 == 0)), 1.0)
        c = np.array((x, y, z - 0.09))
        K.bloque(metal, c + nrm * 0 + tng * (paso / 2 - 0.03) + Z * 0.085, tng * 0.03, nrm * (M.ANCHO_ESCALA / 2 - 0.1), Z * 0.02, K.BRONCE, 1.0)
        s += paso
    # Zancas, balaustrada del lado del vacío, faroles y arbotantes bajo los tramos.
    s = 0.0
    while s < roto - 1.0:
        a, b = np.array(M.escala(s)), np.array(M.escala(min(s + 1.8, roto - 0.5)))
        tng, nrm = tangente_escala(s + 0.9)
        for lado in (-1, 1):
            K.caja_eje(piedra, a + nrm * lado * (M.ANCHO_ESCALA / 2 + 0.25) - Z * 0.5, b + nrm * lado * (M.ANCHO_ESCALA / 2 + 0.25) - Z * 0.5, 0.5, 1.4,
                       K.PIEDRA * 0.8, 0.85)
        pa = a + nrm * (M.ANCHO_ESCALA / 2 + 0.25)
        K.bloque(piedra, pa + Z * 0.55, tng * 0.16, nrm * 0.16, Z * 0.55, K.PIEDRA, 1.0)
        K.caja_eje(piedra, pa + Z * 1.1, b + nrm * (M.ANCHO_ESCALA / 2 + 0.25) + Z * 1.1, 0.34, 0.16, K.PIEDRA * 1.05, 1.0)
        s += 1.8
    s = 4.0
    while s < roto - 2.0:
        x, y, z = M.escala(s)
        tng, nrm = tangente_escala(s)
        p = np.array((x, y, z))
        K.farol(piedra, luz, p + nrm * (M.ANCHO_ESCALA / 2 + 0.25) + Z * 0.2, alto=1.3, fuerza=0.5 + 0.4 * (s / roto), pedestal=0.28)
        s += 9.5
    s = 3.0
    while s < M.S_PUERTA - M.LARGO_BORDE:
        x, y, z = M.escala(s)
        tng, nrm = tangente_escala(s)
        p = np.array((x, y, z))
        pared = p - nrm * (M.ANCHO_ESCALA / 2 + 1.2)
        if s < roto:
            # Muro de sillería bajo el tramo, cosido a la pared, con un arco ciego cada 7 m.
            pa_ = np.array(M.escala(max(s - 3.5, 0.0)))
            pb_ = np.array(M.escala(min(s + 3.5, roto)))
            mid = (pa_ + pb_) / 2
            K.bloque(piedra, mid - nrm * 0.6 - Z * 4.0, (pb_ - pa_) / 2 * 1.02, nrm * (M.ANCHO_ESCALA / 2 + 1.8), Z * 3.7, K.PIEDRA * 0.8, 0.75)
            K.bloque(piedra, mid + nrm * (M.ANCHO_ESCALA / 2 + 0.6) - Z * 7.0, tng * 1.0, nrm * 0.9, Z * 1.6, K.PIEDRA * 0.7, 0.6)
        else:
            # Por encima del escalón roto: solo ménsulas que esperan y cadenas de quienes no llegaron a forjar.
            K.bloque(piedra, pared + nrm * 1.2 - Z * 0.4, tng * 0.5, nrm * 1.3, Z * 0.35, K.PIEDRA * 0.8, 0.8)
            K.bloque(piedra, pared + nrm * 0.5 - Z * 1.4, tng * 0.45, nrm * 0.5, Z * 0.9, K.PIEDRA * 0.7, 0.7)
            if rng.random() < 0.5:
                largo = rng.uniform(4.0, 12.0)
                K.cadena(metal, pared + nrm * 2.2 - Z * 0.6, pared + nrm * 2.4 - Z * (0.6 + largo), 0.45, K.HIERRO * 1.5)
        s += 7.0 if s < roto else 4.3
    s = 0.0
    # Portales sobre los descansos: el primero entero; los de arriba, rotos (aún no hay escalones).
    for n, a, b, za, zb in M.PERFIL:
        if not n.startswith("Descanso_") or n == "Descanso_Hueco":
            continue
        sm = (a + b) / 2
        x, y, z = M.escala(sm)
        tng, nrm = tangente_escala(sm)
        c = np.array((x, y, z))
        existe = sm < roto
        if existe:
            K.bloque(piedra, c - Z * 0.15, tng * ((b - a) / 2 + 0.2), nrm * (M.ANCHO_ESCALA / 2 + 0.3), Z * 0.15, K.PIEDRA * 0.86, 1.0)
        K.arco(piedra, c, nrm, M.ANCHO_ESCALA + 0.8, 4.2, 1.1, 1.3, K.PIEDRA * 0.9, rng, roto=0.0 if existe else 0.85, dintel=0.9 if existe else 0.0)
        if existe:
            K.estandarte(tela, luz, c - nrm * (M.ANCHO_ESCALA / 2 + 0.95) + Z * 7.4, nrm, 1.6, 5.0, rng)
    # El escalón roto: torcido, partido, con un rojo tenue (lo que la historia necesita ver desde lejos).
    x, y, z = M.ESCALON_ROTO
    tng, nrm = tangente_escala(M.S_ESCALON_ROTO)
    for k, (desp, giro) in enumerate(((-1.0, 0.18), (1.1, -0.32))):
        c = np.array((x, y, z - 0.25 - 0.18 * k)) + nrm * desp * 1.1
        luz.caja_orientada(c, tng * (paso / 2), nrm * 1.05, np.array((0, 0, 0.07)) + nrm * giro * 0.4, L.BRASA, 1.0, 0.85)


def rellano_y_pie(gr, rng):
    piedra, metal, luz, tela = gr.piedra, gr.metal, gr.luz, gr.tela
    # Rellano: puerta de arranque de la Escala, faroles, un banco y estandartes.
    x, y, z = M.escala(0.0)
    tng, nrm = tangente_escala(0.5)
    c = np.array((x, y, z)) - tng * 1.5
    K.arco(piedra, c, nrm, M.ANCHO_ESCALA + 1.4, 5.2, 1.4, 1.6, K.PIEDRA * 0.92, rng, dintel=1.2, apuntado=1.2)
    for lado in (-1, 1):
        K.farol(piedra, luz, c + nrm * lado * (M.ANCHO_ESCALA / 2 + 2.4) - tng * 2.0, alto=1.2, fuerza=0.8)
    rx, ry, rz = M.RELLANO
    rc = np.array((rx, ry, rz))
    radial = unit(np.array((rx, ry, 0.0)))
    tgr = horiz(radial)
    K.bloque(piedra, rc - radial * 2.0 + tgr * 6.0 + Z * 0.25, tgr * 1.2, radial * 0.35, Z * 0.25, K.PIEDRA, 0.9)
    K.estandarte(tela, luz, rc + radial * 6.8 + tgr * 8.0 + Z * 6.0, -radial, 1.8, 6.0, rng)
    # Puerta del Alba: dos pilares forjados, un arco apuntado y el anillo de la referencia, con el alba detrás.
    px, py, pz = M.PUERTA
    tng, nrm = tangente_escala(M.S_PUERTA)
    c = np.array((px, py, pz))
    # La grada forjada desemboca por el este, a 4 m del eje del portal.
    ancho_alba = 13.0
    K.arco(piedra, c, tng, ancho_alba, 12.0, 2.4, 2.6, K.PIEDRA, rng, apuntado=1.35, dintel=0.0)
    for lado in (-1, 1):
        pilar = c + tng * lado * (ancho_alba * 0.5 + 1.2)
        K.bloque(metal, pilar + nrm * 1.35 + Z * 6.0, tng * 1.0, nrm * 0.08, Z * 5.5, K.BRONCE * 1.2, 1.0)
        K.prisma(piedra, pilar + Z * 12.0, 1.4, 4.0, K.PIEDRA, lados=4, estrecha=0.3, punta=2.5, giro=0.78)
    s0, s1 = M.S_PUERTA - M.LARGO_BORDE / 2, M.S_PUERTA + M.LARGO_BORDE / 2
    for k in range(8):
        sa, sb = s0 + (s1 - s0) * k / 8, s0 + (s1 - s0) * (k + 1) / 8
        a, b = np.array(M.escala(sa), float), np.array(M.escala(sb), float)
        a[2] = b[2] = M.Z_BORDE
        cc = (a + b) / 2 - nrm * 1.2
        K.bloque(piedra, cc - Z * 1.5, (b - a) / 2 * 1.02, nrm * (M.ANCHO_ESCALA / 2 + 1.9), Z * 1.5, K.PIEDRA * 0.86, 0.9)
        K.bloque(piedra, cc - Z * 4.0 - nrm * 1.0, (b - a) / 2 * 0.5, nrm * 2.2, Z * 1.2, K.PIEDRA * 0.7, 0.6)
    anillo_c = c + Z * 22.0 - nrm * 1.0
    for i in range(36):
        a0, a1 = 2 * math.pi * i / 36, 2 * math.pi * (i + 1) / 36
        if i in (8, 9):
            continue
        am = (a0 + a1) / 2
        d = tng * math.cos(am) + Z * math.sin(am)
        tg = -tng * math.sin(am) + Z * math.cos(am)
        K.bloque(piedra, anillo_c + d * 10.0, tg * (10.0 * (a1 - a0) / 2 * 0.97), nrm * 1.2, d * 1.0, K.PIEDRA * 0.95, 1.0)
    # Alba: una lámina cálida y pálida detrás del vano y un haz vertical, delicados.
    gr.velo.cinta(lambda u: c + tng * (u - 0.5) * 7.0 - nrm * 1.6, lambda u: c + tng * (u - 0.5) * 7.0 - nrm * 1.6 + Z * 15.0,
                  tuple(K.CALIDA), 8, 4, lambda u, v: float(math.sin(math.pi * u) * (1 - v * 0.6) * 0.75), cae=0.0)
    gr.velo.cinta(lambda u: anillo_c + tng * (u - 0.5) * 6.0 - nrm * 2.0, lambda u: anillo_c + tng * (u - 0.5) * 14.0 - nrm * 2.0 + Z * 160.0,
                  (0.85, 0.66, 0.62), 10, 3, lambda u, v: float(math.sin(math.pi * u) * (1 - v) ** 2 * 0.35), cae=0.0)
    gr.velo.cinta(lambda u: anillo_c + tng * math.cos(u * 2 * math.pi) * 9.0 + Z * math.sin(u * 2 * math.pi) * 9.0 - nrm * 1.8,
                  lambda u: anillo_c - nrm * 1.8, (0.9, 0.72, 0.6), 4, 24, lambda u, v: float(0.4 * v), cae=0.0)
    # Pie de la Escala: pilares colosales que llevan la mirada arriba, el arco caído y los restos del escalón.
    g = M.ANGULO_ESCALON_ROTO
    for dg, alto in ((3.6, 46.0), (-3.4, 38.0)):
        q = np.array(M.en_pared(g + dg, 16.0, 0.0))
        rd = unit((q[0], q[1], 0.0))
        z0 = suelo(q[0], q[1])
        K.bloque(piedra, q + Z * (z0 + alto / 2 - 4.0), horiz(rd) * 2.2, rd * 2.2, Z * (alto / 2 + 3.0), K.PIEDRA * 0.86, 0.85)
        K.bloque(piedra, q + Z * (z0 - 1.0), horiz(rd) * 3.0, rd * 3.0, Z * 2.6, K.PIEDRA * 0.8, 0.6)
        for k in range(1, int(alto // 8)):
            K.bloque(piedra, q + Z * (z0 + k * 8.0), horiz(rd) * 2.5, rd * 2.5, Z * 0.3, K.PIEDRA * 0.95, 0.95)
        K.farol(piedra, luz, q - rd * 3.5 + Z * z0, alto=1.2, fuerza=0.6)
    q0 = np.array(M.en_pared(g - 9.0, 22.0, 0.0))
    if libre(q0[0], q0[1], 6.0, 3.0):
        for i in range(7):
            p = q0 + unit((rng.uniform(-1, 1), rng.uniform(-1, 1), 0)) * rng.uniform(0, 8)
            K.bloque(piedra, p + Z * (suelo(p[0], p[1]) + 0.6), (rng.uniform(1, 2.2), 0, 0), (0, rng.uniform(0.8, 1.4), 0), Z * 0.8, K.PIEDRA * 0.85, 0.7)
    rx, ry, _ = M.RESTOS_ESCALON
    for k in range(6):
        p = np.array((rx + rng.uniform(-4, 4), ry + rng.uniform(-4, 4), 0.0))
        p[2] = suelo(p[0], p[1]) + 0.15
        luz.caja((p[0], p[1], p[2]), rng.uniform(0.4, 1.2), rng.uniform(0.3, 0.6), 0.09, L.BRASA * 0.8, 1.0, 0.35, giro=rng.uniform(0, 180))


# ---------------------------------------------------------------- 4. Las Celdas

NIVELES_CELDAS = (6.0, 22.0, 40.0, 60.0, 80.0)
G0_CELDAS, G1_CELDAS = 170.0, 199.0


def celdas(gr, rng):
    piedra, metal, luz, tela, follaje = gr.piedra, gr.metal, gr.luz, gr.tela, gr.follaje
    fondo = 8.0
    for nivel, z in enumerate(NIVELES_CELDAS):
        # Losa de la galería y ménsulas bajo ella.
        g = G0_CELDAS
        while g < G1_CELDAS - 0.01:
            g1 = min(g + 1.2, G1_CELDAS)
            a, b = np.array(M.en_pared(g, fondo / 2, z)), np.array(M.en_pared(g1, fondo / 2, z))
            c = (a + b) / 2
            rd = unit((c[0], c[1], 0.0))
            ext = fondo / 2 + (2.0 if (nivel == 3 and 176.8 < g < 181.2) else 0.0)
            K.bloque(piedra, c - Z * 0.45 + rd * (ext - fondo / 2) / 2 * 0, (b - a) / 2 * 1.02, rd * ext, Z * 0.45, K.PIEDRA * 0.82, 0.9)
            if nivel > 0:
                K.bloque(piedra, c - rd * 1.0 - Z * 1.6, (b - a) / 2 * 0.25, rd * 2.5, Z * 1.1, K.PIEDRA * 0.72, 0.6)
            g = g1
        # Arcada del frente.
        pts = [M.en_pared(gg, fondo - 0.4, z) for gg in np.linspace(G0_CELDAS, G1_CELDAS, 40)]
        K.arcada(piedra, pts, 5.0, 3.4, 1.0, 1.1, K.PIEDRA * 0.9, rng, roto=0.12 if nivel < 4 else 0.3, dintel=0.9)
        # Antepecho entre los pilares.
        for gg in np.arange(G0_CELDAS + 0.6, G1_CELDAS, 1.15):
            if nivel == 3 and 177.0 < gg < 181.0:
                continue
            a, b = np.array(M.en_pared(gg - 0.5, fondo - 0.4, z)), np.array(M.en_pared(gg + 0.5, fondo - 0.4, z))
            K.bloque(piedra, (a + b) / 2 + Z * 0.5, (b - a) / 2, horiz(b - a) * 0.3, Z * 0.5, K.PIEDRA * 0.86, 0.9)
        # Celdas: vanos en arco tallados en la roca, con reja; unas pocas con una luz muy tenue dentro.
        for gg in np.arange(G0_CELDAS + 1.0, G1_CELDAS - 0.5, 2.3):
            es_lia = nivel == 4 and abs(gg - 175.6) < 1.2
            gq = 175.6 if es_lia else gg + rng.uniform(-0.3, 0.3)
            c = np.array(M.en_pared(gq, 0.25, z))
            rd = unit((c[0], c[1], 0.0))
            tg = horiz(rd)
            K.bloque(piedra, c - rd * 0.2 + Z * 2.2, tg * 1.5, rd * 0.35, Z * 2.2, K.CARBON * 0.45, 0.25)
            K.arco(piedra, c + rd * 0.35, tg, 2.8, 2.6, 0.55, 0.7, K.PIEDRA * 0.95, rng, dovelas=7)
            if es_lia:
                K.bloque(metal, c + rd * 0.45 + Z * 2.0, tg * 1.35, rd * 0.06, Z * 2.0, K.BRONCE * 0.9, 0.9)
                K.punto_de_luz(luz, c - rd * 0.1 + Z * 1.6, 0.35, 0.8, registrar=True)
            else:
                K.reja(metal, c + rd * 0.45, tg, 2.7, 3.9, K.HIERRO * 1.4)
                if rng.random() < 0.18:
                    K.punto_de_luz(luz, c - rd * 0.15 + Z * 1.4, 0.18, 0.45)
        # Estandartes y faroles colgados en la arcada; enredaderas carmesí que bajan.
        for gg in np.arange(G0_CELDAS + 2.0, G1_CELDAS - 1.0, 5.5):
            c = np.array(M.en_pared(gg, fondo - 0.2, z + 6.6))
            K.estandarte(tela, luz, c, unit((c[0], c[1], 0)), 1.5, 4.0, rng, emblema=nivel % 2 == 0)
        for gg in rng.uniform(G0_CELDAS, G1_CELDAS, 4):
            top = np.array(M.en_pared(float(gg), fondo - 0.3, z + 6.2))
            largo = rng.uniform(5.0, 14.0)
            for k in range(int(largo / 0.9)):
                q = top - Z * k * 0.9 + unit((top[0], top[1], 0)) * 0.1 * math.sin(k)
                K.roca(follaje, q, (0.45, 0.45, 0.4), K.CARMESI * rng.uniform(0.6, 1.0), rng, aplastar=1.0, rugosidad=0.4)
        if nivel > 0:
            for gg in rng.uniform(G0_CELDAS + 1, G1_CELDAS - 1, 3):
                a = np.array(M.en_pared(float(gg), fondo - 1.2, z - 1.0))
                K.cadena(metal, a, a - Z * rng.uniform(4.0, 12.0), 0.35, K.HIERRO * 1.5)
    # Cornisa superior y coronación sobre el último nivel.
    for gg in np.arange(G0_CELDAS, G1_CELDAS, 1.2):
        a, b = np.array(M.en_pared(gg, 1.6, 92.0)), np.array(M.en_pared(gg + 1.2, 1.6, 92.0))
        K.bloque(piedra, (a + b) / 2, (b - a) / 2 * 1.02, horiz(b - a) * 1.8, Z * 0.6, K.PIEDRA * 0.8, 0.9)
    # Ascensores de contrapeso (A1): vigas, poleas, cadenas, cestas y contrapesos. Fuera de las galerías.
    for k, gg in enumerate((176.0, 184.0, 192.0)):
        top = np.array(M.en_pared(gg, 10.0, 88.0))
        base = np.array(M.en_pared(gg, 0.0, 88.0))
        K.caja_eje(piedra, base, top + unit((top[0], top[1], 0)) * 0.8, 1.0, 1.2, K.PIEDRA * 0.75, 0.9)
        rd = unit((top[0], top[1], 0))
        tg = horiz(rd)
        K.prisma(metal, top - tg * 0.4, 1.3, 0.8, K.HIERRO * 1.6, lados=12, eje=tg)
        for lado, cesta_z in ((-1, NIVELES_CELDAS[k + 1]), (1, 30.0 + 15 * k)):
            p = top + tg * lado * 0.9
            K.cadena(metal, p, p.copy() * np.array((1, 1, 0)) + Z * (cesta_z + 2.4), 0.5, K.HIERRO * 1.6)
            q = p * np.array((1, 1, 0)) + Z * cesta_z
            if lado < 0:
                for i in range(4):
                    K.bloque(madera := metal, q + Z * (1.2 + i * 0.35), tg * 1.4, rd * 1.4, Z * 0.06, K.MADERA * 1.2, 0.9)
                K.bloque(metal, q + Z * 0.15, tg * 1.5, rd * 1.5, Z * 0.15, K.MADERA, 0.8)
            else:
                K.bloque(metal, q + Z * 1.2, tg * 0.9, rd * 0.9, Z * 1.2, K.HIERRO * 1.2, 0.9)
    K.farol(piedra, luz, np.array(M.CELDAS_PIE) + Z * suelo(*M.CELDAS_PIE[:2]) * 0 - Z * 0.0 + np.array((6.0, 0, 0)), alto=1.2, fuerza=0.7)


# ---------------------------------------------------------------- 5. Los Fuelles

def fuelles(gr, rng):
    piedra, metal, luz, tela = gr.piedra, gr.metal, gr.luz, gr.tela
    zf = M.FUELLES[2]
    for k, g in enumerate((130.0, 133.5, 137.0)):
        c = np.array(M.en_pared(g, 14.0, zf))
        rd = unit((c[0], c[1], 0.0))     # hacia fuera de la caldera (hacia la pared)
        tg = horiz(rd)
        esc = 1.0 - 0.08 * k
        # Fuelle de acordeón: tablas de madera y pliegues de cuero oscuro, sobre un zócalo de piedra.
        K.bloque(piedra, c + Z * 0.8, tg * 6.8 * esc, rd * 3.6 * esc, Z * 0.8, K.PIEDRA * 0.8, 0.7)
        z = zf + 1.6
        for p in range(7):
            ancho = (6.0 if p % 2 == 0 else 5.3) * esc
            h = 0.9
            K.bloque(tela if p % 2 else metal, np.array((c[0], c[1], z + h / 2)), tg * ancho, rd * (3.0 if p % 2 == 0 else 2.6) * esc, Z * h / 2,
                     (K.TELA * 0.8 if p % 2 else K.MADERA * 1.1), 0.85)
            z += h
        K.bloque(metal, np.array((c[0], c[1], z + 0.25)), tg * 6.4 * esc, rd * 3.3 * esc, Z * 0.25, K.MADERA * 1.2, 1.0)
        K.caja_eje(metal, np.array((c[0], c[1], z + 0.5)) - tg * 6.0, np.array((c[0], c[1], z + 3.5)) - tg * 9.0, 0.5, 0.5, K.MADERA, 1.0)
        # Tobera hacia la pared y conducto de piedra que sube hasta la boca monumental.
        bo = c + rd * 3.0 * esc + Z * 3.5
        pared_p = np.array(M.en_pared(g, 1.2, zf + 3.5))
        K.caja_eje(piedra, bo, pared_p, 2.4, 2.4, K.PIEDRA * 0.85, 0.8)
        K.caja_eje(piedra, pared_p + Z * 1.0, pared_p + Z * (24.0 + 4 * k), 3.0, 3.0, K.PIEDRA * 0.78, 0.8)
        boca = np.array(M.en_pared(g, -0.6, zf + 26.0 + 4 * k))
        K.arco(piedra, boca, tg, 7.0, 6.0, 1.8, 2.4, K.PIEDRA * 0.9, rng, apuntado=1.3, dintel=1.4)
        K.bloque(piedra, boca - rd * 0.8 + Z * 6.5, tg * 3.4, rd * 0.4, Z * 6.5, K.CARBON * 0.4, 0.2)
        # Telas rasgadas que cuelgan quietas: el aire todavía no corre.
        for j in range(3):
            K.estandarte(tela, luz, boca + rd * 1.4 + tg * (j - 1) * 2.0 + Z * 12.5, -rd, 1.2, rng.uniform(8, 14), rng,
                         color=K.TELA * 0.7, emblema=False)
    # Telas largas sobre toda la terraza (las de la llegada, ahora tela de verdad).
    for g in (127.5, 129.8, 132.0, 134.6, 136.9, 139.0):
        c = np.array(M.en_pared(g, 1.8, zf + rng.uniform(38.0, 54.0)))
        K.estandarte(tela, luz, c, -unit((c[0], c[1], 0)), rng.uniform(1.6, 2.4), rng.uniform(18.0, 28.0), rng, color=K.MALVA * 0.55, emblema=False)
    # Balaustrada en el labio de la terraza y faroles.
    for gg in np.arange(126.8, 140.4, 0.7):
        a = np.array(M.en_pared(gg, 31.2, zf))
        b = np.array(M.en_pared(gg + 0.7, 31.2, zf))
        if rng.random() < 0.12:
            continue
        K.bloque(piedra, (a + b) / 2 + Z * 0.5, (b - a) / 2, horiz(b - a) * 0.3, Z * 0.5, K.PIEDRA * 0.85, 0.9)
    for gg in (128.0, 139.0):
        K.farol(piedra, luz, np.array(M.en_pared(gg, 26.0, zf)), alto=1.2, fuerza=0.7)


# ---------------------------------------------------------------- 6. Cantera de Obsidiana

def cantera(gr, rng):
    obs, luz, piedra, metal = gr.obsidiana, gr.luz, gr.piedra, gr.metal
    poli = OJ["OBSIDIANA_POLI"]
    claves = [M.S[n][:2] for n in ("Obsidiana_Entrada", "Vera", "Jardin_Vidrio", "Obsidiana_Alta")] + [M.TOBOGANES[0][1][0][:2]]
    corredores = [(M.S["Obsidiana_Entrada"], M.S["Vera"]), (M.S["Vera"], M.S["Obsidiana_Alta"]), (M.S["Obsidiana_Entrada"], M.S["Jardin_Vidrio"])]

    def despejado(x, y, m=7.0):
        if any(math.hypot(x - a, y - b) < m for a, b in claves):
            return False
        for a, b in corredores:
            if float(OJ["dist_polilinea"](np.array([x]), np.array([y]), [a, b])[0]) < 5.0:
                return False
        return libre(x, y, 3.5, 2.0)

    # Grandes esquirlas al fondo, contra la pared: la silueta que se ve desde el Ojo.
    for g in np.arange(-26.0, 32.0, 1.1):
        if rng.random() < 0.15:
            continue
        base = np.array(M.en_pared(g, rng.uniform(3.0, 18.0), 0.0))
        if not despejado(base[0], base[1], 6.0):
            continue
        base[2] = suelo(base[0], base[1]) - 2.0
        rd = unit((base[0], base[1], 0))
        eje = unit(-rd * rng.uniform(0.15, 0.55) + Z + horiz(rd) * rng.uniform(-0.3, 0.3))
        K.cristal(obs, luz, base, eje, rng.uniform(18, 58), rng.uniform(3.0, 7.5), rng, veta=0.35)
    # Racimos en los bancales.
    intentos = 0
    puestos = 0
    while puestos < 110 and intentos < 6000:
        intentos += 1
        x, y = rng.uniform(232, 332), rng.uniform(-85, 130)
        if not OJ["en_poligono"](np.array([x]), np.array([y]), poli)[0] or not despejado(x, y):
            continue
        z0 = suelo(x, y)
        puestos += 1
        for _ in range(int(rng.integers(2, 6))):
            eje = unit((rng.uniform(-0.5, 0.5), rng.uniform(-0.5, 0.5), 1.0))
            K.cristal(obs, luz, (x + rng.uniform(-2, 2), y + rng.uniform(-2, 2), z0 - 0.6), eje, rng.uniform(3, 14), rng.uniform(0.6, 2.2), rng, veta=0.2)
    # Al pie de cada frente de bancal (d = 86 - 86 k / 6 de la pared), cristales apoyados contra el escalón.
    for kb in range(1, 6):
        d_b = 86.0 - 86.0 * kb / 6.0
        for g in np.arange(-22.0, 28.0, 1.4):
            if rng.random() < 0.35:
                continue
            b = np.array(M.en_pared(g, d_b + rng.uniform(0.8, 3.5), 0.0))
            if not OJ["en_poligono"](np.array([b[0]]), np.array([b[1]]), poli)[0] or not despejado(b[0], b[1], 6.0):
                continue
            rd = unit((b[0], b[1], 0.0))
            b[2] = suelo(b[0], b[1]) - 0.8
            for _ in range(int(rng.integers(1, 4))):
                eje = unit(Z + rd * rng.uniform(0.1, 0.5) + horiz(rd) * rng.uniform(-0.4, 0.4))
                K.cristal(obs, luz, b + horiz(rd) * rng.uniform(-1.5, 1.5), eje, rng.uniform(5, 16), rng.uniform(0.9, 2.6), rng, veta=0.25)
    # Atrezo de cantera (decorativo): grúa de madera, andamio, vagonetas y raíles; un portal tallado arriba.
    for (x, y) in ((262.0, -44.0), (300.0, -20.0)):
        if not despejado(x, y, 5.0):
            continue
        z0 = suelo(x, y)
        b = np.array((x, y, z0))
        for i in range(4):
            K.caja_eje(metal, b + np.array(((i % 2) * 3 - 1.5, (i // 2) * 3 - 1.5, 0)), b + np.array(((i % 2) * 2 - 1.0, (i // 2) * 2 - 1.0, 14.0)),
                       0.35, 0.35, K.MADERA, 0.9)
        for zz in (4.0, 8.0, 12.0):
            K.bloque(metal, b + Z * zz, (1.8, 0, 0), (0, 1.8, 0), Z * 0.12, K.MADERA * 1.1, 0.9)
        K.caja_eje(metal, b + Z * 14.0, b + Z * 14.0 + np.array((-12.0, 4.0, 6.0)), 0.5, 0.5, K.MADERA, 1.0)
        punta = b + Z * 20.0 + np.array((-12.0, 4.0, 0.0))
        K.cadena(metal, punta, punta - Z * 7.0, 0.4, K.HIERRO * 1.5)
        K.cristal(obs, luz, punta - Z * 10.5, Z, 2.4, 1.3, rng)
    for (x, y) in ((252.0, -10.0), (258.0, -16.0)):
        if despejado(x, y, 3.0):
            z0 = suelo(x, y)
            K.bloque(metal, (x, y, z0 + 0.9), (1.2, 0, 0), (0, 0.8, 0), Z * 0.55, K.MADERA * 1.1, 0.85)
            for s in (-1, 1):
                K.prisma(metal, (x + s * 0.8, y - 0.9, z0 + 0.35), 0.35, 0.15, K.HIERRO * 1.4, lados=10, eje=(0, 1.0, 0))
    ax, ay, az = M.S["Obsidiana_Alta"]
    q = np.array((ax + 14.0, ay + 10.0, 0.0))
    q[2] = suelo(q[0], q[1])
    if despejado(q[0], q[1], 4.0):
        K.arco(piedra, q, (0.0, 1.0, 0.0), 5.0, 4.5, 1.4, 2.0, K.PIEDRA * 0.95, rng, dintel=1.0)
        K.farol(piedra, luz, q + np.array((-2.0, -4.0, 0.0)), alto=1.1, fuerza=0.7)
    for n in ("Obsidiana_Entrada", "Jardin_Vidrio"):
        x, y, _ = M.S[n]
        K.farol(piedra, luz, np.array((x + 4.5, y - 4.5, suelo(x + 4.5, y - 4.5))), alto=1.1, fuerza=0.6)


# ---------------------------------------------------------------- 7. Puentes y cornisas

def puentes(gr, rng):
    for nombre in ("Puente_Escoria", "Puente_Veta"):
        pts = [p for n, a, p in M.CAMINOS if n == nombre][0]
        ancho = [a for n, a, p in M.CAMINOS if n == nombre][0]
        K.puente_de_arcos(gr.piedra, gr.metal, gr.luz, pts, ancho, None, rng, vano=16.0, libre=lambda x, y: libre(x, y, 6.0, 3.0),
                          surco=(nombre == "Puente_Veta"))


def rellanos_de_puente(gr):
    """El Puente de la Veta acaba 3 m antes del primer bancal de la Cantera: un rellano de llegada salva el hueco."""
    pts = [p for n, a, p in M.CAMINOS if n == "Puente_Veta"][0]
    a, b = np.array(pts[-2], float), np.array(pts[-1], float)
    t = unit((b - a) * np.array((1, 1, 0)))
    c = b + t * 4.0
    K.bloque(gr.piedra, c - Z * 1.0, t * 6.0, horiz(t) * 4.5, Z * 1.0, K.PIEDRA * 0.85, 0.9)
    K.bloque(gr.piedra, c - Z * 6.0, t * 5.0, horiz(t) * 3.8, Z * 4.0, K.PIEDRA * 0.7, 0.6)


G_ESCALINATA = 144.2


def escalinata_fuelles(piedra):
    """El tramo final de la Cornisa del Viento (rescoldo_mapa) entra en la terraza de los Fuelles 6-7 m por debajo de su
    superficie. Sin tocar terreno ni plano: desde 144,2° una escalinata tallada (contrahuella 0,25 m) sube a 145 m."""
    pts = [p for n, a, p in M.CAMINOS if n == "Cornisa_Viento"][0]
    g_ini, g_fin = 175.6, 136.0
    z0 = 80.0 + 65.0 * (g_ini - G_ESCALINATA) / (g_ini - g_fin)
    g_top = 140.3
    n = int(math.ceil((M.FUELLES[2] - z0) / 0.25))
    for i in range(n):
        g0 = G_ESCALINATA + (g_top - G_ESCALINATA) * i / n
        g1 = G_ESCALINATA + (g_top - G_ESCALINATA) * (i + 1) / n
        a, b = np.array(M.en_pared(g0, 4.0, 0.0)), np.array(M.en_pared(g1, 4.0, 0.0))
        top = min(z0 + (i + 1) * (M.FUELLES[2] - z0) / n, M.FUELLES[2])
        c = (a + b) / 2
        K.bloque(piedra, np.array((c[0], c[1], top - 1.2)), (b - a) / 2 * 1.05, horiz(b - a) * 2.9, Z * 1.2, K.PIEDRA * (0.8 + 0.06 * (i % 2)), 0.9)
    # Último tramo, ya a 145 m, hasta el borde de la terraza.
    a, b = np.array(M.en_pared(g_top, 4.0, 0.0)), np.array(M.en_pared(139.0, 4.0, 0.0))
    c = (a + b) / 2
    K.bloque(piedra, np.array((c[0], c[1], M.FUELLES[2] - 1.2)), (b - a) / 2 * 1.05, horiz(b - a) * 2.9, Z * 1.2, K.PIEDRA * 0.82, 0.9)


def cornisas(gr, rng):
    piedra, luz = gr.piedra, gr.luz
    for nombre in ("Cornisa_Viento", "Senda_Brecha"):
        pts = [p for n, a, p in M.CAMINOS if n == nombre][0]
        ancho = [a for n, a, p in M.CAMINOS if n == nombre][0]
        for a, b in zip(pts[:-1], pts[1:]):
            a, b = np.array(a, float), np.array(b, float)
            n = max(1, int(np.linalg.norm(b[:2] - a[:2]) / 3.0))
            for k in range(n):
                pa, pb = a + (b - a) * k / n, a + (b - a) * (k + 1) / n
                gm = M.angulo(*((pa + pb) / 2)[:2])
                if nombre == "Senda_Brecha" and 244.0 <= gm <= 248.0:
                    continue
                if nombre == "Cornisa_Viento" and gm < G_ESCALINATA:
                    continue
                t = unit(pb - pa)
                lado = horiz(t)
                c = (pa + pb) / 2
                rd = unit((c[0], c[1], 0))
                fuera = -rd if np.dot(lado, -rd) > 0 else rd
                K.bloque(piedra, c - Z * 0.4, (pb - pa) / 2 * 1.04, lado * (ancho / 2 + 0.5), Z * 0.4, K.PIEDRA * 0.82, 0.9)
                K.bloque(piedra, c - Z * 1.5 - fuera * 0.4, (pb - pa) / 2 * 0.3, lado * 1.6, Z * 0.8, K.PIEDRA * 0.7, 0.6)
                K.bloque(piedra, c - rd * 0 + (-rd) * (ancho / 2 + 0.2) * (1 if np.dot(-rd, -rd) else 1) + Z * 0.45, (pb - pa) / 2 * 1.01,
                         rd * 0.25, Z * 0.45, K.PIEDRA * 0.9, 0.9)
                if k % 9 == 4:
                    K.punto_de_luz(luz, c - rd * (ancho / 2 + 0.2) + Z * 1.2, 0.2, 0.6)
    escalinata_fuelles(piedra)
    for x, y, z, r in M.SALTOS_BRECHA:
        K.prisma(piedra, (x, y, z - 6.0), r, 6.0, K.PIEDRA * 0.85, lados=8, estrecha=1.0)


# ---------------------------------------------------------------- 8. Llano de los Sentados, Vado y Pie

def llano(gr, rng):
    piedra, metal, luz, follaje = gr.piedra, gr.metal, gr.luz, gr.follaje
    fragua = np.array((0.0, 0.0))
    for (x, y, esc) in ((-128.0, -218.0, 15.0), (98.0, -162.0, 13.0)):
        for _ in range(30):
            if libre(x, y, 16.0, 15.0):
                break
            x, y = x + rng.uniform(-6, 6), y + rng.uniform(-6, 6)
        mira = math.degrees(math.atan2(fragua[1] - y, fragua[0] - x))
        K.estatua_encapuchada(piedra, (x, y, suelo(x, y) - 0.4), mira, esc, rng)
    # Restos de monumentos: columnas rotas, arcos caídos, un obelisco tumbado.
    puestos = 0
    for _ in range(400):
        if puestos >= 26:
            break
        x, y = rng.uniform(-170, 120), rng.uniform(-260, -95)
        if M.distancia_a_pared(x, y) < 25 or math.hypot(x, y) < 112 or math.hypot(x - OX, y - OY) < 40 or not libre(x, y, 6.0, 4.0):
            continue
        z0 = suelo(x, y)
        r = rng.random()
        if r < 0.55:
            K.columna(piedra, (x, y, z0 - 0.3), rng.uniform(0.7, 1.2), rng.uniform(5, 11), K.PIEDRA * 0.82, rng, rota=True)
        elif r < 0.8:
            K.arco(piedra, (x, y, z0 - 0.3), (math.cos(rng.uniform(0, 6)), math.sin(rng.uniform(0, 6)), 0), rng.uniform(4, 6.5),
                   rng.uniform(3.5, 6), 1.1, 1.3, K.PIEDRA * 0.82, rng, roto=0.7)
        else:
            d = unit((rng.uniform(-1, 1), rng.uniform(-1, 1), 0.0))
            K.prisma(piedra, (x, y, z0 + 0.6), 1.3, rng.uniform(9, 15), K.PIEDRA * 0.78, lados=4, estrecha=0.6, punta=1.5, eje=d)
        puestos += 1
    # Cadenas clavadas al suelo junto a algunos Sentados: el autocastigo.
    for (x, y) in ALMAS:
        if rng.random() > 0.45:
            continue
        a = rng.uniform(0, 2 * math.pi)
        st = np.array((x + 2.2 * math.cos(a), y + 2.2 * math.sin(a), 0.0))
        st[2] = suelo(st[0], st[1])
        K.bloque(metal, st + Z * 0.35, (0.07, 0, 0), (0, 0.07, 0), Z * 0.45, K.HIERRO * 1.5, 0.9)
        K.cadena(metal, st + Z * 0.7, np.array((x, y, suelo(x, y) + 0.3)), 0.12, K.HIERRO * 1.6, comba=0.25)
    # Objetos abandonados: ruedas, arcones, faroles volcados.
    for _ in range(18):
        x, y = rng.uniform(-150, 90), rng.uniform(-240, -110)
        if not libre(x, y, 4.5, 2.2) or math.hypot(x - OX, y - OY) < 25:
            continue
        z0 = suelo(x, y)
        if rng.random() < 0.4:
            K.prisma(metal, (x, y, z0 + 0.15), rng.uniform(0.5, 0.8), 0.14, K.MADERA * 1.1, lados=10)
        elif rng.random() < 0.7:
            K.bloque(metal, (x, y, z0 + 0.3), (0.5, 0, 0), (0, 0.35, 0), Z * 0.3, K.MADERA, 0.8)
        else:
            K.bloque(metal, (x, y, z0 + 0.15), (0.18, 0, 0), (0, 0.18, 0), Z * 0.15, K.HIERRO * 1.6, 0.9)
    # Árboles carmesí marchitos en los bordes del Llano.
    for _ in range(14):
        x, y = rng.uniform(-200, 140), rng.uniform(-270, -90)
        if M.distancia_a_pared(x, y) < 14 or math.hypot(x - OX, y - OY) < 35 or not libre(x, y, 6.0, 4.0) or math.hypot(x, y) < 105:
            continue
        K.arbol(piedra, follaje, (x, y, suelo(x, y)), rng.uniform(7, 13), rng, hojas=0.55)
    # Vado de Pómez (antes de la Fragua): piedras porosas dormidas en el labio norte de la Herida.
    for _ in range(26):
        a = math.radians(rng.uniform(20, 110))
        r = rng.uniform(98, 140)
        x, y = r * math.cos(a), r * math.sin(a)
        if not libre(x, y, 5.0, 2.0):
            continue
        K.roca(gr.roca, (x, y, suelo(x, y) - 0.4), (rng.uniform(1.2, 4.0), rng.uniform(1.0, 3.0), rng.uniform(0.8, 2.2)), K.POMEZ, rng,
               aplastar=0.8, rugosidad=0.45, poros=0.45)


# ---------------------------------------------------------------- 9. El Ojo (lo que se pisa y se toca)

def eje_senda(d):
    """Punto y dirección de la Senda de Amparo a d metros del Ojo."""
    pts = np.array([p[:2] for p in SENDA], float)
    largos = np.r_[0, np.cumsum(np.linalg.norm(np.diff(pts, axis=0), axis=1))]
    d = min(max(d, 0.0), largos[-1])
    p = np.array([np.interp(d, largos, pts[:, k]) for k in range(2)])
    q = np.array([np.interp(min(d + 0.5, largos[-1]), largos, pts[:, k]) for k in range(2)])
    q0 = np.array([np.interp(max(d - 0.5, 0), largos, pts[:, k]) for k in range(2)])
    t = unit(np.r_[q - q0, 0.0])
    return np.r_[p, 0.0], t, largos[-1]


def lejos_de_costras(x, y, m):
    return all(math.hypot(x - cx, y - cy) > r + m for cx, cy, r in M.COSTRAS_A0)


def ojo(vis, sol, rng):
    """Detalle de la llegada. `vis`: sin colisión; `sol`: con colisión (pilares, pedestales, troncos, rocas)."""
    _, _, largo = eje_senda(0)
    # Senda empedrada: Amparo barre la ceniza y debajo aparecen las losas antiguas.
    empedrar(vis.piedra, SENDA, 4.8, rng, desde=7.5)
    # Anillo de piedra roto alrededor del cráter: el Ojo fue un lugar construido.
    for i in range(44):
        a = 2 * math.pi * i / 44
        if rng.random() < 0.3:
            continue
        rd = np.array((math.cos(a), math.sin(a), 0.0))
        c = np.array((OX, OY, 0.0)) + rd * 8.6
        K.bloque(vis.piedra, c + Z * (suelo(c[0], c[1]) + 0.05), horiz(rd) * 0.55, rd * 0.4, Z * 0.11, K.PIEDRA * 0.8, 0.85)
    # Puerta del Ojo: un arco antiguo sobre la senda, con un estandarte. Pilares con colisión.
    for d_arco in (9.0, 10.0, 11.0, 8.0):
        p, t, _ = eje_senda(d_arco)
        n = horiz(t)
        ok = all(lejos_de_costras(*(p + n * s * 4.9)[:2], 2.0) for s in (-1, 1))
        if ok:
            break
    zc = suelo(p[0], p[1]) - 0.2
    K.arco(vis.piedra, p + Z * zc, n, 8.4, 6.2, 1.5, 1.7, K.PIEDRA * 0.95, rng, dintel=1.1, apuntado=1.12)
    for s in (-1, 1):
        q = p + n * s * (4.2 + 0.75)
        K.bloque(sol.piedra, q + Z * (zc + 3.1), n * 0.75, t * 0.85, Z * 3.1, K.PIEDRA * 0.9, 0.9)
    K.estandarte(vis.tela, vis.luz, p - n * 4.95 - t * 0.95 + Z * (zc + 6.0), -t, 1.4, 4.6, rng)
    # Faroles de Amparo a lo largo de la senda: llevan la mirada hasta ella.
    existentes = []
    pa, pb = np.array(SENDA[0][:2]), np.array(SENDA[1][:2])
    e = (pb - pa) / np.linalg.norm(pb - pa)
    l2 = np.array((-e[1], e[0]))
    for s in (14.0, 27.0, 40.0):
        existentes.append(pa + e * s - l2 * 3.6)
    for k in range(70):
        existentes.append(pa + e * (6.0 + k * 0.34) + l2 * 3.6)
    faroles = 0
    for d_f, lado in ((17.0, 1), (21.0, -1), (33.5, -1), (36.0, 1), (46.5, 1), (49.0, -1), (60.0, 1), (72.0, -1), (84.0, 1)):
        for ajuste in (0.0, 1.5, -1.5, 3.0):
            p, t, _ = eje_senda(d_f + ajuste)
            n = horiz(t)
            q = p + n * lado * 3.15
            if lejos_de_costras(q[0], q[1], 1.6) and min(np.linalg.norm(q[:2] - x) for x in existentes) > 1.2:
                K.farol(sol.piedra, vis.luz, q + Z * (suelo(q[0], q[1]) - 0.05), alto=1.15, fuerza=1.0)
                faroles += 1
                break
    # Junto a Amparo: el rincón más cálido de la llegada.
    ax, ay, _ = M.S["Amparo"]
    for a in (60.0, 170.0, 300.0):
        q = np.array((ax + 3.8 * math.cos(math.radians(a)), ay + 3.8 * math.sin(math.radians(a)), 0.0))
        if lejos_de_costras(q[0], q[1], 1.6) and float(OJ["dist_polilinea"](np.array([q[0]]), np.array([q[1]]), SENDA)[0]) > 2.8:
            K.farol(sol.piedra, vis.luz, q + Z * (suelo(q[0], q[1]) - 0.05), alto=0.9, fuerza=0.9, pedestal=0.3)
    # Flores de brasa: a los lados de la senda y en el labio del cráter, en matas.
    for _ in range(46):
        d_f = rng.uniform(6.0, 90.0)
        p, t, _ = eje_senda(d_f)
        n = horiz(t)
        c = p + n * rng.choice((-1, 1)) * rng.uniform(2.6, 5.5)
        if not lejos_de_costras(c[0], c[1], 1.0):
            continue
        for _ in range(int(rng.integers(2, 6))):
            q = c + np.array((rng.uniform(-0.8, 0.8), rng.uniform(-0.8, 0.8), 0.0))
            K.flor(vis.luz, q + Z * (suelo(q[0], q[1]) + 0.02), rng, tam=rng.uniform(0.12, 0.2), fuerza=rng.uniform(0.5, 0.9))
    for _ in range(22):
        a = rng.uniform(0, 2 * math.pi)
        q = np.array((OX + 6.2 * math.cos(a) + rng.uniform(-0.5, 0.5), OY + 6.2 * math.sin(a) + rng.uniform(-0.5, 0.5), 0.0))
        K.flor(vis.luz, q + Z * (suelo(q[0], q[1]) + 0.02), rng, tam=0.15, fuerza=0.6)
    # Copas carmesí, marchitas, sobre los árboles petrificados que ya había.
    for (x, y, alto) in ARBOLES_OJO:
        hacia = unit((-x, -y, 0.0))
        top = np.array((x, y, 0.0)) + hacia * alto * 0.12 + Z * alto * 0.82
        for _ in range(int(rng.integers(2, 5))):
            q = top + np.array((rng.uniform(-1.6, 1.6), rng.uniform(-1.6, 1.6), rng.uniform(-1.8, 0.6)))
            tam = rng.uniform(0.5, 1.1)
            K.roca(vis.follaje, q, (tam * 1.4, tam * 1.2, tam * 0.9), K.CARMESI * rng.uniform(0.7, 1.15), rng, aplastar=0.8, rugosidad=0.4)
    # Dos árboles carmesí grandes que enmarcan la llegada (tronco con colisión).
    for (x, y, alto) in ((8.0, -232.0, 13.0), (66.0, -221.0, 11.0)):
        if not libre(x, y, 5.0, 3.0):
            continue
        z0 = suelo(x, y)
        tronco_rng = np.random.default_rng(int(abs(x * 31 + y)))
        K.arbol(vis.piedra, vis.follaje, (x, y, z0), alto, tronco_rng, hojas=1.0)
        K.prisma(sol.piedra, (x, y, z0 - 0.3), 0.55, 3.2, K.MADERA, lados=8, estrecha=0.8)
    # Restos: una columnata rota al este, tras el Guardián, y rocas grandes en los bordes. Con colisión.
    pts = [np.array((78.0, -250.0, 0.0)), np.array((84.0, -214.0, 0.0))]
    for i in range(6):
        q = pts[0] + (pts[1] - pts[0]) * (i / 5)
        if libre(q[0], q[1], 4.0, 3.0):
            K.columna(sol.piedra, q + Z * (suelo(q[0], q[1]) - 0.3), 0.8, rng.uniform(5.0, 9.0), K.PIEDRA * 0.85, rng, rota=(i % 2 == 1))
    for i in range(3):
        a0, a1 = pts[0] + (pts[1] - pts[0]) * (i * 2 / 5), pts[0] + (pts[1] - pts[0]) * ((i * 2 + 1) / 5)
        if i == 1:
            continue
        c = (a0 + a1) / 2
        K.arco(vis.piedra, c + Z * (suelo(c[0], c[1]) - 0.3), a1 - a0, np.linalg.norm(a1 - a0) - 1.6, 6.5, 1.6, 1.6, K.PIEDRA * 0.85, rng,
               roto=0.35, dintel=0.9)
    rocas = 0
    for _ in range(300):
        if rocas >= 12:
            break
        a = rng.uniform(0, 2 * math.pi)
        r = rng.uniform(26, 66)
        x, y = OX + r * math.cos(a), OY + r * math.sin(a)
        if not libre(x, y, 6.0, 4.0) or any(math.hypot(x - ax_, y - ay_) < 5 for ax_, ay_, _ in ARBOLES_OJO):
            continue
        K.roca(sol.roca, (x, y, suelo(x, y) - 0.3), (rng.uniform(1.5, 3.5), rng.uniform(1.2, 2.6), rng.uniform(1.0, 2.2)), K.ROCA * 1.4, rng,
               aplastar=0.75, rugosidad=0.3)
        rocas += 1
    # Un mástil con estandarte a la izquierda de la llegada, como en la referencia.
    p, t, _ = eje_senda(3.0)
    q = np.array((OX - 9.5, OY + 1.0, 0.0))
    if lejos_de_costras(q[0], q[1], 2.0):
        zq = suelo(q[0], q[1])
        K.bloque(sol.piedra, q + Z * (zq + 0.4), (0.7, 0, 0), (0, 0.7, 0), Z * 0.5, K.PIEDRA * 0.85, 0.8)
        K.bloque(vis.piedra, q + Z * (zq + 5.0), (0.16, 0, 0), (0, 0.16, 0), Z * 4.6, K.MADERA, 0.9)
        K.estandarte(vis.tela, vis.luz, q + Z * (zq + 9.0) + np.array((0.25, 0, 0)), (1.0, 0.25, 0.0), 1.5, 5.6, rng)


# ---------------------------------------------------------------- 10. Caminos, Vado y escalones forjables

def empedrar(ob, puntos, ancho, rng, desde=0.0, color=K.PIEDRA):
    """Losas antiguas a ras de suelo a lo largo de una senda (sin colisión: el suelo es el que se pisa)."""
    pts = np.array([p[:2] for p in puntos], float)
    largos = np.r_[0, np.cumsum(np.linalg.norm(np.diff(pts, axis=0), axis=1))]
    media = ancho / 2 - 0.1
    d = desde
    while d < largos[-1] - 1.0:
        p = np.array([np.interp(d, largos, pts[:, k]) for k in range(2)] + [0.0])
        q = np.array([np.interp(min(d + 0.5, largos[-1]), largos, pts[:, k]) for k in range(2)] + [0.0])
        t = unit(q - p)
        n = horiz(t)
        fila = rng.uniform(0.9, 1.4)
        u = -media
        while u < media:
            a = min(rng.uniform(0.8, 1.6), media - u)
            if a > 0.25 and rng.random() > (0.1 + 0.25 * (abs(u + a / 2) > media - 0.7)):
                c = p + t * (fila / 2) + n * (u + a / 2)
                zc = suelo(c[0], c[1])
                K.bloque(ob, np.array((c[0], c[1], zc + 0.005)), t * (fila / 2 - 0.05), n * (a / 2 - 0.05), Z * 0.035,
                         color * rng.uniform(0.62, 0.82), 0.9)
            u += a
        d += fila


def caminos(gr, rng):
    borde = [p for n, a, p in M.CAMINOS if n == "Borde_Herida"][0]
    empedrar(gr.losas, borde, 4.8, rng)
    # Hitos de piedra con un farol cada cierto trecho: el camino largo y seguro se lee de lejos.
    pts = np.array([p[:2] for p in borde], float)
    largos = np.r_[0, np.cumsum(np.linalg.norm(np.diff(pts, axis=0), axis=1))]
    for d in np.arange(30.0, largos[-1] - 10.0, 38.0):
        p = np.array([np.interp(d, largos, pts[:, k]) for k in range(2)] + [0.0])
        q = np.array([np.interp(d + 0.5, largos, pts[:, k]) for k in range(2)] + [0.0])
        n = horiz(unit(q - p))
        for s in (1, -1):
            c = p + n * s * 3.3
            if lejos_de_costras(c[0], c[1], 1.5) and libre(c[0], c[1], 2.8, 2.0):
                K.farol(gr.piedra, gr.luz, c + Z * (suelo(c[0], c[1]) - 0.05), alto=1.1, fuerza=0.75)
                break
    # Escalones tallados en el frente del Rellano: de la última piedra del Vado a z = 200.
    a = np.array(M.PIEDRAS[-1][:3], float)
    b = np.array(M.RELLANO_FRENTE, float)
    t = unit((b - a) * np.array((1, 1, 0)))
    n_p = max(1, M.PELDANOS_LLEGADA)
    inicio = a + t * (M.PIEDRAS[-1][3] + 0.2)
    for i in range(n_p):
        top = inicio[2] + (i + 1) * (b[2] - a[2]) / n_p
        c = inicio + t * (i + 0.5) * M.HUELLA
        K.bloque(gr.piedra, np.array((c[0], c[1], top - 0.6)), t * M.HUELLA * 0.55, horiz(t) * 2.4, Z * 0.6, K.PIEDRA * 0.85, 0.9)


def pomez(ob, x, y, z, r, rng, isla=False):
    """Piedra de pómez del Vado: cara de arriba plana (se pisa), cuerpo poroso que se afila hacia abajo."""
    lados = 11 if isla else 9
    K.prisma(ob, (x, y, z - 0.9), r, 0.9, K.POMEZ * rng.uniform(0.9, 1.1), lados=lados, giro=rng.uniform(0, 6.3), estrecha=0.97, vis=(0.75, 1.0))
    K.prisma(ob, (x, y, z - 0.9), r * 0.98, r * (1.4 if not isla else 1.1), K.POMEZ * 0.75, lados=lados, giro=rng.uniform(0, 6.3), estrecha=0.25,
             eje=(0, 0, -1.0), vis=(0.85, 0.35))
    for _ in range(3 if isla else 2):
        a = rng.uniform(0, 2 * math.pi)
        K.roca(ob, (x + r * 0.8 * math.cos(a), y + r * 0.8 * math.sin(a), z - 1.4), (r * 0.35, r * 0.3, r * 0.4), K.POMEZ * 0.85, rng,
               rugosidad=0.5, poros=0.5)


def vado(gr, rng):
    """Las 33 piedras del Vado en sus medidas exactas. Se entregan desactivadas: aparecen al encender la Fragua."""
    for x, y, z, r, tramo in M.PIEDRAS:
        if tramo.startswith("Columna"):
            continue
        pomez(gr.roca, x, y, z, r, rng, isla=tramo in ("Arranque", "Isla_Corriente", "Isla_Alta"))
        if tramo in ("Isla_Corriente", "Isla_Alta"):
            K.farol(gr.piedra, gr.luz, np.array((x + r * 0.55, y, z)), alto=1.0, fuerza=0.7)


def forja(gr, rng):
    """Escalones que faltan por encima del escalón roto (se forjan con las cadenas). Desactivados; el hueco de A6 queda."""
    paso = M.HUELLA
    s = M.S_ESCALON_ROTO - paso
    fin = [a for n, a, b, za, zb in M.PERFIL if n == "Descanso_Hueco"][0]
    while s < fin - paso * 0.5:
        en_descanso = any(n.startswith("Descanso") and a <= s + paso / 2 <= b for n, a, b, za, zb in M.PERFIL)
        x, y, z = M.escala(s + paso / 2)
        tng, nrm = tangente_escala(s + paso / 2)
        K.bloque(gr.piedra, np.array((x, y, z - 0.35)), tng * (paso / 2 + 0.01), nrm * (M.ANCHO_ESCALA / 2), Z * 0.35, K.BRONCE * 1.4, 1.0)
        if not en_descanso and int(s / paso) % 4 == 0:
            K.bloque(gr.metal, np.array((x, y, z + 0.55)) + nrm * (M.ANCHO_ESCALA / 2 + 0.2), tng * 0.08, nrm * 0.08, Z * 0.55, K.BRONCE, 1.0)
        s += paso
    for n, a, b, za, zb in M.PERFIL:
        if n == "Descanso_Hueco":
            x, y, z = M.escala((a + b) / 2)
            tng, nrm = tangente_escala((a + b) / 2)
            K.bloque(gr.piedra, np.array((x, y, z - 0.35)), tng * ((b - a) / 2), nrm * (M.ANCHO_ESCALA / 2), Z * 0.35, K.BRONCE * 1.4, 1.0)


# ---------------------------------------------------------------- exportación

def exportar(nombre, grupo_objs):
    L.exportar("Rescoldo_Arte_" + nombre, grupo_objs)


def main():
    global _ACUM
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    solo = set(args[args.index("--solo") + 1].split(",")) if "--solo" in args else None

    def toca(n):
        return solo is None or n in solo

    os.makedirs(SALIDA, exist_ok=True)
    # La caldera siempre se calcula (las ruinas y cascadas dependen de sus repisas), aunque solo se exporte si toca.
    L.limpiar()
    gc = K.Grupo("Caldera", solidos=())
    rng = np.random.default_rng(2511)
    roca, tope, H, W, R, filas = caldera(gc)
    t = np.linspace(0, 2 * np.pi, NT, endpoint=False)
    acum = np.zeros(NT)
    for k in range(3):
        acum += W[k] + 2.0
    _ACUM = (np.degrees(t), acum)
    if toca("Caldera"):
        ruinas_de_terrazas(gc, rng)
        corona_de_ruinas(gc, lambda tt: OJ["borde_np"](tt) - OJ["dientes_np"](tt), rng)
        cascadas(gc, tope, H, W, R, filas, rng)
        haces(gc)
        exportar("Caldera", [roca] + gc.crear())
    piezas = (
        ("Fragua", lambda g: fragua(g, np.random.default_rng(90))),
        ("Escala", lambda g: (escala(g, np.random.default_rng(245)), rellano_y_pie(g, np.random.default_rng(320)))),
        ("Celdas", lambda g: celdas(g, np.random.default_rng(60))),
        ("Fuelles", lambda g: fuelles(g, np.random.default_rng(145))),
        ("Cantera", lambda g: cantera(g, np.random.default_rng(100))),
        ("Puentes", lambda g: (puentes(g, np.random.default_rng(66)), cornisas(g, np.random.default_rng(67)), rellanos_de_puente(g))),
        ("Llano", lambda g: (llano(g, np.random.default_rng(3)), caminos(g, np.random.default_rng(4)))),
        ("Vado", lambda g: vado(g, np.random.default_rng(130))),
        ("Forja", lambda g: forja(g, np.random.default_rng(265))),
    )
    for nombre, fn in piezas:
        if not toca(nombre):
            continue
        L.limpiar()
        g = K.Grupo(nombre)
        # El empedrado no lleva colisión (se pisa el suelo, que es el de siempre); el resto de la zona sí.
        g.losas = L.Obra(nombre + "_Losas_Piedra")
        fn(g)
        exportar(nombre, g.crear() + [o for o in [g.losas.crear()] if o is not None])
    if toca("Ojo"):
        L.limpiar()
        vis, sol = K.Grupo("Ojo", solidos=()), K.Grupo("Ojo", solido=True)
        ojo(vis, sol, np.random.default_rng(1))
        exportar("Ojo", vis.crear() + sol.crear())
    if solo is None:
        with open(os.path.join(SALIDA, "Rescoldo_Arte_Faroles.json"), "w", encoding="utf-8") as f:
            json.dump({"faroles": [{"x": x, "y": z, "z": y, "fuerza": w} for x, y, z, w in K.FAROLES]}, f, indent=1)
        print("RESCOLDO faroles:", len(K.FAROLES))


main()
