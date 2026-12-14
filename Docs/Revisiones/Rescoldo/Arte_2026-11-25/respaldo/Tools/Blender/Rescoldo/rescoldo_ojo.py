"""El Rescoldo — vista de llegada (El Ojo): la caldera entera tal como se ve al llegar, y el detalle cercano del Ojo.

Solo lo necesario para juzgar composición, escala, luz y atmósfera. El resto de zonas se construirá después.
Estado del mundo: el de la llegada (Fragua apagada, Escala rota, farolillos apagados, ceniza cayendo).
Todas las medidas salen de rescoldo_mapa.py.

Uso: blender -b --factory-startup --python Tools/Blender/Rescoldo/rescoldo_ojo.py
Salida: Assets/04_Models/Rescoldo/Rescoldo_*.fbx
"""
import math
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import rescoldo_lib as L  # noqa: E402
import rescoldo_mapa as M  # noqa: E402
from rescoldo_lib import Obra, fbm, ruido, suave  # noqa: E402

OJO = np.array(M.S["Ojo"][:2])
R_CERCA = 86.0             # radio del detalle cercano alrededor del Ojo
PASO_LEJOS = 2.5
PASO_CERCA = 0.75


def pared_np(t):
    return 310.0 + 12.0 * np.sin(t * 5.0) + 8.0 * np.cos(t * 3.0)


def borde_np(t):
    """Altura del borde, con la muesca de la Puerta del Alba (320 m) en el centro de la pared norte."""
    h = 290.0 + 40.0 * np.sin(t) + 6.0 * (fbm(np.degrees(t) * 9.0, 0.0, 30.0, 41, 3) - 0.5)
    g = np.degrees(t) % 360.0
    muesca = 1.0 - suave(1.2, 2.4, np.abs(g - 90.0))
    return h * (1 - muesca) + M.Z_BORDE * muesca


def dist_polilinea(x, y, puntos):
    mejor = np.full(np.shape(x), 1e9)
    for (ax, ay, *_), (bx, by, *_) in zip(puntos[:-1], puntos[1:]):
        ux, uy = bx - ax, by - ay
        t = np.clip(((x - ax) * ux + (y - ay) * uy) / (ux * ux + uy * uy), 0, 1)
        mejor = np.minimum(mejor, np.hypot(x - (ax + ux * t), y - (ay + uy * t)))
    return mejor


def en_poligono(x, y, poli):
    dentro = np.zeros(np.shape(x), bool)
    n = len(poli)
    for i in range(n):
        x1, y1 = poli[i]
        x2, y2 = poli[(i + 1) % n]
        cruza = ((y1 > y) != (y2 > y)) & (x < (x2 - x1) * (y - y1) / (y2 - y1 + 1e-9) + x1)
        dentro ^= cruza
    return dentro


OBSIDIANA_POLI = [(238, -72), (305, -82), (330, 128), (248, 120)]
SENDA = [p for n, a, p in M.CAMINOS if n == "Senda_Amparo"][0]


def cerca_de_costra(x, y, margen):
    """A0: True si (x, y) cae a menos de `margen` metros del borde de alguna costra."""
    return any(math.hypot(x - cx, y - cy) < r + margen for cx, cy, r in M.COSTRAS_A0)


def huecos_costras(x, y):
    """A0: (hueco 0-1 bajo cada placa, halo 0-1 alrededor) para arrays de puntos."""
    hueco = np.zeros(np.shape(x))
    halo = np.zeros(np.shape(x))
    for cx, cy, r in M.COSTRAS_A0:
        d = np.hypot(x - cx, y - cy)
        hueco = np.maximum(hueco, 1 - suave(r - 0.35, r + 0.1, d))
        halo = np.maximum(halo, np.exp(-((d - r - 0.4) / 0.9) ** 2))
    return hueco, halo


# ---------------------------------------------------------------- suelo de la caldera

def suelo_base(x, y):
    """Altura del suelo de la caldera (sin el detalle cercano). Devuelve z, color, visibilidad y emisión."""
    r = np.hypot(x, y)
    t = np.arctan2(y, x)
    g = np.degrees(t) % 360.0
    d = pared_np(t) - r
    llano = 0.55 * (fbm(x, y, 46, 3) - 0.5) + 0.25 * (fbm(x, y, 11, 5) - 0.5)
    talud = 10.0 * (1 - suave(0, 26, d)) ** 1.6 * (0.6 + 0.8 * fbm(x, y, 30, 7))
    z = llano + talud

    # La Herida: anillo de brasas alrededor de la columna, con grietas que brillan.
    hondo = -35.0 + 30.0 * (np.minimum(r, 95.0) / 95.0) ** 2
    grieta = 1 - np.abs(2 * fbm(x * 1.0, y * 1.0, 14, 11, 3) - 1)
    hondo = hondo - 2.5 * grieta
    k_herida = 1 - suave(94.0, 97.5, r)
    z = z * (1 - k_herida) + hondo * k_herida
    # Columna de basalto de la Fragua.
    k_col = 1 - suave(41.5, 43.5, r)
    z = z * (1 - k_col) + (M.Z_FRAGUA + 0.15 * (fbm(x, y, 8, 13) - 0.5)) * k_col

    # Terrazas talladas: Celdas (6 m) y Fuelles (145 m), contrafuerte del Rellano (200 m).
    celdas = (1 - suave(198.0, 201.0, g)) * suave(167.0, 170.0, g) * (1 - suave(28.0, 31.0, d))
    z = np.maximum(z, 6.0 * celdas + z * (1 - celdas))
    fuelles = (1 - suave(139.5, 140.5, g)) * suave(126.5, 127.5, g) * (1 - suave(31.0, 32.5, d))
    z = np.where(fuelles > 0.5, M.FUELLES[2] + 0.2 * fbm(x, y, 6, 17), z)
    a_rell = M.ANGULO_RELLANO
    rellano = (np.abs(g - a_rell) < 2.4) & (d < M.FONDO_RELLANO + 1.0)
    z = np.where(rellano, M.Z_RELLANO, z)
    # Cantera de Obsidiana: bancales de 10 m de 100 a 150 m, subiendo hacia la pared.
    obs = en_poligono(x, y, OBSIDIANA_POLI)
    banco = 100.0 + 10.0 * np.floor(np.clip((86.0 - d) / 86.0, 0, 0.999) * 6.0)
    z = np.where(obs, banco, z)

    # Color: ceniza perla en el llano, ennegrecida cerca de la Herida, roca donde la pendiente es fuerte.
    color = L.CENIZA[None, :] * (0.82 + 0.32 * fbm(x, y, 24, 19))[:, None]
    quemado = (1 - suave(97.0, 135.0, r))[:, None]
    color = color * (1 - quemado * 0.55) + L.CENIZA_OSCURA[None, :] * quemado * 0.55
    color = np.where((k_herida > 0.5)[:, None], L.CARBON_CLARO[None, :] * (0.7 + 0.6 * grieta[:, None]), color)
    color = np.where((k_col > 0.5)[:, None], L.ESCORIA[None, :], color)
    color = np.where(((celdas > 0.5) | (fuelles > 0.5) | rellano)[:, None] & (d < 33)[:, None], L.CENIZA_OSCURA[None, :] * 0.8, color)
    color = np.where(obs[:, None], L.OBSIDIANA[None, :], color)
    vis = np.clip(0.55 + 0.45 * suave(0, 40, d), 0, 1) * np.where(k_herida > 0.5, 0.45, 1.0)
    emision = np.where(k_herida > 0.5, suave(0.78, 0.95, grieta) * (0.35 + 0.65 * (1 - suave(-35, -10, hondo))), 0.0)
    return z, color, vis, emision, d


