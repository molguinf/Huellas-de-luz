"""Módulo 01: cuerpo base de la protagonista.

Construye el cuerpo por secciones, con quads y bucles a ambos lados de cada articulación. Una sola malla:
la topología une brazos y piernas sin costuras, así que no hizo falta separarla en piezas.

Uso:
    blender -b --python Tools/Blender/Protagonista/modulo_01_cuerpo_base.py -- [--reemplazar]
También se puede abrir en la pestaña Scripting de Blender, en un archivo nuevo, y pulsar Ejecutar.
"""
import math
import os
import sys

import bpy
from mathutils import Quaternion, Vector

try:
    CARPETA = os.path.dirname(os.path.abspath(__file__))
except NameError:
    CARPETA = os.path.dirname(bpy.context.space_data.text.filepath)
if not os.path.isfile(os.path.join(CARPETA, "prota_lib.py")):
    CARPETA = os.path.dirname(bpy.context.space_data.text.filepath)
sys.path.insert(0, CARPETA)

import prota_lib as L  # noqa: E402
import prota_medidas as M  # noqa: E402

ARCHIVO = "Protagonista_M01_CuerpoBase.blend"
EJE_X, EJE_Z = Vector((1, 0, 0)), Vector((0, 0, 1))

# Datos para el rig: centros de cada dedo y vértices por zona. No alteran la malla.
DEDOS_CENTROS = {}
ZONAS = {}


class Malla:
    def __init__(self):
        self.v = []
        self.f = []

    def vert(self, p):
        self.v.append(Vector(p))
        return len(self.v) - 1

    def anillo(self, puntos):
        return [self.vert(p) for p in puntos]

    def puente(self, a, b, saltar=()):
        """Une dos anillos cerrados del mismo tamaño. saltar lista los tramos que quedan abiertos."""
        n = len(a)
        for i in range(n):
            if i not in saltar:
                j = (i + 1) % n
                self.f.append((a[i], a[j], b[j], b[i]))


def superelipse(angulo, exponente):
    """Seno y coseno de una sección entre elipse y rectángulo."""
    s, c = math.sin(angulo), math.cos(angulo)
    e = 2.0 / exponente
    return math.copysign(abs(s) ** e, s), math.copysign(abs(c) ** e, c)


def punto_torso(fila, columna):
    _, z, cy, ancho, frente, espalda = fila
    s, c = superelipse(columna / (M.COLUMNAS_TORSO - 1) * math.pi, M.EXPONENTE_TORSO)
    x = 0.0 if columna in (0, M.COLUMNAS_TORSO - 1) else ancho * s
    y = cy - (frente if c > 0 else espalda) * c
    return (x, y, z)


def construir_torso(m):
    """Filas de media sección de la pelvis a la coronilla, con el hueco del hombro abierto."""
    filas = M.FILAS_TORSO
    t = []
    for i, fila in enumerate(filas):
        puntos = [list(punto_torso(fila, c)) for c in range(M.COLUMNAS_TORSO)]
        if i == 0:
            for c, p in enumerate(puntos):
                lateral = abs(c - 4) / 4.0
                p[2] += M.CAIDA_INGLE * (0.5 - lateral) * 2.0
        t.append(m.anillo(puntos))

    nombres = [f[0] for f in filas]
    a0, a1 = nombres.index(M.FILA_AXILA), nombres.index(M.FILA_HOMBRO_ALTO)
    c0, c1 = M.COLUMNAS_HOMBRO
    for r in range(len(t) - 1):
        for c in range(M.COLUMNAS_TORSO - 1):
            if a0 <= r < a1 and c0 <= c < c1:
                continue
            m.f.append((t[r][c], t[r][c + 1], t[r + 1][c + 1], t[r + 1][c]))

    # Coronilla en quads: una línea central y cinco caras por lado.
    v = t[-1]
    y0, y1 = m.v[v[0]].y, m.v[v[8]].y
    z = M.Z_CORONILLA
    c = [m.vert((0.0, y0 + (y1 - y0) * k, z - caida)) for k, caida in ((0.25, 0.005), (0.5, 0.0), (0.75, 0.005))]
    m.f += [(v[0], v[1], v[2], c[0]), (c[0], v[2], v[3], c[1]), (c[1], v[3], v[4], v[5]),
            (c[1], v[5], v[6], c[2]), (c[2], v[6], v[7], v[8])]

    contorno = ([t[a0][c] for c in range(c0, c1 + 1)]
                + [t[r][c1] for r in range(a0 + 1, a1)]
                + [t[a1][c] for c in range(c1, c0 - 1, -1)]
                + [t[r][c0] for r in range(a1 - 1, a0, -1)])
    return t, contorno


