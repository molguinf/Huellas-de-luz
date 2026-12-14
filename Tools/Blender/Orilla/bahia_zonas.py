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

# Alturas del terreno ya calculadas: el mismo punto se pide muchas veces (losas, pretiles, barandillas) y cada cálculo
# recorre todos los caminos de la bahía. precalcular() las pide de una vez con numpy.
_ALTURAS = {}


def terreno(x, y):
    k = (round(float(x), 3), round(float(y), 3))
    h = _ALTURAS.get(k)
    if h is None:
        h = _ALTURAS[k] = K.terreno(k[0], k[1])
    return h


def precalcular(puntos):
    faltan = sorted({(round(float(x), 3), round(float(y), 3)) for x, y in puntos} - _ALTURAS.keys())
    if not faltan:
        return
    xs = np.array([x for x, _ in faltan])
    ys = np.array([y for _, y in faltan])
    for k, h in zip(faltan, K.T.altura(xs, ys)):
        _ALTURAS[k] = float(h)
SITIO = {n: (x, y, z) for n, x, y, z in M.SITIOS}
CAMINO = {n: p for n, _, _, p in M.CAMINOS}
SEMI = {n: s for n, s, _, _ in M.CAMINOS}
# Tramos de pretil ya colocados (x, y): la barandilla automática no duplica un pretil que ya existe.
PRETILES = []
# Sitios donde un camino desemboca en otra cosa (escaleras, rellanos, arcos): ahí nunca va una barandilla automática.
ENTRADAS = ("Marisma_Entrada", "Marisma_Salida", "Escala_Pie", "Escala_Cima", "Gran_Arco", "Rampa_Pie", "Salida_Grieta", "Piedra_Cabo")


def dist_caminos(x, y, salvo=()):
    """Distancia al borde del camino más cercano (negativa: dentro del camino)."""
    mejor = 1e9
    for nombre, pts in CAMINO.items():
        if nombre in salvo:
            continue
        d, _ = K.T.distancia_camino(np.array([float(x)]), np.array([float(y)]), pts)
        mejor = min(mejor, float(d[0]) - SEMI[nombre])
    return mejor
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
    cache = {}
    vecinos = ((0, 0), (1.1, 0), (-1.1, 0), (0, 1.1), (0, -1.1))

    def suelo(x, y):
        """Lo más alto del terreno alrededor del punto. La malla del terreno es una rejilla de 2 m y entre sus vértices
        no coincide con una losa plana: con la altura del punto solo, el terreno asomaba por encima del camino
        (correcciones 2026-12-14). Mismo resultado para el mismo punto: las filas vecinas siguen encajando."""
        k = (round(x, 3), round(y, 3))
        if k not in cache:
            cache[k] = max(terreno(x + dx, y + dy) for dx, dy in vecinos)
        return cache[k]

    if sobre:
        # Todas las alturas que se van a pedir, de una vez (sin tocar el azar de las losas).
        pedir = []
        n_ = max(2, int(ancho * 2 / 1.7))
        for (p, d), (q, e) in zip(filas[:-1], filas[1:]):
            l0, l1 = Vector((-d.y, d.x, 0)), Vector((-e.y, e.x, 0))
            esquinas = [p - l0 * (ancho + 0.15), p + l0 * (ancho + 0.15), q + l1 * (ancho + 0.15), q - l1 * (ancho + 0.15)]
            for k in range(n_):
                u0, u1 = -ancho + 2 * ancho * k / n_, -ancho + 2 * ancho * (k + 1) / n_ - 0.08
                esquinas += [p + l0 * u0, p + l0 * u1, q + l1 * u1, q + l1 * u0]
            for v in esquinas:
                pedir.append((v.x, v.y))
                pedir += [(round(v.x, 3) + dx, round(v.y, 3) + dy) for dx, dy in vecinos]
        precalcular(pedir)

    for (p, d), (q, e) in zip(filas[:-1], filas[1:]):
        l0, l1 = Vector((-d.y, d.x, 0)), Vector((-e.y, e.x, 0))
        # Lecho de piedra continuo bajo las losas: donde falta una se ve piedra gastada, no un hueco sin terminar.
        def zl(v):
            return suelo(v.x, v.y) + 0.035 if sobre else v.z + 0.025
        lecho = [p - l0 * (ancho + 0.15), p + l0 * (ancho + 0.15), q + l1 * (ancho + 0.15), q - l1 * (ancho + 0.15)]
        arriba = [Vector((v.x, v.y, zl(v))) for v in lecho]
        ob.cara(arriba, tuple(c_ * 0.62 for c_ in LOSA), 0.8)
        if sobre:
            # Faldón a los lados: el camino, ahora algo más alto, no deja ver un hueco bajo su borde.
            for i0, i1 in ((0, 3), (2, 1)):
                a_, b_ = arriba[i0], arriba[i1]
                ob.cara((a_, b_, Vector((b_.x, b_.y, terreno(b_.x, b_.y) - 0.4)), Vector((a_.x, a_.y, terreno(a_.x, a_.y) - 0.4))),
                        tuple(c_ * 0.55 for c_ in LOSA), 0.7)
        n = max(2, int(ancho * 2 / 1.7))
        for k in range(n):
            if rng.random() < 0.12:
                continue
            u0, u1 = -ancho + 2 * ancho * k / n, -ancho + 2 * ancho * (k + 1) / n - 0.08

            def z(v):
                return suelo(v.x, v.y) + 0.06 if sobre else v.z + 0.05

            a, b, c, e2 = p + l0 * u0, p + l0 * u1, q + l1 * u1, q + l1 * u0
            quad = [Vector((v.x, v.y, z(v))) for v in (a, b, c, e2)]
            tono = rng.uniform(0.82, 1.1)
            base = LOSA_CLARA if rng.random() < 0.3 else LOSA
            ob.cara(quad, tuple(c_ * tono for c_ in base), 0.86)