def suelo():
    lado = np.arange(-345.0, 345.0 + 0.01, PASO_LEJOS)
    X, Y = np.meshgrid(lado, lado, indexing="ij")
    x, y = X.ravel(), Y.ravel()
    z, color, vis, emision, d = suelo_base(x, y)
    # Bajo el detalle cercano del Ojo el suelo lejano se hunde un poco: así no se pelean las dos mallas.
    cerca = np.hypot(x - OJO[0], y - OJO[1])
    z = z - 0.6 * (1 - suave(R_CERCA - 8, R_CERCA - 2, cerca))
    for cx, cy, r in M.COSTRAS_A0:
        z = z - 1.0 * (1 - suave(r + 1.0, r + 3.6, np.hypot(x - cx, y - cy)))
    n = len(lado)
    Z = z.reshape(n, n)
    # Fuera de la pared se cierra contra ella: los vértices exteriores suben al pie de la pared.
    D = d.reshape(n, n)
    Z = np.where(D < -2, np.maximum(Z, 12.0), Z)
    o = L.rejilla("Rescoldo_Suelo", X, Y, Z, color.reshape(n, n, 3), vis.reshape(n, n), emision.reshape(n, n), suelo=True)
    # Se quitan las caras muy fuera de la pared: no se ven y harían colisión inútil.
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(o.data)
    borrar = [f for f in bm.faces if all((math.hypot(v.co.x, v.co.y) - float(pared_np(math.atan2(v.co.y, v.co.x)))) > 4.0 for v in f.verts)]
    bmesh.ops.delete(bm, geom=borrar, context="FACES")
    bm.to_mesh(o.data)
    bm.free()
    return o


def cerca_del_ojo():
    """Detalle cercano: dunas finas de ceniza, la senda barrida por Amparo, costras con grietas y el cráter del Ojo."""
    lado = np.arange(-R_CERCA - 4, R_CERCA + 4 + 0.01, PASO_CERCA)
    X, Y = np.meshgrid(lado + OJO[0], lado + OJO[1], indexing="ij")
    x, y = X.ravel(), Y.ravel()
    z, color, vis, emision, _ = suelo_base(x, y)
    rho = np.hypot(x - OJO[0], y - OJO[1])
    # Ondas que deja la ceniza al caer y posarse.
    ondas = 0.05 * np.sin(x * 0.9 + 2.0 * fbm(x, y, 9, 23)) * fbm(x, y, 18, 29)
    z = z + ondas + 0.12 * (fbm(x, y, 3.0, 31) - 0.5)
    # Senda barrida: 4,8 m de ancho, un poco más baja y oscura, con las marcas de la escoba en diagonal.
    ds = dist_polilinea(x, y, SENDA)
    k_senda = 1 - suave(2.0, 2.9, ds)
    escoba = 0.5 + 0.5 * np.sin((x + y) * 3.1 + 3.0 * fbm(x, y, 4, 37))
    z = z - 0.07 * k_senda
    color = color * (1 - k_senda[:, None] * (0.22 + 0.08 * escoba[:, None]))
    # A0: costras solo donde de verdad ceden (M.COSTRAS_A0). Debajo de cada placa, un hueco de 1 m con paredes
    # empinadas (más de 50°: no se sale andando, sí saltando); alrededor, un halo de grietas rojas muy tenues.
    # La placa que lo cubre la pone CostrasRescoldo en Unity. Ya no hay costras decorativas que no cedan.
    hueco, halo = huecos_costras(x, y)
    z = z - M.PROFUNDIDAD_COSTRA * hueco
    fisura = 1 - np.abs(2 * fbm(x, y, 1.4, 47, 3) - 1)
    grieta = halo * suave(0.84, 0.96, fisura)
    emision = emision + grieta * 0.28 + hueco * 0.55
    color = color * (1 - (halo * 0.18 + hueco * 0.6)[:, None]) + L.BRASA[None, :] * (grieta * 0.18)[:, None]
    # El Ojo: un cráter poco hondo con el labio levantado, donde salió de la luz.
    labio = 0.45 * np.exp(-((rho - 4.6) / 1.1) ** 2)
    hueco = -0.55 * (1 - suave(0.0, 4.0, rho))
    k_ojo = 1 - suave(14.0, 20.0, rho)
    z = z * (1 - k_ojo) + (labio + hueco + 0.03 * (fbm(x, y, 1.5, 53) - 0.5)) * k_ojo + z * 0.0
    quemado = np.exp(-((rho - 4.6) / 2.2) ** 2)
    color = color * (1 - quemado[:, None] * 0.35)
    # Borde: se hunde bajo el suelo lejano.
    borde = suave(R_CERCA - 6, R_CERCA, np.maximum(np.abs(x - OJO[0]), np.abs(y - OJO[1])))
    z = z - 1.2 * borde
    n = len(lado)
    return L.rejilla("Rescoldo_Ojo", X, Y, z.reshape(n, n), color.reshape(n, n, 3), vis.reshape(n, n), emision.reshape(n, n), suelo=True)


# ---------------------------------------------------------------- pared y borde

_S_TABLA = np.linspace(0, M.S_PUERTA, 600)
_G_ESCALA = np.array([M.angulo(*M.escala(s)[:2]) for s in _S_TABLA])
_Z_ESCALA = np.array([M.escala(s)[2] for s in _S_TABLA])


def roza_mascara(t, z):
    """1 dentro de la roza tallada para la Gran Escala (una banda diagonal en la pared norte)."""
    g = np.degrees(t) % 360.0
    g0, g1 = M.ANGULO_ARRANQUE - 3.0, M.ANGULO_PUERTA + 0.5
    z_eje = np.interp(g, _G_ESCALA, _Z_ESCALA)
    dentro = (g > g0) & (g < g1)
    return np.where(dentro, (1 - suave(3.2, 4.6, np.abs(z - (z_eje + 1.4)))), 0.0)


def dientes_np(t):
    """E2: el borde deja de ser una línea limpia: muescas y dientes de basalto rotos. Nunca en la Puerta ni en la Brecha."""
    g = np.degrees(t) % 360.0
    diente = suave(0.56, 0.84, fbm(g * 2.2, 0.0, 3.0, 89, 2)) * 9.0 + 2.5 * (fbm(g * 9.0, 0.0, 2.0, 97, 2) - 0.5)
    libre = suave(5.0, 12.0, np.abs(g - 90.0)) * suave(4.0, 9.0, np.abs(g - 258.7))
    return np.maximum(diente, 0.0) * libre


def pared():
    nt, nz = 1100, 96
    t = np.linspace(0, 2 * np.pi, nt)
    T, F = np.meshgrid(t, np.linspace(0, 1, nz), indexing="ij")
    tope = borde_np(T) - dientes_np(T)
    Zs = -3.0 + F * (tope + 3.0)
    g = np.degrees(T) % 360.0
    # La cara nunca entra hacia el centro: la Escala, encajada a 1 m de ella, no puede quedar atravesada.
    # E2: basalto columnar. Columnas verticales largas (≈3 m de ancho, ≈100 m de alto) en vez de estratos horizontales.
    columnas = 1 - np.abs(2 * fbm(g * 10.0, Zs * 0.06, 6, 67, 3) - 1)
    # Estratos muy suaves e inclinados: solo rompen la verticalidad, ya no hacen bandas.
    estratos = 0.5 + 0.5 * np.sin(Zs * 0.07 + g * 0.04 + 2.0 * fbm(g * 3.0, Zs * 0.05, 20, 61, 2))
    # Alcobas: grandes entrantes oscuros entre masas de columnas, solo donde no hay sendas, celdas, fuelles ni Escala.
    masas = fbm(g * 1.0, Zs * 0.01, 7, 73, 2)
    sin_obra = (1 - suave(36.0, 42.0, g) * (1 - suave(92.0, 98.0, g)))  # Escala
    sin_obra = sin_obra * (1 - suave(122.0, 128.0, g) * (1 - suave(255.0, 262.0, g)))  # Fuelles, Cornisa, Celdas, Senda, Brecha
    alcoba = (1 - suave(0.33, 0.55, masas)) * sin_obra * suave(18.0, 40.0, Zs)
    hacia_fuera = 2.2 * columnas ** 2 + 0.25 * estratos + 3.2 * alcoba
    roza = roza_mascara(T, Zs)
    hacia_fuera += 1.4 * roza
    # La Brecha: muesca que atraviesa la pared sur a 120 m.
    brecha = (1 - suave(5.0, 9.0, np.abs(g - 258.7))) * (1 - suave(10.0, 15.0, np.abs(Zs - 122.0)))
    hacia_fuera += 72.0 * brecha
    # Pie de la pared: más tendido, enterrado en el talud.
    hacia_fuera += 6.0 * (1 - suave(0, 22, Zs))
    R = pared_np(T) + hacia_fuera
    X, Y = R * np.cos(T), R * np.sin(T)
    # Color: basalto violáceo o pizarra según la masa, aristas de columna más claras, regueros de ceniza en las juntas,
    # la base cubierta de ceniza y la pared aclarándose al subir hacia la luz del borde.
    tono = fbm(g * 2.0, Zs * 0.012, 9, 101, 2)[..., None]
    base = L.CARBON[None, None, :] * (1 - tono) + np.array((0.042, 0.046, 0.066))[None, None, :] * tono
    color = base * (0.78 + 0.42 * columnas[..., None]) * (1 - 0.4 * alcoba[..., None])
    color = color * (0.85 + 0.35 * suave(0.0, 300.0, Zs)[..., None])
    regueros = suave(0.6, 0.74, fbm(g * 16.0, Zs * 0.02, 5, 79, 2)) * (1 - columnas) * suave(10.0, 60.0, Zs)
    color = color * (1 - 0.6 * regueros[..., None]) + L.CENIZA_OSCURA[None, None, :] * 1.05 * (0.6 * regueros)[..., None]
    pie = (1 - suave(0.0, 26.0, Zs)) * 0.55
    color = color * (1 - pie[..., None]) + L.CENIZA[None, None, :] * 0.55 * pie[..., None]
    color = color * (1 - roza[..., None] * 0.45)
    vis = np.clip(0.35 + 0.65 * suave(0.0, 260.0, Zs), 0, 1) * (1 - roza * 0.3) * (1 - 0.6 * brecha) * (1 - 0.3 * alcoba)
    return L.rejilla("Rescoldo_Pared", X, Y, Zs, color, vis, None, suavizar=True)


