"""Arquitectura caminable de la Bahía: lo que el jugador ve de cerca en cada zona.

Mismo lenguaje que la vista aprobada: piedra azul grisácea, color por vértice y oclusión horneada en el alfa.
Uso: blender -b --factory-startup --python Tools/Blender/Orilla/bahia_zonas.py
"""
import math
import os
import random
import sys

import numpy as np
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bahia_hitos as K  # noqa: E402
import bahia_mapa as M  # noqa: E402
import orilla_lib as L  # noqa: E402
from bahia_hitos import CLARA, HUECO, MADERA, MADERA_CLARA, MARFIL, MARFIL_CLARO, ORO, OSCURA, PIEDRA, PIZARRA, Obra, terreno  # noqa: E402

MUSGO = (0.16, 0.26, 0.24)
TELA = (0.26, 0.31, 0.50)
LOSA = (0.30, 0.33, 0.45)
LOSA_CLARA = (0.42, 0.45, 0.58)
SITIO = {n: (x, y, z) for n, x, y, z in M.SITIOS}
CAMINO = {n: p for n, _, _, p in M.CAMINOS}
M_CANAL = {n: p for n, p in M.CANALES}


def vec(p, dz=0.0):
    return Vector((p[0], p[1], p[2] + dz))


def por_tramos(puntos, paso):
    """Puntos equidistantes sobre una polilínea, con su dirección."""
    res = []
    for a, b in zip(puntos[:-1], puntos[1:]):
        a, b = vec(a), vec(b)
        d = b - a
        n = max(1, int(d.length / paso))
        for i in range(n):
            res.append((a.lerp(b, i / n), Vector((d.x, d.y, 0)).normalized()))
    res.append((vec(puntos[-1]), res[-1][1]))
    return res


def losas(ob, puntos, ancho, paso=2.4, seed=1, sobre=True):
    """Pavimento gastado que sigue el suelo. Faltan losas aquí y allá: aquí pasó mucha gente hace mucho."""
    rng = random.Random(seed)
    filas = por_tramos(puntos, paso)
    for (p, d), (q, e) in zip(filas[:-1], filas[1:]):
        l0, l1 = Vector((-d.y, d.x, 0)), Vector((-e.y, e.x, 0))
        n = max(2, int(ancho * 2 / 1.7))
        for k in range(n):
            if rng.random() < 0.12:
                continue
            u0, u1 = -ancho + 2 * ancho * k / n, -ancho + 2 * ancho * (k + 1) / n - 0.08

            def z(v):
                return terreno(v.x, v.y) + 0.05 if sobre else v.z + 0.05

            a, b, c, e2 = p + l0 * u0, p + l0 * u1, q + l1 * u1, q + l1 * u0
            quad = [Vector((v.x, v.y, z(v))) for v in (a, b, c, e2)]
            tono = rng.uniform(0.82, 1.1)
            base = LOSA_CLARA if rng.random() < 0.3 else LOSA
            ob.cara(quad, tuple(c_ * tono for c_ in base), 0.86)


def pretil(ob, puntos, lado, alto=1.05, ancho=0.5, desfase=3.2, roto=0.12, seed=2, huecos=()):
    """Murete del lado del vacío: protege y dibuja el camino desde lejos. huecos: (x, y, r) por donde pasa el agua."""
    rng = random.Random(seed)
    filas = por_tramos(puntos, 3.0)
    for (p, d), (q, e) in zip(filas[:-1], filas[1:]):
        if rng.random() < roto:
            continue
        a = p + Vector((-d.y, d.x, 0)) * lado * desfase
        b = q + Vector((-e.y, e.x, 0)) * lado * desfase
        m = (a + b) / 2
        if any(math.hypot(m.x - hx, m.y - hy) < hr for hx, hy, hr in huecos):
            continue
        m = (a + b) / 2
        z = max(terreno(a.x, a.y), terreno(b.x, b.y)) - 0.8
        giro = math.atan2(b.y - a.y, b.x - a.x)
        h = alto + 0.8 + rng.uniform(-0.1, 0.1)
        ob.caja((m.x, m.y, z), ((b - a).length + 0.05, ancho, h), giro, PIEDRA, 0.9)
        ob.caja((m.x, m.y, z + h), ((b - a).length + 0.1, ancho + 0.2, 0.16), giro, CLARA, 1.0)


def ojiva(ob, centro, giro, luz, alto, grueso, fondo, color=PIEDRA, base_oscura=0.6):
    """Arco apuntado de piedra. centro: base del eje del arco."""
    cx, cy, cz = centro
    c, s = math.cos(giro), math.sin(giro)

    def q(u, v, w):
        return Vector((cx + u * c - w * s, cy + u * s + w * c, cz + v))

    n = 12
    r = luz
    inner, outer = [], []
    alto_recto = alto - luz * 0.87
    for k in range(n + 1):
        t = k / n
        a = math.pi * 2 / 3 * (1 - t) if False else 0
    # Medio arco derecho: círculo de radio la luz centrado en el arranque izquierdo.
    for k in range(n + 1):
        a = math.radians(60) * k / n
        inner.append((-luz / 2 + r * math.cos(a), alto_recto + r * math.sin(a)))
        outer.append((-luz / 2 + (r + grueso) * math.cos(a), alto_recto + (r + grueso) * math.sin(a)))
    for lado in (1, -1):
        ins = [(u * lado, v) for u, v in inner]
        out = [(u * lado, v) for u, v in outer]
        for i in range(n):
            for w0, w1, cara in ((-fondo / 2, -fondo / 2, 0), (fondo / 2, fondo / 2, 1)):
                pts = [q(*ins[i][:1], ins[i][1], w0), q(out[i][0], out[i][1], w0), q(out[i + 1][0], out[i + 1][1], w0), q(ins[i + 1][0], ins[i + 1][1], w0)]
                ob.cara(pts if cara else pts[::-1], color, 0.92)
            ob.cara((q(ins[i][0], ins[i][1], -fondo / 2), q(ins[i + 1][0], ins[i + 1][1], -fondo / 2), q(ins[i + 1][0], ins[i + 1][1], fondo / 2), q(ins[i][0], ins[i][1], fondo / 2)), OSCURA, 0.55)
            ob.cara((q(out[i][0], out[i][1], fondo / 2), q(out[i + 1][0], out[i + 1][1], fondo / 2), q(out[i + 1][0], out[i + 1][1], -fondo / 2), q(out[i][0], out[i][1], -fondo / 2)), CLARA, 1.0)
        # Jamba.
        u = lado * (luz / 2 + grueso / 2)
        p = q(u, 0, 0)
        ob.caja((p.x, p.y, cz - 3), (grueso, fondo, alto_recto + 3), giro, color, 1.0, base_oscura)


def farol_apagado(ob, x, y, z, alto=3.6):
    ob.tubo([Vector((x, y, z - 0.4)), Vector((x, y, z + alto))], lambda t: 0.1 - 0.04 * t, OSCURA, 5, luz=0.8)
    ob.tubo([Vector((x, y, z + alto)), Vector((x + 0.5, y, z + alto + 0.25))], 0.04, OSCURA, 4)
    ob.revolucion((x + 0.5, y, z + alto - 0.42), [(0.05, 0), (0.2, 0.08), (0.17, 0.42), (0.02, 0.62)], 6, PIZARRA, luz=0.9)


def banco(ob, x, y, z, giro):
    # Sobre el suelo o el empedrado, nunca enterrado bajo ellos.
    z = max(z, terreno(x, y))
    c, s = math.cos(giro), math.sin(giro)
    ob.caja((x, y, z + 0.32), (1.9, 0.5, 0.12), giro, CLARA, 1.0)
    for u in (-0.75, 0.75):
        ob.caja((x + u * c, y + u * s, z - 0.2), (0.22, 0.42, 0.54), giro, PIEDRA)


def puesto(ob, x, y, z, giro, rng):
    """Puesto de mercado vacío, con la tela aún tendida."""
    c, s = math.cos(giro), math.sin(giro)
    ob.caja((x, y, z), (3.0, 1.1, 0.95), giro, MADERA_CLARA, 0.9)
    for u, v in ((-1.5, -0.8), (1.5, -0.8), (-1.5, 0.8), (1.5, 0.8)):
        px, py = x + u * c - v * s, y + u * s + v * c
        ob.tubo([Vector((px, py, z - 0.2)), Vector((px, py, z + 2.5 + (0.3 if v < 0 else 0)))], 0.06, MADERA, 4)
    a = [Vector((x + u * c - v * s, y + u * s + v * c, z + 2.5 + (0.32 if v < 0 else 0))) for u, v in ((-1.7, -1.0), (1.7, -1.0), (1.7, 1.0), (-1.7, 1.0))]
    ob.cara(a, TELA, 0.9)
    for _ in range(rng.randint(1, 3)):
        ob.revolucion((x + rng.uniform(-1, 1) * c, y + rng.uniform(-1, 1) * s, z + 0.95), [(0.1, 0), (0.17, 0.12), (0.08, 0.3), (0.1, 0.36)], 6, OSCURA, luz=0.8)


