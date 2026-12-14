"""Base común de los modelos de El Rescoldo: ruido, una obra que acumula piezas y la exportación a Unity.

Convención: +X este, +Y norte, Z arriba, en metros. Los modelos salen a Assets/04_Models/Rescoldo.
Cada vértice lleva: color (rgb), visibilidad horneada (alfa del color) y, en la segunda capa UV, la emisión (u).
"""
import math
import os

import bpy
import numpy as np

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
PROYECTO = os.environ.get("HUELLAS_PROYECTO", RAIZ)
SALIDA = os.path.join(PROYECTO, "Assets", "04_Models", "Rescoldo")

# Paleta del documento de diseño (§10), pasada a lineal y ajustada para color de vértice.
CARBON = np.array((0.050, 0.042, 0.062))      # #1d1a22: pared, sombra
CARBON_CLARO = np.array((0.090, 0.078, 0.105))
CENIZA = np.array((0.46, 0.43, 0.41))         # #bdb6b0: suelo y ceniza
CENIZA_OSCURA = np.array((0.20, 0.185, 0.19))
CIRUELA = np.array((0.105, 0.060, 0.135))     # #3b2a4a
BRASA = np.array((0.75, 0.16, 0.035))         # #e0662f: solo grietas, fragua y escalón roto
AMBAR = np.array((0.89, 0.44, 0.15))          # #f2b26b
BRONCE = np.array((0.16, 0.10, 0.055))
HIERRO = np.array((0.055, 0.048, 0.05))
OBSIDIANA = np.array((0.025, 0.022, 0.035))
ESCORIA = np.array((0.07, 0.058, 0.062))

_TABLAS = {}


def ruido(x, y, escala, semilla):
    tabla = _TABLAS.get(semilla)
    if tabla is None:
        tabla = _TABLAS[semilla] = np.random.default_rng(semilla).random((256, 256))
    u, v = np.asarray(x, float) / escala, np.asarray(y, float) / escala
    i, j = np.floor(u).astype(np.int64), np.floor(v).astype(np.int64)
    fu, fv = u - i, v - j
    fu, fv = fu * fu * (3 - 2 * fu), fv * fv * (3 - 2 * fv)

    def t(a, b):
        return tabla[(i + a) & 255, (j + b) & 255]

    return (t(0, 0) * (1 - fu) + t(1, 0) * fu) * (1 - fv) + (t(0, 1) * (1 - fu) + t(1, 1) * fu) * fv


def fbm(x, y, escala, semilla, octavas=4, ganancia=0.5):
    total, amp, norma = 0.0, 1.0, 0.0
    for o in range(octavas):
        total = total + amp * ruido(x, y, escala / 2 ** o, semilla + o * 17)
        norma += amp
        amp *= ganancia
    return total / norma


def suave(a, b, x):
    t = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


