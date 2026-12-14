"""Hitos de la vista de la Orilla: faro, gran reloj, acueducto, villa y primer plano.

Se ven a cientos de metros: importa la silueta, no el detalle. El alfa del color de vértice lleva la oclusión horneada.
Uso: blender -b --factory-startup --python Tools/Blender/Orilla/bahia_hitos.py
"""
import math
import os
import random
import sys

import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bahia_terreno as T  # noqa: E402
import orilla_lib as L  # noqa: E402

PIEDRA = (0.40, 0.43, 0.56)
CLARA = (0.62, 0.63, 0.72)
OSCURA = (0.14, 0.16, 0.26)
HUECO = (0.025, 0.03, 0.08)
PIZARRA = (0.13, 0.18, 0.33)
MADERA = (0.10, 0.10, 0.14)
MADERA_CLARA = (0.26, 0.25, 0.30)
ORO = (0.86, 0.68, 0.42)
# El faro no comparte la piedra de la bahía: es lo único de marfil y bronce de todo el mundo.
MARFIL = (0.86, 0.73, 0.58)
MARFIL_CLARO = (1.0, 0.88, 0.70)
BRONCE = (0.40, 0.31, 0.20)


def terreno(x, y):
    return float(T.altura(np.array([float(x)]), np.array([float(y)]))[0])


class Obra:
    """Malla en construcción con color por vértice. Las caras no comparten vértices entre piezas."""

    def __init__(self):
        self.v, self.f, self.c = [], [], []

    def cara(self, puntos, color, luz=1.0):
        """puntos: lista de Vector. luz puede ser un número o una lista por vértice."""
        base = len(self.v)
        for k, q in enumerate(puntos):
            self.v.append(tuple(q))
            a = luz[k] if isinstance(luz, (list, tuple)) else luz
            self.c.append((*color, a))
        self.f.append(tuple(range(base, base + len(puntos))))

    def caja(self, centro, tam, giro=0.0, color=PIEDRA, luz=1.0, base_oscura=0.55):
        """Caja con la base en centro.z. Se oscurece hacia abajo: oclusión barata."""
        cx, cy, cz = centro
        sx, sy, sz = tam[0] / 2, tam[1] / 2, tam[2]
        c, s = math.cos(giro), math.sin(giro)

        def q(x, y, z):
            return Vector((cx + x * c - y * s, cy + x * s + y * c, cz + z))

        b = [q(-sx, -sy, 0), q(sx, -sy, 0), q(sx, sy, 0), q(-sx, sy, 0)]
        t = [q(-sx, -sy, sz), q(sx, -sy, sz), q(sx, sy, sz), q(-sx, sy, sz)]
        for i in range(4):
            j = (i + 1) % 4
            self.cara((b[i], b[j], t[j], t[i]), color, [luz * base_oscura, luz * base_oscura, luz, luz])
        self.cara(t, color, luz)

    def revolucion(self, centro, perfil, lados, color, modulo=None, luz=1.0):
        """perfil: lista de (radio, z). modulo(theta, z) multiplica el radio."""
        anillos = []
        for r, z in perfil:
            fila = []
            for k in range(lados):
                a = k / lados * math.tau
                m = modulo(a, z) if modulo else 1.0
                fila.append(Vector((centro[0] + math.cos(a) * r * m, centro[1] + math.sin(a) * r * m, centro[2] + z)))
            anillos.append(fila)
        for j in range(len(anillos) - 1):
            for k in range(lados):
                n = (k + 1) % lados
                self.cara((anillos[j][k], anillos[j][n], anillos[j + 1][n], anillos[j + 1][k]), color, luz)

    def hiladas(self, centro, perfil, lados, color, modulo, paso=7.0):
        """Revolución con franjas de piedra: da escala y evita que la torre se lea como un plástico liso."""
        z0, z1 = perfil[0][1], perfil[-1][1]
        puntos = []
        z = z0
        while z < z1:
            r = float(np.interp(z, [p[1] for p in perfil], [p[0] for p in perfil]))
            puntos.append((r, z))
            z += paso
        puntos.append(perfil[-1])
        for i in range(len(puntos) - 1):
            tono = 0.84 if i % 2 else 1.0
            c = tuple(v * tono for v in color)
            self.revolucion(centro, [puntos[i], puntos[i + 1]], lados, c, modulo, luz=0.72 + 0.28 * i / len(puntos))

    def tubo(self, puntos, radio, color, lados=6, luz=1.0):
        """Tubo sobre una polilínea."""
        anillos = []
        for i, p in enumerate(puntos):
            a = puntos[min(i + 1, len(puntos) - 1)] - puntos[max(i - 1, 0)]
            t = a.normalized()
            u = t.cross(Vector((0.13, 0.27, 1))).normalized()
            w = t.cross(u)
            r = radio(i / (len(puntos) - 1)) if callable(radio) else radio
            anillos.append([p + (u * math.cos(k / lados * math.tau) + w * math.sin(k / lados * math.tau)) * r for k in range(lados)])
        for j in range(len(anillos) - 1):
            for k in range(lados):
                n = (k + 1) % lados
                self.cara((anillos[j][k], anillos[j][n], anillos[j + 1][n], anillos[j + 1][k]), color, luz)

    def objeto(self, nombre):
        o = L.malla_color(nombre, np.array(self.v), self.f, np.array(self.c))
        o.data.polygons.foreach_set("use_smooth", [False] * len(o.data.polygons))
        return o


