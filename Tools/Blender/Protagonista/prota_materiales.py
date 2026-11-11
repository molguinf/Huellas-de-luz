"""Materiales con Principled BSDF: color, emisión y alfa, lo único que se traslada directo a URP Lit."""
import os

import bpy

import prota_lib as L

DIR_TEXTURAS = os.path.join(L.RAIZ, "Assets", "04_Models", "Characters", "Protagonista", "Textures")


def textura(arbol, nombre):
    nodo = arbol.nodes.new("ShaderNodeTexImage")
    nodo.image = bpy.data.images.load(os.path.join(DIR_TEXTURAS, nombre), check_existing=True)
    return nodo


def material(nombre, color=(1, 1, 1), rugosidad=0.75, emision=None, fuerza=0.0, tex_color=None, tex_emision=None, translucido=False):
    m = bpy.data.materials.new(nombre)
    m.use_nodes = True
    m.use_backface_culling = False
    arbol = m.node_tree
    p = arbol.nodes["Principled BSDF"]
    p.inputs["Base Color"].default_value = (*color, 1.0)
    p.inputs["Roughness"].default_value = rugosidad
    p.inputs["Specular IOR Level"].default_value = 0.3
    if emision is not None:
        p.inputs["Emission Color"].default_value = (*emision, 1.0)
    p.inputs["Emission Strength"].default_value = fuerza
    if tex_color:
        nodo = textura(arbol, tex_color)
        arbol.links.new(nodo.outputs["Color"], p.inputs["Base Color"])
        if translucido:
            arbol.links.new(nodo.outputs["Alpha"], p.inputs["Alpha"])
    if tex_emision:
        nodo = textura(arbol, tex_emision)
        arbol.links.new(nodo.outputs["Color"], p.inputs["Emission Color"])
    if translucido:
        m.surface_render_method = "BLENDED"
        m.use_transparency_overlap = True
    return m


def crear():
    srgb = lambda r, g, b: tuple(((c + 0.055) / 1.055) ** 2.4 if c > 0.04045 else c / 12.92 for c in (r, g, b))
    return {
        "cuerpo": material("M_Prota_Cuerpo", srgb(0.74, 0.74, 0.79), 0.6),
        "rostro": material("M_Prota_Rostro", srgb(0.30, 0.30, 0.37), 0.5),
        "ojos": material("M_Prota_Ojos", srgb(1.0, 0.95, 0.82), 0.4, srgb(1.0, 0.92, 0.72), 6.0),
        "cabello": material("M_Prota_Cabello", rugosidad=0.7, fuerza=1.0, tex_color="T_Prota_Cabello_Color.png", tex_emision="T_Prota_Cabello_Emision.png"),
        "manto": material("M_Prota_Manto", rugosidad=0.8, fuerza=1.0, tex_color="T_Prota_Manto_Color.png", tex_emision="T_Prota_Manto_Emision.png"),
        "falda": material("M_Prota_Falda", rugosidad=0.8, fuerza=1.0, tex_color="T_Prota_Falda_Color.png", tex_emision="T_Prota_Falda_Emision.png"),
        "vestido": material("M_Prota_Vestido", srgb(0.86, 0.89, 0.97), 0.85, srgb(0.86, 0.89, 0.97), 0.25),
        "velo": material("M_Prota_Velo", rugosidad=0.8, fuerza=1.0, tex_color="T_Prota_Velo_Color.png", tex_emision="T_Prota_Velo_Emision.png", translucido=True),
        "bufanda": material("M_Prota_Bufanda", srgb(0.99, 0.96, 0.90), 0.9, srgb(0.99, 0.94, 0.85), 0.3),
        "botas": material("M_Prota_Botas", srgb(0.98, 0.94, 0.88), 0.7, srgb(0.98, 0.92, 0.82), 0.25),
        "lazos": material("M_Prota_Lazos", srgb(0.98, 0.93, 0.82), 0.6, srgb(1.0, 0.8, 0.47), 0.4),
        "oro": material("M_Prota_Medallon_Oro", srgb(1.0, 0.78, 0.42), 0.35, srgb(1.0, 0.72, 0.35), 1.2),
        "fondo": material("M_Prota_Medallon_Fondo", srgb(0.98, 0.74, 0.42), 0.5, srgb(1.0, 0.62, 0.3), 2.0),
        "huella": material("M_Prota_Medallon_Huella", srgb(1.0, 0.97, 0.9), 0.4, srgb(1.0, 0.95, 0.85), 8.0),
    }