def corona():
    """Lo alto del borde, de la cara interior hacia fuera. Fuera de la caldera solo hay cielo."""
    nt = 1100
    t = np.linspace(0, 2 * np.pi, nt)
    pasos = np.array([0.0, 2.0, 6.0, 14.0, 28.0, 46.0, 64.0, 74.0])
    T, P = np.meshgrid(t, pasos, indexing="ij")
    tope = borde_np(T) - dientes_np(T) * (1 - suave(20.0, 46.0, P))
    Z = tope + 1.5 * (fbm(np.degrees(T) * 8.0, P, 12, 71) - 0.5) - np.where(P > 46, (P - 46) * 2.2, 0.0) + np.where(P < 2.5, 0.0, 1.2)
    R = pared_np(T) + 2.6 + P
    X, Y = R * np.cos(T), R * np.sin(T)
    color = np.broadcast_to(L.CARBON_CLARO[None, None, :], X.shape + (3,)).copy()
    vis = np.ones_like(X)
    return L.rejilla("Rescoldo_Corona", X, Y, Z, color, vis, None)


# ---------------------------------------------------------------- hitos

def tangente_escala(s):
    a = np.array(M.escala(s - 0.3)[:2])
    b = np.array(M.escala(s + 0.3)[:2])
    tng = (b - a) / np.linalg.norm(b - a)
    nrm = np.array((-tng[1], tng[0]))
    p = np.array(M.escala(s)[:2])
    if np.dot(nrm, -p) < 0:                     # que apunte hacia el centro de la caldera (el lado del vacío)
        nrm = -nrm
    return np.r_[tng, 0.0], np.r_[nrm, 0.0]


def escala(obra, brasas):
    """La Gran Escala en su estado de llegada: construida hasta el escalón roto; por encima solo la roza y las ménsulas."""
    tramo_hasta = M.S_ESCALON_ROTO
    s = 0.0
    paso = M.HUELLA
    while s < tramo_hasta - paso * 0.5:
        x, y, z = M.escala(s + paso / 2)
        tng, nrm = tangente_escala(s + paso / 2)
        en_descanso = any(n.startswith("Descanso") and a <= s + paso / 2 <= b for n, a, b, za, zb in M.PERFIL)
        c = np.array((x, y, z - 0.06))
        obra.caja_orientada(c, tng * (paso / 2 + 0.01), nrm * (M.ANCHO_ESCALA / 2), (0, 0, 0.07), L.HIERRO * 1.4, 1.0)
        # Zancas a los dos lados y el pretil del lado del vacío.
        for lado in (-1, 1):
            pz = c + nrm * lado * (M.ANCHO_ESCALA / 2 + 0.08) + np.array((0, 0, -0.25))
            obra.caja_orientada(pz, tng * (paso / 2 + 0.02), nrm * 0.09, (0, 0, 0.28), L.BRONCE, 0.9)
        if int(round(s / paso)) % 6 == 0:
            poste = c + nrm * (M.ANCHO_ESCALA / 2 + 0.05) + np.array((0, 0, 0.55))
            obra.caja_orientada(poste, tng * 0.05, nrm * 0.05, (0, 0, 0.55), L.BRONCE, 1.0)
        pas = np.array(M.escala(s + paso)[:2])
        s += paso if not en_descanso else paso
    # Barandilla continua.
    s = 0.0
    while s < tramo_hasta - 1.0:
        a, b = M.escala(s), M.escala(min(s + 2.0, tramo_hasta - 0.5))
        tng, nrm = tangente_escala(s + 1.0)
        pa = np.array(a) + nrm * (M.ANCHO_ESCALA / 2 + 0.05) + np.array((0, 0, 1.08))
        pb = np.array(b) + nrm * (M.ANCHO_ESCALA / 2 + 0.05) + np.array((0, 0, 1.08))
        obra.caja_orientada((pa + pb) / 2, (pb - pa) / 2, nrm * 0.04, (0, 0, 0.04), L.BRONCE * 1.3, 1.0)
        s += 2.0
    # El escalón roto: torcido, partido y con un rojo tenue.
    x, y, z = M.ESCALON_ROTO
    tng, nrm = tangente_escala(M.S_ESCALON_ROTO)
    for k, (desp, giro) in enumerate(((-1.0, 0.18), (1.1, -0.32))):
        c = np.array((x, y, z - 0.25 - 0.18 * k)) + nrm * desp * 1.1
        inclinado = np.array((0, 0, 0.07)) + nrm * giro * 0.4
        brasas.caja_orientada(c, tng * (paso / 2), nrm * 1.05, inclinado, L.BRASA, 1.0, 0.85)
    # Por encima: ménsulas vacías cada 10 peldaños hasta la Puerta, y las de los descansos más grandes.
    s = tramo_hasta + 3.0
    while s < M.S_PUERTA - M.LARGO_BORDE / 2:
        x, y, z = M.escala(s)
        tng, nrm = tangente_escala(s)
        haciapared = -nrm
        base = np.array((x, y, z - 0.4)) + haciapared * (M.ANCHO_ESCALA / 2 + 0.4)
        largo = 1.6
        obra.caja_orientada(base + nrm * largo / 2, tng * 0.12, nrm * largo / 2, (0, 0, 0.14), L.HIERRO * 1.2, 0.9)
        obra.caja_orientada(base + nrm * 0.3 + np.array((0, 0, -0.6)), tng * 0.1, nrm * 0.3, (0, 0, 0.6), L.HIERRO, 0.7)
        s += 10 * M.HUELLA
    # Descanso 1 (existe) y el Rellano con su borde de hierro.
    for n, a, b, za, zb in M.PERFIL:
        if n == "Descanso_1":
            sm = (a + b) / 2
            x, y, z = M.escala(sm)
            tng, nrm = tangente_escala(sm)
            obra.caja_orientada((x, y, z - 0.12), tng * ((b - a) / 2 + 0.2), nrm * (M.ANCHO_ESCALA / 2 + 0.1), (0, 0, 0.12), L.HIERRO * 1.4, 1.0)
            obra.caja_orientada(np.array((x, y, z - 1.0)) + -nrm * (M.ANCHO_ESCALA / 2 + 0.6), tng * 1.6, nrm * 0.8, (0, 0, 0.9), L.HIERRO, 0.8)