# ---------------------------------------------------------------- Faro


def invade_rampa(p, radio, x, y, z0):
    """¿Un tubo de este radio en p entra en el paso de la rampa en espiral (suelo + 2,6 m de altura libre)?"""
    ang = math.atan2(p.y - y, p.x - x) % math.tau
    dist = math.hypot(p.x - x, p.y - y)
    for vuelta in range(3):
        t = (ang + vuelta * math.tau - 0.6) / (math.tau * 2.6)
        if not 0 <= t <= 1:
            continue
        r = 31 - 16 * (t ** 0.75)
        suelo = z0 + 30 + 106 * t
        if r - 1 - radio <= dist <= r + 5 + radio and suelo - 0.3 < p.z + radio and p.z - radio < suelo + 2.6:
            return True
    return False


TORRE = [(37, 18), (31, 34), (25, 58), (20, 88), (16.5, 122), (15, 138)]
TORRE_ALTA = [(14, 149), (12.5, 168), (12, 172)]


def nervios_faro(a, z):
    k = max(0.0, 1.0 - z / 96.0)
    return 1.0 + 0.16 * k * max(0.0, math.cos(a * 6)) ** 6


def pared_faro(centro, angulo, altura, lateral=0.0, relieve=0.0):
    radio = np.interp(altura, [z for r, z in TORRE + TORRE_ALTA], [r for r, z in TORRE + TORRE_ALTA])
    a = angulo + math.atan2(lateral, radio)
    radio *= nervios_faro(a, altura) if altura < 138 else 1.0
    return Vector((centro[0] + math.cos(a) * (radio + relieve),
                   centro[1] + math.sin(a) * (radio + relieve), centro[2] + altura))


def ventanas_faro():
    for piso in (60, 92, 120, 158):
        lados = 48 if piso < 138 else 36
        for k in range(8):
            a = math.tau * (round(k * lados / 8) + 0.5) / lados
            yield piso, a