def pretil(ob, puntos, lado, alto=1.05, ancho=0.5, desfase=3.2, roto=0.12, seed=2, huecos=()):
    """Murete del lado del vacío: protege y dibuja el camino desde lejos. huecos: (x, y, r) por donde pasa el agua."""
    rng = random.Random(seed)
    resto = random.Random(seed + 1000)
    filas = por_tramos(puntos, 3.0)
    for (p, d), (q, e) in zip(filas[:-1], filas[1:]):
        roto_aqui = rng.random() < roto
        a = p + Vector((-d.y, d.x, 0)) * lado * desfase
        b = q + Vector((-e.y, e.x, 0)) * lado * desfase
        m = (a + b) / 2
        if any(math.hypot(m.x - hx, m.y - hy) < hr for hx, hy, hr in huecos):
            continue
        # Una pieza de pretil nunca se queda en medio de otro camino (antes quedaban trozos sueltos en el paso).
        if dist_caminos(m.x, m.y) < -0.4:
            continue
        PRETILES.append((m.x, m.y))
        # Correcciones 2026-12-14: la altura se mide desde el camino y no desde el suelo bajo el pretil, que ya cae hacia
        # el vacío. Antes unos tramos quedaban bajísimos y otros altos según la ladera; ahora la baranda va pareja.
        camino_z = max((terreno(p.x, p.y) + terreno(q.x, q.y)) / 2, terreno(a.x, a.y), terreno(b.x, b.y))
        z = min(terreno(a.x, a.y), terreno(b.x, b.y)) - 0.8
        giro = math.atan2(b.y - a.y, b.x - a.x)
        if roto_aqui:
            # Antes el hueco quedaba abierto al vacío y por ahí se caía. Ahora queda el resto del murete, roto y bajo:
            # se sigue leyendo como ruina, pero no se puede salir andando.
            h = camino_z + 0.75 + resto.uniform(0.0, 0.2) - z
            ob.caja((m.x, m.y, z), ((b - a).length + 0.05, ancho, h), giro, PIEDRA, 0.85)
            continue
        h = camino_z + alto - z + rng.uniform(-0.03, 0.03)
        ob.caja((m.x, m.y, z), ((b - a).length + 0.05, ancho, h), giro, PIEDRA, 0.9)
        ob.caja((m.x, m.y, z + h), ((b - a).length + 0.1, ancho + 0.2, 0.16), giro, CLARA, 1.0)


def barandilla_vacio(ob, nombre, seed, caida=1.2, alto=1.05, ancho=0.5):
    """Pretil en los lados del camino que dan a una caída de más de «caida» metros y aún no tienen uno.
    Nunca en un cruce con otro camino ni junto a una entrada (escaleras, rellanos, arcos)."""
    rng = random.Random(seed)
    pts = CAMINO[nombre]
    semi = SEMI[nombre]
    filas = por_tramos(pts, 3.0)
    puestos = 0
    for (p, d), (q, e) in zip(filas[:-1], filas[1:]):
        for lado in (-1, 1):
            la, lb = Vector((-d.y, d.x, 0)) * lado, Vector((-e.y, e.x, 0)) * lado
            a, b = p + la * (semi + 0.45), q + lb * (semi + 0.45)
            m = (a + b) / 2
            fuera = (la + lb).normalized()
            camino_z = (terreno(p.x, p.y) + terreno(q.x, q.y)) / 2
            # ¿Hay vacío al lado? Se mira a 1,5 m y a 3 m del borde.
            abajo = min(terreno(m.x + fuera.x * 1.5, m.y + fuera.y * 1.5), terreno(m.x + fuera.x * 3.0, m.y + fuera.y * 3.0))
            if abajo > camino_z - caida:
                continue
            if any(math.hypot(m.x - x, m.y - y) < 2.4 for x, y in PRETILES):
                continue
            if dist_caminos(m.x, m.y, salvo=(nombre,)) < 1.5:
                continue
            if any(math.hypot(m.x - SITIO[s][0], m.y - SITIO[s][1]) < 7.0 for s in ENTRADAS):
                continue
            base = min(terreno(a.x, a.y), terreno(b.x, b.y)) - 0.6
            h = camino_z + alto - base + rng.uniform(-0.06, 0.06)
            giro = math.atan2(b.y - a.y, b.x - a.x)
            ob.caja((m.x, m.y, base), ((b - a).length + 0.1, ancho, h), giro, PIEDRA, 0.9)
            ob.caja((m.x, m.y, base + h), ((b - a).length + 0.15, ancho + 0.2, 0.16), giro, CLARA, 1.0)
            PRETILES.append((m.x, m.y))
            puestos += 1
    print("BARANDILLA", nombre, puestos, "tramos")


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


