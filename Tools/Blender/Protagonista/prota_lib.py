"""Utilidades comunes de los módulos de la protagonista (Blender 4.3)."""
import os
import sys

import bmesh
import bpy
from mathutils import Vector

VERSION_ESPERADA = (4, 3)
ARCHIVOS_PROTEGIDOS = ("Protagonista_Modelado.blend",)

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
DIR_PROTAGONISTA = os.path.join(RAIZ, "Docs", "Modelado3D", "Protagonista")
DIR_BLEND = os.path.join(DIR_PROTAGONISTA, "Blender")
DIR_REFERENCIAS = os.path.join(DIR_PROTAGONISTA, "Referencias")
DIR_REVISIONES = os.path.join(DIR_PROTAGONISTA, "Revisiones")


def comprobar_version():
    actual = bpy.app.version[:2]
    if actual != VERSION_ESPERADA:
        raise RuntimeError(f"Se esperaba Blender {VERSION_ESPERADA}, y esta es la versión {bpy.app.version_string}.")
    print(f"PROTA Blender {bpy.app.version_string}")


def argumentos():
    """Argumentos del script, después de -- en la línea de comandos."""
    return sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []


def comprobar_referencias(*nombres):
    for nombre in nombres:
        ruta = os.path.join(DIR_REFERENCIAS, nombre)
        if not os.path.isfile(ruta):
            raise FileNotFoundError(f"Falta la referencia {ruta}")


def preparar_escena():
    """Deja la escena vacía. En Blender abierto nunca actúa sobre un archivo protegido."""
    if os.path.basename(bpy.data.filepath) in ARCHIVOS_PROTEGIDOS:
        raise RuntimeError("Este script no se ejecuta sobre un archivo protegido: abre Archivo > Nuevo primero.")
    if bpy.app.background:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        return
    for coleccion in [c for c in bpy.data.collections if c.name.startswith("PROTA_")]:
        for objeto in list(coleccion.objects):
            bpy.data.objects.remove(objeto)
        bpy.data.collections.remove(coleccion)
    for nombre in ("Cube", "Light", "Camera"):
        objeto = bpy.data.objects.get(nombre)
        if objeto is not None:
            bpy.data.objects.remove(objeto)


def coleccion(nombre, padre=None):
    c = bpy.data.collections.get(nombre) or bpy.data.collections.new(nombre)
    destino = padre.children if padre is not None else bpy.context.scene.collection.children
    if c.name not in destino:
        destino.link(c)
    return c


def malla_a_objeto(nombre, vertices, caras, col):
    """Crea un objeto a partir de listas, quita los vértices sueltos y unifica las normales."""
    malla = bpy.data.meshes.new(nombre)
    malla.from_pydata([tuple(v) for v in vertices], [], caras)
    bm = bmesh.new()
    bm.from_mesh(malla)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(malla)
    bm.free()
    malla.polygons.foreach_set("use_smooth", [True] * len(malla.polygons))
    malla.update()
    objeto = bpy.data.objects.new(nombre, malla)
    col.objects.link(objeto)
    return objeto


def guardar_blend(nombre, reemplazar=False):
    """Guarda en Docs/Modelado3D/Protagonista/Blender. No pisa nada si no se pide de forma expresa."""
    if nombre in ARCHIVOS_PROTEGIDOS:
        raise RuntimeError(f"{nombre} está protegido.")
    os.makedirs(DIR_BLEND, exist_ok=True)
    ruta = os.path.join(DIR_BLEND, nombre)
    if os.path.exists(ruta) and not reemplazar:
        raise FileExistsError(f"{ruta} ya existe. Para regenerarlo pasa --reemplazar.")
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=ruta, check_existing=False, relative_remap=True)
    print(f"PROTA guardado {ruta}")
    return ruta


def vector(t):
    return Vector(t)