def casa_calle(ob, x, y, z, giro, ancho, fondo, alto, rng):
    """Casa de calle, para verla a dos metros: zócalo, puerta, ventanas con su vela apagada y cubierta."""
    c, s = math.cos(giro), math.sin(giro)
    fr = Vector((s, -c, 0))
    lado = Vector((c, s, 0))
    ob.caja((x, y, z - 6), (ancho, fondo, alto + 6), giro, CLARA if rng.random() < 0.5 else PIEDRA, 1.0, 0.45)
    ob.caja((x, y, z - 1), (ancho + 0.3, fondo + 0.3, 1.8), giro, OSCURA, 0.8, 0.8)
    w, d, r = ancho / 2 + 0.5, fondo / 2 + 0.5, ancho * 0.6

    def q(a, b, h):
        return Vector((x + a * c - b * s, y + a * s + b * c, z + alto + h))

    ob.cara((q(-w, -d, 0), q(w, -d, 0), q(0, -d, r)), PIEDRA, 0.9)
    ob.cara((q(w, d, 0), q(-w, d, 0), q(0, d, r)), PIEDRA, 0.9)
    ob.cara((q(w, -d, 0), q(w, d, 0), q(0, d, r), q(0, -d, r)), PIZARRA, 1.0)
    ob.cara((q(-w, d, 0), q(-w, -d, 0), q(0, -d, r), q(0, d, r)), PIZARRA, 1.0)
    frente = Vector((x, y, z)) + fr * (fondo / 2 + 0.06)
    # Puerta apuntada.
    ob.cara((frente - lado * 0.8, frente + lado * 0.8, frente + lado * 0.8 + Vector((0, 0, 2.0)), frente + Vector((0, 0, 2.8)), frente - lado * 0.8 + Vector((0, 0, 2.0))), MADERA, 0.6)
    for u in (-ancho * 0.3, ancho * 0.3):
        b = frente + lado * u + Vector((0, 0, alto * 0.52))
        ob.cara((b - lado * 0.5, b + lado * 0.5, b + lado * 0.5 + Vector((0, 0, 1.3)), b + Vector((0, 0, 1.9)), b - lado * 0.5 + Vector((0, 0, 1.3))), HUECO, 0.5)
        ob.caja((b.x, b.y, b.z - 0.12), (1.3, 0.3, 0.12), giro, CLARA, 1.0)


# ---------------------------------------------------------------- Zonas


def zona_paso():
    ob = Obra()
    losas(ob, CAMINO["Paso"], 1.9, seed=3)
    # Lado de la bahía: el este. Los arcos rotos recuerdan que esto fue un camino real.
    pretil(ob, CAMINO["Paso"][3:], -1, roto=0.3, seed=4)
    for x, y, g, l, h in ((-21, 150, 0.1, 7.6, 7.5), (-6, 202, 2.6, 8.0, 8.5), (37, 251, 2.2, 8.0, 8.0)):
        ojiva(ob, (x, y, terreno(x, y) - 0.2), g, l, h, 0.9, 1.2)
    for x, y, r in ((-30, 110, 1.2), (14, 232, 1.0), (60, 262, 1.6), (-27, 160, 1.3)):
        ob.revolucion((x, y, terreno(x, y) - 0.5), [(r, 0), (r * 0.8, 1.2 * r), (r * 0.25, 2.2 * r)], 7, MUSGO, luz=0.8)
    # Cada banco, de frente a lo que mira (la vista la fija BahiaBuilder.Bench).
    banco(ob, *SITIO["Banco_Paso"][:2], SITIO["Banco_Paso"][2], 1.178)
    # Rellano de la marisma: se acaba el camino y empieza la niebla.
    for s, g in ((SITIO["Marisma_Entrada"], 0.62), (SITIO["Marisma_Salida"], 0.2)):
        ob.caja((s[0], s[1], s[2] - 8), (9, 9, 8), g, PIEDRA, 1.0, 0.5)
        ob.revolucion((s[0] + 4, s[1] + 4, s[2]), [(0.5, 0), (0.42, 2.6), (0.1, 3.2)], 6, OSCURA, luz=0.8)
        ob.revolucion((s[0] - 4, s[1] - 4, s[2]), [(0.5, 0), (0.42, 2.0), (0.1, 2.6)], 6, OSCURA, luz=0.8)
    ob.objeto("Zona_Paso")
    L.exportar("Zona_Paso")


def zona_villa():
    ob = Obra()
    rng = random.Random(9)
    # Gran arco: la puerta de la Villa.
    ax, ay, az = SITIO["Gran_Arco"]
    ojiva(ob, (ax, ay, az - 0.3), math.radians(95), 13, 24, 2.6, 4.4, PIEDRA)
    for s in (-1, 1):
        p = Vector((ax, ay, 0)) + Vector((-math.sin(math.radians(5)) * s * 0 + 0, s * 11.5, 0))
        ob.caja((p.x, p.y, az - 8), (6.4, 6.4, 30), math.radians(5), PIEDRA, 1.0, 0.5)
        ob.revolucion((p.x, p.y, az + 22), [(4.6, 0), (1.0, 9), (0.1, 14)], 8, PIZARRA)
        # Muralla que baja por la ladera: el arco no está solo en medio de la nada.
        q = p + Vector((0, s * 16, 0))
        ob.caja(((p.x + q.x) / 2, (p.y + q.y) / 2, az - 10), (3.0, 18, 20), math.radians(5), OSCURA, 0.9, 0.5)
    losas(ob, CAMINO["Subida_Villa"], 2.5, seed=5)
    pretil(ob, CAMINO["Subida_Villa"][1:4], -1, seed=6, desfase=3.7)
    # Calle: casas a ambos lados, mirando al camino.
    filas = por_tramos(CAMINO["Subida_Villa"][2:], 12.0)
    for i, (p, d) in enumerate(filas[:-1]):
        lado = Vector((-d.y, d.x, 0))
        giro = math.atan2(d.y, d.x)
        for s in (1,) if i % 2 else (1, -1):
            ancho, fondo, alto = rng.uniform(8, 10.5), rng.uniform(6, 8), rng.uniform(5.5, 9)
            c = p + lado * s * (fondo / 2 + 4.0)
            casa_calle(ob, c.x, c.y, terreno(c.x, c.y) - 0.2, giro + (0 if s > 0 else math.pi), ancho, fondo, alto, rng)
        if i % 2 == 0:
            f = p - lado * 3.1
            farol_apagado(ob, f.x, f.y, terreno(f.x, f.y))
    # Plaza del reloj.
    fx, fy, fz = SITIO["Fuente"]
    for r0, r1, n, tono in ((3, 9, 18, LOSA_CLARA), (9, 18, 30, LOSA), (18, 32, 44, LOSA_CLARA)):
        for k in range(n):
            a0, a1 = k / n * math.tau, (k + 0.94) / n * math.tau
            if rng.random() < 0.05:
                continue
            pts = [Vector((fx + math.cos(a) * r, fy + math.sin(a) * r, 88.06)) for a, r in ((a0, r0), (a1, r0), (a1, r1 - 0.1), (a0, r1 - 0.1))]
            ob.cara(pts, tuple(c * rng.uniform(0.86, 1.08) for c in tono), 0.88)
    ob.revolucion((fx, fy, fz - 0.2), [(3.2, 0), (3.2, 0.7), (2.9, 0.75), (2.7, 0.3), (0.5, 0.3), (0.45, 1.8), (1.3, 2.1), (1.2, 2.25), (0.3, 2.3), (0.25, 3.4), (0.45, 3.5), (0.05, 4.2)], 18, CLARA)
    for x, y, g in ((276, 276, 0.3), (272, 254, -0.2), (292, 246, 0.5), (336, 258, 1.2)):
        puesto(ob, x, y, 88.05, g, rng)
    # Carillón: cuatro campanillas de la más grande a la más pequeña.
    cx, cy, cz = SITIO["Carillon"]
    ob.caja((cx - 2.6, cy, cz - 0.3), (0.3, 0.3, 4.6), 0.4, OSCURA)
    ob.caja((cx + 2.6, cy + 1.1, cz - 0.3), (0.3, 0.3, 4.6), 0.4, OSCURA)
    ob.tubo([Vector((cx - 2.6, cy, cz + 4.2)), Vector((cx + 2.6, cy + 1.1, cz + 4.2))], 0.1, OSCURA, 5)
    # Mesa puesta para dos.
    mx, my, mz = SITIO["Mesa"]
    ob.caja((mx, my, mz + 0.7), (1.8, 1.0, 0.08), 0.3, MADERA_CLARA, 0.95)
    ob.caja((mx, my, mz - 0.1), (0.2, 0.2, 0.8), 0.3, MADERA)
    for u in (-0.55, 0.55):
        ob.revolucion((mx + u * 0.95, my + u * 0.3, mz + 0.78), [(0.02, 0), (0.17, 0.02), (0.19, 0.05)], 8, CLARA)
        ob.caja((mx + u * 2.2, my + u * 0.7, mz - 0.1), (0.5, 0.5, 0.55), 0.3, MADERA)
        ob.caja((mx + u * 2.5, my + u * 0.78, mz + 0.45), (0.1, 0.5, 0.65), 0.3, MADERA)
    # Puerta del reloj y cerradura.
    kx, ky, kz = SITIO["Cerradura"]
    ob.revolucion((kx, ky, kz - 0.1), [(0.7, 0), (0.55, 0.2), (0.32, 0.3), (0.3, 1.1), (0.5, 1.25), (0.44, 1.32)], 10, PIEDRA)
    # Bancos y mirador del sur: desde aquí se ve la Orilla, ya pequeña, y el faro más cerca.
    bx, by, bz = SITIO["Banco_Villa"]
    banco(ob, bx, by, bz, -0.915)
    pts = [(250, 232, 88), (300, 228, 88), (312, 229, 88)]
    pretil(ob, [(a, b, c) for a, b, c in pts], -1, desfase=1.0, roto=0.05, seed=8)
    pretil(ob, CAMINO["Ronda_Sur"], -1, desfase=3.3, seed=12)
    losas(ob, CAMINO["Ronda_Sur"], 2.2, seed=13)
    losas(ob, CAMINO["Subida_Jardines"], 2.2, seed=14)
    ob.objeto("Zona_Villa")
    L.exportar("Zona_Villa")