def rotar_marco(u, f, eje, grados):
    q = Quaternion(eje, math.radians(grados))
    return q @ u, q @ f


def seccion_palma(centro, u, f, ancho, grosor):
    """Anillo de 10 vértices: los índices 4-8 forman el dorso y 3, 2, 1, 0, 9 la palma."""
    puntos = [None] * 10
    for j in range(5):
        desplazamiento = f * (ancho * (1.0 - j / 2.0))
        puntos[4 + j] = centro + desplazamiento + u * grosor
        puntos[(3 - j) % 10] = centro + desplazamiento - u * grosor
    return puntos


def construir_dedo(m, raiz, origen, direccion, u, f, longitud, radio, orden=((1, 1), (1, -1), (-1, -1), (-1, 1)), curva=None, nombre=""):
    """Prolonga un anillo de 4 vértices, con dos bucles por nudillo.

    El anillo se construye perpendicular a la dirección del dedo; orden lo hace coincidir con los vértices de la raíz.
    curva es (eje, grados) por nudillo; por defecto el dedo se flexiona hacia la palma.
    """
    d = direccion.copy()
    arriba = (u - d * u.dot(d)).normalized()
    lado = (f - d * f.dot(d) - arriba * f.dot(arriba)).normalized()
    anterior, posicion, t_previo = raiz, origen.copy(), 0.0
    centros = [origen.copy()]
    inicio = len(m.v)
    for i, t in enumerate(M.TRAMOS_DEDO):
        if i in (2, 4):
            eje, grados = curva or (lado, -M.CURVA_DEDO * 2.0)
            q = Quaternion(eje, math.radians(grados))
            d, arriba, lado = (q @ d).normalized(), (q @ arriba).normalized(), (q @ lado).normalized()
        posicion = posicion + d * longitud * (t - t_previo)
        t_previo = t
        r = radio * (1.0 - 0.28 * t) * (0.6 if t == 1.0 else 1.0)
        anillo = m.anillo([posicion + arriba * (r * a) + lado * (r * b) for a, b in orden])
        m.puente(anterior, anillo)
        anterior = anillo
        centros.append(posicion.copy())
    m.f.append(tuple(anterior))
    if nombre:
        DEDOS_CENTROS[nombre] = centros
        ZONAS[nombre] = [m.v[i].copy() for i in range(inicio, len(m.v))]


