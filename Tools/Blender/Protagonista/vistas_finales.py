"""Vistas finales de entrega. No guarda el .blend.

Uso: blender -b Protagonista_Final.blend --python Tools/Blender/Protagonista/vistas_finales.py
Salida: Docs/Modelado3D/Protagonista/Revisiones/Final/
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import prota_lib as L  # noqa: E402
import prota_vista as V  # noqa: E402

salida = os.path.join(L.DIR_REVISIONES, "Final")
os.makedirs(salida, exist_ok=True)
cam = V.preparar(1000, 1200)
for nombre, posicion in V.VISTAS:
    V.capturar(cam, os.path.join(salida, f"Final_{nombre}.png"), posicion)
V.capturar(cam, os.path.join(salida, "Final_rostro.png"), (0, -5, 1.5), (0, 0, 1.5), 0.8)
