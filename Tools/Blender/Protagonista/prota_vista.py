"""Render de revisión con materiales: luces y cámara temporales, que nunca se guardan en el .blend."""
import math

import bpy
from mathutils import Euler, Vector

FONDO = (0.16, 0.20, 0.34)


def preparar(ancho=900, alto=1080):
    escena = bpy.context.scene
    escena.render.engine = "BLENDER_EEVEE_NEXT"
    escena.render.resolution_x, escena.render.resolution_y = ancho, alto
    escena.render.resolution_percentage = 100
    escena.render.image_settings.file_format = "PNG"
    escena.eevee.taa_render_samples = 24
    escena.view_settings.view_transform = "Standard"
    # El fondo azul solo lo ve la cámara: si ilumina al personaje, tiñe de azul lo que en realidad es perla.
    mundo = bpy.data.worlds.new("Revision")
    mundo.use_nodes = True
    arbol = mundo.node_tree
    fondo = arbol.nodes["Background"]
    fondo.inputs[0].default_value = (0.92, 0.91, 0.93, 1)
    fondo.inputs[1].default_value = 1.15
    camara = arbol.nodes.new("ShaderNodeBackground")
    camara.inputs[0].default_value = (*FONDO, 1)
    rayo = arbol.nodes.new("ShaderNodeLightPath")
    mezcla = arbol.nodes.new("ShaderNodeMixShader")
    arbol.links.new(rayo.outputs["Is Camera Ray"], mezcla.inputs[0])
    arbol.links.new(fondo.outputs[0], mezcla.inputs[1])
    arbol.links.new(camara.outputs[0], mezcla.inputs[2])
    arbol.links.new(mezcla.outputs[0], arbol.nodes["World Output"].inputs[0])
    escena.world = mundo
    for nombre, energia, angulos in (("Sol", 1.5, (55, 0, 25)), ("Relleno", 0.5, (70, 0, 200))):
        d = bpy.data.lights.new(nombre, "SUN")
        d.energy = energia
        d.color = (1.0, 0.96, 0.9)
        o = bpy.data.objects.new(nombre, d)
        o.rotation_euler = Euler([math.radians(a) for a in angulos])
        escena.collection.objects.link(o)
    datos = bpy.data.cameras.new("Revision")
    datos.type = "ORTHO"
    datos.ortho_scale = 2.05
    cam = bpy.data.objects.new("Revision", datos)
    escena.collection.objects.link(cam)
    escena.camera = cam
    for o in bpy.data.objects:
        if o.name.startswith("Ref_"):
            o.hide_render = True
    return cam


def capturar(cam, ruta, posicion, objetivo=(0, 0, 0.9), escala=2.05):
    cam.data.ortho_scale = escala
    cam.location = posicion
    cam.rotation_euler = (Vector(objetivo) - Vector(posicion)).to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.render.filepath = ruta
    bpy.ops.render.render(write_still=True)


VISTAS = (("frontal", (0, -5, 0.9)), ("lateral", (5, 0, 0.9)), ("trasera", (0, 5, 0.9)), ("tres_cuartos", (3.4, -3.6, 1.3)))
