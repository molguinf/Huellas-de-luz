"""Cabello esculpido: mechones gruesos que se funden en una sola masa de nube.

Los mechones son tubos cerrados y solapados. Un remallado por vóxeles los une, el suavizado redondea las uniones
y solo los mechones de la capa baja dejan una punta libre, rizada. El resultado se guarda como malla normal.
"""
import math
import random

import bmesh
import bpy
from mathutils import Vector

from prota_geo import Pieza, suave

CENTRO = Vector((0.0, -0.012, 1.530))
RADIOS = Vector((0.115, 0.126, 0.146))
VOXEL = 0.0042
CARAS = 11000
Z_ALTO, Z_BAJO = 1.70, 1.36


def punto_craneo(az, el, extra=1.0):
    """az 0 delante (-Y), positivo hacia la izquierda. el 90 en la coronilla."""
    a, e = math.radians(az), math.radians(el)
    return CENTRO + Vector((math.sin(a) * math.cos(e) * RADIOS.x, -math.cos(a) * math.cos(e) * RADIOS.y, math.sin(e) * RADIOS.z)) * extra


def catmull(puntos, n):
    """Curva suave que pasa por todos los puntos."""
    q = [puntos[0] * 2 - puntos[1]] + list(puntos) + [puntos[-1] * 2 - puntos[-2]]
    salida = []
    tramos = len(puntos) - 1
    for k in range(n + 1):
        x = k / n * tramos
        i = min(int(x), tramos - 1)
        t = x - i
        a, b, c, d = q[i], q[i + 1], q[i + 2], q[i + 3]
        salida.append(((b * 2) + (c - a) * t + (a * 2 - b * 5 + c * 4 - d) * t * t + (b * 3 - a - c * 3 + d) * t ** 3) * 0.5)
    return salida


def tubo_mechon(p, puntos, ancho, grueso, lado, perfil, secciones=18, lados=8):
    """Tubo elíptico cerrado sobre la curva. perfil(t) escala la sección."""
    centros = catmull([Vector(q) for q in puntos], secciones)

    def seccion(i, tangente):
        f = perfil(i / secciones)
        ancho_eje = (lado - tangente * lado.dot(tangente)).normalized()
        normal = tangente.cross(ancho_eje).normalized()
        return ancho_eje * (ancho * f), normal * (grueso * f)

    p.tubo(centros, seccion, lados, tapas=True)


def perfil_lobulo(t):
    """Nace fino, engorda como una nube y se afina con suavidad."""
    return (0.62 + 0.38 * suave(0.0, 0.28, t)) * (1.0 - suave(0.52, 1.0, t)) ** 0.75 + 0.03


def mechon(p, az, el, radio, z_fin, ancho, rizo=0.0, barrido=0.0):
    """De la raíz baja por el cráneo, sigue la cúpula y acaba en una ola hacia fuera y arriba."""
    a = math.radians(az)
    d = Vector((math.sin(a), -math.cos(a), 0.0))
    t = Vector((math.cos(a), math.sin(a), 0.0))
    raiz = punto_craneo(az, el, 0.92)
    cuerpo = CENTRO * Vector((1, 1, 0))
    altura = raiz.z - z_fin

    def en(fr, ra, dz, ba=0.0):
        return cuerpo + d * ra + t * ba + Vector((0, 0, fr + dz))

    p1 = en(raiz.z, radio * 0.70 + 0.03, altura * -0.02 + 0.012, barrido * 0.2)
    p2 = en(raiz.z, radio * 0.90, -altura * 0.42, barrido * 0.55)
    p3 = en(z_fin, radio, 0.012, barrido)
    if rizo > 0:
        # La punta sale y se levanta: es lo que da el aire de las puntas del concepto.
        p4 = en(z_fin, radio + rizo * 0.85, -0.004, barrido * 1.25)
        p5 = en(z_fin, radio + rizo * 1.5, rizo * 0.72, barrido * 1.45)
        puntos = (raiz, p1, p2, p3, p4, p5)
    else:
        # Las capas altas se hunden en la masa: no dejan puntas sueltas.
        puntos = (raiz, p1, p2, p3, en(z_fin, radio * 0.82, -0.03, barrido * 1.1))
    tubo_mechon(p, puntos, ancho, ancho * 0.56, t + Vector((0, 0, 0.2)), perfil_lobulo)


def flequillo(p, signo, az, el, x_fin, z_fin, y_fin, ancho, rizo):
    """Cortina desde la raya central que rodea el rostro; la punta se abre hacia la mejilla."""
    raiz = punto_craneo(az * signo, el, 0.95)
    salida = punto_craneo((az + 16) * signo, el - 12, 1.13)
    medio = Vector(((x_fin - 0.012) * signo, y_fin - 0.012, (salida.z + z_fin) * 0.5 + 0.012))
    bajo = Vector((x_fin * signo, y_fin, z_fin + 0.01))
    punta = Vector(((x_fin + rizo) * signo, y_fin + 0.012, z_fin + rizo * 0.42))
    tubo_mechon(p, (raiz, salida, medio, bajo, punta), ancho, ancho * 0.5, Vector((1, 0.35, 0.6)), perfil_lobulo)


def mechon_alto(p):
    """Rasgo de la silueta: tallo fino que sube de la coronilla y se abre en una hoja curvada."""
    puntos = (Vector((0.002, -0.020, 1.640)), Vector((0.012, -0.022, 1.715)), Vector((0.046, -0.024, 1.778)), Vector((0.052, -0.024, 1.838)),
              Vector((0.008, -0.024, 1.864)), Vector((-0.052, -0.024, 1.836)))

    def perfil(t):
        return 0.30 + 0.72 * suave(0.28, 0.72, t) * (1.0 - suave(0.74, 1.0, t) ** 1.4)

    tubo_mechon(p, puntos, 0.036, 0.012, Vector((1, 0, 0.5)), perfil, secciones=24)