def escalera_rellano(ob, s, g, ancho=3.4, huella=0.32, contra=0.22):
    """Peldaños desde el camino hasta la losa del rellano, por la cara que mira al Paso (-X local).
    El camino llegaba 1,2 m por debajo de la losa: sin peldaños solo se subía saltando contra una pared."""
    c, sn = math.cos(g), math.sin(g)

    def mundo(lx, ly):
        return s[0] + lx * c - ly * sn, s[1] + lx * sn + ly * c

    for k in range(1, 40):
        d0, d1 = (k - 1) * huella, k * huella
        arriba = s[2] - k * contra
        esquinas = [mundo(-4.5 - d, u) for d in (d0, d1) for u in (-ancho / 2, ancho / 2)]
        suelo = [terreno(x, y) for x, y in esquinas]
        if arriba <= min(suelo):
            break
        cx, cy = mundo(-4.5 - (d0 + d1) / 2, 0)
        base = min(suelo) - 0.5
        ob.caja((cx, cy, base), (huella + 0.02, ancho, arriba - base), g, PIEDRA, 1.0, 0.5)


def zona_paso():
    ob = Obra()
    losas(ob, CAMINO["Paso"], 1.9, seed=3)
    # Lado de la bahía: el este. Los arcos rotos recuerdan que esto fue un camino real.
    pretil(ob, CAMINO["Paso"][3:], -1, roto=0.3, seed=4)
    for x, y, g, l, h in ((-21, 150, 0.1, 7.6, 7.5), (-6, 202, 2.6, 8.0, 8.5), (37, 251, 2.2, 8.0, 8.0)):
        ojiva(ob, (x, y, terreno(x, y) - 0.2), g, l, h, 0.9, 1.2)
    for x, y, r in ((-30, 110, 1.2), (14, 232, 1.0), (60, 262, 1.6), (-27, 160, 1.3)):
        # Una roca de musgo quedaba en medio del camino: las que lo tocan no se ponen.
        if dist_caminos(x, y) < r + 0.8:
            continue
        ob.revolucion((x, y, terreno(x, y) - 0.5), [(r, 0), (r * 0.8, 1.2 * r), (r * 0.25, 2.2 * r)], 7, MUSGO, luz=0.8)
    # El banco estaba en el centro del camino: va al borde del lado de la montaña, paralelo al paso, mirando a la bahía.
    bx, by, bz = SITIO["Banco_Paso"]
    _, sobre = K.T.distancia_camino(np.array([float(bx)]), np.array([float(by)]), CAMINO["Paso"])
    ux, uy = 22 - 0, 240 - 214
    lu = math.hypot(ux, uy)
    ux, uy = ux / lu, uy / lu
    nx, ny = -uy, ux                      # +lado del Paso: la montaña (el pretil va al -1, la bahía)
    bx, by = bx + nx * (SEMI["Paso"] + 1.1), by + ny * (SEMI["Paso"] + 1.1)
    banco(ob, bx, by, max(bz, terreno(bx, by)), math.atan2(uy, ux))
    barandilla_vacio(ob, "Paso", 41)
    # Rellano de la marisma: se acaba el camino y empieza la niebla.
    # Los postes van sobre la losa (antes quedaban fuera, flotando). En la entrada flanquean la escalera: un portal.
    for s, g, postes in ((SITIO["Marisma_Entrada"], 0.62, ((-3.9, 2.3, 2.6), (-3.9, -2.3, 2.0))),
                         (SITIO["Marisma_Salida"], 0.2, ((3.6, 3.6, 3.2), (-3.6, -3.6, 2.6)))):
        ob.caja((s[0], s[1], s[2] - 8), (9, 9, 8), g, PIEDRA, 1.0, 0.5)
        c, sn = math.cos(g), math.sin(g)
        for lx, ly, alto in postes:
            ob.revolucion((s[0] + lx * c - ly * sn, s[1] + lx * sn + ly * c, s[2]), [(0.5, 0), (0.42, alto - 0.6), (0.1, alto)], 6, OSCURA, luz=0.8)
    escalera_rellano(ob, SITIO["Marisma_Entrada"], 0.62)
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
    pretil(ob, CAMINO["Subida_Villa"][1:4], -1, roto=0.0, seed=6, desfase=3.7)
    # Calle: casas a ambos lados, mirando al camino.
    filas = por_tramos(CAMINO["Subida_Villa"][2:], 12.0)
    casas = []
    for i, (p, d) in enumerate(filas[:-1]):
        lado = Vector((-d.y, d.x, 0))
        giro = math.atan2(d.y, d.x)
        for s in (1,) if i % 2 else (1, -1):
            ancho, fondo, alto = rng.uniform(8, 10.5), rng.uniform(6, 8), rng.uniform(5.5, 9)
            c = p + lado * s * (fondo / 2 + 4.0)
            # Sin casas que se metan unas en otras, en otro camino o en la ladera (antes se solapaban y atravesaban
            # el terreno en las curvas de la calle).
            radio = math.hypot(ancho, fondo) / 2
            esquinas = [terreno(c.x + dx * ancho / 2, c.y + dy * fondo / 2) for dx in (-1, 1) for dy in (-1, 1)]
            if any(math.hypot(c.x - x, c.y - y) < radio + r - 1.0 for x, y, r in casas):
                continue
            if dist_caminos(c.x, c.y, salvo=("Subida_Villa",)) < radio - 0.5 or dist_caminos(c.x, c.y) < radio * 0.55:
                continue
            if max(esquinas) - min(esquinas) > 3.5:
                continue
            casas.append((c.x, c.y, radio))
            casa_calle(ob, c.x, c.y, min(esquinas) - 0.2, giro + (0 if s > 0 else math.pi), ancho, fondo, alto, rng)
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
    # Zócalo de la plaza: donde el suelo queda por debajo, la losa baja en un muro de sillería hasta el terreno, en vez de
    # verse como una lámina flotando. Donde la caída es grande, un murete bajo impide salir por el borde.
    nz = 72
    for k in range(nz):
        a0, a1 = k / nz * math.tau, (k + 1) / nz * math.tau
        p0 = Vector((fx + math.cos(a0) * 31.9, fy + math.sin(a0) * 31.9, 88.06))
        p1 = Vector((fx + math.cos(a1) * 31.9, fy + math.sin(a1) * 31.9, 88.06))
        suelo = min(terreno(p0.x, p0.y), terreno(p1.x, p1.y))
        if suelo > 87.9:
            continue
        if dist_caminos((p0.x + p1.x) / 2, (p0.y + p1.y) / 2) < 0.5:
            continue
        fondo_muro = suelo - 1.0
        ob.cara((p0, p1, Vector((p1.x, p1.y, fondo_muro)), Vector((p0.x, p0.y, fondo_muro))), tuple(c_ * 0.9 for c_ in PIEDRA), 0.75)
        ob.cara((Vector((p0.x, p0.y, fondo_muro)), Vector((p1.x, p1.y, fondo_muro)), p1, p0), tuple(c_ * 0.9 for c_ in PIEDRA), 0.75)
        ob.caja(((p0.x + p1.x) / 2, (p0.y + p1.y) / 2, 87.9), ((p1 - p0).length + 0.05, 0.5, 0.36), (a0 + a1) / 2 + math.pi / 2, CLARA, 0.95)
        if 88.06 - suelo > 2.0:
            ob.caja(((p0.x + p1.x) / 2, (p0.y + p1.y) / 2, 88.0), ((p1 - p0).length + 0.05, 0.45, 0.85), (a0 + a1) / 2 + math.pi / 2, PIEDRA, 0.9)
            PRETILES.append(((p0.x + p1.x) / 2, (p0.y + p1.y) / 2))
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
    pretil(ob, CAMINO["Ronda_Sur"], -1, desfase=3.3, roto=0.0, seed=12)
    losas(ob, CAMINO["Ronda_Sur"], 2.2, seed=13)
    losas(ob, CAMINO["Subida_Jardines"], 2.2, seed=14)
    # Barandillas del lado del vacío: la subida a la Villa no tenía nada a la izquierda y se podía caer a propósito.
    barandilla_vacio(ob, "Subida_Villa", 43)
    barandilla_vacio(ob, "Ronda_Sur", 44)
    barandilla_vacio(ob, "Subida_Jardines", 45)
    ob.objeto("Zona_Villa")
    L.exportar("Zona_Villa")


