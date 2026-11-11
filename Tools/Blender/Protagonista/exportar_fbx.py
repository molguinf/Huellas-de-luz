"""Exporta el personaje a FBX para Unity sin tocar el .blend: nunca guarda el archivo.

Uso: blender -b Protagonista_Final.blend --python Tools/Blender/Protagonista/exportar_fbx.py
Salida: Assets/04_Models/Characters/Protagonista/Models/Protagonista.fbx

Las mallas salen con Mirror, Mask y Suavizado aplicados y sin animación. El esqueleto queda en la pose neutral.
"""
import os
import sys

import bpy

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import prota_lib as L  # noqa: E402

SALIDA = os.path.join(L.RAIZ, "Assets", "04_Models", "Characters", "Protagonista", "Models", "Protagonista.fbx")


def main():
    L.comprobar_version()
    os.makedirs(os.path.dirname(SALIDA), exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for nombre in ("PROTA_Cuerpo", "PROTA_Ropa", "PROTA_Cabello", "PROTA_Accesorios", "PROTA_Esqueleto"):
        for o in bpy.data.collections[nombre].objects:
            o.select_set(True)
    arm = bpy.data.objects["Prota_Esqueleto"]
    bpy.context.view_layer.objects.active = arm
    for pb in arm.pose.bones:
        pb.matrix_basis.identity()
    bpy.ops.export_scene.fbx(
        filepath=SALIDA, use_selection=True, object_types={"ARMATURE", "MESH"},
        use_mesh_modifiers=True, mesh_smooth_type="FACE", use_tspace=False,
        add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X", use_armature_deform_only=False,
        bake_anim=False, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", global_scale=1.0,
        axis_forward="-Z", axis_up="Y", bake_space_transform=False, path_mode="AUTO", embed_textures=False)
    print("PROTA exportado", SALIDA, os.path.getsize(SALIDA) // 1024, "KB")


main()