def relleno(p):
    """Volumen interior cerrado: evita huecos entre mechones sin asomar por delante del rostro."""
    for centro, ejes in (((0.0, 0.034, 1.552), (0.126, 0.135, 0.128)), ((0.0, 0.070, 1.470), (0.150, 0.100, 0.082))):
        filas = []
        for j in range(1, 12):
            a = j / 12 * math.pi
            filas.append([Vector(centro) + Vector((ejes[0] * math.sin(a) * math.cos(i / 20 * math.tau), ejes[1] * math.sin(a) * math.sin(i / 20 * math.tau), ejes[2] * math.cos(a)))
                          for i in range(20)])
        ids = p.rejilla(filas, cerrada=True)
        p.tapa(list(reversed(ids[0])))
        p.tapa(ids[-1])


def radio_nube(az):
    """Más ancho a los lados que detrás: en el concepto la melena se abre en campana."""
    lateral = abs(math.sin(math.radians(az)))
    return 0.158 + 0.066 * lateral ** 1.4


def mechones(p):
    rng = random.Random(41)
    # Capa alta y media: el cuerpo de la nube, sin puntas.
    for az in range(46, 316, 24):
        a = az + rng.uniform(-5, 5)
        mechon(p, a, rng.uniform(70, 80), radio_nube(a) * 0.80, rng.uniform(1.525, 1.555), 0.072, barrido=rng.uniform(-0.03, 0.03))
    for az in range(50, 312, 20):
        a = az + rng.uniform(-4, 4)
        mechon(p, a, rng.uniform(46, 58), radio_nube(a) * 0.95, rng.uniform(1.445, 1.485), 0.070, barrido=rng.uniform(-0.04, 0.04))
    # Capa baja: olas con punta rizada. Se alternan largas y cortas para que el contorno no sea un serrucho.
    for k, az in enumerate(range(54, 310, 21)):
        a = az + rng.uniform(-4, 4)
        largo = k % 2 == 0
        lateral = abs(math.sin(math.radians(a)))
        z = (1.385 if largo else 1.425) + rng.uniform(-0.008, 0.008) + 0.012 * (1 - lateral)
        rizo = (0.052 if largo else 0.032) * (0.62 + 0.38 * lateral) + rng.uniform(0.0, 0.008)
        sentido = 1.0 if math.sin(math.radians(a)) > 0 else -1.0
        mechon(p, a, rng.uniform(28, 38), radio_nube(a) * (1.0 if largo else 0.95), z, 0.060, rizo, barrido=sentido * rng.uniform(0.0, 0.05))


def remallar(objeto):
    """Une los tubos en una superficie continua, la suaviza y la deja en un número razonable de caras."""
    voxel = objeto.modifiers.new("Union", "REMESH")
    voxel.mode = "VOXEL"
    voxel.voxel_size = VOXEL
    suavizado = objeto.modifiers.new("Suave", "SMOOTH")
    suavizado.factor = 0.6
    suavizado.iterations = 12
    bpy.context.view_layer.update()
    grafo = bpy.context.evaluated_depsgraph_get()
    malla = bpy.data.meshes.new_from_object(objeto.evaluated_get(grafo))
    caras = len(malla.polygons)
    objeto.modifiers.clear()
    vieja = objeto.data
    objeto.data = malla
    bpy.data.meshes.remove(vieja)

    reductor = objeto.modifiers.new("Reduce", "DECIMATE")
    reductor.ratio = min(1.0, CARAS / caras)
    bpy.context.view_layer.update()
    grafo = bpy.context.evaluated_depsgraph_get()
    malla = bpy.data.meshes.new_from_object(objeto.evaluated_get(grafo))
    objeto.modifiers.clear()
    vieja = objeto.data
    objeto.data = malla
    malla.name = objeto.name
    bpy.data.meshes.remove(vieja)


def mapear_uv(objeto):
    """V sigue la altura: raíz perlada arriba y puntas cálidas abajo. U rodea la cabeza."""
    bm = bmesh.new()
    bm.from_mesh(objeto.data)
    capa = bm.loops.layers.uv.verify()
    for cara in bm.faces:
        cara.smooth = True
        for bucle in cara.loops:
            q = bucle.vert.co
            u = (math.atan2(q.x, -q.y - 0.012) / math.tau) % 1.0
            bucle[capa].uv = (u, min(1.0, max(0.0, (q.z - Z_BAJO) / (Z_ALTO - Z_BAJO))))
    bm.to_mesh(objeto.data)
    bm.free()


def cabello(col, material):
    p = Pieza()
    relleno(p)
    mechones(p)
    for signo in (1.0, -1.0):
        flequillo(p, signo, 3, 84, 0.078, 1.545, -0.118, 0.054, 0.012)
        flequillo(p, signo, 10, 80, 0.122, 1.462, -0.086, 0.056, 0.020)
        flequillo(p, signo, 22, 74, 0.150, 1.392, -0.058, 0.056, 0.042)
        flequillo(p, signo, 36, 66, 0.178, 1.408, -0.030, 0.058, 0.050)
    mechon_alto(p)
    objeto = p.objeto("Prota_Cabello", col, [material])
    remallar(objeto)
    mapear_uv(objeto)
    return objeto