def puerta(obra, luz):
    x, y, z = M.PUERTA
    tng, nrm = tangente_escala(M.S_PUERTA)
    for lado in (-1, 1):
        base = np.array((x, y, z)) + tng * lado * 3.4
        obra.caja_orientada(base + np.array((0, 0, 7.0)), tng * 0.55, nrm * 0.55, (0, 0, 7.0), L.BRONCE * 1.2, 1.0)
        obra.caja_orientada(base + np.array((0, 0, 0.5)), tng * 0.9, nrm * 0.9, (0, 0, 0.5), L.BRONCE, 0.8)
        obra.caja_orientada(base + np.array((0, 0, 14.2)), tng * 0.8, nrm * 0.8, (0, 0, 0.25), L.BRONCE * 1.3, 1.0)
    # Arco fino entre los pilares, cerrado: la Puerta no se abre hasta el final.
    for k in range(9):
        a = math.pi * k / 8
        p = np.array((x, y, z + 14.0)) + tng * math.cos(a) * 3.4 + np.array((0, 0, math.sin(a) * 2.0))
        obra.caja_orientada(p, tng * 0.45, nrm * 0.25, (0, 0, 0.25), L.BRONCE * 1.4, 1.0)
    # La luz pálida que se cuela por la Puerta: una lámina detrás, que la vista lee como el alba que espera.
    luz.caja_orientada(np.array((x, y, z + 7.0)) - nrm * 0.8, tng * 2.8, nrm * 0.05, (0, 0, 6.8), np.array((0.85, 0.80, 0.70)), 1.0, 0.65)


def fragua(obra):
    """La Fragua Mayor, apagada: un salón octogonal sobre la columna y la chimenea de 120 m."""
    obra.perfil_revolucion((0, 0, M.Z_FRAGUA), [(25.0, -0.5, 0.45), (25.0, 9.0, 0.7), (23.0, 13.0, 0.8), (17.0, 19.0, 0.9), (13.4, 22.0, 1.0)],
                           L.ESCORIA * 1.2, lados=8)
    for i in range(8):
        a = math.radians(22.5 + 45 * i)
        c = (26.2 * math.cos(a), 26.2 * math.sin(a), M.Z_FRAGUA + 6.0)
        L.Obra.caja(obra, c, 1.6, 1.6, 6.0, L.ESCORIA, 0.8, giro=math.degrees(a))
    # Portones (oeste, este y norte): huecos oscuros, la forja no da luz todavía.
    for a in (180.0, 0.0, 90.0):
        r = math.radians(a)
        obra.caja((25.3 * math.cos(r), 25.3 * math.sin(r), M.Z_FRAGUA + 4.0), 0.6, 3.2, 4.0, L.CARBON * 0.3, 0.3, giro=a)
    perfil = [(12.6, 10.0, 0.6)]
    for k in range(1, 12):
        z = 10.0 + k * 9.6
        r = 12.6 - 5.0 * (k / 11) ** 0.8
        perfil.append((r + (0.5 if k % 3 == 0 else 0.0), z, 0.6 + 0.4 * k / 11))
    perfil += [(9.6, 116.0, 1.0), (10.2, 120.0, 1.0), (8.4, 120.2, 1.0), (7.0, 110.0, 0.3)]
    obra.perfil_revolucion((0, 0, M.Z_FRAGUA), perfil, L.ESCORIA, lados=20)
    # E4: la boca de la chimenea, rota: bloques sueltos y un diente que se inclina hacia la Escala.
    rng = np.random.default_rng(71)
    for k in range(9):
        a = 2 * math.pi * k / 9 + rng.uniform(-0.15, 0.15)
        alto = rng.uniform(1.0, 5.5) if k != 3 else 9.0
        c = (9.4 * math.cos(a), 9.4 * math.sin(a), M.Z_FRAGUA + 120.0 + alto / 2)
        obra.caja(c, 1.4, 0.9, alto / 2, L.ESCORIA * 1.1, 1.0, giro=math.degrees(a) + rng.uniform(-12, 12))
    # E4: la columna de la Fragua sale de la Herida como un órgano de basalto: prismas de seis caras de alturas distintas.
    for k in range(84):
        a = 2 * math.pi * k / 84 + rng.uniform(-0.02, 0.02)
        g = math.degrees(a) % 360.0
        r = rng.uniform(40.5, 45.5)
        tope = M.Z_FRAGUA - rng.uniform(1.5, 26.0) ** 1.0
        if min(abs(g - 0.0), abs(g - 360.0), abs(g - 180.0)) < 7.0:
            tope = min(tope, M.Z_FRAGUA - 7.0)
        radio = rng.uniform(1.5, 2.9)
        obra.cilindro((r * math.cos(a), r * math.sin(a), -32.0), radio, radio * 0.96, tope + 32.0, L.CARBON * rng.uniform(1.1, 1.8),
                      lados=6, vis=(0.25, 0.9), tapa=True, ruido_r=0.08, semilla=300 + k)


def puentes(obra):
    for nombre, ancho, puntos in M.CAMINOS:
        if nombre not in ("Puente_Escoria", "Puente_Veta"):
            continue
        p = np.array(puntos, float)
        largos = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p[:, :2], axis=0), axis=1))]
        total = largos[-1]
        for d0 in np.arange(0, total, 4.0):
            d1 = min(d0 + 4.0, total)
            a = np.array([np.interp(d0, largos, p[:, k]) for k in range(3)])
            b = np.array([np.interp(d1, largos, p[:, k]) for k in range(3)])
            tng = (b - a) / max(np.linalg.norm(b - a), 1e-6)
            lado = np.array((-tng[1], tng[0], 0.0))
            lado /= max(np.linalg.norm(lado), 1e-6)
            c = (a + b) / 2 - np.array((0, 0, 0.6))
            mitad = (d0 + d1) / 2
            r = math.hypot(c[0], c[1])
            canto = 1.6 + (2.6 if 42 < r < 96 else 0.0) * math.sin(math.pi * np.clip((r - 42) / 54, 0, 1))
            obra.caja_orientada(c - np.array((0, 0, canto / 2 - 0.6)), (b - a) / 2 * 1.02, lado * ancho / 2, (0, 0, canto / 2), L.ESCORIA, 0.85)
            for s in (-1, 1):
                obra.caja_orientada(c + lado * s * (ancho / 2 - 0.25) + np.array((0, 0, 1.15)), (b - a) / 2, lado * 0.22, (0, 0, 0.5), L.ESCORIA * 1.25, 1.0)
            if nombre == "Puente_Veta":
                obra.caja_orientada(c + np.array((0, 0, 0.62)), (b - a) / 2, lado * 0.5, (0, 0, 0.04), L.CARBON * 0.4, 0.5)
        # Pilas sobre el llano (no sobre la Herida, que se cruza con un solo arco).
        for d in np.arange(30.0, total - 20.0, 48.0):
            q = np.array([np.interp(d, largos, p[:, k]) for k in range(3)])
            r = math.hypot(q[0], q[1])
            if r < 100:
                continue
            obra.cilindro((q[0], q[1], -2.0), 4.2, 3.0, q[2] - 2.6, L.ESCORIA * 0.9, lados=10, vis=(0.5, 0.85), tapa=False, ruido_r=0.25, semilla=int(d))


def cornisas(obra):
    for nombre, ancho, puntos in M.CAMINOS:
        if nombre not in ("Cornisa_Viento", "Senda_Brecha"):
            continue
        for a, b in zip(puntos[:-1], puntos[1:]):
            a, b = np.array(a, float), np.array(b, float)
            n = max(1, int(np.linalg.norm(b[:2] - a[:2]) / 4.0))
            for k in range(n):
                pa, pb = a + (b - a) * k / n, a + (b - a) * (k + 1) / n
                tng = pb - pa
                lado = np.array((-tng[1], tng[0], 0.0))
                lado /= np.linalg.norm(lado)
                c = (pa + pb) / 2 - np.array((0, 0, 0.5))
                obra.caja_orientada(c, tng / 2 * 1.05, lado * (ancho / 2 + 0.6), (0, 0, 0.5), L.CARBON_CLARO * 0.9, 0.8)