def zona_puerto():
    ob = Obra()
    rng = random.Random(21)
    losas(ob, CAMINO["Bajada_Puerto"], 2.6, seed=15)
    pretil(ob, CAMINO["Bajada_Puerto"][1:-2], -1, seed=16, desfase=3.9)
    # Muelle: la cabeza está seca; su cola solo aparece con la marea baja.
    a, b = vec(SITIO["Muelle_Cabeza"]), vec(SITIO["Muelle_Fin"])
    n = 66
    for i in range(n):
        p, q = a.lerp(b, i / n), a.lerp(b, (i + 1) / n)
        m = (p + q) / 2
        ob.caja((m.x, m.y, p.z - 0.5), (4.2, (q - p).length + 0.1, 0.5), math.pi / 2 * 0, MADERA_CLARA, 0.85, 0.9)
        for s in (-1, 1) if i % 3 == 1 else ():
            ob.tubo([Vector((m.x + s * 2.3, m.y, m.z - 30)), Vector((m.x + s * 2.3, m.y, m.z + 1.1 + rng.uniform(-0.4, 0.2)))], 0.2, MADERA, 5, luz=0.8)
    # Caja de la carta.
    cx, cy, cz = SITIO["Carta"]
    ob.caja((cx, cy, cz - 0.3), (0.8, 0.5, 0.4), 0.2, OSCURA, 0.9)
    # Muro del puerto con el mural de las tres mareas.
    mx, my, mz = SITIO["Mural"]
    inicio_mural = len(ob.v)
    ob.caja((mx, my + 4.2, mz - 6), (22, 1.2, 14), 0, PIEDRA, 1.0, 0.7)
    for k, (zb, tono) in enumerate(((1.0, 0.72), (-2.5, 0.66), (-6.0, 0.6))):
        ob.caja((mx, my + 3.55, mz + zb), (22, 0.1, 0.5), 0, tuple(c * tono for c in OSCURA), 0.7, 1.0)
    for k, u in enumerate((-6.6, 0, 6.6)):
        ob.cara((Vector((mx + u - 3, my + 3.54, mz + 2)), Vector((mx + u + 3, my + 3.54, mz + 2)), Vector((mx + u + 3, my + 3.54, mz + 6.6)), Vector((mx + u - 3, my + 3.54, mz + 6.6))), LOSA_CLARA, 0.9)
    # Panel 1: barca alta y argolla. Panel 2: cadena tensa. Panel 3: reja abierta y gente.
    for u, z, w in ((-7.3, 4.6, 2.2), (-0.4, 3.2, 2.2)):
        ob.cara((Vector((mx + u - w / 2, my + 3.5, mz + z)), Vector((mx + u + w / 2, my + 3.5, mz + z)), Vector((mx + u + w / 2 - 0.5, my + 3.5, mz + z - 0.7)), Vector((mx + u - w / 2 + 0.5, my + 3.5, mz + z - 0.7))), OSCURA, 0.7)
    ob.tubo([Vector((mx + 1.0, my + 3.5, mz + 3.2)), Vector((mx + 2.2, my + 3.5, mz + 6.0))], 0.06, OSCURA, 4)
    ob.tubo([Vector((mx - 6.2, my + 3.5, mz + 4.8)), Vector((mx - 5.0, my + 3.5, mz + 5.4))], 0.06, ORO, 4)
    for k in range(5):
        ob.tubo([Vector((mx + 4.6 + k * 0.5, my + 3.5, mz + 2.6)), Vector((mx + 4.6 + k * 0.5, my + 3.5, mz + 5.6))], 0.05, OSCURA, 4)
    # Girado media vuelta: los paneles miran al muelle, por donde se llega.
    for i in range(inicio_mural, len(ob.v)):
        x, y, z = ob.v[i]
        ob.v[i] = (2 * mx - x, 2 * (my + 4.2) - y, z)
    # Dársena: muros, escalera hundida y bolardos.
    dx, dy = 424.0, 200.0
    for u, v, w, h in ((0, 9.2, 22, 1.6), (0, -9.2, 22, 1.6), (11.2, 0, 1.6, 20)):
        ob.caja((dx + u, dy + v, -26), (w, h, 32), 0, PIEDRA, 0.95, 0.7)
    # Paso del muelle a la dársena: losas en voladizo.
    ob.caja((410, 200, 3.4), (14, 7, 0.6), 0, LOSA, 1.0, 0.9)
    ob.caja((418, 200, 2.2), (2.4, 6, 0.5), 0, LOSA, 1.0, 0.9)
    # Peldaños para subir desde la barca sin saltar.
    for k, tope in enumerate((3.68, 3.36, 3.03)):
        ob.caja((417.17 + k * 0.33, 200, tope - 0.6), (0.34, 6, 0.6), 0, LOSA, 0.96, 0.9)
    for u in (-6, 2, 8):
        ob.revolucion((dx + u, dy + 7.6, 6), [(0.3, 0), (0.24, 0.8), (0.34, 0.95), (0.05, 1.1)], 6, OSCURA, luz=0.85)
    # Argolla en el muro del fondo.
    ax, ay, az = SITIO["Argolla"]
    ob.tubo([Vector((ax - 0.6, ay + math.cos(k / 16 * math.tau) * 0.5, az + math.sin(k / 16 * math.tau) * 0.5)) for k in range(17)], 0.09, ORO, 5, luz=1.0)
    # Capilla ahogada: solo se alcanza su tejado con la marea alta.
    cx, cy, cz = SITIO["Capilla"]
    ob.caja((cx, cy, -30), (12, 9, 30), 0.5, PIEDRA, 0.9, 0.6)
    ob.caja((cx, cy, 0), (12.6, 9.6, 2.4), 0.5, CLARA, 1.0, 0.8)
    ob.revolucion((cx + 3, cy - 2, 2.4), [(1.0, 0), (0.1, 6)], 6, PIZARRA)
    ob.caja((cx - 2, cy + 1, 2.4), (1.2, 0.9, 0.9), 0.5, MARFIL, 0.95)
    # Escollera entre la dársena y la capilla: se ve siempre, pero solo la barca alta deja saltar.
    ob.caja((434.5, 188, 0), (5, 4, 0.9), 0.3, PIEDRA, 0.9, 0.7)
    for x, y, g in ((360, 200, 0.2), (378, 190, -0.3), (392, 212, 1.0), (412, 196, 0.1)):
        ob.caja((x, y, 4.0), (1.3, 1.0, 0.9), g, MADERA, 0.8, 0.9)
    pretil(ob, ((366, 188, 4), (420, 188, 4)), -1, desfase=0.2, roto=0.3, seed=17)
    banco(ob, 386, 200, 4, 1.797)
    losas(ob, CAMINO["Bajamar"], 2.6, seed=19, paso=3.0)
    ob.objeto("Zona_Puerto")
    L.exportar("Zona_Puerto")


# Cuencos con agua: (centro x, y, suelo, radio interior, agua baja, agua llena, alto del borde).
ESTANQUE = (644.0, 352.0, 118.0, 11.0, 118.25, 118.85, 1.05)
# La poza está a ras de suelo: se llena desde el centro hacia el borde.
POZA = (505.0, 352.0, 105.95, 3.0, 106.2, 106.2, 0.5)
# Cubierta del acueducto entre el caño y el tramo caído, sobre la línea de sus pilares.
ACUEDUCTO = ((521.0, 292.04, 104.22), (528.3, 290.0, 104.22), (553.6, 281.2, 104.22))
INFORME_CANALES = []


def traza_canal(puntos, paso=1.0):
    """Fondo del canal fila a fila: sigue el suelo y nunca sube. Donde el suelo se hunde de golpe
    (el borde de un acantilado) el canal sigue la cota dibujada y pasa a ir elevado."""
    filas = por_tramos(puntos, paso)
    res, previo, enterrado = [], None, 0.0
    for p, d in filas:
        suelo = terreno(p.x, p.y)
        elevado = suelo < p.z - 2.5
        cruce = not elevado and cerca_de_camino(p.x, p.y)
        # Sobre el suelo; al cruzar un camino, casi a ras para que se pase por encima.
        z = p.z - 0.32 if elevado else suelo + (0.01 if cruce else 0.06)
        if previo is not None:
            z = min(z, previo)
        enterrado = max(enterrado, suelo + 0.06 - z) if not elevado else enterrado
        res.append((Vector((p.x, p.y, z)), d, suelo, elevado))
        previo = z
    return res, enterrado


def agua_en(p, suelo, elevado):
    """Altura del agua sobre el fondo: por debajo de la coronación también donde el canal cruza un camino."""
    arriba = suelo + 0.12 if not elevado and cerca_de_camino(p.x, p.y) else max(p.z + 0.45, suelo + 0.2)
    return min(p.z + 0.22, arriba - 0.04)


