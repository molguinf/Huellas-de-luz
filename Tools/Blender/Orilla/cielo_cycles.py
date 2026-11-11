"""Cielo de la Orilla: cúmulos volumétricos renderizados en Cycles a un panorama, para usarlo como cielo pintado.

El coste se paga una vez aquí; en el juego el cielo es una sola textura, apta para gráficos integrados.
Uso: blender -b --factory-startup --python Tools/Blender/Orilla/cielo_cycles.py -- salida.png ancho muestras
Convención: +Y de Blender = norte; el resplandor del horizonte queda al sureste, tras el faro.
"""
import math
import sys

import bpy

argv = sys.argv[sys.argv.index("--") + 1:]
SALIDA, ANCHO, MUESTRAS = argv[0], int(argv[1]), int(argv[2])
LAT_MIN, LAT_MAX = -6.0, 62.0
AZ_SOL, EL_SOL = 122.0, 4.0  # acimut desde el norte, hacia el este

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
c.volume_max_steps = 256
c.volume_bounces = 5
c.max_bounces = 6
c.use_adaptive_sampling = True
c.adaptive_threshold = 0.05
escena.render.resolution_x = ANCHO
escena.render.resolution_y = int(ANCHO * (LAT_MAX - LAT_MIN) / 360.0)
escena.render.resolution_percentage = 100
escena.render.image_settings.file_format = "PNG"
escena.render.image_settings.color_depth = "16"
escena.render.filepath = SALIDA
escena.view_settings.view_transform = "Standard"
escena.view_settings.look = "None"

cam_d = bpy.data.cameras.new("Pan")
cam_d.type = "PANO"
cam_d.panorama_type = "EQUIRECTANGULAR"
cam_d.latitude_min, cam_d.latitude_max = math.radians(LAT_MIN), math.radians(LAT_MAX)
cam_d.longitude_min, cam_d.longitude_max = -math.pi, math.pi
cam_d.clip_end = 60000
cam = bpy.data.objects.new("Pan", cam_d)
escena.collection.objects.link(cam)
escena.camera = cam
cam.location = (0, 0, 60)
cam.rotation_euler = (math.radians(90), 0, 0)  # el centro de la imagen mira a +Y

# Cielo: degradado de hora azul, con la franja cálida solo hacia el sol.
mundo = bpy.data.worlds.new("Cielo")
mundo.use_nodes = True
escena.world = mundo
n, l = mundo.node_tree.nodes, mundo.node_tree.links
fondo = n["Background"]
coord = n.new("ShaderNodeTexCoord")
sep = n.new("ShaderNodeSeparateXYZ")
l.new(coord.outputs["Generated"], sep.inputs[0])
rampa = n.new("ShaderNodeValToRGB")
r = rampa.color_ramp
r.interpolation = "EASE"
for pos, col in ((0.0, (0.46, 0.50, 0.66, 1)), (0.06, (0.33, 0.39, 0.62, 1)), (0.3, (0.135, 0.185, 0.40, 1)), (1.0, (0.05, 0.075, 0.20, 1))):
    e = r.elements.new(pos) if pos not in (0.0, 1.0) else (r.elements[0] if pos == 0.0 else r.elements[-1])
    e.position, e.color = pos, col
l.new(sep.outputs["Z"], rampa.inputs[0])
az, el = math.radians(AZ_SOL), math.radians(EL_SOL)
sol_dir = (math.sin(az) * math.cos(el), math.cos(az) * math.cos(el), math.sin(el))
punto = n.new("ShaderNodeVectorMath")
punto.operation = "DOT_PRODUCT"
punto.inputs[1].default_value = sol_dir
l.new(coord.outputs["Generated"], punto.inputs[0])
pot = n.new("ShaderNodeMath")
pot.operation = "POWER"
pot.use_clamp = True
limite = n.new("ShaderNodeMath")
limite.operation = "MAXIMUM"
limite.inputs[1].default_value = 0.0
l.new(punto.outputs["Value"], limite.inputs[0])
l.new(limite.outputs[0], pot.inputs[0])
pot.inputs[1].default_value = 9.0
mezcla = n.new("ShaderNodeMix")
mezcla.data_type = "RGBA"
mezcla.inputs["B"].default_value = (1.0, 0.72, 0.46, 1)
l.new(pot.outputs[0], mezcla.inputs["Factor"])
l.new(rampa.outputs["Color"], mezcla.inputs["A"])
l.new(mezcla.outputs["Result"], fondo.inputs["Color"])
# La cámara ve el degradado tal cual; las nubes reciben más luz ambiental lavanda para que sus bases no se ensucien.
ruta = n.new("ShaderNodeLightPath")
ambiente = n.new("ShaderNodeMath")
ambiente.operation = "MULTIPLY_ADD"
ambiente.inputs[1].default_value = -1.55
ambiente.inputs[2].default_value = 2.55
l.new(ruta.outputs["Is Camera Ray"], ambiente.inputs[0])
l.new(ambiente.outputs[0], fondo.inputs["Strength"])