def celdas(obra):
    """La aldea vertical: celdas talladas en la pared oeste, repisas y las cadenas de los ascensores. Farolillos apagados."""
    rng = np.random.default_rng(5)
    for z in (6.0, 22.0, 40.0, 60.0, 80.0):
        for g in np.arange(170.0, 199.0, 2.4):
            if rng.random() < 0.25:
                continue
            x, y, _ = M.en_pared(g, 0.4, z)
            obra.caja((x, y, z + 2.2), 0.5, 1.4, 2.2, L.CARBON * 0.25, 0.25, giro=g)
        a = M.en_pared(170.0, 2.4, z)
        b = M.en_pared(199.0, 2.4, z)
        for g in np.arange(170.0, 199.0, 1.5):
            x, y, _ = M.en_pared(g, 2.2, z)
            obra.caja((x, y, z - 0.35), 2.0, 0.9, 0.35, L.CARBON_CLARO, 0.8, giro=g)
    for g in (176.0, 184.0, 192.0):
        x, y, _ = M.en_pared(g, 5.0, 0)
        obra.caja((x, y, 45.0), 0.08, 0.08, 39.0, L.HIERRO, 0.6, giro=g)
        obra.caja((x, y, 84.5), 1.2, 1.2, 0.6, L.HIERRO * 1.2, 0.9, giro=g)
    x, y, z = M.CELDA_LIA
    obra.caja((x, y, z + 2.4), 0.6, 1.8, 2.4, L.BRONCE * 0.6, 0.5, giro=175.6)
    # E4: cadenas sueltas entre las repisas y farolillos apagados en cada nivel (se encenderán con A1, no ahora).
    for z0, z1 in ((22.0, 6.0), (40.0, 22.0), (60.0, 40.0), (80.0, 60.0)):
        for g in rng.uniform(171.0, 198.0, 4):
            x, y, _ = M.en_pared(float(g), 3.0, 0)
            largo = (z0 - z1) * rng.uniform(0.35, 0.9)
            obra.caja((x, y, z0 - largo / 2), 0.05, 0.05, largo / 2, L.HIERRO * 1.6, 0.7, giro=float(g))
        for g in np.arange(172.0, 198.0, 4.6):
            x, y, _ = M.en_pared(float(g), 2.9, 0)
            obra.caja((x, y, z0 + 1.6), 0.16, 0.16, 0.22, L.HIERRO * 1.8, 0.9, giro=float(g))


def fuelles(obra):
    for k, g in enumerate((130.0, 133.5, 137.0)):
        x, y, _ = M.en_pared(g, 14.0, 0)
        z = M.FUELLES[2]
        obra.caja((x, y, z + 4.5), 6.0, 3.0, 4.5 - k * 0.6, L.BRONCE * 0.7, 0.8, giro=g + 90)
        obra.caja((x, y, z + 9.5 - k * 0.6), 6.4, 3.4, 0.4, L.HIERRO, 1.0, giro=g + 90)
    # E4: telas rasgadas, largas, colgando quietas sobre los Fuelles (el aire no corre todavía).
    rng = np.random.default_rng(13)
    for g in (127.5, 129.8, 132.0, 134.6, 136.9, 139.0):
        x, y, _ = M.en_pared(g, 1.6, 0)
        arriba = M.FUELLES[2] + rng.uniform(34.0, 52.0)
        z = arriba
        largo_total = rng.uniform(18.0, 30.0)
        while z > arriba - largo_total:
            tramo = rng.uniform(2.0, 4.5)
            ancho = rng.uniform(0.9, 1.6) * (0.6 + 0.4 * (z - (arriba - largo_total)) / largo_total)
            obra.caja((x, y, z - tramo / 2), 0.05, ancho, tramo / 2, L.CIRUELA * rng.uniform(0.7, 1.1), 0.75, giro=g)
            z -= tramo + rng.uniform(0.0, 0.6)


def obsidiana(obra):
    rng = np.random.default_rng(9)
    for _ in range(26):
        x = rng.uniform(250, 312)
        y = rng.uniform(-60, 115)
        import rescoldo_mapa as MM
        if MM.distancia_a_pared(x, y) < 6:
            continue
        z = 100.0 + 10.0 * math.floor(min(max((86.0 - MM.distancia_a_pared(x, y)) / 86.0, 0), 0.999) * 6.0)
        h = rng.uniform(4, 16)
        # E4: esquirlas de vidrio negro, afiladas: el brillo violeta del material las recorta.
        obra.cilindro((x, y, z - 0.5), rng.uniform(1.0, 2.8), rng.uniform(0.05, 0.4), h * 2, L.OBSIDIANA * 1.4, lados=5,
                      vis=(0.6, 1.0), tapa=True, ruido_r=0.35, semilla=int(x * 7 + y))


# ---------------------------------------------------------------- atrezo del Ojo y almas

def atrezo(obra, brillo):
    ox, oy = OJO
    rng = np.random.default_rng(21)
    # La costra que dejó la luz al cerrarse: un disco caliente en el fondo del cráter.
    obra_disco = brillo
    obra_disco.cilindro((ox, oy, -0.62), 3.9, 3.7, 0.14, np.array((1.0, 0.72, 0.40)), lados=40, vis=(1, 1), emision=0.9)
    for k in range(70):
        a = rng.uniform(0, 2 * math.pi)
        r = rng.uniform(3.6, 5.6)
        brillo.caja((ox + r * math.cos(a), oy + r * math.sin(a), 0.02 + 0.3 * math.exp(-((r - 4.6) / 1.1) ** 2)), rng.uniform(0.04, 0.14), rng.uniform(0.25, 0.7), 0.03,
                    L.BRASA, 1.0, rng.uniform(0.4, 0.9), giro=math.degrees(a) + 90)
    # E3: árboles de ceniza petrificados en tres arboledas que enmarcan las vistas (no repartidos al azar).
    # Troncos que se retuercen hacia la Fragua, como si se hubieran quedado mirándola; ramas en dos niveles.
    guardian = np.array(M.S["Guardian_Llegada"][:2]) if "Guardian_Llegada" in M.S else np.array((ox + 12.0, oy + 7.0))
    arboledas = [((ox - 24.0, oy + 16.0), 6, 8.0), ((ox + 30.0, oy + 34.0), 5, 7.0), ((ox - 52.0, oy + 46.0), 7, 10.0)]
    for i_ar, ((ax, ay), cuantos, radio) in enumerate(arboledas):
        for k in range(cuantos):
            a = rng.uniform(0, 2 * math.pi)
            r = radio * math.sqrt(rng.uniform(0.05, 1.0))
            x, y = ax + r * math.cos(a), ay + r * math.sin(a)
            if (M.distancia_a_pared(x, y) < 10 or float(dist_polilinea(np.array([x]), np.array([y]), SENDA)[0]) < 4.5
                    or math.hypot(x - ox, y - oy) < 11 or math.hypot(x - guardian[0], y - guardian[1]) < 6 or cerca_de_costra(x, y, 3.0)):
                continue
            arbol(obra, rng, x, y, rng.uniform(5.0, 12.5), semilla=100 + 10 * i_ar + k)
    # Rocas: fragmentos de basalto columnar (prismas de seis caras), en grupos, algunos caídos.
    for k in range(16):
        a = rng.uniform(0, 2 * math.pi)
        r = rng.uniform(10, 80)
        cx, cy = ox + r * math.cos(a), oy + r * math.sin(a)
        for j in range(int(rng.integers(2, 5))):
            x, y = cx + rng.uniform(-2.5, 2.5), cy + rng.uniform(-2.5, 2.5)
            if float(dist_polilinea(np.array([x]), np.array([y]), SENDA)[0]) < 3.8 or math.hypot(x - ox, y - oy) < 8 or cerca_de_costra(x, y, 1.5):
                continue
            radio = rng.uniform(0.35, 0.9)
            alto = rng.uniform(0.4, 2.6) if rng.random() < 0.7 else rng.uniform(2.6, 4.2)
            obra.cilindro((x, y, -0.35), radio, radio * 0.94, alto, L.CARBON_CLARO * rng.uniform(1.0, 1.5), lados=6,
                          vis=(0.55, 1.0), tapa=True, ruido_r=0.12, semilla=200 + k * 7 + j)
    bx, by = ox - 7.0, oy + 5.0
    obra.caja((bx, by, 0.24), 1.1, 0.32, 0.24, L.CARBON_CLARO * 1.6, 0.9, giro=-10)
    for s in (-0.8, 0.8):
        obra.caja((bx + s, by, 0.12), 0.18, 0.3, 0.12, L.CARBON_CLARO * 1.3, 0.8, giro=-10)