def cerca_de_camino(x, y):
    for nombre in ("Paseo_Jardines", "Subida_Jardines"):
        dist, _ = K.T.distancia_camino(np.array([x]), np.array([y]), CAMINO[nombre])
        if dist[0] < 2.3:
            return True
    return False


def canal_piedra(ob, filas, w=0.55, t=0.32):
    """Canal tallado continuo: fondo, dos paredes y una falda que entra en el suelo. Bajo los caminos va cubierto por una losa."""
    perfiles = []
    for p, d, suelo, elevado in filas:
        l = Vector((-d.y, d.x, 0))
        cruce = not elevado and cerca_de_camino(p.x, p.y)
        arriba = suelo + 0.12 if cruce else max(p.z + 0.45, suelo + 0.2)
        abajo = p.z - 0.9 if elevado else min(p.z, suelo) - 0.55
        perfiles.append(dict(
            ei=p - l * (w + t), ib=p - l * w, ibd=p + l * w, ed=p + l * (w + t),
            arriba=arriba, abajo=abajo, fondo=p.z, cubierto=False, elevado=elevado))

    def at(v, z):
        return Vector((v.x, v.y, z))

    for a, b in zip(perfiles[:-1], perfiles[1:]):
        # Fondo.
        ob.cara((at(a["ib"], a["fondo"]), at(a["ibd"], a["fondo"]), at(b["ibd"], b["fondo"]), at(b["ib"], b["fondo"])), OSCURA, 0.42)
        for lado, (e, i) in (("izq", ("ei", "ib")), ("der", ("ed", "ibd"))):
            # Cara interior, coronación y cara exterior.
            ob.cara((at(a[i], a["fondo"]), at(b[i], b["fondo"]), at(b[i], b["arriba"]), at(a[i], a["arriba"])), PIEDRA, [0.45, 0.45, 0.8, 0.8])
            ob.cara((at(a[i], a["arriba"]), at(b[i], b["arriba"]), at(b[e], b["arriba"]), at(a[e], a["arriba"])), LOSA_CLARA, 1.0)
            ob.cara((at(a[e], a["arriba"]), at(b[e], b["arriba"]), at(b[e], b["abajo"]), at(a[e], a["abajo"])), PIEDRA, [0.85, 0.85, 0.5, 0.5])
        if a["elevado"] or b["elevado"]:
            ob.cara((at(a["ei"], a["abajo"]), at(a["ed"], a["abajo"]), at(b["ed"], b["abajo"]), at(b["ei"], b["abajo"])), OSCURA, 0.35)
        if a["cubierto"] and b["cubierto"]:
            ob.cara((at(a["ei"], a["arriba"]), at(b["ei"], b["arriba"]), at(b["ed"], b["arriba"]), at(a["ed"], a["arriba"])), LOSA_CLARA, 0.95)
    # Pilares bajo los tramos elevados: bajan hasta la roca.
    for k, f in enumerate(perfiles):
        if f["elevado"] and k % 4 == 2:
            c = (f["ib"] + f["ibd"]) / 2
            suelo = terreno(c.x, c.y)
            alto = f["abajo"] - suelo + 1.0
            ob.caja((c.x, c.y, suelo - 1.0), (1.2, 1.2, alto), math.atan2(f["ibd"].y - f["ib"].y, f["ibd"].x - f["ib"].x), PIEDRA, 0.85, 0.5)


def cuenco(ob, cx, cy, suelo, r, alto, grosor, bocas, n=32, color=PIEDRA):
    """Borde de piedra a trozos alrededor de un fondo oscuro. bocas: ángulos (rad) por donde entra o sale el agua."""
    for k in range(n):
        a0, a1 = k / n * math.tau, (k + 1) / n * math.tau
        medio = (a0 + a1) / 2
        if any(abs(math.atan2(math.sin(medio - b), math.cos(medio - b))) < math.pi / n * 1.2 + 0.55 / r for b in bocas):
            continue
        rm = r + grosor / 2
        largo = 2 * rm * math.sin(math.pi / n) + 0.08
        ob.caja((cx + math.cos(medio) * rm, cy + math.sin(medio) * rm, suelo - 0.4), (grosor, largo, alto + 0.4), medio, color, 0.95, 0.6)
        ob.caja((cx + math.cos(medio) * rm, cy + math.sin(medio) * rm, suelo + alto), (grosor + 0.18, largo + 0.02, 0.12), medio, CLARA, 1.0)
    # Fondo: tapa la hierba y da profundidad al agua.
    anillo = [Vector((cx + math.cos(a) * (r + 0.05), cy + math.sin(a) * (r + 0.05), suelo + 0.03)) for a in np.linspace(0, math.tau, 40, endpoint=False)]
    ob.cara(anillo, (0.08, 0.10, 0.16), 0.4)


def angulo_hacia(c, p):
    return math.atan2(p[1] - c[1], p[0] - c[0])


def cerca_de_canal(x, y, r):
    for _, puntos in M.CANALES:
        if K.T.distancia_camino(np.array([x]), np.array([y]), puntos)[0][0] < r:
            return True
    return False


def tramos_libres(x, y, largo, giro, paso=0.5, hueco=2.2):
    """Trozos de un muro recto que no pisan ningún canal: el agua pasa por un hueco."""
    d = Vector((math.cos(giro), math.sin(giro), 0))
    libres, actual = [], []
    n = int(largo / paso)
    for k in range(n + 1):
        u = -largo / 2 + k * largo / n
        q = Vector((x, y, 0)) + d * u
        if cerca_de_canal(q.x, q.y, hueco):
            if len(actual) > 1:
                libres.append(actual)
            actual = []
        else:
            actual.append(u)
    if len(actual) > 1:
        libres.append(actual)
    res = []
    for tramo in libres:
        a, b = tramo[0], tramo[-1]
        m = Vector((x, y, 0)) + d * ((a + b) / 2)
        res.append((m.x, m.y, b - a))
    return res


def estanque(ob, rng):
    cx, cy, suelo, r, bajo, lleno, alto = ESTANQUE
    salida = M_CANAL["Estanque_P1"][0]
    boca = angulo_hacia((cx, cy), salida)
    cuenco(ob, cx, cy, suelo, r, alto, 0.9, (boca,), n=36)
    # Compuerta abierta: dos postes y un dintel de madera a cada lado de la boca.
    l = Vector((-math.sin(boca), math.cos(boca), 0))
    base = Vector((cx + math.cos(boca) * (r + 0.45), cy + math.sin(boca) * (r + 0.45), suelo))
    for s in (-1, 1):
        q = base + l * s * 0.95
        ob.caja((q.x, q.y, suelo - 0.3), (0.34, 0.34, 2.5), boca, MADERA, 0.9, 0.6)
    ob.caja((base.x, base.y, suelo + 2.2), (0.3, 2.3, 0.28), boca, MADERA, 0.9, 0.7)
    ob.caja((base.x, base.y, suelo + 1.6), (0.12, 1.7, 0.55), boca, MADERA_CLARA, 0.85, 0.8)
    # Manantial: nace en una grieta entre rocas, al nordeste, y cae al estanque.
    mx, my, mz = SITIO["Manantial"]
    roca = [(657.0, 363.5, 3.0, 7.4), (660.0, 360.5, 2.6, 5.6), (655.0, 366.5, 2.4, 4.8), (660.5, 366.0, 3.0, 6.4), (652.6, 363.6, 1.3, 2.6)]
    for x, y, rr, h in roca:
        z = terreno(x, y)
        rad = lambda a, hh, rr=rr: 1 + 0.16 * math.sin(a * 3 + rr) + 0.1 * math.sin(a * 7 + hh * 0.4)
        ob.revolucion((x, y, z - 0.6), [(rr, 0), (rr * 1.02, h * 0.3), (rr * 0.82, h * 0.7), (rr * 0.45, h * 0.95), (rr * 0.08, h)], 12, OSCURA, rad, luz=0.75)
    # Peña por la que corre el agua antes de caer, y su labio asomado al estanque.
    giro = angulo_hacia((cx, cy), (mx, my))
    u = Vector((math.cos(giro), math.sin(giro), 0))
    pie = Vector((mx, my, 0)) + u * 0.9
    ob.caja((pie.x, pie.y, suelo - 0.5), (2.2, 2.4, mz - 0.22 - suelo + 0.5), giro, PIEDRA, 0.85, 0.5)
    ob.caja((mx - u.x * 0.4, my - u.y * 0.4, mz - 0.6), (1.3, 1.3, 0.38), giro, PIEDRA, 0.95, 0.7)
    atras = Vector((mx, my, 0)) + u * 2.4
    ob.caja((atras.x, atras.y, suelo - 0.5), (1.8, 3.0, mz + 1.8 - suelo), giro, OSCURA, 0.7, 0.5)