class Obra:
    """Acumula vértices, caras, colores y emisión de muchas piezas; al final crea un solo objeto."""

    def __init__(self, nombre):
        self.nombre = nombre
        self.v, self.f, self.c, self.e = [], [], [], []

    def _base(self):
        return len(self.v)

    def malla(self, verts, caras, color, vis=1.0, emision=0.0):
        b = self._base()
        verts = np.asarray(verts, float)
        self.v.extend(verts.tolist())
        n = len(verts)
        col = np.asarray(color, float)
        if col.ndim == 1:
            col = np.tile(col, (n, 1))
        vis = np.broadcast_to(np.asarray(vis, float), (n,))
        emi = np.broadcast_to(np.asarray(emision, float), (n,))
        self.c.extend(np.c_[col, vis].tolist())
        self.e.extend(emi.tolist())
        self.f.extend([[b + i for i in cara] for cara in caras])

    def caja(self, centro, x, y, z, color, vis=1.0, emision=0.0, giro=0.0):
        """Caja de medio-lados x, y, z, girada `giro` grados alrededor de Z."""
        cx, cy, cz = centro
        cg, sg = math.cos(math.radians(giro)), math.sin(math.radians(giro))
        pts = []
        for dz in (-z, z):
            for dx, dy in ((-x, -y), (x, -y), (x, y), (-x, y)):
                pts.append((cx + dx * cg - dy * sg, cy + dx * sg + dy * cg, cz + dz))
        caras = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
        vis_v = [vis * 0.55, vis * 0.55, vis * 0.55, vis * 0.55, vis, vis, vis, vis]
        self.malla(pts, caras, color, vis_v, emision)

    def caja_orientada(self, centro, eje_x, eje_y, eje_z, color, vis=1.0, emision=0.0):
        """Caja con tres semiejes cualesquiera (vectores)."""
        c = np.asarray(centro, float)
        ex, ey, ez = (np.asarray(a, float) for a in (eje_x, eje_y, eje_z))
        pts = []
        for sz in (-1, 1):
            for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                pts.append(c + sx * ex + sy * ey + sz * ez)
        caras = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
        self.malla(pts, caras, color, [vis * 0.6] * 4 + [vis] * 4, emision)

    def cilindro(self, base, radio_abajo, radio_arriba, alto, color, lados=16, vis=(0.5, 1.0), emision=0.0, tapa=True, ruido_r=0.0, semilla=1):
        bx, by, bz = base
        pts, caras = [], []
        for k, (r, z, vv) in enumerate(((radio_abajo, bz, vis[0]), (radio_arriba, bz + alto, vis[1]))):
            for i in range(lados):
                a = 2 * math.pi * i / lados
                rr = r * (1 + ruido_r * (float(ruido(i * 3.1, k * 7.7, 1.3, semilla)) - 0.5))
                pts.append((bx + rr * math.cos(a), by + rr * math.sin(a), z))
        for i in range(lados):
            j = (i + 1) % lados
            caras.append((i, j, lados + j, lados + i))
        if tapa:
            caras.append(tuple(range(lados, 2 * lados)))
        vis_v = [vis[0]] * lados + [vis[1]] * lados
        self.malla(pts, caras, color, vis_v, emision)

    def perfil_revolucion(self, centro, perfil, color, lados=24, emision=0.0):
        """perfil: [(radio, z, visibilidad)] de abajo arriba."""
        cx, cy, cz = centro
        pts, vis = [], []
        for r, z, vv in perfil:
            for i in range(lados):
                a = 2 * math.pi * i / lados
                pts.append((cx + r * math.cos(a), cy + r * math.sin(a), cz + z))
                vis.append(vv)
        caras = []
        for k in range(len(perfil) - 1):
            for i in range(lados):
                j = (i + 1) % lados
                caras.append((k * lados + i, k * lados + j, (k + 1) * lados + j, (k + 1) * lados + i))
        self.malla(pts, caras, color, vis, emision)

    def crear(self):
        if not self.v:
            return None
        m = bpy.data.meshes.new(self.nombre)
        m.from_pydata(self.v, [], self.f)
        capa = m.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
        capa.data.foreach_set("color", np.asarray(self.c, dtype=np.float32).ravel())
        uv0 = m.uv_layers.new(name="UV0")
        uv1 = m.uv_layers.new(name="Emision")
        idx = np.zeros(len(m.loops), dtype=np.int64)
        m.loops.foreach_get("vertex_index", idx)
        e = np.asarray(self.e, dtype=np.float32)[idx]
        uv1.data.foreach_set("uv", np.c_[e, np.zeros_like(e)].ravel())
        v = np.asarray(self.v, dtype=np.float32)[idx]
        uv0.data.foreach_set("uv", np.c_[v[:, 0] * 0.1, v[:, 1] * 0.1].ravel())
        m.polygons.foreach_set("use_smooth", [False] * len(m.polygons))
        m.validate(clean_customdata=False)
        m.update()
        o = bpy.data.objects.new(self.nombre, m)
        bpy.context.scene.collection.objects.link(o)
        print("RESCOLDO", self.nombre, len(self.v), "vértices", len(self.f), "caras")
        return o


def rejilla(nombre, X, Y, Z, color, vis, emision=None, suavizar=True, suelo=False):
    """Malla de rejilla (n, m) con color (n, m, 3), visibilidad (n, m) y emisión (n, m).

    El orden (i, j) -> (i, j+1) -> (i+1, j+1) -> (i+1, j) deja la normal según j x i: hacia el centro en la pared
    (i = ángulo, j = altura) y hacia arriba en la corona. En un suelo (i = x, j = y) quedaría hacia abajo, y el
    CharacterController atraviesa las caras traseras: con suelo=True se invierte el giro para que mire arriba."""
    n, mm = X.shape
    verts = np.c_[X.ravel(), Y.ravel(), Z.ravel()]
    i, j = np.meshgrid(np.arange(n - 1), np.arange(mm - 1), indexing="ij")
    a = (i * mm + j).ravel()
    caras = np.c_[a, a + mm, a + mm + 1, a + 1] if suelo else np.c_[a, a + 1, a + mm + 1, a + mm]
    me = bpy.data.meshes.new(nombre)
    me.from_pydata(verts.tolist(), [], caras.tolist())
    capa = me.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
    capa.data.foreach_set("color", np.c_[color.reshape(-1, 3), vis.ravel()].astype(np.float32).ravel())
    me.uv_layers.new(name="UV0")
    uv1 = me.uv_layers.new(name="Emision")
    if emision is not None:
        idx = np.zeros(len(me.loops), dtype=np.int64)
        me.loops.foreach_get("vertex_index", idx)
        e = emision.ravel().astype(np.float32)[idx]
        uv1.data.foreach_set("uv", np.c_[e, np.zeros_like(e)].ravel())
    me.polygons.foreach_set("use_smooth", [suavizar] * len(me.polygons))
    me.update()
    o = bpy.data.objects.new(nombre, me)
    bpy.context.scene.collection.objects.link(o)
    print("RESCOLDO", nombre, len(verts), "vértices")
    return o


def limpiar():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o)
    for m in list(bpy.data.meshes):
        bpy.data.meshes.remove(m)


def exportar(nombre, objetos):
    os.makedirs(SALIDA, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for o in objetos:
        if o is not None:
            o.select_set(True)
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(SALIDA, nombre + ".fbx"), use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH", "EMPTY"}, mesh_smooth_type="FACE",
        use_mesh_modifiers=True, colors_type="LINEAR", add_leaf_bones=False, bake_anim=False, path_mode="AUTO")
    print("RESCOLDO exportado", nombre)