def arbol(obra, rng, x, y, alto, semilla):
    """Árbol de ceniza petrificado: tronco en tres tramos que se inclina, y ramas que se abren en dos niveles."""
    hacia = np.array((-x, -y, 0.0))
    hacia /= max(np.linalg.norm(hacia), 1e-6)
    inclina = rng.uniform(0.08, 0.22)
    base = np.array((x, y, -0.3))
    radio = 0.18 + alto * 0.035
    color = L.CENIZA * rng.uniform(0.55, 0.72)
    for tramo in range(3):
        largo = alto / 3
        giro = np.array((rng.uniform(-0.15, 0.15), rng.uniform(-0.15, 0.15), 1.0)) + hacia * inclina * (tramo + 1)
        giro /= np.linalg.norm(giro)
        punta = base + giro * largo
        obra.caja_orientada((base + punta) / 2, (punta - base) / 2, np.cross(giro, (0, 0, 1.0001)) * radio / max(np.linalg.norm(np.cross(giro, (0, 0, 1.0001))), 1e-6),
                            np.cross(giro, np.cross(giro, (0, 0, 1.0001))) * radio / max(np.linalg.norm(np.cross(giro, (0, 0, 1.0001))), 1e-6),
                            color * (0.8 + 0.1 * tramo), 0.6 + 0.2 * tramo)
        radio *= 0.68
        base = punta
        if tramo >= 1:
            for b in range(3 if tramo == 1 else 4):
                ab = rng.uniform(0, 2 * math.pi)
                largo_r = alto * rng.uniform(0.12, 0.28)
                d = np.array((math.cos(ab), math.sin(ab), rng.uniform(0.25, 0.9)))
                d /= np.linalg.norm(d)
                p0 = base - giro * largo * rng.uniform(0.0, 0.5)
                lado = np.array((-d[1], d[0], 0.0))
                lado /= max(np.linalg.norm(lado), 1e-6)
                grosor = max(radio * 0.5, 0.04)
                obra.caja_orientada(p0 + d * largo_r / 2, d * largo_r / 2, lado * grosor, np.cross(d, lado) * grosor, color * 0.95, 0.9)
                # Ramilla final, más fina y más quebrada.
                d2 = d + np.array((rng.uniform(-0.6, 0.6), rng.uniform(-0.6, 0.6), rng.uniform(-0.2, 0.5)))
                d2 /= np.linalg.norm(d2)
                p1 = p0 + d * largo_r
                l2 = largo_r * 0.55
                lado2 = np.array((-d2[1], d2[0], 0.0))
                lado2 /= max(np.linalg.norm(lado2), 1e-6)
                obra.caja_orientada(p1 + d2 * l2 / 2, d2 * l2 / 2, lado2 * grosor * 0.6, np.cross(d2, lado2) * grosor * 0.6, color, 1.0)


def detalles_narrativos(obra):
    """E3: lo que dejaron quienes pasaron por el Ojo. Sin colisión y sin texto: cadenas, faroles apagados, montículos."""
    ox, oy = OJO
    rng = np.random.default_rng(57)
    # Una cadena medio enterrada que corre junto a la senda, como si alguien la hubiera arrastrado hasta cansarse.
    p = np.array(SENDA[0][:2], float)
    q = np.array(SENDA[1][:2], float)
    eje = (q - p) / np.linalg.norm(q - p)
    lado = np.array((-eje[1], eje[0]))
    for k in range(70):
        s = 6.0 + k * 0.34
        c = p + eje * s + lado * (3.4 + 0.5 * math.sin(k * 0.21))
        giro = math.degrees(math.atan2(eje[1], eje[0])) + (90.0 if k % 2 else 0.0)
        obra.caja((c[0], c[1], -0.02), 0.17, 0.05, 0.05, L.HIERRO * 2.2, 0.9, giro=giro)
    # Faroles apagados, caídos o de pie, en el borde de la senda: nadie volvió a encenderlos.
    for k, s in enumerate((14.0, 27.0, 40.0)):
        c = p + eje * s - lado * (3.3 + rng.uniform(0, 0.6))
        caido = k == 1
        alto = 0.28
        if caido:
            obra.caja((c[0], c[1], 0.12), alto, 0.16, 0.14, L.HIERRO * 1.6, 0.8, giro=rng.uniform(0, 180))
        else:
            obra.caja((c[0], c[1], 0.02), 0.04, 0.04, 1.1, L.HIERRO * 1.4, 0.8)
            obra.caja((c[0], c[1], 1.25), 0.16, 0.16, alto * 0.7, L.HIERRO * 1.8, 1.0)
            obra.caja((c[0], c[1], 1.25), 0.12, 0.12, alto * 0.55, np.array((0.16, 0.15, 0.18)), 1.0)
    # Montículos de piedras con un eslabón encima, a los pies de la arboleda: pequeñas despedidas.
    for k in range(5):
        a = rng.uniform(0, 2 * math.pi)
        r = rng.uniform(14, 34)
        cx, cy = ox - 24.0 + r * math.cos(a) * 0.4, oy + 16.0 + r * math.sin(a) * 0.4
        if float(dist_polilinea(np.array([cx]), np.array([cy]), SENDA)[0]) < 4.0 or cerca_de_costra(cx, cy, 1.5):
            continue
        for j, (rr, hh) in enumerate(((0.45, 0.16), (0.32, 0.13), (0.2, 0.1))):
            obra.caja((cx, cy, 0.05 + j * 0.24), rr, rr * 0.9, hh, L.CARBON_CLARO * 1.5, 0.9, giro=rng.uniform(0, 90))
        obra.caja((cx, cy, 0.78), 0.12, 0.035, 0.035, L.HIERRO * 2.4, 1.0, giro=rng.uniform(0, 180))
    # Junto al banco: una cadena dejada sobre el asiento, enroscada.
    bx, by = ox - 7.0, oy + 5.0
    for k in range(9):
        a = 2 * math.pi * k / 9
        obra.caja((bx + 0.35 + 0.22 * math.cos(a), by + 0.06 + 0.22 * math.sin(a), 0.52), 0.07, 0.028, 0.028, L.HIERRO * 2.2, 1.0, giro=math.degrees(a))


def figura_sentada(obra, x, y, mira, escala=1.0, ceniza=0.5, ojos=0.25, cadena=True):
    """Un alma sentada con su cadena en el regazo. Modelo provisional: los personajes se modelan aparte."""
    cg, sg = math.cos(math.radians(mira)), math.sin(math.radians(mira))
    def P(dx, dy, dz):
        return (x + (dx * cg - dy * sg) * escala, y + (dx * sg + dy * cg) * escala, dz * escala)
    tela = L.CENIZA * (0.35 + 0.5 * ceniza)
    obra.perfil_revolucion(P(0, 0, 0), [(0.48 * escala, 0.0, 0.5), (0.46 * escala, 0.25, 0.7), (0.30 * escala, 0.62, 0.85), (0.22 * escala, 0.88, 1.0), (0.10 * escala, 1.02, 1.0)],
                           tela, lados=9)
    obra.caja(P(0.38, 0, 0.18), 0.32 * escala, 0.3 * escala, 0.16 * escala, tela * 0.95, 0.8, giro=mira)
    # E3: la cabeza cae hacia delante (la culpa pesa) y la ceniza se ha posado en hombros y cabeza.
    obra.perfil_revolucion(P(0.12, 0, 0.78), [(0.12 * escala, 0.0, 0.8), (0.16 * escala, 0.12, 1.0), (0.13 * escala, 0.26, 1.0), (0.02 * escala, 0.33, 1.0)], L.CARBON * 0.5, lados=8)
    for lado in (-1, 1):
        obra.caja(P(0.25, lado * 0.055, 0.88), 0.02 * escala, 0.025 * escala, 0.012 * escala, np.array((0.95, 0.90, 0.80)), 1.0, ojos * 0.7, giro=mira)
    palido = L.CENIZA * (0.95 + 0.25 * ceniza)
    obra.perfil_revolucion(P(0.0, 0, 0.6), [(0.31 * escala, 0.0, 1.0), (0.25 * escala, 0.1, 1.0), (0.12 * escala, 0.2, 1.0)], palido, lados=9)
    obra.perfil_revolucion(P(0.13, 0, 1.0), [(0.13 * escala, 0.0, 1.0), (0.09 * escala, 0.06, 1.0), (0.02 * escala, 0.11, 1.0)], palido, lados=8)
    if cadena:
        for k in range(7):
            a = 2 * math.pi * k / 7
            obra.caja(P(0.42 + 0.13 * math.cos(a), 0.13 * math.sin(a), 0.36), 0.05 * escala, 0.025 * escala, 0.025 * escala, L.HIERRO * 2.0, 1.0, giro=mira + math.degrees(a))
        # La cadena cae del regazo al suelo y se pierde bajo la ceniza.
        for k in range(9):
            u = k / 8
            obra.caja(P(0.55 + 0.5 * u, 0.12 * math.sin(u * 3.0), 0.34 * (1 - u) ** 1.6 + 0.01), 0.05 * escala, 0.025 * escala, 0.025 * escala,
                      L.HIERRO * 2.0, 1.0, giro=mira + (90.0 if k % 2 else 0.0))