def zona_canales():
    """Los canales son un dibujo en el suelo: van aparte y sin colisión para no cortar el paso.
    También escribe el recorrido del agua de cada canal para que Unity tienda el agua justo encima del fondo."""
    ob = Obra()
    lineas = []
    for nombre, puntos in M.CANALES:
        filas, enterrado = traza_canal(puntos)
        canal_piedra(ob, filas)
        INFORME_CANALES.append(f"{nombre}: {len(filas)} filas, enterrado máx {enterrado:.2f} m, elevado {sum(1 for f in filas if f[3])}")
        lineas.append("canal " + nombre + " " + " ".join(f"{p.x:.2f} {p.y:.2f} {agua_en(p, s, e):.2f}" for p, _, s, e in filas))
    # Poza al pie del árbol: recibe los dos canales que llegan y deja salir el que sigue.
    cx, cy, suelo, r, bajo, lleno, alto = POZA
    bocas = [angulo_hacia((cx, cy), M_CANAL["P1_Arbol"][-1]), angulo_hacia((cx, cy), M_CANAL["P3_Arbol"][-1]), angulo_hacia((cx, cy), M_CANAL["Arbol_P4"][0])]
    cuenco(ob, cx, cy, suelo, r, alto, 0.55, bocas, n=18, color=LOSA_CLARA)
    for nombre, (cx, cy, suelo, r, bajo, lleno, _) in (("Estanque", ESTANQUE), ("Poza_Arbol", POZA)):
        lineas.append(f"charca {nombre} {cx:.2f} {cy:.2f} {bajo:.2f} {lleno:.2f} {r + 0.1:.2f}")
    # Bordillos sobre el acueducto: el agua corre entre ellos hasta el tramo caído. Se abren donde llega el mirador.
    filas = por_tramos(ACUEDUCTO, 2.0)
    for (p, d), (q, e) in zip(filas[:-1], filas[1:]):
        for s in (-1, 1):
            a, b = p + Vector((-d.y, d.x, 0)) * 1.75 * s, q + Vector((-e.y, e.x, 0)) * 1.75 * s
            m = (a + b) / 2
            if s == 1 and 536 < m.x < 546:
                continue
            ob.caja((m.x, m.y, 104.0), ((b - a).length + 0.05, 0.3, 0.32), math.atan2(b.y - a.y, b.x - a.x), LOSA_CLARA, 1.0, 0.7)
    lineas.append("canal Acueducto " + " ".join(f"{x:.2f} {y:.2f} {z:.2f}" for x, y, z in ACUEDUCTO))
    ob.objeto("Zona_Jardines_Canales")
    L.exportar("Zona_Jardines_Canales")
    with open(os.path.join(L.PROYECTO, "Assets", "03_Materials", "Orilla", "Canales.txt"), "w", encoding="utf-8") as f:
        f.write("\n".join(lineas) + "\n")
    print("ORILLA canales\n" + "\n".join(INFORME_CANALES))
def zona_jardines():
    ob = Obra()
    rng = random.Random(31)
    # Estanque: un cuenco de piedra con su compuerta hacia el primer partidor, y el manantial que lo llena.
    estanque(ob, rng)
    # Muros de terraza y pérgolas.
    for x, y, w, g in ((600, 328, 34, 0.1), (560, 310, 40, 0.0), (530, 356, 30, 0.1), (620, 362, 30, 0.0)):
        for cx, cy, largo in tramos_libres(x, y, w, g):
            ob.caja((cx, cy, 103), (largo, 1.0, 4.6), g, PIEDRA, 0.95, 0.6)
            ob.caja((cx, cy, 107.6), (largo + 0.3, 1.3, 0.2), g, CLARA, 1.0)
    for x, y, g in ((588, 356, 1.3), (548, 345, 1.5), (580, 318, 0.2)):
        for u in (-3, 0, 3):
            px, py = x + math.cos(g) * u, y + math.sin(g) * u
            z = terreno(px, py)
            ojiva(ob, (px, py, z), g + math.pi / 2, 2.8, 4.2, 0.22, 0.26, MADERA_CLARA, 0.9)
    # Bancales vacíos: se llenarán de flores al volver el agua.
    for k in range(16):
        x, y = rng.uniform(530, 620), rng.uniform(316, 356)
        largo, giro = rng.uniform(4, 8), rng.uniform(-0.2, 0.2)
        if K.T.distancia_camino(np.array([x]), np.array([y]), CAMINO["Paseo_Jardines"])[0][0] < 6.5 or cerca_de_canal(x, y, 3.0 + largo / 2) or math.hypot(x - SITIO["Banco_Jardines"][0], y - SITIO["Banco_Jardines"][1]) < 5 + largo / 2:
            continue
        ob.caja((x, y, terreno(x, y) - 0.3), (largo, 1.6, 0.6), giro, MADERA, 0.7, 0.9)
    # Estatuas sin rostro de quienes subieron: una por árbol.
    for x, y in ((540, 356), (560, 356), (580, 358)):
        z = terreno(x, y)
        ob.caja((x, y, z - 0.2), (1.2, 1.2, 1.1), 0.1, PIEDRA)
        ob.revolucion((x, y, z + 0.9), [(0.5, 0), (0.42, 1.0), (0.26, 1.6), (0.22, 1.9), (0.18, 2.1), (0.02, 2.3)], 8, CLARA)
    bx, by, bz = SITIO["Banco_Jardines"]
    # Al borde sur de los Jardines, de frente al faro al otro lado de la bahía.
    banco(ob, bx, by, bz, 0.347)
    losas(ob, CAMINO["Paseo_Jardines"], 1.6, seed=33)
    # Borde del acantilado sur: se deja abierto el paso al mirador de la página.
    # Huecos por donde el agua sale al vacío: los dos desagües y el caño del acueducto.
    pretil(ob, ((482, 334, 106), (482, 322, 106), (490, 314, 106), (508, 311, 106), (520, 309, 106), (532, 304, 106)), 1, desfase=0.0, roto=0.08, seed=34,
           huecos=((485.5, 319.5, 2.6), (521, 308.5, 2.4)))
    pretil(ob, ((552, 303, 106), (590, 303, 106), (610, 306, 106), (628, 311, 106)), 1, desfase=0.0, roto=0.08, seed=35, huecos=((576, 302.5, 2.4),))
    # Paso al acueducto: el mirador de la página.
    ob.caja((541, 300, 103.6), (5, 16, 0.8), 1.3, LOSA, 1.0, 0.9)
    ob.objeto("Zona_Jardines")
    L.exportar("Zona_Jardines")


def islote(ob, cx, cy, z, r, hondo, rng, piso=LOSA, roto=True, borde=(0.82, 1.12)):
    """Peñasco que se soltó de la roca: arriba suelo de calle, abajo raíz de piedra rota."""
    n = 11
    anillo = []
    for k in range(n):
        a = k / n * math.tau
        q = r * rng.uniform(*borde)
        anillo.append((math.cos(a) * q, math.sin(a) * q))
    arriba = [Vector((cx + u, cy + v, z)) for u, v in anillo]
    ob.cara(arriba, piso, 0.98)
    capas = ((0.95, -0.6, PIEDRA), (0.72, -hondo * 0.4, OSCURA), (0.36, -hondo * 0.8, OSCURA), (0.06, -hondo, OSCURA))
    prev = arriba
    for f, dz, c in capas:
        nxt = [Vector((cx + u * f + rng.uniform(-0.3, 0.3), cy + v * f + rng.uniform(-0.3, 0.3), z + dz + rng.uniform(-0.4, 0.4))) for u, v in anillo]
        for k in range(n):
            j = (k + 1) % n
            ob.cara((prev[k], nxt[k], nxt[j], prev[j]), c, 0.75)
        prev = nxt


def cadena_islotes(ob, puntos, rng, r=1.5):
    for x, y, z in puntos:
        islote(ob, x, y, z, r, rng.uniform(3, 7), rng, borde=(0.98, 1.06))


def zona_campanario():
    ob = Obra()
    rng = random.Random(41)
    # Escalera rota desde la Villa hasta el primer peñasco.
    inicio = (428, 252, 88.2)
    ix, iy, iz = SITIO["Isla_Noa"]
    islote(ob, ix, iy, iz, 13, 22, rng, borde=(1.0, 1.1))
    cadenas = dict(M.CADENAS)
    # Escala de Noa: peldaños sueltos sobre el vacío. Se sube andando; los saltos quedan para las campanas.
    a, b = vec(SITIO["Escala_Pie"]), vec(SITIO["Escala_Cima"])
    giro = math.atan2(b.y - a.y, b.x - a.x)
    pasos = 32
    for i in range(1, pasos):
        p = a.lerp(b, i / pasos)
        hondo = 1.0 + rng.uniform(0, 1.6)
        ob.caja((p.x, p.y, p.z - hondo), ((b - a).length / pasos + 0.12, 3.4 + rng.uniform(-0.15, 0.15), hondo), giro, LOSA, 0.95, 0.5)
    # Peñasco del campanario: arranque de la torre, con las cuatro cuerdas.
    for k in range(4):
        a = k / 4 * math.tau + 0.4
        px, py = ix + 6 + math.cos(a) * 3.2, iy + 5 + math.sin(a) * 3.2
        ob.caja((px, py, iz - 0.2), (1.2, 1.2, 9 - k * 1.2), a, PIEDRA, 1.0, 0.7)
    ob.caja((ix + 6, iy + 5, iz + 7.2), (8, 8, 0.6), 0.3, CLARA)
    # Calle rota: casas partidas en los peñascos grandes.
    for nombre, r in (("Campana_1", 6), ("Campana_2", 6), ("Campana_3", 6), ("Campana_4", 7)):
        x, y, z = SITIO[nombre]
        islote(ob, x, y, z, r, 12, rng, borde=(1.0, 1.1))
        ob.caja((x - 3.4, y + 3.0, z - 0.2), (2.4, 2.4, 2.8), rng.uniform(0, 3), PIEDRA, 0.9, 0.7)
        ojiva(ob, (x + 2.8, y + 3.0, z - 0.2), rng.uniform(0, 3), 2.6, 5.5, 0.34, 0.5, PIEDRA)
    for nombre in ("Uno", "Dos", "Tres", "Cuatro"):
        cadena_islotes(ob, cadenas[nombre], rng)
    # Telas colgando: quietas hasta que vuelve el viento (en Unity se animan).
    ob.objeto("Zona_Campanario")
    L.exportar("Zona_Campanario")