def mural_mareas(ob):
    """Tríptico de piedra y teselas en la cara del muelle, a altura de lectura."""
    x, y, z = 384.0, 191.55, 4.05
    fondo = (0.105, 0.20, 0.29)
    sal = (0.62, 0.74, 0.76)
    cobre = (0.65, 0.34, 0.16)
    oro = (0.90, 0.67, 0.34)
    rng = random.Random(172)
    ob.caja((x, y - 0.45, z - 0.35), (12.7, 1.25, 4.8), 0, PIEDRA)
    ob.caja((x, y - 0.36, z + 4.15), (13.2, 1.55, 0.24), 0, CLARA)
    ob.caja((x, y - 0.35, z - 0.12), (13.12, 1.46, 0.36), 0, PIZARRA)

    def tesela(u, v, w, h, color, depth=0.27):
        # Las caras miran al norte (+Y en Blender, +Z en Unity).
        ob.cara(tuple(Vector((x - a, y + depth, z + b)) for a, b in
                      ((u-w/2, v-h/2), (u+w/2, v-h/2), (u+w/2, v+h/2), (u-w/2, v+h/2))), color)

    def trazo(puntos, color, ancho=0.105, depth=0.32):
        ob.tubo([Vector((x-u, y+depth, z+v)) for u,v in puntos], ancho/2, color, 6, luz=1.0)

    def argolla(u, v, r, color):
        trazo([(u+r*math.cos(k*math.tau/20), v+r*math.sin(k*math.tau/20)) for k in range(21)], color)

    for panel, u in enumerate((-4.0, 0.0, 4.0)):
        tesela(u, 2.19, 3.84, 3.65, fondo, depth=0.197)
        for fila in range(13):
            for col in range(14):
                tono = rng.uniform(0.72, 1.28)
                tesela(u-1.73+col*0.265+rng.uniform(-0.015,0.015), 0.62+fila*0.26,
                       0.249, 0.245, tuple(c*tono for c in fondo), depth=0.23)
        for k in range(18):
            for v in (0.42, 3.98):
                tesela(u - 1.79 + k*0.21, v, 0.19, 0.105, sal if k % 3 else cobre)
        for lado in (-1, 1):
            trazo([(u + lado*1.88, 0.47), (u + lado*1.88, 3.93)], cobre)
        for k in range(3):
            v = 1.0 + k*0.55
            trazo([(u-1.65+j*0.15, v+0.052*math.sin(j*0.85)) for j in range(23)],
                  sal if k == (2, 1, 0)[panel] else (0.25, 0.39, 0.47), 0.079)
        if panel < 2:
            v = (2.45, 1.84)[panel]
            tesela(u-0.38, v-0.12, 1.13, 0.27, cobre, depth=0.315)
            trazo([(u-1.13,v+0.15),(u-0.94,v-0.14),(u-0.69,v-0.31),
                   (u+0.1,v-0.31),(u+0.5,v+0.1),(u-1.13,v+0.15)], oro)
            argolla(u+1.02, 3.25, 0.18, oro)
            cadena = [(u+0.45,v+0.1),(u+0.71,v+0.02),(u+1.02,3.06)] if panel == 0 else [(u+0.45,v+0.1),(u+1.02,3.06)]
            trazo(cadena, oro, 0.116)
            if panel == 0:
                trazo([(u-0.78, 3.12), (u-0.78, 3.71)], oro, 0.089)
                trazo([(u-1.02, 3.42), (u-0.54, 3.42)], oro, 0.089)
                trazo([(u-0.94, 3.26), (u-0.62, 3.58)], sal, 0.072)
                trazo([(u-0.94, 3.58), (u-0.62, 3.26)], sal, 0.072)
        else:
            arco = [(u-1.05,1.28),(u-1.05,2.75),(u-0.79,3.12),(u,3.60),
                    (u+0.79,3.12),(u+1.05,2.75),(u+1.05,1.28)]
            trazo(arco, sal, 0.19)
            trazo([(u-0.93,2.53),(u+0.93,2.53)], oro, 0.13)
            for k in (-2,-1,0,1,2):
                trazo([(u+k*0.30,2.53),(u+k*0.30,3.41-abs(k)*0.17)], oro)
            for dx, alto in ((-0.62, 0.68), (-0.06, 0.79), (0.52, 0.88)):
                x_p = u + dx
                pie = 1.32 + dx * 0.20
                argolla(x_p, pie + alto, 0.086, oro)
                trazo([(x_p-0.10,pie+0.41),(x_p,pie+alto-0.14),(x_p+0.13,pie+0.43)], cobre, 0.105)
                trazo([(x_p-0.12,pie),(x_p,pie+0.34),(x_p+0.12,pie+0.02)], oro, 0.095)