def faro(ob):
    x, y = L.FARO
    z0 = L.Z_CABO - 3
    c = (x, y, z0)

    ob.revolucion(c, [(52, 0), (50, 7), (44, 9), (43, 15), (37, 18)], 48, OSCURA, luz=0.72)
    ob.hiladas(c, TORRE, 48, MARFIL, nervios_faro)
    # Primer balcón.
    # El vientre del balcón sube: la rampa final pasa por debajo y antes chocaba con la cabeza.
    ob.revolucion(c, [(15, 142.5), (21, 145), (22, 146.6), (21, 148), (14, 149)], 36, MARFIL_CLARO)
    ob.hiladas(c, TORRE_ALTA, 36, MARFIL, None, 5.0)
    ob.revolucion(c, [(12, 172), (16.5, 175), (17, 178), (11, 179)], 36, MARFIL_CLARO)
    # Linterna: cámara oscura rodeada de columnas, cúpula y aguja.
    ob.revolucion(c, [(9, 179), (9, 193)], 24, HUECO, luz=0.6)
    for k in range(12):
        a = k / 12 * math.tau
        cx, cy = x + math.cos(a) * 10.5, y + math.sin(a) * 10.5
        ob.caja((cx, cy, z0 + 179), (1.2, 1.2, 14.5), a, MARFIL_CLARO, base_oscura=0.9)
    ob.revolucion(c, [(12.5, 193), (12.5, 194.5), (10, 199), (5, 205), (1.4, 212), (0.3, 226)], 24, BRONCE)
    # Pináculos en los dos balcones: una corona de agujas que afina la silueta.
    for z, r, n, alto in ((148, 19.5, 12, 9.0), (178, 15.0, 10, 7.0)):
        for k in range(n):
            a = (k + 0.5) / n * math.tau
            ob.revolucion((x + math.cos(a) * r, y + math.sin(a) * r, z0 + z), [(0.8, 0), (0.7, alto * 0.45), (0.1, alto)], 5, MARFIL_CLARO)
    # Arbotantes: dan una silueta de catedral, no de faro de costa.
    for k in range(6):
        a = (k + 0.5) / 6 * math.tau
        d = Vector((math.cos(a), math.sin(a), 0))
        pie = Vector((x, y, z0)) + d * 66 + Vector((0, 0, 4))
        ob.caja(tuple(pie - Vector((0, 0, 14))), (9, 9, 42), a, MARFIL)
        ob.revolucion(tuple(pie + Vector((0, 0, 28))), [(4.6, 0), (0.4, 15)], 8, BRONCE)
        cabeza = Vector((x, y, z0 + 96)) + d * 21
        arco = [pie.lerp(cabeza, t) + Vector((0, 0, 26 + 26 * math.sin(t * math.pi) * 0.4)) * (1 - t * 0.98) for t in np.linspace(0, 1, 14)]
        # Pulido 2026-11-30: un arbotante bajaba sobre la rampa a 200 m y tapaba media rampa. Se corta donde entraría en el
        # paso de la rampa: acaba bajo su borde, como si la sostuviera. Los que no la tocan quedan igual.
        for j, p in enumerate(arco):
            if j > 0 and invade_rampa(p, 3.6 - 1.6 * j / (len(arco) - 1), x, y, z0):
                print("ARBOTANTE", k, "cortado en", j, "de", len(arco), tuple(round(c, 1) for c in p))
                arco = arco[:j]
                break
        ob.tubo(arco, lambda t: 3.6 - 1.6 * t, MARFIL, 6)
    # Rampa en espiral: el camino final, legible desde el otro lado de la bahía.
    n = 180
    filas = []
    for i in range(n + 1):
        t = i / n
        z = 30 + 106 * t
        a = t * math.tau * 2.6 + 0.6
        r = 31 - 16 * (t ** 0.75)
        d = Vector((math.cos(a), math.sin(a), 0))
        cen = Vector((x, y, z0 + z))
        # Mantén una banda libre junto a la pared, incluso delante de los nervios.
        interior = min(r + 3.4, max(r - 1.0, np.interp(z, [h for _, h in TORRE],
            [rad for rad, _ in TORRE]) * nervios_faro(a, z) + 0.18))
        filas.append((cen + d * interior, cen + d * (r + 5.0), cen + d * (r + 5.0) + Vector((0, 0, 2.4))))
    for i in range(n):
        a, b = filas[i], filas[i + 1]
        ob.cara((a[0], a[1], b[1], b[0]), MARFIL_CLARO, 1.0)
        # El pretil se abre donde desemboca la escalera ceremonial (a = 1,0 rad, 7,2 m de ancho). Antes la abertura medía
        # 18 m y a los lados de la escalera se caía de la rampa (pulido 2026-11-30).
        if not 3 <= i < 6:
            ob.cara((a[1], a[2], b[2], b[1]), MARFIL_CLARO, 0.95)
        ob.cara((a[0] - Vector((0, 0, 2.2)), a[1] - Vector((0, 0, 1.0)), b[1] - Vector((0, 0, 1.0)), b[0] - Vector((0, 0, 2.2))), OSCURA, 0.5)
        ob.cara((a[1] - Vector((0, 0, 1.0)), a[1], b[1], b[1] - Vector((0, 0, 1.0))), OSCURA, 0.6)
    # Jambas y vidrio siguen el mismo perfil inclinado que la mampostería.
    for piso, a in ventanas_faro():
        puntos = [pared_faro(c, a, piso + h, l, 0.10)
                  for l, h in ((-1.3, 0), (1.3, 0), (1.3, 8), (0, 10), (-1.3, 8))]
        medio = pared_faro(c, a, piso + 4, 0, 0.10)
        for k in range(len(puntos)):
            ob.cara((medio, puntos[k], puntos[(k + 1) % len(puntos)]), HUECO, 0.5)


def estrella(ob, cen, derecha, arriba, radio, color, luz):
    """Estrella de cuatro puntas, plana: el símbolo del faro."""
    puntos = []
    for k in range(8):
        a = k / 8 * math.tau
        r = radio if k % 2 == 0 else radio * 0.2
        puntos.append(cen + (derecha * math.cos(a) + arriba * math.sin(a)) * r)
    for k in range(8):
        ob.cara((cen, puntos[k], puntos[(k + 1) % 8]), color, luz)