def almas(obra):
    rng = np.random.default_rng(33)
    fragua = np.array((0.0, 0.0))
    puestos = []
    cx, cy = M.S["Llano"][:2]
    # Filas irregulares mirando hacia la Fragua; las más cercanas al Ojo se ven nada más llegar.
    # E3: en corros pequeños (dos, tres, cinco juntos que no se miran) y alguno solo, no repartidos por igual.
    corros = [(cx + rng.uniform(-90, 90), cy + rng.uniform(-55, 50), rng.uniform(4.5, 9.0)) for _ in range(11)]
    intentos = 0
    while len(puestos) < 42 and intentos < 20000:
        intentos += 1
        if rng.random() < 0.8:
            ccx, ccy, rad = corros[int(rng.integers(0, len(corros)))]
            a = rng.uniform(0, 2 * math.pi)
            x, y = ccx + rad * math.sqrt(rng.random()) * math.cos(a), ccy + rad * math.sqrt(rng.random()) * math.sin(a)
        else:
            x = cx + rng.uniform(-95, 95)
            y = cy + rng.uniform(-60, 55)
        if (float(dist_polilinea(np.array([x]), np.array([y]), SENDA)[0]) < 4.5 or math.hypot(x - OJO[0], y - OJO[1]) < 22
                or cerca_de_costra(x, y, 2.0)):
            continue
        if any(math.hypot(x - a, y - b) < 2.2 for a, b in puestos) or M.distancia_a_pared(x, y) < 20:
            continue
        puestos.append((x, y))
    for x, y in puestos:
        mira = math.degrees(math.atan2(fragua[1] - y, fragua[0] - x)) + rng.uniform(-25, 25)
        figura_sentada(obra, x, y, mira, rng.uniform(0.92, 1.08), ceniza=rng.uniform(0.2, 0.9), ojos=rng.uniform(0.08, 0.25))
    fx, fy, _ = M.S["Fermin"]
    figura_sentada(obra, fx, fy, 60.0, 1.0, ceniza=1.0, ojos=0.18)


def amparo(obra):
    """Amparo: anciana con escoba de ramas de ceniza, sin cadena. Provisional."""
    x, y, _ = M.S["Amparo"]
    mira = math.degrees(math.atan2(OJO[1] - y, OJO[0] - x))
    cg, sg = math.cos(math.radians(mira)), math.sin(math.radians(mira))
    def P(dx, dy, dz):
        return (x + dx * cg - dy * sg, y + dx * sg + dy * cg, dz)
    capa = np.array((0.16, 0.085, 0.10))
    obra.perfil_revolucion(P(0, 0, 0), [(0.36, 0.0, 0.6), (0.33, 0.5, 0.8), (0.24, 1.05, 0.9), (0.2, 1.28, 1.0), (0.08, 1.38, 1.0)], capa, lados=10)
    obra.perfil_revolucion(P(0.05, 0, 1.24), [(0.11, 0.0, 0.9), (0.15, 0.11, 1.0), (0.12, 0.24, 1.0), (0.02, 0.3, 1.0)], L.CARBON * 0.5, lados=8)
    for lado in (-1, 1):
        obra.caja(P(0.16, lado * 0.05, 1.37), 0.02, 0.022, 0.012, np.array((1.0, 0.92, 0.75)), 1.0, 0.6, giro=mira)
    # Escoba: palo inclinado y un manojo de ramas de ceniza.
    a, b = np.array(P(0.35, 0.28, 1.15)), np.array(P(0.9, 0.55, 0.05))
    d = (b - a) / np.linalg.norm(b - a)
    lado = np.array((-d[1], d[0], 0.0))
    lado /= np.linalg.norm(lado)
    obra.caja_orientada((a + b) / 2, (b - a) / 2, lado * 0.025, np.cross(d, lado) * 0.025, L.BRONCE * 1.5, 1.0)
    for k in range(9):
        q = b + np.array((0, 0, 0.02)) + lado * (k - 4) * 0.06
        obra.caja_orientada(q, d * 0.25, lado * 0.02, np.cross(d, lado) * 0.02, L.CENIZA * 0.75, 0.9)


def agujas(obra):
    """E4: agujas de basalto sobre el borde, recortadas contra el cielo. Ninguna cerca de la Puerta ni de la Brecha."""
    rng = np.random.default_rng(91)
    g = 0.0
    while g < 360.0:
        g += rng.uniform(4.0, 11.0)
        if abs(g - 90.0) < 14.0 or abs(g - 258.7) < 10.0:
            continue
        t = math.radians(g)
        tope = float(borde_np(np.array([t]))[0] - dientes_np(np.array([t]))[0])
        r = float(pared_np(np.array([t]))[0]) + rng.uniform(5.0, 16.0)
        for j in range(int(rng.integers(1, 4))):
            alto = rng.uniform(8.0, 42.0) * (0.55 if j else 1.0)
            dg = math.radians(rng.uniform(-0.8, 0.8))
            x, y = r * math.cos(t + dg), r * math.sin(t + dg)
            obra.cilindro((x, y, tope - 4.0), rng.uniform(2.2, 4.5), rng.uniform(0.2, 0.9), alto + 4.0, L.CARBON * 0.75, lados=5,
                          vis=(0.6, 1.0), tapa=True, ruido_r=0.3, semilla=int(g * 13) + j)


def cadenas_de_la_escala(obra):
    """E4: sobre el escalón roto, de las ménsulas vacías cuelgan cadenas: lo que quedó de quienes no llegaron a forjar."""
    rng = np.random.default_rng(77)
    s = M.S_ESCALON_ROTO + 6.0
    while s < M.S_PUERTA - M.LARGO_BORDE / 2 - 4.0:
        x, y, z = M.escala(s)
        tng, nrm = tangente_escala(s)
        if rng.random() < 0.55:
            largo = rng.uniform(3.0, 11.0)
            p = np.array((x, y, z - 0.6)) - nrm * (M.ANCHO_ESCALA / 2 - 1.0)
            obra.caja_orientada(p + np.array((0, 0, -largo / 2)), tng * 0.05, nrm * 0.05, (0, 0, largo / 2), L.HIERRO * 1.8, 0.8)
        s += rng.uniform(4.0, 9.0)