def pavimento_bajamar(ob):
    """Una sola rasante transitable. Las juntas se colorean sin abrir huecos en el suelo."""
    puntos = [(411.6, 214.0, 4.0), *CAMINO["Bajamar"], (630, 255.8, -14)]
    filas = por_tramos(puntos, 2.4)
    rng = random.Random(319)
    bordes = (-2.45, -2.14, -0.72, 0.72, 2.14, 2.45)
    secciones = []
    for i, (p, e) in enumerate(filas):
        d = filas[i - 1][1] if i > 0 else e
        tangente = (d + e).normalized()
        normal = Vector((-tangente.y, tangente.x, 0)) / max(0.7, tangente.dot(e))
        secciones.append((p, normal))
    for i, ((p, a), (q, b)) in enumerate(zip(secciones[:-1], secciones[1:])):
        for k, (u,v) in enumerate(zip(bordes[:-1], bordes[1:])):
            base = (0.47, 0.51, 0.58) if k in (0,4) else LOSA
            tono = rng.uniform(0.83, 1.08)
            # Se eleva diez centímetros sobre el terreno tallado para evitar que la rejilla se vea a través.
            dz = Vector((0,0,0.10))
            ob.cara((p+a*u+dz,q+b*u+dz,q+b*v+dz,p+a*v+dz),
                    tuple(c*tono for c in base), 0.96)
        if i % 6 == 0:
            for lado in (-1, 1):
                w = p + a * (2.28 * lado)
                baliza_piedra(ob, w, 0.85 if i else 1.23)


def baliza_piedra(ob, p, alto):
    ob.revolucion(p, [(0.32,0.07),(0.34,0.20),(0.25,0.30),(0.19,alto-0.12),
                      (0.25,alto-0.10),(0.24,alto),(0.08,alto+0.09)], 7, PIEDRA, luz=1.0)
    ob.revolucion(p, [(0.196,alto-0.20),(0.196,alto-0.13)], 7, ORO, luz=1.0)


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
    mural_mareas(ob)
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
    pavimento_bajamar(ob)
    barandilla_vacio(ob, "Bajada_Puerto", 47)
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
    anteriores = [cadenas[n][-1][:2] for n in ("Uno", "Dos", "Tres", "Cuatro")]
    for i, (nombre, r) in enumerate((("Campana_1", 6), ("Campana_2", 6), ("Campana_3", 6), ("Campana_4", 7))):
        x, y, z = SITIO[nombre]
        islote(ob, x, y, z, r, 12, rng, borde=(1.0, 1.1))
        # Aquí había un bloque de 2,4 m junto a cada campana que se leía como un cubo suelto: fuera (2026-12-14).
        rng.uniform(0, 3)
        rng.uniform(0, 3)  # Conserva la forma de los peñascos y sus saltos.
        px, py = anteriores[i]
        giro = math.atan2(py - y, px - x) + math.pi / 2
        escala = 1.9 - i * 0.36
        luz = 0.92 * escala + 0.63
        c, si = math.cos(giro), math.sin(giro)
        dintel = 4.6 + 0.34 * escala
        for lado in (-1, 1):
            u = lado * (luz + 0.34)
            ob.caja((x+u*c, y+u*si, z-0.38), (0.95, 1.45, dintel + 0.41), giro, PIEDRA)
            for h in (0.10, 4.20, 4.81):
                ob.caja((x+u*c, y+u*si, z+h), (1.06, 1.58, 0.16), giro, CLARA)
        ob.caja((x,y,z+dintel), (2*luz+1.20, 0.86, 0.38), giro, MADERA_CLARA)
        ob.caja((x,y,z+dintel+0.37), (2*luz+1.60, 1.75, 0.36), giro, CLARA)
        ob.tubo([Vector((x,y,z+4.57)),Vector((x,y,z+dintel+0.16))], 0.084, ORO, 8)
    for nombre in ("Uno", "Dos", "Tres", "Cuatro"):
        cadena_islotes(ob, cadenas[nombre], rng)
    # Telas colgando: quietas hasta que vuelve el viento (en Unity se animan).
    ob.objeto("Zona_Campanario")
    L.exportar("Zona_Campanario")