def tubo_cueva(ob, puntos, ancho, alto, rng, color=(0.11, 0.12, 0.2), huecos=()):
    """Galería vista desde dentro: suelo llano y bóveda irregular. Las caras miran al interior."""
    n = 12
    filas = []
    for i, (p, w, h) in enumerate(puntos):
        a = puntos[min(i + 1, len(puntos) - 1)][0] - puntos[max(i - 1, 0)][0]
        d = Vector((a.x, a.y, 0)).normalized()
        lado = Vector((-d.y, d.x, 0))
        fila = []
        for k in range(n + 1):
            t = k / n * math.pi
            u = math.cos(t) * w * rng.uniform(0.9, 1.1)
            v = math.sin(t) ** 0.8 * h * rng.uniform(0.9, 1.08)
            fila.append(p + lado * u + Vector((0, 0, v)))
        filas.append(fila)
    for f0, f1 in zip(filas[:-1], filas[1:]):
        for k in range(n):
            z = (f0[k].z + f0[k + 1].z) / 2
            luz = 0.55 + 0.4 * rng.random()
            tono = tuple(c * rng.uniform(0.8, 1.2) for c in color)
            medio = (f0[k] + f1[k] + f1[k + 1] + f0[k + 1]) / 4
            # Boca de un ramal: esa parte de la pared no existe.
            if any((medio - Vector(c)).length < r for c, r in huecos):
                continue
            ob.cara((f0[k], f1[k], f1[k + 1], f0[k + 1]), tono, luz)
        ob.cara((f0[n], f1[n], f1[0], f0[0]), (0.14, 0.15, 0.24), 0.8)


def cueva_tramo(a, b, paso, ancho, alto):
    a, b = Vector(a), Vector(b)
    n = max(2, int((b - a).length / paso))
    return [(a.lerp(b, i / n), ancho, alto) for i in range(n + 1)]


# Eje de las Galerías: (x, y, z, semiancho, alto). Los ensanchamientos son las salas.
GALERIA = (
    (630, 256, -15, 3.2, 4.2), (632, 268, -18, 3.2, 4.2), (644, 280, -24, 3.0, 4), (660, 282, -32, 3.0, 4), (674, 276, -40, 3.2, 4.2),
    (684, 268, -41, 8.0, 7.0), (696, 256, -41, 9.0, 8.0), (702, 240, -46, 3.2, 4), (702, 226, -54, 3.0, 4), (702, 205, -56, 3.0, 3.8),
    (703, 190, -56, 6.0, 5.5), (703, 176, -56, 6.0, 5.5), (704, 158, -56, 3.0, 3.8), (704, 140, -56, 3.0, 3.8), (705, 126, -56, 6.5, 6.0),
    (706, 110, -56, 6.5, 6.0), (707, 94, -56, 3.0, 3.8), (709, 78, -54, 3.0, 4), (712, 66, -52, 8.0, 9), (712, 54, -52, 8.0, 9),
)


def zona_galerias():
    ob = Obra()
    rng = random.Random(51)
    pts = []
    for (x0, y0, z0, w0, h0), (x1, y1, z1, w1, h1) in zip(GALERIA[:-1], GALERIA[1:]):
        n = max(2, int(math.dist((x0, y0, z0), (x1, y1, z1)) / 3.0))
        for i in range(n):
            t = i / n
            pts.append((Vector((x0, y0, z0)).lerp(Vector((x1, y1, z1)), t), w0 + (w1 - w0) * t, h0 + (h1 - h0) * t))
    pts.append((Vector(GALERIA[-1][:3]), GALERIA[-1][3], GALERIA[-1][4]))
    tubo_cueva(ob, pts, 3, 4, rng, huecos=(((697.5, 185, -54.2), 3.6),))
    # Ramal de Bruma: sale de la sala bajo la bahía hacia el oeste.
    tubo_cueva(ob, [(Vector((703, 183, -56)).lerp(Vector((664, 196, -56)), i / 12), 2.6 + (i > 10) * 3, 3.6 + (i > 10) * 2) for i in range(2, 13)], 3, 4, rng)
    # Refugios en la pared: donde el ascua no sufre el aire.
    for x, y, z in ((701, 214, -55.8), (705, 150, -55.8), (706, 100, -55.8)):
        ob.caja((x + 3.6, y, z - 0.4), (3.0, 3.0, 0.4), 0, (0.12, 0.13, 0.2), 0.7, 1.0)
    # Pozo de la grieta: sube hasta el cabo.
    gx, gy = 712, 60
    tubo = [(Vector((gx, gy, z)), 6.5, 2) for z in range(-44, 116, 4)]
    n = 14
    for (p0, _, _), (p1, _, _) in zip(tubo[:-1], tubo[1:]):
        for k in range(n):
            a0, a1 = k / n * math.tau, (k + 1) / n * math.tau
            r0, r1 = 6.5 + rng.uniform(-0.5, 0.5), 6.5 + rng.uniform(-0.5, 0.5)
            ob.cara((p0 + Vector((math.cos(a0) * r0, math.sin(a0) * r0, 0)), p1 + Vector((math.cos(a0) * r1, math.sin(a0) * r1, 0)),
                     p1 + Vector((math.cos(a1) * r1, math.sin(a1) * r1, 0)), p0 + Vector((math.cos(a1) * r0, math.sin(a1) * r0, 0))), (0.13, 0.13, 0.2), 0.7)
    ob.objeto("Zona_Galerias")
    L.exportar("Zona_Galerias")


def zona_boca():
    """Portal exterior de las Galerías: lo que se ve desde la Bajamar. Usa el material del exterior."""
    ob = Obra()
    rx, ry, rz = SITIO["Reja"]
    ojiva(ob, (rx, ry, rz - 0.2), 0.0, 7.0, 8.5, 1.0, 1.8, PIEDRA)
    for s in (-1, 1):
        ob.caja((rx + s * 7, ry + 1.5, rz - 2), (6, 4, 16), 0, OSCURA, 0.9, 0.6)
    ob.caja((rx, ry + 1.8, rz + 8), (9, 4, 8), 0, OSCURA, 0.9, 0.6)
    # Rampa que baja a la oscuridad: se apoya en la sala de entrada.
    ob.cara((Vector((rx - 3.2, ry - 2, rz + 0.1)), Vector((rx + 3.2, ry - 2, rz + 0.1)), Vector((rx + 3.2, ry + 11, rz - 3.9)), Vector((rx - 3.2, ry + 11, rz - 3.9))), LOSA, 0.8)
    ob.objeto("Zona_Boca")
    L.exportar("Zona_Boca")


def zona_cabo():
    ob = Obra()
    rng = random.Random(61)
    losas(ob, CAMINO["Cabo"], 2.4, seed=62)
    # Jardín de las lámparas: una por cada persona que Ilen vio pasar.
    for k in range(70):
        a = rng.uniform(0, math.tau)
        r = rng.uniform(84, 118)
        x, y = 722 + math.cos(a) * r, -40 + math.sin(a) * r * 0.86
        z = terreno(x, y)
        if z < 106:
            continue
        ob.revolucion((x, y, z - 0.2), [(0.26, 0), (0.17, 0.2), (0.14, 1.0), (0.3, 1.06), (0.3, 1.4), (0.04, 1.7)], 6, MARFIL)
    # Escalera ceremonial al arranque de la rampa, entre dos arbotantes.
    a, b = vec(SITIO["Rampa_Pie"]), vec(SITIO["Rampa_Inicio"])
    n = 92
    d = Vector((b.x - a.x, b.y - a.y, 0)).normalized()
    lado = Vector((-d.y, d.x, 0))
    giro = math.atan2(d.y, d.x)
    for i in range(n):
        p = a.lerp(b, i / n)
        q = a.lerp(b, (i + 1) / n)
        m = (p + q) / 2
        ob.caja((m.x, m.y, p.z - 2.6), ((q - p).length * 0.95 + 0.25, 7.2, 2.6 + (q.z - p.z) * 0.5), giro, MARFIL_CLARO, 1.0, 0.75)
        if i % 13 == 0:
            for s in (-1, 1):
                f = m + lado * s * 3.9
                ob.revolucion((f.x, f.y, m.z), [(0.34, 0), (0.28, 1.7), (0.42, 1.8), (0.1, 2.3)], 6, MARFIL)
    # Terraza del rito: anillo llano alrededor del faro, con su pretil.
    tx, ty, tz = SITIO["Terraza"]
    n = 40
    # La rampa rodea el balcón por fuera y entra a la terraza por esta abertura del pretil.
    entrada = 5.6
    for k in range(n):
        a0, a1 = k / n * math.tau, (k + 1) / n * math.tau
        p = [Vector((tx + math.cos(a) * r, ty + math.sin(a) * r, tz)) for a, r in ((a0, 27), (a1, 27), (a1, 13.6), (a0, 13.6))]
        ob.cara(p, tuple(c * (0.92 + 0.12 * (k % 2)) for c in MARFIL_CLARO), 1.0)
        b0 = [Vector((tx + math.cos(a) * 27, ty + math.sin(a) * 27, tz + h)) for a, h in ((a0, -1.4), (a1, -1.4), (a1, 1.15), (a0, 1.15))]
        if abs((a0 + a1) / 2 - entrada) > 0.17:
            ob.cara(b0, MARFIL, 0.95)
        ob.cara([Vector((tx + math.cos(a) * r, ty + math.sin(a) * r, tz - 1.4)) for a, r in ((a0, 19), (a1, 19), (a1, 27), (a0, 27))], OSCURA, 0.55)
    # Tramo final de la rampa: atraviesa el balcón hasta la terraza.
    x, y = L.FARO
    z0 = L.Z_CABO - 3
    filas = []
    pasos = 18
    for i in range(pasos + 1):
        a = math.tau * 2.6 + 0.6 + i * (entrada + math.tau * 2 - (math.tau * 2.6 + 0.6)) / pasos
        z = 30 + 106 + (tz - z0 - 136) * i / pasos
        r = min(18 + 1.3 * i, 31)
        d = Vector((math.cos(a), math.sin(a), 0))
        filas.append((Vector((x, y, z0 + z)) + d * (r - 3.4), Vector((x, y, z0 + z)) + d * (r + 3.4)))
    for a, b in zip(filas[:-1], filas[1:]):
        ob.cara((a[0], a[1], b[1], b[0]), MARFIL_CLARO, 1.0)
        ob.cara((a[0] - Vector((0, 0, 1.2)), a[1] - Vector((0, 0, 1.2)), b[1] - Vector((0, 0, 1.2)), b[0] - Vector((0, 0, 1.2))), OSCURA, 0.5)
        ob.cara((a[1] - Vector((0, 0, 1.2)), a[1] + Vector((0, 0, 1.1)), b[1] + Vector((0, 0, 1.1)), b[1] - Vector((0, 0, 1.2))), MARFIL, 0.95)
    # Puente de la rampa a la terraza.
    ob.caja((x + math.cos(entrada) * 29, y + math.sin(entrada) * 29, tz - 0.5), (9.5, 7.0, 0.5), entrada, MARFIL_CLARO, 1.0, 0.7)
    banco(ob, *SITIO["Banco_Cabo"], 1.019)
    ob.objeto("Zona_Cabo")
    L.exportar("Zona_Cabo")