def construir_brazo(m, contorno):
    d = Vector(M.direccion_brazo())
    giro_total = EJE_X.rotation_difference(d)
    hombro = Vector(M.HOMBRO)

    centro = sum((m.v[i] for i in contorno), Vector()) / len(contorno)
    angulos = []
    for i in contorno:
        o = m.v[i] - centro
        a = math.atan2(o.y, -o.z)
        while angulos and a < angulos[-1]:
            a += math.tau
        angulos.append(a)
    uniforme = [math.radians(-36.0 + 36.0 * k) for k in range(10)]

    def anillo(c, u, f, alto, fondo, redondez=1.0):
        puntos = []
        for k in range(10):
            a = angulos[k] + (uniforme[k] - angulos[k]) * redondez
            puntos.append(c + u * (-alto * math.cos(a)) + f * (fondo * math.sin(a)))
        return puntos

    # Curva de Bézier: sale del torso en horizontal y llega tangente a la dirección del brazo, sin retroceder.
    fin = hombro + d * M.ARRANQUE_FIN
    control = fin - d * ((centro.z - fin.z) / -d.z)
    anterior = contorno
    for s, alto, fondo, redondez in M.ARRANQUE_BRAZO:
        c = centro * (1 - s) ** 2 + control * (2 * s * (1 - s)) + fin * s ** 2
        tangente = ((control - centro) * (1 - s) + (fin - control) * s).normalized()
        q = EJE_X.rotation_difference(tangente)
        u = q @ EJE_Z
        f = u.cross(tangente)
        nuevo = m.anillo(anillo(c, u, f, alto, fondo, redondez))
        m.puente(anterior, nuevo)
        anterior = nuevo

    u0 = giro_total @ EJE_Z
    f0 = u0.cross(d)
    codo = M.LONGITUD_BRAZO
    muneca = M.LONGITUD_BRAZO + M.LONGITUD_ANTEBRAZO

    def marco(t):
        k = min(1.0, max(0.0, (t - codo) / (muneca - codo)))
        return rotar_marco(u0, f0, d, -M.GIRO_MANO * k)

    for t, alto, fondo in M.SECCIONES_BRAZO:
        u, f = marco(t)
        nuevo = m.anillo(anillo(hombro + d * t, u, f, alto, fondo))
        m.puente(anterior, nuevo)
        anterior = nuevo

    # Palma. El tramo 8 (borde del pulgar) entre las dos primeras secciones queda abierto para el pulgar.
    u, f = marco(muneca)
    secciones = []
    for i, (t, ancho, grosor) in enumerate(M.SECCIONES_PALMA):
        nuevo = m.anillo(seccion_palma(hombro + d * t, u, f, ancho, grosor))
        m.puente(anterior, nuevo, saltar=(8,) if i == 1 else ())
        anterior = nuevo
        secciones.append(nuevo)

    final = secciones[-1]
    dorso = [final[4 + j] for j in range(5)]
    palma = [final[(3 - j) % 10] for j in range(5)]
    for j, (longitud, abertura, radio) in enumerate(M.DEDOS):
        raiz = [dorso[j], dorso[j + 1], palma[j + 1], palma[j]]
        origen = sum((m.v[i] for i in raiz), Vector()) / 4.0
        direccion = (Quaternion(u, math.radians(abertura)) @ d).normalized()
        construir_dedo(m, raiz, origen, direccion, u, f, longitud, radio, nombre=("Little", "Ring", "Middle", "Index")[j])

    a, b = secciones[0], secciones[1]
    raiz = [a[8], a[9], b[9], b[8]]
    longitud, abertura, radio = M.PULGAR
    origen = sum((m.v[i] for i in raiz), Vector()) / 4.0
    direccion = (Quaternion(u, math.radians(abertura)) @ d - u * 0.18).normalized()
    # La raíz del pulgar va del lado de la muñeca al de los dedos: su "lado" apunta hacia la muñeca.
    construir_dedo(m, raiz, origen, direccion, u, -d, longitud, radio, orden=((1, 1), (-1, 1), (-1, -1), (1, -1)),
                   curva=(u, M.CURVA_PULGAR), nombre="Thumb")


def construir_pierna(m, t):
    """La base de la pelvis y la arista central de la ingle forman el primer anillo de la pierna."""
    anterior = list(t[0])
    n = len(anterior)
    for z, cx, cy, ancho, frente, espalda, inclinacion, giro in M.SECCIONES_PIERNA:
        puntos = []
        g = math.radians(giro)
        for k in range(n):
            a = math.radians((k - 4) * 40.0)
            s, c = math.sin(a), math.cos(a)
            x = ancho * c
            y = (frente if s < 0 else espalda) * s
            puntos.append((cx + x * math.cos(g) + y * math.sin(g), cy - x * math.sin(g) + y * math.cos(g), z + inclinacion * c))
        nuevo = m.anillo(puntos)
        m.puente(anterior, nuevo)
        anterior = nuevo

    centro = sum((m.v[i] for i in anterior), Vector()) / n
    polo = m.vert(centro)
    for k in range(n):
        m.f.append((anterior[k], anterior[(k + 1) % n], polo))


def crear_cuerpo(col):
    m = Malla()
    t, contorno = construir_torso(m)
    n_torso = len(m.v)
    construir_brazo(m, contorno)
    n_brazo = len(m.v)
    construir_pierna(m, t)
    ZONAS["brazo"] = [v.copy() for v in m.v[n_torso:n_brazo]]
    ZONAS["pierna"] = [v.copy() for v in m.v[n_brazo:]]
    objeto = L.malla_a_objeto("Prota_Cuerpo", m.v, m.f, col)

    espejo = objeto.modifiers.new("Simetria", "MIRROR")
    espejo.use_axis = (True, False, False)
    espejo.use_clip = True
    espejo.use_mirror_merge = True
    espejo.merge_threshold = 0.0005
    suavizado = objeto.modifiers.new("Suavizado", "SUBSURF")
    suavizado.levels = 1
    suavizado.render_levels = 2
    return objeto