def tubo_cueva(ob, puntos, rng, color=(0.11, 0.12, 0.2), abrir=None, cerrar=False):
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
            if abrir is not None and abrir(medio):
                continue
            ob.cara((f0[k], f1[k], f1[k + 1], f0[k + 1]), tono, luz)
        ob.cara((f0[n], f1[n], f1[0], f0[0]), (0.14, 0.15, 0.24), 0.8)

    if cerrar:
        borde = filas[-1]
        centro = (borde[0] + borde[-1]) / 2 + Vector((0, 0, puntos[-1][2] * 0.42))
        interior = puntos[-2][0] - puntos[-1][0]
        for a, b in zip(borde[:-1], borde[1:]):
            verts = (a, b, centro) if (b-a).cross(centro-a).dot(interior) > 0 else (b, a, centro)
            ob.cara(verts, color, 0.84)
        a, b = borde[-1], borde[0]
        verts = (a, b, centro) if (b-a).cross(centro-a).dot(interior) > 0 else (b, a, centro)
        ob.cara(verts, color, 0.84)


def cueva_tramo(a, b, paso, ancho, alto):
    a, b = Vector(a), Vector(b)
    n = max(2, int((b - a).length / paso))
    return [(a.lerp(b, i / n), ancho, alto) for i in range(n + 1)]


# Eje de las Galerías: (x, y, z, semiancho, alto). Los ensanchamientos son las salas.
GALERIA = (
    (630, 255.1, -13.92, 3.1, 5.0), (632, 268, -18, 3.2, 4.2), (644, 280, -24, 3.0, 4), (660, 282, -32, 3.0, 4), (674, 276, -40, 3.2, 4.2),
    (684, 268, -41, 8.0, 7.0), (696, 256, -41, 9.0, 8.0), (702, 240, -46, 3.2, 4), (702, 226, -54, 3.0, 4), (702, 205, -56, 3.0, 3.8),
    (703, 190, -56, 6.0, 5.5), (703, 176, -56, 6.0, 5.5), (704, 158, -56, 3.0, 3.8), (704, 140, -56, 3.0, 3.8), (705, 126, -56, 6.5, 6.0),
    (706, 110, -56, 6.5, 6.0), (707, 94, -56, 3.0, 3.8), (709, 78, -54, 3.0, 4), (712, 66, -52, 8.0, 9), (712, 54, -52, 8.0, 9),
)


