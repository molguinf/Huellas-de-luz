"""Construye la protagonista completa sobre la base del módulo 01 y guarda el archivo fuente final.

Uso:
    blender -b --factory-startup --python Tools/Blender/Protagonista/construir_personaje.py -- [--reemplazar]
Antes hay que generar las texturas con generar_texturas.py.
Salida: Docs/Modelado3D/Protagonista/Blender/Protagonista_Final.blend
"""
import math
import os
import sys

import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import modulo_01_cuerpo_base as B  # noqa: E402
import prota_cabello as CAB  # noqa: E402
import prota_lib as L  # noqa: E402
import prota_materiales as MAT  # noqa: E402
import prota_medidas as M  # noqa: E402
import prota_rig as R  # noqa: E402
import prota_ropa as ROPA  # noqa: E402
from prota_geo import Pieza  # noqa: E402

ARCHIVO = "Protagonista_Final.blend"


def ajustar_cuerpo():
    """Correcciones sobre M01 para vivir bajo la ropa: el pie sube y se estrecha para quedar dentro de la bota,
    y gira hacia fuera (en M01 giraba hacia dentro)."""
    tabla = []
    for z, cx, cy, ancho, frente, espalda, inclinacion, giro in M.SECCIONES_PIERNA:
        if z < 0.075:
            z = z * 0.86 + 0.012
            ancho, frente, espalda = ancho * 0.9, frente * 0.95, espalda * 0.92
        tabla.append((z, cx, cy, ancho, frente, espalda, inclinacion, -giro))
    M.SECCIONES_PIERNA = tabla


def elipsoide(p, centro, ejes, mat):
    nu, nv = 10, 7
    filas = []
    for j in range(1, nv):
        a = j / nv * math.pi
        filas.append([centro + ejes[0] * (math.sin(a) * math.cos(i / nu * math.tau)) + ejes[1] * (math.sin(a) * math.sin(i / nu * math.tau)) + ejes[2] * math.cos(a)
                      for i in range(nu)])
    ids = p.rejilla(filas, cerrada=True, mat=mat)
    p.tapa(list(reversed(ids[0])), mat)
    p.tapa(ids[-1], mat)


def ojos(col, material, cuerpo):
    """Dos ojos que siguen la superficie real del rostro."""
    grafo = bpy.context.evaluated_depsgraph_get()
    arbol = BVHTree.FromObject(cuerpo, grafo)
    p = Pieza()
    for s in (1.0, -1.0):
        impacto, normal, _, _ = arbol.ray_cast(Vector((0.046 * s, -0.5, 1.505)), Vector((0, 1, 0)))
        if impacto is None:
            raise RuntimeError("No se encontró el rostro para colocar los ojos")
        arriba = (Vector((0, 0, 1)) - normal * normal.z).normalized()
        lado = normal.cross(arriba).normalized()
        elipsoide(p, impacto + normal * 0.0012, (lado * 0.0135, arriba * 0.0235, normal * 0.0035), 0)
    return p.objeto("Prota_Ojos", col, [material])


def materiales_cuerpo(cuerpo, mats):
    cuerpo.data.materials.append(mats["cuerpo"])
    cuerpo.data.materials.append(mats["rostro"])
    for pol in cuerpo.data.polygons:
        if pol.center.z > M.Z_MENTON + 0.012:
            pol.material_index = 1


def uv_cuerpo(cuerpo):
    bpy.context.view_layer.objects.active = cuerpo
    cuerpo.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.01)
    bpy.ops.object.mode_set(mode="OBJECT")
    cuerpo.select_set(False)


def main():
    L.comprobar_version()
    reemplazar = "--reemplazar" in L.argumentos()
    ruta = os.path.join(L.DIR_BLEND, ARCHIVO)
    if os.path.exists(ruta) and not reemplazar:
        raise FileExistsError(f"{ruta} ya existe. Para regenerarlo pasa --reemplazar.")
    L.comprobar_referencias(M.REF_POSE_A, M.REF_HOJA)
    L.preparar_escena()
    bpy.context.scene.unit_settings.system = "METRIC"

    B.crear_referencias(L.coleccion("PROTA_Referencias"))
    c_cuerpo, c_ropa = L.coleccion("PROTA_Cuerpo"), L.coleccion("PROTA_Ropa")
    c_pelo, c_acc = L.coleccion("PROTA_Cabello"), L.coleccion("PROTA_Accesorios")
    c_rig = L.coleccion("PROTA_Esqueleto")

    mats = MAT.crear()
    ajustar_cuerpo()
    cuerpo = B.crear_cuerpo(c_cuerpo)
    materiales_cuerpo(cuerpo, mats)
    uv_cuerpo(cuerpo)

    bpy.context.view_layer.update()
    piezas_ojos = ojos(c_cuerpo, mats["ojos"], cuerpo)
    vestido = ROPA.vestido(c_ropa, mats["vestido"], B.punto_torso)
    falda = ROPA.falda(c_ropa, mats["falda"])
    manto = ROPA.manto(c_ropa, mats["manto"])
    velos = ROPA.velos(c_ropa, mats["velo"])
    bufanda = ROPA.bufanda(c_ropa, mats["bufanda"])
    botas = ROPA.botas(c_ropa, mats["botas"], mats["lazos"])
    cabello = CAB.cabello(c_pelo, mats["cabello"])
    medallon = ROPA.medallon(c_acc, mats["oro"], mats["fondo"], mats["huella"])

    arm = R.crear_esqueleto(c_rig, B.DEDOS_CENTROS)
    zonas = {k: v for k, v in B.ZONAS.items()}
    R.pesar_cuerpo(cuerpo, arm, zonas, B.DEDOS_CENTROS)
    R.ocultar_bajo_bota(cuerpo, 0.082)
    R.pesar_pieza(piezas_ojos, arm, lambda p: {"Head": 1.0})
    R.pesar_pieza(cabello, arm, lambda p: {"Head": 1.0})
    R.pesar_pieza(vestido, arm, lambda p: R.por_lado(R.pesos_cuerpo(Vector((abs(p.x), p.y, p.z)), "torso", {}), p.x) if p.z > 0.82 else R.falda_pesos(p, 0.90, 0.68, 0.95), 3)
    R.pesar_pieza(falda, arm, lambda p: R.falda_pesos(p, 0.97, 0.62, 0.9), 4)
    R.pesar_pieza(manto, arm, R.manto_pesos, 4)
    R.pesar_pieza(velos, arm, lambda p: R.falda_pesos(p, 0.96, 0.45, 0.88), 4)
    R.pesar_pieza(bufanda, arm, R.bufanda_pesos, 3)
    R.pesar_pieza(botas, arm, R.botas_pesos)
    R.vincular_a_hueso(medallon, arm, "UpperChest")

    print("PROTA piezas", [(o.name, len(o.data.polygons)) for o in bpy.data.objects if o.type == "MESH"])
    L.guardar_blend(ARCHIVO, reemplazar)


main()