def zona_umbral():
    """La promesa: un arco de marfil flotando sobre el faro, con un plano más luminoso entrevisto detrás."""
    ob = Obra()
    rng = random.Random(71)
    ux, uy, uz = SITIO["Umbral"]
    islote(ob, ux, uy, uz, 18, 26, rng, piso=MARFIL_CLARO)
    ojiva(ob, (ux, uy + 6, uz - 0.2), 0.3, 13, 24, 1.4, 2.4, MARFIL_CLARO)
    ob.objeto("Zona_Umbral")
    L.exportar("Zona_Umbral")


# ---------------------------------------------------------------- Piezas sueltas (centradas en el origen)


def pieza(nombre, f):
    L.limpiar()
    ob = Obra()
    f(ob)
    ob.objeto(nombre)
    L.exportar(nombre)


def p_piedra_luz(ob):
    ob.revolucion((0, 0, -0.3), [(0.9, 0), (0.62, 0.35), (0.42, 1.3), (0.5, 1.9), (0.1, 2.5)], 6, PIEDRA)
    K.estrella(ob, Vector((0, -0.47, 1.45)), Vector((1, 0, 0)), Vector((0, 0, 1)), 0.34, ORO, 1.0)
    K.estrella(ob, Vector((0, 0.47, 1.45)), Vector((1, 0, 0)), Vector((0, 0, 1)), 0.34, ORO, 1.0)


def p_banco(ob):
    banco(ob, 0, 0, 0, 0)


def piedra_marisma(ob, musgo):
    rng = random.Random(81 if musgo else 82)
    n = 8
    anillo = [(math.cos(k / n * math.tau) * rng.uniform(1.0, 1.25), math.sin(k / n * math.tau) * rng.uniform(1.0, 1.25)) for k in range(n)]
    top = [Vector((u, v, 0)) for u, v in anillo]
    ob.cara(top, MUSGO if musgo else (0.24, 0.26, 0.36), 0.95)
    if musgo:
        ob.cara([Vector((u * 0.72, v * 0.72, 0.03)) for u, v in anillo], (0.22, 0.34, 0.27), 1.0)
    bot = [Vector((u * 0.8, v * 0.8, -7)) for u, v in anillo]
    for k in range(n):
        j = (k + 1) % n
        ob.cara((top[k], bot[k], bot[j], top[j]), OSCURA, 0.7)


def p_partidor(ob):
    """Rueda de piedra con una ranura: su boca indica hacia dónde sale el agua."""
    ob.revolucion((0, 0, -0.2), [(1.25, 0), (1.25, 0.5), (1.05, 0.56), (0.2, 0.56)], 14, LOSA_CLARA)
    ob.caja((0.55, 0, 0.5), (1.3, 0.34, 0.14), 0, OSCURA, 0.4, 1.0)
    ob.revolucion((0, 0, 0.5), [(0.2, 0), (0.15, 1.0), (0.3, 1.05), (0.26, 1.2)], 8, OSCURA)


def p_reja(ob):
    for k in range(9):
        u = -3 + k * 0.75
        ob.tubo([Vector((u, 0, 0)), Vector((u, 0, 8.0 - abs(u) * 0.7))], 0.09, OSCURA, 5, luz=0.9)
    for z in (1.6, 3.6, 5.6):
        ob.tubo([Vector((-3.2, 0, z)), Vector((3.2, 0, z))], 0.07, OSCURA, 4)


def p_barca(ob):
    K.barca(ob, 0, 0, 0, 0, 9.5, 0.0, 0.0)
    ob.caja((0, 0, 0.82), (9.0, 2.5, 0.12), 0, MADERA_CLARA, 0.9, 1.0)


def p_campana(ob):
    ob.revolucion((0, 0, -1.3), [(0.92, 0), (0.8, 0.1), (0.5, 0.7), (0.42, 1.15), (0.2, 1.32), (0.03, 1.36)], 12, BRONCE_OSC)
    ob.tubo([Vector((0, 0, 0)), Vector((0, 0, 0.4))], 0.05, OSCURA, 4)


BRONCE_OSC = (0.32, 0.27, 0.22)


def p_arbol(ob, vivo, puntas=None):
    """Árbol de Rocío. Las ramas son las mismas seco y vivo; las hojas van con su propio azar."""
    rng = random.Random(91)
    rh = random.Random(92)
    color = (0.16, 0.14, 0.17)

    def rama(base, d, largo, grueso, nivel):
        fin = base + d * largo
        ob.tubo([base, base.lerp(fin, 0.5) + Vector((rng.uniform(-0.3, 0.3), rng.uniform(-0.3, 0.3), 0)), fin], lambda t: grueso * (1 - 0.5 * t), color, 6, luz=0.75)
        if nivel == 0:
            if puntas is not None:
                puntas.append(fin)
            if vivo:
                hojas_en(ob, fin, rh)
            return
        for _ in range(3 if nivel > 1 else 2):
            nd = (d + Vector((rng.uniform(-0.8, 0.8), rng.uniform(-0.8, 0.8), rng.uniform(-0.15, 0.5)))).normalized()
            rama(fin, nd, largo * 0.68, grueso * 0.58, nivel - 1)

    rama(Vector((0, 0, -0.4)), Vector((0.05, 0.03, 1)).normalized(), 3.8, 0.5, 4)


def hojas_en(ob, fin, rh):
    for _ in range(9):
        c = fin + Vector((rh.uniform(-1.2, 1.2), rh.uniform(-1.2, 1.2), rh.uniform(-0.6, 0.9)))
        tam = rh.uniform(0.5, 0.95)
        tono = (0.82, 0.88, 1.0) if rh.random() < 0.6 else (0.45, 0.60, 0.92)
        for g in (0.0, 1.05, 2.1):
            K.estrella(ob, c, Vector((math.cos(g), math.sin(g), 0)), Vector((0, 0, 1)), tam, tono, 1.0)


def arbol_hojas():
    """Las hojas del árbol, un ramillete por punta de rama, en el orden en que crecen las ramas.
    En Unity brotan una tras otra cuando la poza desborda."""
    L.limpiar()
    puntas = []
    p_arbol(Obra(), False, puntas)
    rh = random.Random(92)
    for i, fin in enumerate(puntas):
        ob = Obra()
        hojas_en(ob, fin, rh)
        ob.objeto(f"Hojas_{i:02d}")
    L.exportar("Prop_Arbol_Hojas")


def p_flores(ob):
    rng = random.Random(95)
    for _ in range(620):
        x, y = rng.uniform(516, 622), rng.uniform(312, 362)
        z = terreno(x, y) + 0.02
        if z < 104:
            continue
        for _ in range(3):
            u, v = x + rng.uniform(-0.8, 0.8), y + rng.uniform(-0.8, 0.8)
            h = rng.uniform(0.3, 0.62)
            ob.tubo([Vector((u, v, z)), Vector((u, v, z + h))], 0.012, (0.16, 0.28, 0.24), 3, luz=0.8)
            tono = (0.90, 0.92, 1.0) if rng.random() < 0.62 else (0.42, 0.56, 0.95)
            K.estrella(ob, Vector((u, v, z + h)), Vector((1, 0.3, 0)).normalized(), Vector((0, 0.2, 1)).normalized(), rng.uniform(0.09, 0.16), tono, 1.0)