def faro_luz(ob):
    """Lo que brilla en el faro apagado: la memoria de Ilen. El alfa del color lleva el avance por la espiral (0 abajo, 1 arriba)."""
    x, y = L.FARO
    z0 = L.Z_CABO - 3
    centro = Vector((x, y, z0))
    arriba = Vector((0, 0, 1))
    oro = (1.0, 0.70, 0.34)
    # Hilo de oro: corre por el pretil de la rampa. Es el camino del final, dibujado desde el primer segundo.
    n = 360
    filas = []
    for i in range(n + 1):
        t = i / n
        z = 30 + 106 * t
        a = t * math.tau * 2.6 + 0.6
        r = 31 - 16 * (t ** 0.75)
        d = Vector((math.cos(a), math.sin(a), 0))
        p = centro + Vector((0, 0, z)) + d * (r + 5.0) + Vector((0, 0, 2.4))
        filas.append((p + d * 0.28 - arriba * 1.5, p + d * 0.28 + arriba * 0.15, t))
    for i in range(n):
        # Comparte la abertura de la escalera con el pretil sólido.
        if 6 <= i < 12:
            continue
        a, b = filas[i], filas[i + 1]
        ob.cara((a[0], b[0], b[1], a[1]), oro, [a[2], b[2], b[2], a[2]])
    ambar, celeste = (1.0, 0.58, 0.24), (0.30, 0.46, 0.85)
    for piso, a in ventanas_faro():
        t = (piso - 30) / 130
        for s in (-1, 1):
            i0, i1 = s * 0.14, s * 1.12
            for color, contorno in ((ambar, ((i0, .2), (i1, .2), (i1, 5), (i0, 5))),
                                    (celeste, ((i0, 5), (i1, 5), (i1, 7.8), (i0, 9.4)))):
                ob.cara([pared_faro(centro, a, piso + h, l, 0.16) for l, h in contorno], color, t)
    # Estrellas en los balcones y gran estrella en la aguja.
    for z, r, m in ((146, 22.3, 16), (177, 17.3, 12)):
        for k in range(m):
            a = k / m * math.tau
            d = Vector((math.cos(a), math.sin(a), 0))
            estrella(ob, centro + Vector((0, 0, z)) + d * r, Vector((-d.y, d.x, 0)), arriba, 1.25, oro, 1.0)
    cima = centro + Vector((0, 0, 234))
    for g in (0.0, math.pi / 2):
        estrella(ob, cima, Vector((math.cos(g), math.sin(g), 0)), arriba, 8.5, oro, 1.0)


def anillo_armilar(nombre, radio, grueso, marcas):
    """Un aro de la corona, centrado en el origen para que gire sobre sí mismo."""
    ob = Obra()
    n = 72
    puntos = [Vector((math.cos(k / n * math.tau) * radio, math.sin(k / n * math.tau) * radio, 0)) for k in range(n + 1)]
    ob.tubo(puntos, grueso, (1.0, 0.72, 0.38), 5, luz=1.0)
    for k in range(marcas):
        a = k / marcas * math.tau
        p = Vector((math.cos(a) * radio, math.sin(a) * radio, 0))
        ob.revolucion(tuple(p - Vector((0, 0, 1.3))), [(0.05, 0), (0.8, 1.3), (0.05, 2.6)], 5, (1.0, 0.76, 0.42), luz=1.0)
    return ob.objeto(nombre)


# ---------------------------------------------------------------- Gran reloj


