"""Prueba de deformación: pone el esqueleto en cada pose, mide y renderiza. Nunca guarda el .blend.

Uso: blender -b Protagonista_Final.blend --python Tools/Blender/Protagonista/probar_rig.py -- [--sin-render] [salida]

Mide por pose y pieza:
- Estiramiento: cuánto cambia la longitud de las aristas respecto a la pose neutral.
- Cruces cuerpo-ropa: pares de caras que se atraviesan, descontando los que ya hay en la pose neutral.
"""
import json
import math
import os
import sys

import bmesh
import bpy
from mathutils import Quaternion, Vector
from mathutils.bvhtree import BVHTree

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import prota_lib as L  # noqa: E402
import prota_vista as V  # noqa: E402

X, Y, Z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))
ROPA = ("Prota_Vestido", "Prota_Falda", "Prota_Manto", "Prota_Velos", "Prota_Bufanda", "Prota_Botas", "Prota_Cabello")

# Cada pose: hueso -> [(eje en el mundo, grados)]. El lado derecho se escribe aparte para las poses asimétricas.


def ambos(hueso, eje, grados):
    d = Vector((-eje.x, eje.y, eje.z))
    return {"Left" + hueso: [(eje, grados)], "Right" + hueso: [(d, -grados)]}


def juntar(*partes):
    r = {}
    for p in partes:
        for k, v in p.items():
            r.setdefault(k, []).extend(v)
    return r


def dedos(grados):
    r = {}
    for d in ("Index", "Middle", "Ring", "Little"):
        for f in ("Proximal", "Intermediate", "Distal"):
            for lado, s in (("Left", 1), ("Right", -1)):
                r[f"{lado}{d}{f}"] = [(Y, grados * s)]
    return r


POSES = {
    "neutral": {},
    "brazos_arriba": ambos("UpperArm", Y, -95),
    "brazos_horizontal": ambos("UpperArm", Y, -46),
    "brazos_abajo": ambos("UpperArm", Y, 34),
    "brazos_delante": juntar(ambos("UpperArm", Y, -30), ambos("UpperArm", Z, -70)),
    "codos": juntar(ambos("UpperArm", Y, 30), ambos("LowerArm", X, 95)),
    "manos_dedos": juntar(ambos("Hand", X, 40), dedos(55)),
    "rodillas": juntar({"LeftUpperLeg": [(X, -75)], "LeftLowerLeg": [(X, 110)]}, {"RightLowerLeg": [(X, 60)]}),
    "pies": {"LeftFoot": [(X, -30)], "RightFoot": [(X, 30)], "LeftToes": [(X, 25)]},
    "cabeza_cuello": {"Neck": [(Z, 25), (X, -10)], "Head": [(Z, 30), (Y, 12)]},
    "torso": {"Spine": [(X, -14), (Z, 14)], "Chest": [(X, -12), (Z, 14)], "UpperChest": [(Y, 8)]},
    "caminar": juntar(
        {"LeftUpperLeg": [(X, -30)], "LeftLowerLeg": [(X, 14)], "LeftFoot": [(X, 8)], "RightUpperLeg": [(X, 24)], "RightLowerLeg": [(X, 34)], "RightFoot": [(X, -10)]},
        ambos("UpperArm", Y, 36), {"LeftUpperArm": [(X, 24)], "RightUpperArm": [(X, -28)]}, {"Spine": [(Z, 7)], "Chest": [(Z, -10)]}),
    "salto": juntar(
        {"LeftUpperLeg": [(X, -70)], "LeftLowerLeg": [(X, 90)], "RightUpperLeg": [(X, -22)], "RightLowerLeg": [(X, 62)], "LeftFoot": [(X, 22)], "RightFoot": [(X, 30)]},
        ambos("UpperArm", Y, -72), {"Spine": [(X, 6)]}),
}


def aplicar(arm, pose):
    for pb in arm.pose.bones:
        pb.rotation_mode = "QUATERNION"
        pb.rotation_quaternion = Quaternion()
    for nombre, giros in pose.items():
        pb = arm.pose.bones[nombre]
        reposo = pb.bone.matrix_local.to_3x3().inverted()
        q = Quaternion()
        for eje, grados in giros:
            q = Quaternion((reposo @ eje).normalized(), math.radians(grados)) @ q
        pb.rotation_quaternion = q
    bpy.context.view_layer.update()