def p_roca_errante(ob):
    rng = random.Random(97)
    islote(ob, 0, 0, 0, 8, 12, rng, piso=MUSGO)
    for x, y, c in ((2, 2, MADERA_CLARA), (-3, 1, OSCURA), (3, -3, LOSA_CLARA), (-1, -4, MADERA)):
        ob.caja((x, y, -0.1), (rng.uniform(0.6, 1.3), rng.uniform(0.6, 1.2), rng.uniform(0.4, 1.0)), rng.uniform(0, 3), c, 0.9)


def p_nicho(ob):
    ob.revolucion((0, 0, -0.1), [(0.8, 0), (0.6, 0.2), (0.34, 0.9), (0.55, 1.05), (0.5, 1.2), (0.2, 1.12)], 9, (0.2, 0.2, 0.28))


def p_espejo(ob):
    ob.revolucion((0, 0, -0.1), [(0.8, 0), (0.5, 0.25), (0.22, 0.4), (0.2, 1.2)], 10, MARFIL)


def p_espejo_luna(ob):
    n = 24
    ob.cara([Vector((math.cos(k / n * math.tau) * 0.95, 0, 1.6 + math.sin(k / n * math.tau) * 1.25)) for k in range(n)], (0.72, 0.80, 0.96), 1.0)
    pts = [Vector((math.cos(k / n * math.tau) * 1.05, -0.04, 1.6 + math.sin(k / n * math.tau) * 1.35)) for k in range(n + 1)]
    ob.tubo(pts, 0.08, ORO, 5, luz=1.0)


def p_brasero(ob):
    ob.revolucion((0, 0, -0.1), [(0.6, 0), (0.28, 0.25), (0.16, 0.8), (0.62, 1.1), (0.72, 1.24), (0.5, 1.2), (0.1, 1.05)], 10, BRONCE_OSC)


# ---------------------------------------------------------------- Almas


def alma(ob, alto, ancho, tela, accesorio=None, encorvado=0.0, sentado=False):
    """Mismo lenguaje que la protagonista: rostro oscuro y sencillo, ojos de luz, telas suaves."""
    h = alto
    pecho = Vector((0, encorvado * 0.5, h * 0.72))
    cabeza = Vector((0, encorvado, h * 0.88))
    if sentado:
        ob.revolucion((0, 0, 0), [(ancho * 1.1, 0), (ancho * 1.0, h * 0.2), (ancho * 0.7, h * 0.38), (ancho * 0.42, h * 0.5)], 12, tela)
        pecho = Vector((0, 0, h * 0.5))
        cabeza = Vector((0, 0, h * 0.66))
    else:
        perfil = [(ancho * 1.05, 0), (ancho * 0.92, h * 0.2), (ancho * 0.72, h * 0.45), (ancho * 0.6, h * 0.62), (ancho * 0.72, h * 0.72), (ancho * 0.4, h * 0.8)]
        anillos = []
        ob.revolucion((0, encorvado * 0.3, 0), perfil, 12, tela, modulo=lambda a, z: 1.0 + 0.05 * math.sin(a * 5 + z * 3))
    # Hombros y manto.
    ob.revolucion(tuple(pecho - Vector((0, 0, h * 0.04))), [(ancho * 0.1, h * 0.14), (ancho * 0.8, h * 0.06), (ancho * 0.92, -h * 0.05), (ancho * 0.7, -h * 0.28)], 10, tuple(c * 0.82 for c in tela))
    # Cabeza oscura y capucha.
    r = h * 0.09
    ob.revolucion(tuple(cabeza - Vector((0, 0, r))), [(0.01, 0), (r * 0.8, r * 0.3), (r, r), (r * 0.85, r * 1.6), (0.01, r * 2)], 10, (0.05, 0.055, 0.09))
    ob.revolucion(tuple(cabeza - Vector((0, -r * 0.3, r * 1.1))), [(r * 1.4, 0), (r * 1.3, r * 1.2), (r * 1.05, r * 2.0), (r * 0.4, r * 2.6), (0.01, r * 2.8)], 10, tuple(c * 0.9 for c in tela),
                  modulo=lambda a, z: 1.0 if math.sin(a) > -0.2 else 0.72)
    # Ojos de luz: mismos que la protagonista, en color frío.
    for s in (-1, 1):
        K.estrella(ob, cabeza + Vector((s * r * 0.42, -r * 0.92, r * 0.1)), Vector((1, 0, 0)), Vector((0, 0, 1)), r * 0.2, (0.9, 0.92, 1.0), 1.0)
    if accesorio:
        accesorio(ob, h, ancho)


def bordon(ob, h, w):
    ob.tubo([Vector((w * 1.2, -0.1, 0)), Vector((w * 1.25, -0.1, h * 1.02))], 0.028, MADERA_CLARA, 5)
    ob.revolucion((-w * 0.2, w * 0.9, h * 0.55), [(0.04, 0), (0.22, 0.1), (0.25, 0.28), (0.1, 0.44)], 7, (0.24, 0.2, 0.22))


def llave(ob, h, w):
    ob.tubo([Vector((0, w * 1.1, h * 0.28)), Vector((0, w * 1.05, h * 0.92))], 0.05, ORO, 5, luz=0.9)
    pts = [Vector((math.cos(k / 12 * math.tau) * 0.16, w * 1.05, h * 0.98 + math.sin(k / 12 * math.tau) * 0.16)) for k in range(13)]
    ob.tubo(pts, 0.035, ORO, 4, luz=0.9)


def cantaro(ob, h, w):
    ob.revolucion((w * 1.0, -0.02, h * 0.5), [(0.1, 0), (0.22, 0.08), (0.24, 0.26), (0.1, 0.44), (0.08, 0.54), (0.12, 0.58)], 9, (0.34, 0.27, 0.27))


def cuerda(ob, h, w):
    for k in range(4):
        z = h * (0.62 - k * 0.05)
        pts = [Vector((-w * 0.92 + math.cos(a / 8 * math.tau) * 0.13, math.sin(a / 8 * math.tau) * 0.13, z)) for a in range(9)]
        ob.tubo(pts, 0.018, (0.74, 0.72, 0.64), 3)


def farol_mano(ob, h, w):
    ob.tubo([Vector((w * 1.1, -0.15, h * 0.62)), Vector((w * 1.1, -0.15, h * 0.48))], 0.012, OSCURA, 3)
    ob.revolucion((w * 1.1, -0.15, h * 0.34), [(0.02, 0), (0.11, 0.02), (0.1, 0.13), (0.02, 0.18)], 6, (0.15, 0.18, 0.3))


def almas():
    pieza("Alma_Tadeo", lambda ob: alma(ob, 1.72, 0.3, (0.30, 0.33, 0.46), bordon, sentado=True))
    pieza("Alma_Eloy", lambda ob: alma(ob, 1.5, 0.34, (0.25, 0.27, 0.41), llave, encorvado=-0.26))
    pieza("Alma_Alba", lambda ob: alma(ob, 1.68, 0.3, (0.30, 0.42, 0.40), cantaro))
    pieza("Alma_Noa", lambda ob: alma(ob, 1.8, 0.23, (0.42, 0.46, 0.68), cuerda))
    pieza("Alma_Sereno", lambda ob: alma(ob, 1.78, 0.3, (0.20, 0.23, 0.38), farol_mano))
    pieza("Alma_Bruma", lambda ob: alma(ob, 1.05, 0.25, (0.34, 0.34, 0.5), None, sentado=True))
    pieza("Alma_Bruma_Pie", lambda ob: alma(ob, 1.12, 0.21, (0.34, 0.34, 0.5)))
    pieza("Alma_Musgo", lambda ob: alma(ob, 1.5, 0.36, (0.20, 0.30, 0.27), None, sentado=True))
    pieza("Alma_Eco", lambda ob: alma(ob, 1.72, 0.28, (0.8, 0.84, 1.0)))


def main():
    for f in (zona_paso, zona_villa, zona_puerto, zona_jardines, zona_canales, zona_campanario, zona_galerias, zona_boca, zona_cabo, zona_umbral):
        L.limpiar()
        f()
    pieza("Prop_Piedra_Luz", p_piedra_luz)
    pieza("Prop_Banco", p_banco)
    pieza("Prop_Piedra_Firme", lambda ob: piedra_marisma(ob, True))
    pieza("Prop_Piedra_Falsa", lambda ob: piedra_marisma(ob, False))
    pieza("Prop_Partidor", p_partidor)
    pieza("Prop_Reja", p_reja)
    pieza("Prop_Barca", p_barca)
    pieza("Prop_Campana", p_campana)
    pieza("Prop_Arbol_Muerto", lambda ob: p_arbol(ob, False))
    pieza("Prop_Arbol_Vivo", lambda ob: p_arbol(ob, True))
    arbol_hojas()
    pieza("Prop_Flores", p_flores)
    pieza("Prop_Nicho", p_nicho)
    pieza("Prop_Roca_Errante", p_roca_errante)
    pieza("Prop_Espejo_Pie", p_espejo)
    pieza("Prop_Espejo_Luna", p_espejo_luna)
    pieza("Prop_Brasero", p_brasero)
    almas()


if __name__ == "__main__":
    main()