def reloj(ob):
    x, y = L.RELOJ
    z0 = L.Z_RELOJ
    cara = (Vector((0, 0, 0)) - Vector((x, y, 0))).normalized()   # mira hacia la Orilla
    lado = Vector((-cara.y, cara.x, 0))
    giro = math.atan2(lado.y, lado.x)
    cen = Vector((x, y, z0 + 66))
    R = 34.0

    # Basamento escalonado.
    for k, (ancho, fondo, alto) in enumerate(((150, 60, 6), (130, 50, 6), (112, 42, 6))):
        ob.caja((x, y, z0 + k * 6 - (70 if k == 0 else 2)), (ancho, fondo, alto + (70 if k == 0 else 2)), giro, OSCURA if k == 0 else PIEDRA)
    # Torres gemelas que sostienen el anillo.
    for s in (-1, 1):
        p = Vector((x, y, 0)) + lado * s * (R + 12)
        ob.caja((p.x, p.y, z0 + 14), (18, 22, 74), giro, PIEDRA)
        ob.caja((p.x, p.y, z0 + 88), (21, 25, 4), giro, CLARA)
        ob.caja((p.x, p.y, z0 + 92), (14, 18, 16), giro, PIEDRA)
        ob.revolucion((p.x, p.y, z0 + 108), [(10.5, 0), (5, 14), (1.2, 26), (0.2, 36)], 8, PIZARRA)
        for piso in (34, 58):
            for u in (-1, 1):
                q = p + cara * 11.2 + lado * u * 4 + Vector((0, 0, z0 + piso))
                ob.cara((q - lado * 1.6, q + lado * 1.6, q + lado * 1.6 + Vector((0, 0, 8)), q + Vector((0, 0, 10.5)), q - lado * 1.6 + Vector((0, 0, 8))), HUECO, 0.5)

    def anillo(radio, grueso, color, alto=None, lados=8, n=96):
        puntos = [cen + (lado * math.cos(k / n * math.tau) + Vector((0, 0, 1)) * math.sin(k / n * math.tau)) * radio for k in range(n + 1)]
        ob.tubo(puntos, grueso, color, lados)

    anillo(R, 3.4, CLARA)
    anillo(R + 4.4, 0.9, PIEDRA)
    anillo(R - 5.2, 1.0, PIEDRA)
    anillo(R * 0.46, 1.5, CLARA)
    # Radios y marcas de las tres horas de la noche.
    for k in range(12):
        a = k / 12 * math.tau + 0.13
        d = lado * math.cos(a) + Vector((0, 0, 1)) * math.sin(a)
        ob.tubo([cen + d * (R * 0.46), cen + d * (R - 5)], 0.55, PIEDRA, 5)
    for a in (1.05, math.pi / 2, 2.09):
        d = lado * math.cos(a) + Vector((0, 0, 1)) * math.sin(a)
        ob.revolucion(tuple(cen + d * (R + 5.5) - Vector((0, 0, 2.6))), [(0.1, 0), (2.3, 2.6), (0.1, 5.2)], 6, ORO, luz=1.0)
    # Disco lunar en el centro y aguja detenida.
    # Disco de la luna con su sombra: una media luna que dice qué mide este reloj.
    n = 40
    ejeX, ejeZ = lado, Vector((0, 0, 1))
    disco = [cen + (ejeX * math.cos(k / n * math.tau) + ejeZ * math.sin(k / n * math.tau)) * (R * 0.42) for k in range(n)]
    ob.cara(disco, CLARA, 1.0)
    sombra = [cen + cara * 0.3 + (ejeX * (math.cos(k / n * math.tau) + 0.34) + ejeZ * (math.sin(k / n * math.tau) + 0.1)) * (R * 0.34) for k in range(n)]
    ob.cara(sombra, HUECO, 0.7)
    ob.tubo([cen + cara * 2.2, cen + cara * 2.2 + (lado * math.cos(2.2) + Vector((0, 0, 1)) * math.sin(2.2)) * (R - 8)], lambda t: 1.0 - 0.8 * t, ORO, 4)
    # Pesas que descienden hacia la marea: cuentan que el reloj mueve algo más abajo.
    for s in (-0.42, 0.42):
        q = cen + lado * s * R
        ob.tubo([q, q - Vector((0, 0, 48))], 0.3, OSCURA, 4)
        ob.revolucion(tuple(q - Vector((0, 0, 60))), [(0.3, 0), (3.2, 2), (3.2, 10), (0.3, 12)], 8, OSCURA)


# ---------------------------------------------------------------- Acueducto


def acueducto(ob):
    """Arcos sobre la orilla norte y este. Su repetición es la regla con la que el ojo mide la distancia."""
    z_top = 104.0
    theta0, theta1, n = math.radians(84), math.radians(14), 15
    previo = None
    for i in range(n + 1):
        t = i / n
        a = theta0 + (theta1 - theta0) * t
        x = L.CENTRO[0] + math.cos(a) * L.RADIOS[0] * 1.03
        y = L.CENTRO[1] + math.sin(a) * L.RADIOS[1] * 1.03
        p = Vector((x, y, 0))
        ob.caja((x, y, -46), (6, 8, z_top - 24 + 46), math.atan2(y - 70, x - 380), PIEDRA, base_oscura=0.7)
        if previo is not None and i not in (6, 10):  # dos tramos caídos
            q = previo
            d = (p - q)
            lado = Vector((-d.y, d.x, 0)).normalized() * 3.4
            m = 16
            for k in range(m):
                u0, u1 = k / m, (k + 1) / m
                def alto(u):
                    return z_top - 8 - 20 * (1 - max(0.0, 1 - (2 * u - 1) ** 2) ** 0.5)

                a0, a1 = q.lerp(p, u0), q.lerp(p, u1)
                b0, b1 = a0 + Vector((0, 0, alto(u0))), a1 + Vector((0, 0, alto(u1)))
                top0, top1 = a0 + Vector((0, 0, z_top)), a1 + Vector((0, 0, z_top))
                ob.cara((b0 + lado, b1 + lado, top1 + lado, top0 + lado), PIEDRA, 0.95)
                ob.cara((b1 - lado, b0 - lado, top0 - lado, top1 - lado), PIEDRA, 0.95)
                ob.cara((b0 - lado, b1 - lado, b1 + lado, b0 + lado), OSCURA, 0.4)
                ob.cara((top0 + lado, top1 + lado, top1 - lado, top0 - lado), CLARA, 1.0)
        previo = p


