"""Auditoría de un .blend de la protagonista: inspecciona la malla real. Nunca guarda el archivo.

Uso: blender -b archivo.blend --python Tools/Blender/Protagonista/auditar_base.py
"""
from collections import Counter

import bmesh
import bpy
from mathutils.kdtree import KDTree

print("AUD archivo", bpy.path.basename(bpy.data.filepath), "guardado con", bpy.data.version)
print("AUD objetos", [(o.name, o.type) for o in bpy.data.objects])

for o in bpy.data.objects:
    if o.type != "MESH" or not o.data.polygons:
        continue
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bm.normal_update()
    print("AUD malla", o.name, "vertices", len(bm.verts), "caras", len(bm.faces), "modificadores", [m.type for m in o.modifiers])
    arbol = KDTree(len(bm.verts))
    for i, v in enumerate(bm.verts):
        arbol.insert(v.co, i)
    arbol.balance()
    dobles = sum(1 for v in bm.verts if len(arbol.find_range(v.co, 1e-5)) > 1)
    print("AUD vertices duplicados", dobles)
    print("AUD valencias", sorted(Counter(len(v.link_edges) for v in bm.verts).items()))
    bordes = [e for e in bm.edges if len(e.link_faces) == 1]
    print("AUD aristas abiertas", len(bordes), "todas en x=0:", all(abs(v.co.x) < 1e-6 for e in bordes for v in e.verts))
    print("AUD aristas internas (mas de 2 caras)", sum(1 for e in bm.edges if len(e.link_faces) > 2))
    longitudes = sorted(e.calc_length() for e in bm.edges)
    print("AUD arista min/mediana/max", round(longitudes[0], 4), round(longitudes[len(longitudes) // 2], 4), round(longitudes[-1], 4))
    relacion = []
    for f in bm.faces:
        ls = [e.calc_length() for e in f.edges]
        relacion.append(max(ls) / max(min(ls), 1e-6))
    relacion.sort()
    print("AUD proporcion de caras mediana/p95/max", round(relacion[len(relacion) // 2], 2), round(relacion[int(len(relacion) * 0.95)], 2), round(relacion[-1], 2))
    print("AUD fuera del lado izquierdo", sum(1 for v in bm.verts if v.co.x < -1e-6))
    bm.free()