def zona_galerias():
    ob = Obra()
    rng = random.Random(51)
    pts = []
    for tramo, ((x0, y0, z0, w0, h0), (x1, y1, z1, w1, h1)) in enumerate(zip(GALERIA[:-1], GALERIA[1:])):
        n = max(2, int(math.dist((x0, y0, z0), (x1, y1, z1)) / 3.0))
        for i in range(n):
            t = i / n
            p = Vector((x0, y0, z0)).lerp(Vector((x1, y1, z1)), t)
            # La loseta del terreno termina en y=258. El primer tramo de bóveda recibe sus pies sin un escalón.
            if tramo == 0:
                p.z = -13.92 - 0.21 * min(1, (p.y - 255.1) / 3.2) - 3.87 * max(0, (p.y - 258.3) / 9.7)
            w = w0 + (w1 - w0) * t
            cerca_nicho = min(abs(p.y - y) for y in (214, 150, 100))
            if tramo > 7 and cerca_nicho < 7:
                w = max(w, 5.0 - 0.23 * cerca_nicho)
            pts.append((p, w, h0 + (h1 - h0) * t))
    pts.append((Vector(GALERIA[-1][:3]), GALERIA[-1][3], GALERIA[-1][4]))

    def aberturas(p):
        ramal = p.x < 699 and 180.0 < p.y < 190.4 and p.z < -51.6
        pozo = p.z > -48 and math.hypot(p.x - 712, p.y - 60) < 5.7
        return ramal or pozo

    tubo_cueva(ob, pts, rng, abrir=aberturas, cerrar=True)
    # Hitos bajos de piedra con incrustación de sal. El oro intenso se reserva para el ascua.
    for i in (3, 6, 9, 12, 15, 18, 21):
        p, w, _ = pts[i]
        d = pts[i+1][0] - pts[i-1][0]
        lado = Vector((-d.y, d.x, 0)).normalized()
        for signo in (-1, 1):
            baliza_piedra(ob, p + lado * min(2.0, w*0.67)*signo, 0.82)
    # Ramal de Bruma: sale de la sala bajo la bahía hacia el oeste.
    ramal = [(700,184,-56,3.5,4.0), (695,186,-56,3.45,4.0), (690,188,-56,3.4,4.0),
             (678,192,-56,3.1,4.2), (669,195,-56,4.35,4.5), (661,197,-56,4.65,5.0),
             (659,197.5,-56,3.85,4.4)]
    tubo_cueva(ob, [(Vector(p[:3]),p[3],p[4]) for p in ramal], rng, cerrar=True)
    for x, y in ((696, 188.0), (690, 190.4), (679, 194.0), (666, 198.1)):
        baliza_piedra(ob, Vector((x,y,-56)), 0.86)
    # Anillo bajo, a ras del piso, y piedras que señalan el receptáculo de Ilen.
    for k in range(16):
        a = (k + 0.5) * math.tau / 16
        x, y = 712 + 2.65 * math.cos(a), 60 + 2.65 * math.sin(a)
        ob.caja((x,y,-52.02), (0.37,1.00,0.11), a, CLARA, 0.97)
    for x in (709.1,714.9):
        baliza_piedra(ob, Vector((x,61.0,-52)), 1.37)
    ob.revolucion((712,60,-52), [(0.89,0.02),(0.79,0.14),(0.49,0.27),(0.37,0.79),
                    (0.63,0.88),(0.68,1.0),(0.35,1.03),(0.23,0.92)], 10, CLARA, luz=1.0)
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
    ojiva(ob, (rx, ry - 2.3, rz - 0.18), 0.0, 3.45, 6.1, 0.82, 1.9, CLARA)
    for lado in (-1, 1):
        x = rx + lado*4.45
        ob.caja((x, ry - 0.68, rz - 0.3), (1.3, 4.2, 5.3), 0, PIEDRA)
        for alto in (0.25, 1.35, 4.75, 5.05):
            ob.caja((x, ry - 0.70, rz + alto), (1.42, 4.25, 0.15), 0, PIZARRA)
        baliza_piedra(ob, Vector((rx+lado*3.87,ry-2.5,rz)), 1.35)
    # El cabrestante queda detrás de la ojiva. El tambor de piedra recibe el rastrillo al subir.
    ob.caja((rx, ry + 0.74, rz + 5.05), (10.0, 3.42, 0.56), 0, PIEDRA)
    ob.caja((rx, ry + 0.78, rz + 5.6), (8.4, 3.35, 3.8), 0, PIZARRA)
    ob.caja((rx, ry + 0.78, rz + 9.38), (8.8, 3.6, 0.23), 0, CLARA)
    for x in (-2.8, 0, 2.8):
        ob.caja((rx + x, ry - 0.91, rz + 6.0), (0.76, 0.13, 2.95), 0, PIEDRA)
        ob.caja((rx + x, ry - 1.0, rz + 7.29), (0.24, 0.08, 0.68), 0, ORO)
    ob.objeto("Zona_Boca")
    L.exportar("Zona_Boca")


