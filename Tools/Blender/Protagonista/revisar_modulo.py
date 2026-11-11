"""Capturas e informe técnico de un módulo. Abre el .blend, mide y renderiza; nunca lo guarda.

Uso:
    blender -b Docs/Modelado3D/Protagonista/Blender/Protagonista_M01_CuerpoBase.blend \\
        --python Tools/Blender/Protagonista/revisar_modulo.py -- M01
"""
import math
import os
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import prota_lib as L  # noqa: E402
import prota_medidas as M  # noqa: E402

OBJETO = "Prota_Cuerpo"
FONDO = (0.33, 0.38, 0.50)


def malla_evaluada(objeto, nivel):
    """Copia de la malla con simetría y el nivel de subdivisión pedido."""
    suavizado = objeto.modifiers["Suavizado"]
    previo = suavizado.levels
    suavizado.levels = nivel
    if nivel == 0:
        suavizado.show_viewport = False
    grafo = bpy.context.evaluated_depsgraph_get()
    grafo.update()
    malla = bpy.data.meshes.new_from_object(objeto.evaluated_get(grafo))
    suavizado.levels = previo
    suavizado.show_viewport = True
    return malla


def analizar(malla):
    bm = bmesh.new()
    bm.from_mesh(malla)
    bm.verts.ensure_lookup_table()
    bm.normal_update()
    caras = len(bm.faces)
    r = {
        "vertices": len(bm.verts),
        "caras": caras,
        "triangulos": sum(len(f.verts) - 2 for f in bm.faces),
        "quads": sum(1 for f in bm.faces if len(f.verts) == 4),
        "tris": sum(1 for f in bm.faces if len(f.verts) == 3),
        "ngons": sum(1 for f in bm.faces if len(f.verts) > 4),
        "aristas_abiertas": sum(1 for e in bm.edges if len(e.link_faces) == 1),
        "aristas_no_manifold": sum(1 for e in bm.edges if len(e.link_faces) > 2),
        "vertices_sueltos": sum(1 for v in bm.verts if not v.link_faces),
        "caras_degeneradas": sum(1 for f in bm.faces if f.calc_area() < 1e-9),
        "normales_incoherentes": sum(1 for e in bm.edges if len(e.link_faces) == 2 and not e.is_contiguous),
    }
    arbol = KDTree(len(bm.verts))
    for i, v in enumerate(bm.verts):
        arbol.insert(v.co, i)
    arbol.balance()
    r["error_simetria"] = max(arbol.find(Vector((-v.co.x, v.co.y, v.co.z)))[2] for v in bm.verts)

    zs = [v.co.z for v in bm.verts]
    xs = [v.co.x for v in bm.verts]
    ys = [v.co.y for v in bm.verts]
    r["alto"], r["ancho"], r["fondo"] = max(zs) - min(zs), max(xs) - min(xs), max(ys) - min(ys)
    r["z_min"], r["z_max"] = min(zs), max(zs)
    r["centro_x"] = (max(xs) + min(xs)) / 2.0
    # Autointersección: pares de caras que se cruzan sin compartir vértices.
    arbol_bvh = BVHTree.FromBMesh(bm)
    bm.faces.ensure_lookup_table()
    cruces, zonas = 0, []
    for a, b in arbol_bvh.overlap(arbol_bvh):
        if a < b and not (set(bm.faces[a].verts) & set(bm.faces[b].verts)):
            cruces += 1
            zonas.append(bm.faces[a].calc_center_median())
    r["cruces_caras"] = cruces
    r["zonas_cruces"] = sorted({(round(abs(c.x), 1), round(c.z, 1)) for c in zonas})
    bm.free()
    return r


def ancho_en(malla, z, tolerancia=0.012):
    xs = [v.co.x for v in malla.vertices if abs(v.co.z - z) < tolerancia and abs(v.co.x) < 0.2]
    return 2 * max(xs) if xs else 0.0


def preparar_render(ancho, alto):
    escena = bpy.context.scene
    escena.render.engine = "BLENDER_WORKBENCH"
    escena.render.resolution_x, escena.render.resolution_y = ancho, alto
    escena.render.resolution_percentage = 100
    escena.render.image_settings.file_format = "PNG"
    escena.render.film_transparent = False
    escena.display.shading.light = "STUDIO"
    escena.display.shading.color_type = "SINGLE"
    escena.display.shading.single_color = (0.74, 0.74, 0.80)
    escena.display.shading.show_cavity = True
    escena.display.shading.cavity_type = "WORLD"
    escena.display.shading.show_shadows = False
    escena.display.render_aa = "8"
    mundo = bpy.data.worlds.new("Revision")
    mundo.color = FONDO
    escena.world = mundo


def camara(nombre):
    datos = bpy.data.cameras.new(nombre)
    datos.type = "ORTHO"
    objeto = bpy.data.objects.new(nombre, datos)
    bpy.context.scene.collection.objects.link(objeto)
    bpy.context.scene.camera = objeto
    return objeto