def geometria(objeto):
    """Vértices y caras en el mundo tras los modificadores."""
    grafo = bpy.context.evaluated_depsgraph_get()
    ev = objeto.evaluated_get(grafo)
    malla = ev.to_mesh()
    mundo = objeto.matrix_world
    v = [(mundo @ x.co) for x in malla.vertices]
    f = [tuple(p.vertices) for p in malla.polygons]
    e = [tuple(x.vertices) for x in malla.edges]
    ev.to_mesh_clear()
    return v, f, e


def cruces(a, b):
    """Índices de las caras del cuerpo que atraviesa la pieza."""
    ta = BVHTree.FromPolygons(a[0], a[1], all_triangles=False)
    tb = BVHTree.FromPolygons(b[0], b[1], all_triangles=False)
    return {i for i, _ in ta.overlap(tb)}


def main():
    L.comprobar_version()
    args = L.argumentos()
    render = "--sin-render" not in args
    args = [a for a in args if not a.startswith("--")]
    salida = args[0] if args else os.path.join(L.DIR_REVISIONES, "Final", "Poses")
    os.makedirs(salida, exist_ok=True)

    arm = bpy.data.objects["Prota_Esqueleto"]
    cuerpo = bpy.data.objects["Prota_Cuerpo"]
    piezas = [cuerpo] + [bpy.data.objects[n] for n in ROPA]
    cam = V.preparar(640, 768) if render else None

    aplicar(arm, {})
    base = {o.name: geometria(o) for o in piezas}
    longitudes = {k: [(g[0][a] - g[0][b]).length for a, b in g[2]] for k, g in base.items()}
    base_cruces = {n: cruces(base["Prota_Cuerpo"], base[n]) for n in ROPA}

    resultados = {}
    for nombre, pose in POSES.items():
        aplicar(arm, pose)
        g = {o.name: geometria(o) for o in piezas}
        # Una pose que no mueve lo que debe no prueba nada: se mide el recorrido real de las puntas de los dedos.
        if nombre == "manos_dedos":
            v0, v1 = base["Prota_Cuerpo"][0], g["Prota_Cuerpo"][0]
            tope = max(p.x for p in v0) - 0.03
            recorridos = {}
            for lado, s in (("izquierda", 1), ("derecha", -1)):
                indices = [i for i, p in enumerate(v0) if s * p.x > tope]
                recorridos[lado] = round(max((v1[i] - v0[i]).length for i in indices), 3)
            print("RIG recorrido de las puntas de los dedos (m)", recorridos)
            if min(recorridos.values()) < 0.03:
                print("RIG FALLO: los dedos no se mueven")
        fila = {}
        for k, datos in g.items():
            ratios = sorted((datos[0][a] - datos[0][b]).length / max(l, 1e-5) for (a, b), l in zip(datos[2], longitudes[k]))
            fila[k] = {"estira_max": round(ratios[-1], 2), "estira_p99": round(ratios[int(len(ratios) * 0.99)], 2), "comprime_min": round(ratios[0], 2)}
        for n in ROPA:
            nuevos = cruces(g["Prota_Cuerpo"], g[n]) - base_cruces[n]
            fila[n]["cruces"] = len(nuevos)
            if nuevos:
                centros = sorted({(round(g["Prota_Cuerpo"][0][g["Prota_Cuerpo"][1][i][0]].x, 1), round(g["Prota_Cuerpo"][0][g["Prota_Cuerpo"][1][i][0]].z, 1)) for i in nuevos})
                fila[n]["zonas"] = centros[:6]
        resultados[nombre] = fila
        total = sum(fila[n]["cruces"] for n in ROPA)
        peor = max(fila.items(), key=lambda kv: kv[1]["estira_max"])
        print(f"RIG {nombre:18s} cruces {total:4d} {[(n[6:], fila[n]['cruces']) for n in ROPA if fila[n]['cruces']]} estira {peor[0][6:]} {peor[1]['estira_max']} p99cuerpo {fila['Prota_Cuerpo']['estira_p99']}")
        if render:
            V.capturar(cam, os.path.join(salida, f"pose_{nombre}.png"), (2.6, -4.2, 1.2), (0, 0, 0.9), 2.5)
            if nombre in ("neutral", "caminar", "salto", "brazos_arriba"):
                V.capturar(cam, os.path.join(salida, f"pose_{nombre}_lateral.png"), (5, 0, 0.9), (0, 0, 0.9), 2.5)

    aplicar(arm, {})
    with open(os.path.join(salida, "metricas.json"), "w", encoding="utf-8") as f:
        json.dump({"base_cruces": {k: len(v) for k, v in base_cruces.items()}, "poses": resultados}, f, indent=1, ensure_ascii=False)
    print("RIG base", {k[6:]: len(v) for k, v in base_cruces.items()})


main()