def rellano_rampa(ob, fin, pie, alto, ang0, ang1, rampa_z, ancho, nu=10, nv=6):
    """Rellano entre el último peldaño (horizontal, a «alto») y el borde exterior de la rampa del faro (r = 34,9), que sube
    con la espiral. Superficie reglada: cada fila une un punto del peldaño con su punto del borde, a la altura de la rampa."""
    fx, fy = L.FARO
    d = Vector((fin.x - pie.x, fin.y - pie.y, 0)).normalized()
    lado = Vector((-d.y, d.x, 0))
    eje = math.atan2(fin.y - fy, fin.x - fx)
    tangente = Vector((-math.sin(eje), math.cos(eje), 0))
    # El lado +lado del peldaño va al ángulo mayor de la abertura si apunta en el sentido de la espiral.
    angs = (ang0, ang1) if lado.dot(tangente) > 0 else (ang1, ang0)

    def punto(u, v):
        atras = Vector((fin.x, fin.y, alto)) + lado * (u - 0.5) * ancho
        ang = angs[0] + (angs[1] - angs[0]) * u
        borde = Vector((fx + math.cos(ang) * 34.9, fy + math.sin(ang) * 34.9, rampa_z(ang) + 0.03))
        return atras.lerp(borde, v)

    rejilla = [[punto(i / nu, j / nv) for j in range(nv + 1)] for i in range(nu + 1)]
    for i in range(nu):
        for j in range(nv):
            q = [rejilla[i][j], rejilla[i + 1][j], rejilla[i + 1][j + 1], rejilla[i][j + 1]]
            if (q[1] - q[0]).cross(q[2] - q[1]).z < 0:
                q.reverse()
            ob.cara(tuple(q), MARFIL_CLARO, 1.0)
    # Costados: paños verticales hasta los peldaños, por las dos caras.
    for i in (0, nu):
        for j in range(nv):
            p, q = rejilla[i][j], rejilla[i][j + 1]
            caida = Vector((0, 0, 3.0))
            ob.cara((p, q, q - caida, p - caida), MARFIL, 0.8)
            ob.cara((p - caida, q - caida, q, p), MARFIL, 0.8)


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
    # Pulido 2026-11-30. Antes la escalera iba hasta el borde interior de la rampa (142 m) y cruzaba el exterior 4 m por
    # debajo: arriba se chocaba con la panza de la rampa. Ahora acaba 3 m antes del borde exterior y un rellano inclinado la
    # une a la rampa: sale horizontal del último peldaño y llega al borde siguiendo la pendiente de la espiral (26 %), con el
    # ancho exacto de la abertura del pretil. Una escalera recta contra la rampa dejaba escalones de 1-2 m y huecos a los lados.
    fx, fy = L.FARO
    z0 = L.Z_CABO - 3
    paso_a = math.tau * 2.6 / 180                 # un tramo de la rampa (bahia_hitos.faro)
    ang0, ang1 = 0.6 + 3 * paso_a, 0.6 + 6 * paso_a  # abertura del pretil: tramos 3..5

    def rampa_z(ang):
        return z0 + 30 + 106 * (ang - 0.6) / (math.tau * 2.6)

    for k in range(400):
        q = a.lerp(b, k / 400)
        if math.hypot(q.x - fx, q.y - fy) <= 38.0:
            break
    alto = rampa_z((ang0 + ang1) / 2)
    n = 110
    b = Vector((q.x, q.y, a.z + (alto - a.z) * n / (n - 0.5)))   # la huella del último peldaño queda a la altura «alto»
    rellano_rampa(ob, b, a, alto, ang0, ang1, rampa_z, 10.4)
    d = Vector((b.x - a.x, b.y - a.y, 0)).normalized()
    lado = Vector((-d.y, d.x, 0))
    giro = math.atan2(d.y, d.x)
    for i in range(n):
        p = a.lerp(b, i / n)
        q = a.lerp(b, (i + 1) / n)
        m = (p + q) / 2
        ob.caja((m.x, m.y, p.z - 2.6), ((q - p).length * 0.95 + 0.25, 10.4, 2.6 + (q.z - p.z) * 0.5), giro, MARFIL_CLARO, 1.0, 0.75)
        if i % 13 == 0:
            for s in (-1, 1):
                f = m + lado * s * 5.5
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
        # Abre la curva hacia fuera antes de alcanzar el vuelo del balcón.
        t = i / pasos
        # Correcciones 2026-12-14: la rampa llegaba a la cota de la terraza justo en la abertura y el puente (llano, 3,4 m
        # a cada lado) quedaba 1,6 m por encima de ella: un escalón que no dejaba subir. Ahora sube antes (de t=0,1 a
        # t=0,88) y el último tramo llega llano al puente; va 0,8 m más afuera para no rozar el vuelo del balcón (r 27).
        r = 18.8 + 12 * min(1.0, t * 2.6)
        z = 136 + (tz - z0 - 136) * min(1.0, max(0.0, (t - 0.1) / 0.78))
        d = Vector((math.cos(a), math.sin(a), 0))
        filas.append((Vector((x, y, z0 + z)) + d * (r - 3.4), Vector((x, y, z0 + z)) + d * (r + 3.4)))
    for a, b in zip(filas[:-1], filas[1:]):
        ob.cara((a[0], a[1], b[1], b[0]), MARFIL_CLARO, 1.0)
        ob.cara((a[0] - Vector((0, 0, 1.2)), a[1] - Vector((0, 0, 1.2)), b[1] - Vector((0, 0, 1.2)), b[0] - Vector((0, 0, 1.2))), OSCURA, 0.5)
        ob.cara((a[1] - Vector((0, 0, 1.2)), a[1] + Vector((0, 0, 1.1)), b[1] + Vector((0, 0, 1.1)), b[1] - Vector((0, 0, 1.2))), MARFIL, 0.95)
    # Puente de la rampa a la terraza.
    d = Vector((math.cos(entrada), math.sin(entrada), 0))
    lateral = Vector((-d.y, d.x, 0)) * 3.4
    centro = Vector((x, y, tz))
    interior, exterior = centro + d * 24.1, centro + d * 34.2
    ob.cara((interior + lateral, exterior + lateral, exterior - lateral, interior - lateral), MARFIL_CLARO, 1.0)
    # Pretiles del puente: por el lado al que no llega la rampa y por el borde exterior, para no salir al vacío.
    giro_d = math.atan2(d.y, d.x)
    borde = centro + d * 30.6 + lateral
    ob.caja((borde.x, borde.y, tz - 0.2), (7.4, 0.45, 1.35), giro_d, MARFIL, 0.95)
    fuera = centro + d * 34.0 + lateral * 0.5
    ob.caja((fuera.x, fuera.y, tz - 0.2), (0.45, 3.6, 1.35), giro_d, MARFIL, 0.95)
    barandilla_vacio(ob, "Cabo", 48)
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
        u = -3.2 + k * 0.8
        ob.tubo([Vector((u, 0, 0)), Vector((u, 0, 5.8 - abs(u) * 0.52))],
                0.107, (0.19, 0.21, 0.26), 6, luz=1.0)
    for z in (0.28, 1.63, 3.62):
        ob.caja((0, -0.01, z), (6.56, 0.25, 0.14), 0, PIZARRA, 1.0)
        for x in (-2.4, -1.6, -0.8, 0, 0.8, 1.6, 2.4):
            ob.caja((x, -0.151, z + 0.015), (0.12, 0.075, 0.11), 0, ORO, 0.8)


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