def apuntar(cam, posicion, objetivo):
    cam.location = posicion
    cam.rotation_euler = (Vector(objetivo) - Vector(posicion)).to_track_quat("-Z", "Y").to_euler()


def capturar(ruta):
    bpy.context.scene.render.filepath = ruta
    bpy.ops.render.render(write_still=True)
    print("PROTA captura", ruta)


def superponer(ruta_modelo, ruta_salida):
    """Mezcla el render frontal con la pose A, con la misma escala y encuadre."""
    a = bpy.data.images.load(ruta_modelo)
    b = bpy.data.images.load(os.path.join(L.DIR_REFERENCIAS, M.REF_POSE_A))
    w, h = a.size
    pa, pb = np.empty(w * h * 4, np.float32), np.empty(w * h * 4, np.float32)
    a.pixels.foreach_get(pa)
    b.pixels.foreach_get(pb)
    salida = bpy.data.images.new("superpuesta", w, h)
    mezcla = pa * 0.5 + pb * 0.5
    mezcla[3::4] = 1.0
    salida.pixels.foreach_set(mezcla)
    salida.filepath_raw = ruta_salida
    salida.file_format = "PNG"
    salida.save()
    print("PROTA captura", ruta_salida)


def malla_de_alambre(objeto):
    """Duplicado temporal con las aristas de la malla base, para ver los bucles."""
    copia = objeto.copy()
    copia.data = objeto.data
    copia.color = (0.05, 0.07, 0.16, 1.0)
    objeto.color = (0.78, 0.78, 0.84, 1.0)
    copia.modifiers["Suavizado"].show_render = False
    alambre = copia.modifiers.new("Alambre", "WIREFRAME")
    alambre.thickness = 0.0016
    alambre.use_replace = True
    alambre.use_even_offset = False
    bpy.context.scene.collection.objects.link(copia)
    return copia