# Sol bajo: luz rasante y cálida que perfila las nubes.
sd = bpy.data.lights.new("Sol", "SUN")
sd.energy = 6.0
sd.color = (1.0, 0.80, 0.60)
sd.angle = math.radians(5)
sol = bpy.data.objects.new("Sol", sd)
escena.collection.objects.link(sol)
sol.rotation_mode = "XYZ"
from mathutils import Vector  # noqa: E402
sol.rotation_euler = Vector(sol_dir).to_track_quat("Z", "Y").to_euler()

# Nubes: cubo de 26 km, densidad = bordes de coliflor recortados por masas grandes.
bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, 3000))
caja = bpy.context.object
caja.scale = (30000, 30000, 6000)
m = bpy.data.materials.new("Nube")
m.use_nodes = True
n, l = m.node_tree.nodes, m.node_tree.links
n.clear()
sal = n.new("ShaderNodeOutputMaterial")
vol = n.new("ShaderNodeVolumePrincipled")
vol.inputs["Color"].default_value = (0.985, 0.98, 1.0, 1)
vol.inputs["Anisotropy"].default_value = 0.55
l.new(vol.outputs[0], sal.inputs["Volume"])
geo = n.new("ShaderNodeNewGeometry")


def op(tipo, a=None, b=None, clamp=False):
    x = n.new("ShaderNodeMath")
    x.operation = tipo
    x.use_clamp = clamp
    for i, v in enumerate((a, b)):
        if v is None:
            continue
        if isinstance(v, (int, float)):
            x.inputs[i].default_value = v
        else:
            l.new(v, x.inputs[i])
    return x.outputs[0]


def ruido(escala, detalle=3.0, rug=0.5):
    t = n.new("ShaderNodeTexNoise")
    t.inputs["Scale"].default_value = escala
    t.inputs["Detail"].default_value = detalle
    t.inputs["Roughness"].default_value = rug
    l.new(geo.outputs["Position"], t.inputs["Vector"])
    return t.outputs["Fac"]


def celdas(escala):
    """Bultos redondos: lo que da la forma de coliflor."""
    t = n.new("ShaderNodeTexVoronoi")
    t.feature = "F1"
    t.inputs["Scale"].default_value = escala
    deform = n.new("ShaderNodeVectorMath")
    deform.operation = "ADD"
    ruidov = n.new("ShaderNodeTexNoise")
    ruidov.inputs["Scale"].default_value = escala * 1.6
    l.new(geo.outputs["Position"], ruidov.inputs["Vector"])
    esc = n.new("ShaderNodeVectorMath")
    esc.operation = "SCALE"
    esc.inputs["Scale"].default_value = 0.45 / escala
    l.new(ruidov.outputs["Color"], esc.inputs[0])
    l.new(esc.outputs[0], deform.inputs[1])
    l.new(geo.outputs["Position"], deform.inputs[0])
    l.new(deform.outputs[0], t.inputs["Vector"])
    return op("SUBTRACT", 1.0, t.outputs["Distance"])


sepz = n.new("ShaderNodeSeparateXYZ")
l.new(geo.outputs["Position"], sepz.inputs[0])
x, y, z = sepz.outputs["X"], sepz.outputs["Y"], sepz.outputs["Z"]
# Sin nubes cerca de la cámara: el primer plano lo pone la escena.
radio = op("SQRT", op("ADD", op("MULTIPLY", x, x), op("MULTIPLY", y, y)))
lejos = op("MULTIPLY", op("SUBTRACT", radio, 2600.0), 0.0006)
lejos = op("MINIMUM", op("MAXIMUM", lejos, 0.0), 1.0)
masa = ruido(0.00034, 1.0, 0.4)
torre = op("MAXIMUM", op("SUBTRACT", op("MULTIPLY", masa, 3.2), 1.34), 0.0)  # 0..~0.8
alto = op("MULTIPLY", op("MULTIPLY", torre, lejos), 7200.0)
perfil = op("SUBTRACT", 1.0, op("DIVIDE", z, op("ADD", alto, 1.0)))
b1 = celdas(0.00135)
b2 = celdas(0.0042)
b3 = celdas(0.0125)
bultos = op("ADD", op("MULTIPLY", b1, 0.62), op("ADD", op("MULTIPLY", b2, 0.27), op("MULTIPLY", b3, 0.11)))
campo = op("ADD", perfil, op("MULTIPLY", op("SUBTRACT", bultos, 0.62), 1.5))
dens = op("MULTIPLY", op("MULTIPLY", op("SUBTRACT", campo, 0.0), 14.0), 1.0)
dens = op("MULTIPLY", op("MINIMUM", op("MAXIMUM", dens, 0.0), 1.0), 0.03)
dens = op("MULTIPLY", dens, op("GREATER_THAN", alto, 1.0))
l.new(dens, vol.inputs["Density"])
caja.data.materials.append(m)
bpy.ops.render.render(write_still=True)
