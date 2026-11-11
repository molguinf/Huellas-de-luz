"""Reimporta el FBX en una escena vacía y comprueba lo que contiene de verdad. No guarda nada.

Uso: blender -b --factory-startup --python Tools/Blender/Protagonista/verificar_fbx.py
"""
import os
import sys

import bpy
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import prota_lib as L  # noqa: E402

RUTA = os.path.join(L.RAIZ, "Assets", "04_Models", "Characters", "Protagonista", "Models", "Protagonista.fbx")

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=RUTA, automatic_bone_orientation=False)
tipos = {}
for o in bpy.data.objects:
    tipos[o.type] = tipos.get(o.type, 0) + 1
print("FBX tipos", tipos)
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
print("FBX huesos", len(arm.data.bones), "raiz", [b.name for b in arm.data.bones if not b.parent])
total = 0
for o in sorted(bpy.data.objects, key=lambda x: x.name):
    if o.type != "MESH":
        continue
    tri = sum(len(p.vertices) - 2 for p in o.data.polygons)
    total += tri
    con_peso = sum(1 for v in o.data.vertices if v.groups)
    izq = sum(1 for g in o.vertex_groups if g.name.startswith("Left"))
    der = sum(1 for g in o.vertex_groups if g.name.startswith("Right"))
    print(f"FBX malla {o.name:18s} tris {tri:6d} verts {len(o.data.vertices):6d} con peso {con_peso:6d} grupos L{izq}/R{der} padre {o.parent.name if o.parent else None}/{o.parent_bone or '-'} materiales {[m.name for m in o.data.materials]}")
print("FBX triangulos total", total)
cuerpo = bpy.data.objects.get("Prota_Cuerpo")
if cuerpo:
    grupos = {g.index: g.name for g in cuerpo.vertex_groups}
    manos = {"izq": 0, "der": 0}
    for v in cuerpo.data.vertices:
        p = cuerpo.matrix_world @ v.co
        nombres = [grupos[g.group] for g in v.groups if g.weight > 0.5]
        if p.x < -0.1 and any(n.startswith("Left") for n in nombres):
            manos["izq"] += 1
        if p.x > 0.1 and any(n.startswith("Right") for n in nombres):
            manos["der"] += 1
    print("FBX pesos en el lado contrario (x mundo)", manos)
    print("FBX cuerpo dimensiones", tuple(round(d, 3) for d in cuerpo.dimensions), "escala", tuple(round(s, 3) for s in cuerpo.matrix_world.to_scale()))
print("FBX escala armature", tuple(round(s, 4) for s in arm.matrix_world.to_scale()))