def main():
    L.comprobar_version()
    modulo = (L.argumentos() or ["M01"])[0]
    salida = os.path.join(L.DIR_REVISIONES, modulo)
    os.makedirs(salida, exist_ok=True)
    objeto = bpy.data.objects[OBJETO]

    base = analizar(malla_evaluada(objeto, 0))
    suave_m = malla_evaluada(objeto, 1)
    suave = analizar(suave_m)

    cabezas = suave["alto"] / M.ALTURA_CABEZA
    d = M.direccion_brazo()
    z_ref = {"Hombros": 1.25, "Cintura": 0.99, "Cadera": 0.86}
    anchos = {k: ancho_en(suave_m, z) for k, z in z_ref.items()}
    punta_y = min(v.co.y for v in suave_m.vertices)
    bordes = sum(1 for e in objeto.data.edges)

    mitad = len(objeto.data.vertices)
    fallos = []
    if base["aristas_abiertas"] or base["aristas_no_manifold"]:
        fallos.append("La malla no está cerrada")
    if base["normales_incoherentes"]:
        fallos.append("Normales incoherentes")
    if base["caras_degeneradas"] or base["vertices_sueltos"]:
        fallos.append("Geometría degenerada o suelta")
    if abs(suave["z_min"]) > 0.002:
        fallos.append(f"La suela no está en Z = 0 ({suave['z_min']:.4f})")
    if base["error_simetria"] > 1e-4:
        fallos.append("Simetría rota")
    if base["cruces_caras"] or suave["cruces_caras"]:
        fallos.append(f"La superficie se atraviesa a sí misma ({base['cruces_caras']} pares en la base, {suave['cruces_caras']} suavizada)")

    lineas = [
        f"# Informe técnico {modulo}: cuerpo base", "",
        f"Blender {bpy.app.version_string}. Archivo: `{os.path.basename(bpy.data.filepath)}`.", "",
        "## Resultado", "",
        "**Sin errores de geometría.**" if not fallos else "**Hay errores:** " + "; ".join(fallos), "",
        "## Geometría", "",
        "| Medida | Malla base (nivel 0) | Suavizada (nivel 1) |", "|---|---|---|",
    ]
    for clave, titulo in (("vertices", "Vértices"), ("caras", "Caras"), ("triangulos", "Triángulos"), ("quads", "Quads"), ("tris", "Triángulos sueltos"), ("ngons", "N-gons")):
        lineas.append(f"| {titulo} | {base[clave]} | {suave[clave]} |")
    lineas += [
        "", "## Integridad (malla completa con simetría)", "",
        "| Comprobación | Valor |", "|---|---|",
        f"| Aristas abiertas | {base['aristas_abiertas']} |",
        f"| Aristas con más de dos caras | {base['aristas_no_manifold']} |",
        f"| Vértices sueltos | {base['vertices_sueltos']} |",
        f"| Caras degeneradas | {base['caras_degeneradas']} |",
        f"| Normales incoherentes | {base['normales_incoherentes']} |",
        f"| Pares de caras que se cruzan, malla base | {base['cruces_caras']} |",
        f"| Pares de caras que se cruzan, suavizada | {suave['cruces_caras']} |",
        "", "## Simetría", "",
        f"- Error máximo entre lados, malla base: {base['error_simetria']:.6f} m",
        f"- Error máximo entre lados, suavizada: {suave['error_simetria']:.6f} m",
        f"- Centro en X: {suave['centro_x']:.6f} m",
        "", "## Dimensiones (suavizada)", "",
        "| Medida | Valor |", "|---|---|",
        f"| Altura | {suave['alto']:.3f} m |",
        f"| Altura en cabezas | {cabezas:.2f} |",
        f"| Ancho con brazos | {suave['ancho']:.3f} m |",
        f"| Fondo | {suave['fondo']:.3f} m |",
        f"| Punto más bajo | {suave['z_min']:.4f} m |",
    ]
    for k, v in anchos.items():
        lineas.append(f"| Ancho a la altura de {k.lower()} | {v:.3f} m |")
    lineas += [
        f"| Ángulo del brazo | {math.degrees(math.asin(-d[2])):.1f}° bajo la horizontal |",
        f"| Punta del pie | y = {punta_y:.3f} m |",
        f"| Origen del objeto | {tuple(round(c, 4) for c in objeto.location)} |",
        f"| Medio cuerpo editable | {mitad} vértices, {bordes} aristas |",
        "", "## Objetos y colecciones", "",
    ]
    for c in bpy.data.collections:
        lineas.append(f"- `{c.name}`: " + ", ".join(f"`{o.name}`" for o in c.objects))
    lineas.append(f"\nModificadores de `{OBJETO}`: " + ", ".join(f"`{m.name}`" for m in objeto.modifiers) + ".")
    ruta_informe = os.path.join(salida, f"informe_{modulo}.md")
    with open(ruta_informe, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lineas) + "\n")
    print("PROTA informe", ruta_informe)
    print("PROTA resumen", {k: base[k] for k in ("triangulos", "aristas_abiertas", "aristas_no_manifold", "normales_incoherentes", "caras_degeneradas", "error_simetria", "cruces_caras", "zonas_cruces")}, "suave", suave["alto"], suave["cruces_caras"], suave["zonas_cruces"], "fallos", fallos)

    # Capturas
    for o in bpy.data.objects:
        if o.name.startswith(("Guia_", "Ref_")):
            o.hide_render = True
    objeto.modifiers["Suavizado"].render_levels = 2
    preparar_render(1100, 1320)
    cam = camara("Camara_Revision")
    cam.data.ortho_scale = 2.0
    centro = (0.0, 0.0, 0.85)
    vistas = (("frontal", (0, -5, 0.85)), ("lateral", (5, 0, 0.85)), ("trasera", (0, 5, 0.85)), ("tres_cuartos", (3.4, -3.6, 1.25)))
    for nombre, posicion in vistas:
        apuntar(cam, posicion, centro)
        capturar(os.path.join(salida, f"{modulo}_{nombre}.png"))

    # Detalle de articulaciones sobre la malla base.
    alambre = malla_de_alambre(objeto)
    objeto.modifiers["Suavizado"].show_render = False
    preparar_render(1100, 1100)
    bpy.context.scene.display.shading.show_cavity = False
    bpy.context.scene.display.shading.color_type = "OBJECT"
    detalles = (("hombro", (0.3, -3, 1.15), (0.3, 0, 1.15), 0.62), ("mano", (0.58, -3, 0.82), (0.58, 0, 0.82), 0.34),
                ("cadera_rodilla", (0.1, -3, 0.62), (0.1, 0, 0.62), 0.72), ("perfil_pierna", (3, 0, 0.3), (0, 0, 0.3), 0.75))
    for nombre, posicion, objetivo, escala in detalles:
        cam.data.ortho_scale = escala
        apuntar(cam, posicion, objetivo)
        capturar(os.path.join(salida, f"{modulo}_topologia_{nombre}.png"))
    bpy.data.objects.remove(alambre)
    objeto.modifiers["Suavizado"].show_render = True
    bpy.context.scene.display.shading.show_cavity = True
    bpy.context.scene.display.shading.color_type = "SINGLE"

    # Superposición con la pose A: la imagen define el encuadre.
    metros = M.Z_MENTON / (M.REF_PIXEL_SUELA - M.REF_PIXEL_MENTON)
    referencia = bpy.data.images.load(os.path.join(L.DIR_REFERENCIAS, M.REF_POSE_A))
    ancho, alto = referencia.size
    preparar_render(ancho, alto)
    cam.data.ortho_scale = max(ancho, alto) * metros
    z_centro = (M.REF_PIXEL_SUELA - alto / 2.0) * metros
    apuntar(cam, (0, -5, z_centro), (0, 0, z_centro))
    bpy.context.scene.render.resolution_x, bpy.context.scene.render.resolution_y = ancho, alto
    temporal = os.path.join(salida, "_modelo_frontal.png")
    capturar(temporal)
    superponer(temporal, os.path.join(salida, f"{modulo}_superpuesta_pose_A.png"))
    os.remove(temporal)


main()
