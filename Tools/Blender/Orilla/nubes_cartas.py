"""Masas de nube para el mar: cuatro volúmenes de Cycles pintados en una lámina 2x2 con transparencia.

En el juego son tarjetas que miran a la cámara: dan cuerpo de nube real a un coste mínimo.
Uso: blender -b --factory-startup --python Tools/Blender/Orilla/nubes_cartas.py -- salida.png muestras
"""
import math
import os
import sys

import bpy
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:]
SALIDA, MUESTRAS = argv[0], int(argv[1])
TAM = 512

escena = bpy.context.scene
for o in list(bpy.data.objects):
    bpy.data.objects.remove(o)
escena.render.engine = "CYCLES"
c = escena.cycles
c.device = "CPU"
c.samples = MUESTRAS
c.use_denoising = True
c.denoiser = "OPENIMAGEDENOISE"
c.volume_step_rate = 1.0
c.volume_max_steps = 200
c.volume_bounces = 5
c.max_bounces = 6
escena.render.film_transparent = True
escena.render.resolution_x = escena.render.resolution_y = TAM
escena.render.image_settings.file_format = "PNG"
escena.render.image_settings.color_mode = "RGBA"
escena.view_settings.view_transform = "Standard"

mundo = bpy.data.worlds.new("Aire")
mundo.use_nodes = True
escena.world = mundo
mundo.node_tree.nodes["Background"].inputs[0].default_value = (0.46, 0.52, 0.80, 1)
mundo.node_tree.nodes["Background"].inputs[1].default_value = 1.15

sd = bpy.data.lights.new("Sol", "SUN")
sd.energy = 4.2
sd.color = (1.0, 0.80, 0.62)
sd.angle = math.radians(6)
sol = bpy.data.objects.new("Sol", sd)
escena.collection.objects.link(sol)
sol.rotation_euler = Vector((0.72, -0.62, 0.2)).to_track_quat("Z", "Y").to_euler()

cd = bpy.data.cameras.new("Cam")
cd.type = "ORTHO"
cd.ortho_scale = 2.3
cam = bpy.data.objects.new("Cam", cd)
escena.collection.objects.link(cam)
escena.camera = cam
cam.location = (0, -6, 0.42)
cam.rotation_euler = (math.radians(90), 0, 0)

bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, 0.5))
caja = bpy.context.object
caja.scale = (2.4, 2.4, 1.4)
m = bpy.data.materials.new("Nube")
m.use_nodes = True
n, l = m.node_tree.nodes, m.node_tree.links
n.clear()
sal = n.new("ShaderNodeOutputMaterial")
vol = n.new("ShaderNodeVolumePrincipled")
vol.inputs["Color"].default_value = (0.985, 0.98, 1.0, 1)
vol.inputs["Anisotropy"].default_value = 0.5
l.new(vol.outputs[0], sal.inputs["Volume"])
geo = n.new("ShaderNodeNewGeometry")
desplazar = n.new("ShaderNodeVectorMath")
desplazar.operation = "ADD"
l.new(geo.outputs["Position"], desplazar.inputs[0])


def op(tipo, a=None, b=None):
    x = n.new("ShaderNodeMath")
    x.operation = tipo
    for i, v in enumerate((a, b)):
        if v is None:
            continue
        if isinstance(v, (int, float)):
            x.inputs[i].default_value = v
        else:
            l.new(v, x.inputs[i])
    return x.outputs[0]


def celdas(escala):
    t = n.new("ShaderNodeTexVoronoi")
    t.inputs["Scale"].default_value = escala
    r = n.new("ShaderNodeTexNoise")
    r.inputs["Scale"].default_value = escala * 1.6
    l.new(desplazar.outputs[0], r.inputs["Vector"])
    e = n.new("ShaderNodeVectorMath")
    e.operation = "SCALE"
    e.inputs["Scale"].default_value = 0.45 / escala
    l.new(r.outputs["Color"], e.inputs[0])
    s = n.new("ShaderNodeVectorMath")
    s.operation = "ADD"
    l.new(desplazar.outputs[0], s.inputs[0])
    l.new(e.outputs[0], s.inputs[1])
    l.new(s.outputs[0], t.inputs["Vector"])
    return op("SUBTRACT", 1.0, t.outputs["Distance"])


sep = n.new("ShaderNodeSeparateXYZ")
l.new(geo.outputs["Position"], sep.inputs[0])
x, y, z = sep.outputs["X"], sep.outputs["Y"], sep.outputs["Z"]
# Silueta de banco de nubes: ancho abajo, redondeado arriba, base plana que se funde con el mar.
ancho = op("MULTIPLY", x, 1.0)
r2 = op("ADD", op("MULTIPLY", op("DIVIDE", x, 0.98), op("DIVIDE", x, 0.98)), op("ADD", op("MULTIPLY", op("DIVIDE", y, 0.7), op("DIVIDE", y, 0.7)), op("MULTIPLY", op("DIVIDE", z, 0.72), op("DIVIDE", z, 0.72))))
forma = op("SUBTRACT", 1.0, op("SQRT", r2))
bultos = op("ADD", op("MULTIPLY", celdas(2.6), 0.6), op("ADD", op("MULTIPLY", celdas(7.0), 0.28), op("MULTIPLY", celdas(19.0), 0.12)))
campo = op("ADD", forma, op("MULTIPLY", op("SUBTRACT", bultos, 0.6), 0.95))
d = op("MINIMUM", op("MAXIMUM", op("MULTIPLY", campo, 14.0), 0.0), 1.0)
l.new(op("MULTIPLY", op("MULTIPLY", d, 32.0), op("GREATER_THAN", z, 0.0)), vol.inputs["Density"])
caja.data.materials.append(m)

partes = []
for k, semilla in enumerate(((0, 0, 0), (7.3, 2.1, 1.7), (13.9, 5.5, 8.2), (21.4, 9.8, 3.3))):
    desplazar.inputs[1].default_value = semilla
    ruta = os.path.join(os.path.dirname(SALIDA), f"_carta{k}.png")
    escena.render.filepath = ruta
    bpy.ops.render.render(write_still=True)
    partes.append(ruta)

lamina = bpy.data.images.new("Lamina", TAM * 2, TAM * 2, alpha=True)
import numpy as np  # noqa: E402

datos = np.zeros((TAM * 2, TAM * 2, 4), dtype=np.float32)
for k, ruta in enumerate(partes):
    im = bpy.data.images.load(ruta)
    p = np.array(im.pixels[:], dtype=np.float32).reshape(TAM, TAM, 4)
    a, b = (k % 2) * TAM, (k // 2) * TAM
    datos[b:b + TAM, a:a + TAM] = p
    bpy.data.images.remove(im)
    os.remove(ruta)
lamina.pixels.foreach_set(datos.ravel())
lamina.filepath_raw = SALIDA
lamina.file_format = "PNG"
lamina.save()
