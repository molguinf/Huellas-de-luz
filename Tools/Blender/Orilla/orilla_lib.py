"""Base común de la prueba de la Orilla: medidas de la bahía, ruido y exportación.

Convención: +X este, +Y norte, Z arriba, en metros. La protagonista despierta en el origen.
"""
import math
import os

import bpy
import numpy as np

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
PROYECTO = os.environ.get("HUELLAS_PROYECTO", RAIZ)  # permite generar en otra copia del proyecto
SALIDA = os.path.join(PROYECTO, "Assets", "04_Models", "Orilla")

CENTRO = np.array((380.0, 70.0))      # centro de la bahía
RADIOS = np.array((345.0, 235.0))     # orilla interior
FARO = (722.0, -58.0)                 # eje del faro
Z_CABO = 112.0                        # altura del cabo del faro
RELOJ = (352.0, 318.0)                # terraza del gran reloj
Z_RELOJ = 88.0
AZ_SOL, EL_SOL = 112.0, 11.0          # el horneado usa un sol algo más alto que el del cielo para modelar las formas

BASALTO = np.array((0.075, 0.095, 0.17))
PIEDRA = np.array((0.17, 0.20, 0.31))
PIEDRA_CLARA = np.array((0.34, 0.37, 0.50))
MUSGO = np.array((0.13, 0.20, 0.20))
ARENA = np.array((0.27, 0.285, 0.38))
MARFIL = np.array((0.86, 0.84, 0.86))


_TABLAS = {}


def sol():
    a, e = math.radians(AZ_SOL), math.radians(EL_SOL)
    return np.array((math.sin(a) * math.cos(e), math.cos(a) * math.cos(e), math.sin(e)))


def ruido(x, y, escala, semilla):
    """Ruido de valor suave, evaluable en cualquier punto."""
    tabla = _TABLAS.get(semilla)
    if tabla is None:
        tabla = _TABLAS[semilla] = np.random.default_rng(semilla).random((256, 256))
    u, v = x / escala, y / escala
    i, j = np.floor(u).astype(np.int64), np.floor(v).astype(np.int64)
    fu, fv = u - i, v - j
    fu, fv = fu * fu * (3 - 2 * fu), fv * fv * (3 - 2 * fv)

    def t(a, b):
        return tabla[(i + a) & 255, (j + b) & 255]

    return (t(0, 0) * (1 - fu) + t(1, 0) * fu) * (1 - fv) + (t(0, 1) * (1 - fu) + t(1, 1) * fu) * fv


def fbm(x, y, escala, semilla, octavas=5, ganancia=0.5):
    total, amp, norma = 0.0, 1.0, 0.0
    for o in range(octavas):
        total = total + amp * ruido(x, y, escala / 2 ** o, semilla + o * 17)
        norma += amp
        amp *= ganancia
    return total / norma


def crestas(x, y, escala, semilla, octavas=5):
    """Ruido de crestas: da barrancos y aristas en los acantilados."""
    total, amp, norma = 0.0, 1.0, 0.0
    for o in range(octavas):
        n = ruido(x, y, escala / 2 ** o, semilla + o * 31)
        total = total + amp * (1 - np.abs(2 * n - 1))
        norma += amp
        amp *= 0.5
    return total / norma


def suave(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def limpiar():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o)
    for m in list(bpy.data.meshes):
        bpy.data.meshes.remove(m)


def malla_color(nombre, verts, caras, colores):
    """verts (n,3), caras (m,k) o lista, colores (n,4). Devuelve el objeto enlazado a la escena."""
    m = bpy.data.meshes.new(nombre)
    m.from_pydata(verts.tolist() if hasattr(verts, "tolist") else verts, [], caras.tolist() if hasattr(caras, "tolist") else caras)
    capa = m.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
    capa.data.foreach_set("color", np.asarray(colores, dtype=np.float32).ravel())
    m.polygons.foreach_set("use_smooth", [True] * len(m.polygons))
    m.update()
    o = bpy.data.objects.new(nombre, m)
    bpy.context.scene.collection.objects.link(o)
    return o


def exportar(nombre):
    os.makedirs(SALIDA, exist_ok=True)
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(SALIDA, nombre + ".fbx"), use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH", "EMPTY"}, mesh_smooth_type="FACE",
        use_mesh_modifiers=True, colors_type="LINEAR", add_leaf_bones=False, bake_anim=False, path_mode="AUTO")
    print("ORILLA", nombre, sum(len(o.data.polygons) for o in bpy.data.objects if o.type == "MESH"), "caras")