def velos_y_haces():
    """E4: cascadas de ceniza que caen desde el borde, despegadas de la pared, y haces pálidos de la franja.

    Una sola malla aditiva (material de luz). UV0 = (metros a lo ancho, metros de caída) para el ruido que baja;
    UV1.x = 1 marca lo que cae. El alfa del vértice dice cuánta luz: nace en el borde y se deshace abajo, en la bruma."""
    import bpy
    rng = np.random.default_rng(61)
    verts, cols, uv0, caras = [], [], [], []

    def cinta(puntos_borde, puntos_fondo, color, alfa_fn, uv_fn, filas, columnas):
        base = len(verts)
        for i in range(filas + 1):
            v = i / filas
            for j in range(columnas + 1):
                u = j / columnas
                p = puntos_borde(u) * (1 - v) + puntos_fondo(u) * v
                verts.append(tuple(p))
                cols.append((*color, alfa_fn(u, v)))
                uv0.append(uv_fn(u, v, p))
        for i in range(filas):
            for j in range(columnas):
                a = base + i * (columnas + 1) + j
                caras.append((a, a + 1, a + columnas + 2, a + columnas + 1))

    # Cascadas: ninguna delante de la Escala, los Fuelles, las Celdas ni la Brecha.
    for g, ancho in ((28.0, 22.0), (101.0, 16.0), (153.0, 26.0), (214.0, 20.0), (304.0, 18.0), (338.0, 24.0)):
        t = math.radians(g)
        R = float(pared_np(np.array([t]))[0])
        tope = float(borde_np(np.array([t]))[0] - dientes_np(np.array([t]))[0]) - 1.0
        fondo = 6.0
        alto = tope - fondo
        tang = np.array((-math.sin(t), math.cos(t), 0.0))
        radial = np.array((math.cos(t), math.sin(t), 0.0))
        ancho_m = ancho

        def arriba(u, R=R, tope=tope, tang=tang, radial=radial, ancho_m=ancho_m):
            return radial * (R - 1.5) + tang * (u - 0.5) * ancho_m * 0.7 + np.array((0, 0, tope))

        def abajo(u, R=R, fondo=fondo, tang=tang, radial=radial, ancho_m=ancho_m, alto=alto):
            return radial * (R - 1.5 - 0.035 * alto - 4.0) + tang * (u - 0.5) * ancho_m * 1.35 + np.array((0, 0, fondo))

        def alfa(u, v):
            lados = math.sin(math.pi * u) ** 0.8
            return float(lados * suave(0.0, 0.08, v) * (1 - suave(0.55, 1.0, v)) * 0.95)

        def uvs(u, v, p, alto=alto, ancho_m=ancho_m):
            return (u * ancho_m, v * alto)

        cinta(arriba, abajo, (0.78, 0.75, 0.84), alfa, uvs, 28, 6)

    # Haces de la franja: entran por encima de la Puerta y bajan hacia el sur, casi invisibles, con polvo que flota.
    franja = np.array((0.0, -0.86, -0.5))
    franja /= np.linalg.norm(franja)
    for g, ancho, largo in ((72.0, 26.0, 330.0), (86.0, 14.0, 380.0), (97.0, 34.0, 300.0), (112.0, 18.0, 260.0)):
        t = math.radians(g)
        inicio = np.array((math.cos(t), math.sin(t), 0.0)) * 300.0 + np.array((0, 0, 335.0))
        lado = np.array((1.0, 0.0, 0.0))
        fin = inicio + franja * largo

        def borde_a(u, inicio=inicio, lado=lado, ancho=ancho):
            return inicio + lado * (u - 0.5) * ancho

        def borde_b(u, fin=fin, lado=lado, ancho=ancho):
            return fin + lado * (u - 0.5) * ancho * 1.8

        def alfa_h(u, v):
            return float(math.sin(math.pi * u) * math.sin(math.pi * v) ** 1.5 * 0.32)

        def uvs_h(u, v, p, largo=largo, ancho=ancho):
            return (u * ancho, v * largo * 0.06)

        cinta(borde_a, borde_b, (0.62, 0.6, 0.72), alfa_h, uvs_h, 12, 4)

    me = bpy.data.meshes.new("Rescoldo_Velos")
    me.from_pydata(verts, [], caras)
    capa = me.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
    capa.data.foreach_set("color", np.asarray(cols, np.float32).ravel())
    idx = np.zeros(len(me.loops), dtype=np.int64)
    me.loops.foreach_get("vertex_index", idx)
    l0 = me.uv_layers.new(name="UV0")
    l0.data.foreach_set("uv", np.asarray(uv0, np.float32)[idx].ravel())
    l1 = me.uv_layers.new(name="Emision")
    l1.data.foreach_set("uv", np.c_[np.ones(len(idx)), np.zeros(len(idx))].astype(np.float32).ravel())
    me.update()
    o = bpy.data.objects.new("Rescoldo_Velos", me)
    bpy.context.scene.collection.objects.link(o)
    print("RESCOLDO Rescoldo_Velos", len(verts), "vértices")
    return o


def columna_de_luz():
    """Lo que queda de la Escalera de luz sobre el Ojo: una columna que se apaga hacia arriba."""
    import bpy
    ox, oy = OJO
    lados, alto = 32, 70.0
    filas = [0.0, 0.5, 2.0, 6.0, 14.0, 28.0, 46.0, alto]
    verts, cols, caras = [], [], []
    for k, z in enumerate(filas):
        r = 3.2 + 0.03 * z
        for i in range(lados):
            a = 2 * math.pi * i / lados
            verts.append((ox + r * math.cos(a), oy + r * math.sin(a), z - 0.5))
            cols.append((1.0, 0.86, 0.6, max(0.0, (1 - z / alto) ** 2.2)))
    for k in range(len(filas) - 1):
        for i in range(lados):
            j = (i + 1) % lados
            caras.append((k * lados + i, k * lados + j, (k + 1) * lados + j, (k + 1) * lados + i))
    me = bpy.data.meshes.new("Rescoldo_Luz_Ojo")
    me.from_pydata(verts, [], caras)
    capa = me.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
    capa.data.foreach_set("color", np.asarray(cols, np.float32).ravel())
    me.update()
    o = bpy.data.objects.new("Rescoldo_Luz_Ojo", me)
    bpy.context.scene.collection.objects.link(o)
    return o


def main():
    # E2-E4: --solo Pared,Hitos,Ojo_Atrezo,Almas,Luz regenera solo esos modelos. El suelo (Rescoldo_Suelo) y el detalle
    # cercano del Ojo (Rescoldo_Ojo), que son el terreno que se pisa, no se tocan si no se piden.
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    solo = set(args[args.index("--solo") + 1].split(",")) if "--solo" in args else None

    def toca(nombre):
        return solo is None or nombre in solo

    if toca("Suelo"):
        L.limpiar()
        L.exportar("Rescoldo_Suelo", [suelo()])
    if toca("Ojo"):
        L.limpiar()
        L.exportar("Rescoldo_Ojo", [cerca_del_ojo()])
    if toca("Pared"):
        L.limpiar()
        L.exportar("Rescoldo_Pared", [pared(), corona()])
    if toca("Hitos"):
        L.limpiar()
        hitos, brasas, luz = Obra("Rescoldo_Hitos"), Obra("Rescoldo_Brasas"), Obra("Rescoldo_Alba")
        fragua(hitos)
        escala(hitos, brasas)
        cadenas_de_la_escala(hitos)
        puerta(hitos, luz)
        puentes(hitos)
        cornisas(hitos)
        celdas(hitos)
        fuelles(hitos)
        obsidiana(hitos)
        agujas(hitos)
        L.exportar("Rescoldo_Hitos", [hitos.crear(), brasas.crear(), luz.crear()])
    if toca("Ojo_Atrezo"):
        L.limpiar()
        cerca, brillo, detalle = Obra("Rescoldo_Ojo_Atrezo"), Obra("Rescoldo_Ojo_Costra"), Obra("Rescoldo_Ojo_Detalle")
        atrezo(cerca, brillo)
        detalles_narrativos(detalle)
        L.exportar("Rescoldo_Ojo_Atrezo", [cerca.crear(), brillo.crear(), detalle.crear()])
    if toca("Almas"):
        L.limpiar()
        figuras = Obra("Rescoldo_Almas")
        almas(figuras)
        amparo(figuras)
        L.exportar("Rescoldo_Almas", [figuras.crear()])
    if toca("Luz"):
        L.limpiar()
        L.exportar("Rescoldo_Luz", [columna_de_luz(), velos_y_haces()])


main()