def crear_guias(col):
    """Divisiones de cabeza, cápsula del juego y puntos de articulación. No se renderizan."""
    vertices, aristas = [], []
    for i in range(7):
        z = M.ALTURA_CABEZA * i
        vertices += [(-0.45, 0.0, z), (0.45, 0.0, z)]
        aristas.append((2 * i, 2 * i + 1))
    malla = bpy.data.meshes.new("Guia_Seis_Cabezas")
    malla.from_pydata(vertices, aristas, [])
    guia = bpy.data.objects.new("Guia_Seis_Cabezas", malla)
    guia.hide_render = True
    col.objects.link(guia)

    n = 24
    vertices, aristas = [], []
    for k, z in enumerate((0.0, 1.8)):
        for i in range(n):
            a = i / n * math.tau
            vertices.append((math.cos(a) * 0.35, math.sin(a) * 0.35, z))
            aristas.append((k * n + i, k * n + (i + 1) % n))
    aristas += [(i, n + i) for i in range(0, n, 6)]
    malla = bpy.data.meshes.new("Guia_Capsula_Juego")
    malla.from_pydata(vertices, aristas, [])
    capsula = bpy.data.objects.new("Guia_Capsula_Juego", malla)
    capsula.hide_render = True
    col.objects.link(capsula)

    for nombre, posicion in M.articulaciones().items():
        e = bpy.data.objects.new("Guia_Art_" + nombre, None)
        e.empty_display_type = "SPHERE"
        e.empty_display_size = 0.018
        e.location = posicion
        col.objects.link(e)


def imagen_de_referencia(nombre_objeto, archivo, col, alto, posicion, opacidad):
    imagen = bpy.data.images.load(os.path.join(L.DIR_REFERENCIAS, archivo), check_existing=True)
    imagen.pack()
    e = bpy.data.objects.new(nombre_objeto, None)
    e.empty_display_type = "IMAGE"
    e.data = imagen
    e.empty_display_size = alto
    e.empty_image_offset = (-0.5, 0.0)
    e.use_empty_image_alpha = True
    e.color[3] = opacidad
    e.rotation_euler = (math.pi / 2, 0.0, 0.0)
    e.location = posicion
    e.hide_select = True
    col.objects.link(e)
    return e


def crear_referencias(col):
    """La pose A queda detrás del modelo, alineada en mentón y suela. Las imágenes van dentro del .blend."""
    metros_por_pixel = M.Z_MENTON / (M.REF_PIXEL_SUELA - M.REF_PIXEL_MENTON)
    imagen = bpy.data.images.load(os.path.join(L.DIR_REFERENCIAS, M.REF_POSE_A), check_existing=True)
    ancho, alto = imagen.size
    alto_m = max(ancho, alto) * metros_por_pixel
    base = -(alto - M.REF_PIXEL_SUELA) * metros_por_pixel
    imagen_de_referencia("Ref_Pose_A_Frente", M.REF_POSE_A, col, alto_m, (0.0, 0.6, base), 0.55)
    imagen_de_referencia("Ref_Hoja_Personaje", M.REF_HOJA, col, 2.6, (2.6, 0.6, 0.0), 1.0)


def main():
    L.comprobar_version()
    L.comprobar_referencias(M.REF_POSE_A, M.REF_HOJA)
    reemplazar = "--reemplazar" in L.argumentos()
    ruta = os.path.join(L.DIR_BLEND, ARCHIVO)
    if os.path.exists(ruta) and not reemplazar:
        raise FileExistsError(f"{ruta} ya existe. Para regenerarlo pasa --reemplazar.")

    L.preparar_escena()
    bpy.context.scene.unit_settings.system = "METRIC"
    bpy.context.scene.unit_settings.scale_length = 1.0
    crear_referencias(L.coleccion("PROTA_Referencias"))
    crear_guias(L.coleccion("PROTA_Medidas"))
    cuerpo = crear_cuerpo(L.coleccion("PROTA_Cuerpo"))
    print(f"PROTA cuerpo: {len(cuerpo.data.vertices)} vértices y {len(cuerpo.data.polygons)} caras en medio cuerpo")
    L.guardar_blend(ARCHIVO, reemplazar)


if __name__ == "__main__":
    main()