# ---------------------------------------------------------------- Villa


def casa(ob, x, y, z, giro, ancho, fondo, alto, rng):
    ob.caja((x, y, z - 8), (ancho, fondo, alto + 8), giro, CLARA if rng.random() < 0.45 else PIEDRA, base_oscura=0.5)
    c, s = math.cos(giro), math.sin(giro)

    def q(a, b, h):
        return Vector((x + a * c - b * s, y + a * s + b * c, z + alto + h))

    w, d, r = ancho / 2 + 0.5, fondo / 2 + 0.5, ancho * 0.62
    ob.cara((q(-w, -d, 0), q(w, -d, 0), q(0, -d, r)), PIEDRA, 0.9)
    ob.cara((q(w, d, 0), q(-w, d, 0), q(0, d, r)), PIEDRA, 0.9)
    ob.cara((q(w, -d, 0), q(w, d, 0), q(0, d, r), q(0, -d, r)), PIZARRA, 1.0)
    ob.cara((q(-w, d, 0), q(-w, -d, 0), q(0, -d, r), q(0, d, r)), PIZARRA, 1.0)
    # Ventana apuntada oscura en la fachada que da a la bahía.
    for a in ((-ancho * 0.22, ancho * 0.22) if ancho > 9 else (0,)):
        base = Vector((x + a * c + (fondo / 2 + 0.1) * s, y + a * s - (fondo / 2 + 0.1) * c, z + alto * 0.35))
        l = Vector((c, s, 0)) * 0.9
        ob.cara((base - l, base + l, base + l + Vector((0, 0, 2.6)), base + Vector((0, 0, 3.6)), base - l + Vector((0, 0, 2.6))), HUECO, 0.5)


VENTANAS = []


def villa(ob):
    rng = random.Random(7)
    cx, cy = L.RELOJ
    puestos = 0
    intentos = 0
    ocupados = []
    while puestos < 90 and intentos < 2400:
        intentos += 1
        a = rng.uniform(math.radians(40), math.radians(150))
        r = rng.uniform(1.0, 1.42)
        x = L.CENTRO[0] + math.cos(a) * L.RADIOS[0] * r
        y = L.CENTRO[1] + math.sin(a) * L.RADIOS[1] * r
        if abs(x - cx) < 80 and abs(y - cy) < 42:
            continue
        if math.hypot(x - cx, y - cy) > 215:
            continue
        z = terreno(x, y)
        if z < 22 or z > 150 or any(math.hypot(x - p, y - q) < 12 for p, q in ocupados):
            continue
        # Las calles quedan libres: se sortea igual, para que la villa aprobada no cambie.
        libre = T.lejos_de_caminos(x, y)
        ocupados.append((x, y))
        giro = math.atan2(y - L.CENTRO[1], x - L.CENTRO[0]) - math.pi / 2 + rng.uniform(-0.2, 0.2)
        medidas = (rng.uniform(8, 13), rng.uniform(8, 14), rng.uniform(6, 13))
        if libre:
            casa(ob, x, y, z, giro, *medidas, rng)
            c, s = math.cos(giro), math.sin(giro)
            a = -medidas[0] * 0.22 if medidas[0] > 9 else 0
            VENTANAS.append((x + a * c + (medidas[1] / 2 + 0.1) * s, z + medidas[2] * 0.35 + 1.6, y + a * s - (medidas[1] / 2 + 0.1) * c))
        else:
            rng.random()
        if rng.random() < 0.12 and libre:
            ob.caja((x + 5, y + 5, z - 6), (5, 5, 30), giro, PIEDRA)
            ob.revolucion((x + 5, y + 5, z + 24), [(4, 0), (0.2, 11)], 8, PIZARRA)
        puestos += 1
    print("ORILLA casas", puestos)


# ---------------------------------------------------------------- Primer plano


