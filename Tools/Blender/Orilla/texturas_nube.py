"""Textura de cumbres de nube, repetible en los dos ejes. Se ejecuta con Python del sistema (numpy y Pillow).

Uso: python Tools/Blender/Orilla/texturas_nube.py
R: bultos grandes redondeados. G: detalle fino. B: ruido suave para los bordes deshilachados.
"""
import os

import numpy as np
from PIL import Image

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
TAM = 1024


def worley(celdas, semilla):
    """Distancia al punto más cercano, repetible: valle en el borde de cada bulto."""
    rng = np.random.default_rng(semilla)
    puntos = rng.random((celdas, celdas, 2))
    u = (np.arange(TAM) + 0.5) / TAM * celdas
    x, y = np.meshgrid(u, u, indexing="ij")
    ci, cj = np.floor(x).astype(int), np.floor(y).astype(int)
    mejor = np.full((TAM, TAM), 9.0)
    for a in (-1, 0, 1):
        for b in (-1, 0, 1):
            i, j = ci + a, cj + b
            p = puntos[i % celdas, j % celdas]
            d = np.hypot(i + p[..., 0] - x, j + p[..., 1] - y)
            mejor = np.minimum(mejor, d)
    return mejor


def bultos(celdas, semilla, octavas):
    total, amp, norma = 0.0, 1.0, 0.0
    for o in range(octavas):
        d = np.clip(worley(celdas * 2 ** o, semilla + o), 0, 1)
        total = total + amp * np.sqrt(np.clip(1 - d * d * 1.5, 0, 1))
        norma += amp
        amp *= 0.5
    return total / norma


def suave(celdas, semilla, octavas):
    total, amp, norma = 0.0, 1.0, 0.0
    for o in range(octavas):
        n = celdas * 2 ** o
        r = np.random.default_rng(semilla + o).random((n, n))
        u = np.arange(TAM) / TAM * n
        i = np.floor(u).astype(int)
        f = u - i
        f = f * f * (3 - 2 * f)
        a = r[i % n][:, i % n] * (1 - f)[None, :] + r[i % n][:, (i + 1) % n] * f[None, :]
        b = r[(i + 1) % n][:, i % n] * (1 - f)[None, :] + r[(i + 1) % n][:, (i + 1) % n] * f[None, :]
        total = total + amp * (a * (1 - f)[:, None] + b * f[:, None])
        norma += amp
        amp *= 0.55
    return total / norma


def normal01(a):
    return (a - a.min()) / (a.max() - a.min())


r = normal01(bultos(5, 3, 4))
g = normal01(bultos(14, 40, 3))
b = normal01(suave(6, 80, 5))
im = np.dstack((r, g, b))
ruta = os.path.join(RAIZ, "Assets", "03_Materials", "Orilla", "T_Orilla_Nube.png")
Image.fromarray((im * 255 + 0.5).astype(np.uint8), "RGB").save(ruta)
print("textura", ruta)