def barca(ob, x, y, z, giro, largo, ladeo, rota):
    """Casco de tablas con las cuadernas a la vista. rota: parte del casco que falta."""
    c, s = math.cos(giro), math.sin(giro)
    cl, sl = math.cos(ladeo), math.sin(ladeo)

    def q(u, v, w):
        v2, w2 = v * cl - w * sl, v * sl + w * cl
        return Vector((x + u * c - v2 * s, y + u * s + v2 * c, z + w2))

    n, m = 14, 6
    filas = []
    for i in range(n + 1):
        t = i / n
        u = (t - 0.5) * largo
        manga = largo * 0.17 * (math.sin(t * math.pi) ** 0.62)
        puntal = largo * 0.11 * (0.42 + 0.58 * math.sin(t * math.pi) ** 0.5)
        arrufo = largo * 0.05 * (2 * t - 1) ** 2
        filas.append([q(u, manga * math.cos(k / m * math.pi), arrufo - puntal * math.sin(k / m * math.pi) * 1.0 + puntal) for k in range(m + 1)])
    for i in range(n):
        for k in range(m):
            if i / n > 1 - rota and k < 3:
                continue
            col = MADERA_CLARA if (k % 2 == 0) else MADERA
            ob.cara((filas[i][k], filas[i + 1][k], filas[i + 1][k + 1], filas[i][k + 1]), col, 0.55 + 0.4 * (abs(k - 3) / 3))
    for i in range(1, n, 2):
        ob.tubo([filas[i][k] + Vector((0, 0, 0.05)) for k in range(m + 1)], 0.07, MADERA_CLARA, 4)
    # Mástil roto en las barcas grandes.
    if largo > 6.5:
        b = q(largo * 0.08, 0, largo * 0.05)
        ob.tubo([b, b + Vector((0.5, 0.3, largo * 0.55))], lambda t: 0.11 - 0.05 * t, MADERA_CLARA, 5)


def muelle(ob):
    """Postes que se adentran en las nubes y dirigen la mirada al faro."""
    rng = random.Random(3)
    p = Vector((22, -30, 0))
    fin = Vector((L.FARO[0], L.FARO[1], 0))
    d = (fin - p).normalized()
    lado = Vector((-d.y, d.x, 0))
    for k in range(26):
        q = p + d * (k * 6.5)
        for s in (-1, 1):
            b = q + lado * s * 1.9
            alto = rng.uniform(6.5, 10.5) * (1 if rng.random() > 0.22 else 0.55)
            inclina = Vector((rng.uniform(-0.25, 0.25), rng.uniform(-0.25, 0.25), 0))
            ob.tubo([b + Vector((0, 0, -9)), b + inclina + Vector((0, 0, alto))], 0.26, MADERA, 6, luz=0.8)
        if k < 12 and rng.random() < 0.72:
            for t in (-0.8, 0.0, 0.8):
                a = q + d * t - lado * 2.2 + Vector((0, 0, 5.2))
                b = q + d * t + lado * 2.2 + Vector((0, 0, 5.2 + rng.uniform(-0.15, 0.15)))
                ob.tubo([a, b], 0.14, MADERA_CLARA, 4, luz=0.9)


def hierbas(ob):
    rng = random.Random(11)
    # Matas en los dos flancos del encuadre: dejan libre el centro y hacen de marco.
    matas = []
    for cx, cy, r, n in ((-4, 22, 13, 90), (-12, 12, 8, 50), (6, -24, 11, 70), (-4, -15, 7, 40), (-14, 28, 12, 60), (16, 26, 8, 30)):
        for _ in range(n):
            a, q = rng.uniform(0, math.tau), r * rng.random() ** 0.6
            matas.append((cx + math.cos(a) * q, cy + math.sin(a) * q))
    for x, y in matas:
        z = terreno(x, y)
        for _ in range(12):
            a = rng.uniform(0, math.tau)
            alto = rng.uniform(0.3, 0.8)
            w = 0.03
            b = Vector((x + rng.uniform(-0.25, 0.25), y + rng.uniform(-0.25, 0.25), z - 0.05))
            l = Vector((math.cos(a), math.sin(a), 0)) * w
            viento = Vector((-0.5 + rng.uniform(-0.2, 0.2), 0.25 + rng.uniform(-0.2, 0.2), 0))
            medio = b + Vector((0, 0, alto * 0.6)) + viento * alto * 0.25
            cima = b + Vector((0, 0, alto)) + viento * alto
            col = (0.14, 0.19, 0.22) if rng.random() < 0.6 else (0.30, 0.33, 0.38)
            ob.cara((b - l, b + l, medio + l * 0.7, medio - l * 0.7), col, [0.5, 0.5, 0.8, 0.8])
            ob.cara((medio - l * 0.7, medio + l * 0.7, cima), col, [0.8, 0.8, 1.0])


def piedras(ob):
    rng = random.Random(23)
    for x, y, r in ((-6, 24, 5.0), (-13, 13, 2.8), (6, 30, 3.0), (3, -27, 3.4), (-7, -17, 2.0), (12, -34, 2.2), (-15, 34, 6.0), (20, 34, 2.0), (17, -15, 3.4), (22, -11, 1.5), (-36, -28, 7), (-52, -16, 10)):
        z = terreno(x, y)
        rad = lambda a, h: 1 + 0.18 * math.sin(a * 3 + r) + 0.12 * math.sin(a * 7 + h * 0.2)
        ob.revolucion((x, y, z - r * 0.3), [(r * 0.9, 0), (r, r * 0.3), (r * 0.8, r * 0.75), (r * 0.42, r * 1.1), (r * 0.05, r * 1.25)], 14, OSCURA, rad, luz=0.8)


def pisadas(ob):
    """Las huellas de la protagonista: vino andando desde donde despertó. Dirigen la mirada hacia ella y hacia el faro."""
    rng = random.Random(5)
    inicio, fin = Vector((-18.5, -1.5, 0)), Vector((-0.5, 1.0, 0))
    n = 15
    for i in range(n):
        t = i / (n - 1)
        q = inicio.lerp(fin, t) + Vector((0, 1.3 * math.sin(t * 2.6), 0))
        d = (fin - inicio).normalized()
        lado = Vector((-d.y, d.x, 0)) * (0.13 if i % 2 else -0.13)
        c = q + lado
        z = terreno(c.x, c.y) + 0.035
        g = math.atan2(d.y, d.x) + rng.uniform(-0.12, 0.12)
        anillo = [Vector((c.x + math.cos(g) * math.cos(a) * 0.15 - math.sin(g) * math.sin(a) * 0.075,
                          c.y + math.sin(g) * math.cos(a) * 0.15 + math.cos(g) * math.sin(a) * 0.075, z)) for a in np.linspace(0, math.tau, 10, endpoint=False)]
        ob.cara(anillo, (0.13, 0.14, 0.22), 0.55)


def arco_roto(ob):
    """Portal de los que llegaron: lo primero que vio cada alma. Enmarca la vista por la izquierda."""
    x, y = -30.0, 26.0
    z = terreno(x, y) - 0.5
    for s, alto in ((-1, 15.5), (1, 9.0)):
        ob.caja((x + s * 7.5 * 0.5, y + s * 7.5 * 0.86, z), (3.2, 3.2, alto), 1.05, PIEDRA)
    ob.tubo([Vector((x - 3.75, y - 6.45, z + 15.5 + k)) + Vector((k * 0.5, k * 0.86, 0)) * 1.4 for k in np.linspace(0, 2.2, 6)], 1.3, PIEDRA, 6)


def main():
    L.limpiar()
    ob = Obra()
    faro(ob)
    reloj(ob)
    acueducto(ob)
    ob.objeto("Bahia_Hitos")
    L.exportar("Bahia_Hitos")

    L.limpiar()
    ob = Obra()
    faro_luz(ob)
    ob.objeto("Faro_Luz")
    L.exportar("Faro_Luz")

    L.limpiar()
    anillo_armilar("Anillo_Mayor", 25.0, 0.42, 8)
    anillo_armilar("Anillo_Medio", 21.5, 0.32, 6)
    anillo_armilar("Anillo_Menor", 18.0, 0.26, 4)
    L.exportar("Faro_Corona")

    L.limpiar()
    ob = Obra()
    villa(ob)
    ob.objeto("Bahia_Villa")
    L.exportar("Bahia_Villa")
    with open(os.path.join(L.PROYECTO, "Assets", "03_Materials", "Orilla", "Ventanas.txt"), "w", encoding="utf-8") as f:
        f.write("\n".join("%.1f %.1f %.1f" % v for v in VENTANAS))

    L.limpiar()
    ob = Obra()
    for args in ((1, -14, terreno(1, -14) + 0.1, 2.5, 7.8, 0.28, 0.0), (0, 13, terreno(0, 13) + 0.1, 0.9, 6.0, -0.2, 0.32), (15, 19, terreno(15, 19) + 0.05, 1.5, 7.0, 0.42, 0.18),
                 (-12, -19, terreno(-12, -19) + 0.1, 3.0, 5.2, 0.12, 0.0), (28, -16, terreno(28, -16), 2.9, 6.4, -0.32, 0.4), (-16, 19, terreno(-16, 19) + 0.1, 0.4, 5.6, 0.2, 0.0), (33, 28, terreno(33, 28), 1.1, 8.2, 0.5, 0.0), (11, -10, terreno(11, -10) + 0.05, 2.2, 6.6, 0.34, 0.24)):
        barca(ob, *args)
    muelle(ob)
    hierbas(ob)
    piedras(ob)
    arco_roto(ob)
    pisadas(ob)
    ob.objeto("Orilla_Primer_Plano")
    L.exportar("Orilla_Primer_Plano")


if __name__ == "__main__":
    main()
