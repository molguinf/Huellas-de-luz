"""Texturas de la protagonista, originales y por código. Se ejecuta con Python del sistema (numpy y Pillow).

Uso: python Tools/Blender/Protagonista/generar_texturas.py
Salida: Assets/04_Models/Characters/Protagonista/Textures/
La fila superior de cada imagen corresponde al borde superior de la tela; el borde inferior es el dobladillo.
"""
import math
import os
import random

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
SALIDA = os.path.join(RAIZ, "Assets", "04_Models", "Characters", "Protagonista", "Textures")
TAM = 1024

MARFIL = np.array((0.98, 0.94, 0.86))
PERLA = np.array((0.93, 0.93, 0.96))
CELESTE = np.array((0.66, 0.77, 0.94))
AZUL_GRIS = np.array((0.54, 0.62, 0.80))
LAVANDA = np.array((0.74, 0.74, 0.90))
ORO = np.array((1.0, 0.80, 0.47))


def rampa(puntos):
    """Degradado vertical: lista de (posición 0-1, color)."""
    pos = [p for p, _ in puntos]
    y = np.linspace(0, 1, TAM)
    col = np.stack([np.interp(y, pos, [c[i] for _, c in puntos]) for i in range(3)], axis=1)
    return np.repeat(col[:, None, :], TAM, axis=1)


def ruido(semilla, escala):
    """Manchas suaves que se repiten en horizontal, para que la tela no parezca plana."""
    r = np.random.default_rng(semilla).random((TAM // escala + 1, TAM // escala + 1))
    r[:, -1] = r[:, 0]
    im = Image.fromarray((r * 255).astype(np.uint8)).resize((TAM, TAM), Image.BICUBIC)
    return np.asarray(im.filter(ImageFilter.GaussianBlur(escala / 3)), dtype=np.float32) / 255.0


def estrella(d, x, y, r):
    """Destello de cuatro puntas."""
    k = r * 0.16
    d.polygon([(x, y - r), (x + k, y - k), (x + r * 0.7, y), (x + k, y + k), (x, y + r), (x - k, y + k), (x - r * 0.7, y), (x - k, y - k)], fill=255)


def mascara_estrellas(semilla, cantidad, desde, hasta, rmin, rmax):
    rng = random.Random(semilla)
    im = Image.new("L", (TAM, TAM), 0)
    d = ImageDraw.Draw(im)
    for _ in range(cantidad):
        x, y = rng.uniform(0, TAM), rng.uniform(desde, hasta) * TAM
        r = rng.uniform(rmin, rmax)
        estrella(d, x, y, r)
        estrella(d, x + rng.uniform(r, 2 * r), y + rng.uniform(-r, r), r * 0.42)
    return np.asarray(im, dtype=np.float32) / 255.0


def mascara_hojas(semilla, cantidad, desde, hasta):
    """Formas de pétalo muy difuminadas, en la tela como un estampado de agua."""
    rng = random.Random(semilla)
    im = Image.new("L", (TAM, TAM), 0)
    d = ImageDraw.Draw(im)
    for _ in range(cantidad):
        x, y = rng.uniform(0, TAM), rng.uniform(desde, hasta) * TAM
        a, l, w = rng.uniform(0, math.tau), rng.uniform(40, 120), rng.uniform(14, 34)
        puntos = []
        for k in range(14):
            t = k / 13
            puntos.append((x + math.cos(a) * l * t - math.sin(a) * w * math.sin(math.pi * t), y + math.sin(a) * l * t + math.cos(a) * w * math.sin(math.pi * t)))
        for k in range(13, -1, -1):
            t = k / 13
            puntos.append((x + math.cos(a) * l * t + math.sin(a) * w * math.sin(math.pi * t), y + math.sin(a) * l * t - math.cos(a) * w * math.sin(math.pi * t)))
        d.polygon(puntos, fill=255)
    return np.asarray(im.filter(ImageFilter.GaussianBlur(7)), dtype=np.float32) / 255.0


def borde(ancho):
    """1 en el dobladillo, que se apaga hacia arriba."""
    y = np.linspace(0, 1, TAM)
    return np.clip((y - (1 - ancho)) / ancho, 0, 1)[:, None] ** 1.6 * np.ones((1, TAM))


def guardar(nombre, rgb, alfa=None):
    data = np.clip(rgb, 0, 1)
    if alfa is not None:
        data = np.dstack((data, np.clip(alfa, 0, 1)))
    im = Image.fromarray((data * 255 + 0.5).astype(np.uint8), "RGBA" if alfa is not None else "RGB")
    im.save(os.path.join(SALIDA, nombre))
    print("textura", nombre)


def tela(semilla, rampa_color, estrellas, hojas, ancho_borde):
    base = rampa_color * (0.95 + 0.1 * ruido(semilla, 64))[..., None]
    base = base * (1 - hojas[..., None] * 0.28) + PERLA * hojas[..., None] * 0.28
    glow = borde(ancho_borde)
    base = base * (1 - glow[..., None] * 0.8) + (MARFIL * 0.6 + ORO * 0.4) * glow[..., None] * 0.8
    base = base * (1 - estrellas[..., None]) + ORO * estrellas[..., None]
    emision = base * 0.26 + ORO * (estrellas[..., None] * 0.9 + glow[..., None] ** 2 * 0.55)
    return base, emision


def main():
    os.makedirs(SALIDA, exist_ok=True)

    color, emision = tela(1, rampa([(0, PERLA), (0.25, CELESTE), (0.75, CELESTE), (1, MARFIL)]),
                          mascara_estrellas(11, 26, 0.45, 0.92, 12, 30), mascara_hojas(12, 90, 0.15, 1.0), 0.13)
    guardar("T_Prota_Manto_Color.png", color)
    guardar("T_Prota_Manto_Emision.png", emision)

    color, emision = tela(2, rampa([(0, AZUL_GRIS), (0.35, LAVANDA), (0.8, CELESTE), (1, MARFIL)]),
                          mascara_estrellas(21, 16, 0.5, 0.9, 10, 24), mascara_hojas(22, 70, 0.2, 1.0), 0.16)
    guardar("T_Prota_Falda_Color.png", color)
    guardar("T_Prota_Falda_Emision.png", emision)

    # Velo: marfil translúcido; el dobladillo es más opaco y dorado.
    color, emision = tela(3, rampa([(0, PERLA), (0.6, MARFIL), (1, MARFIL)]), mascara_estrellas(31, 14, 0.4, 0.92, 9, 20), mascara_hojas(32, 50, 0.3, 1.0), 0.18)
    alfa = np.linspace(0.42, 0.72, TAM)[:, None] * np.ones((1, TAM)) + borde(0.16) * 0.28
    guardar("T_Prota_Velo_Color.png", color, alfa)
    guardar("T_Prota_Velo_Emision.png", emision)

    # Cabello: raíz perla, puntas cálidas. V = 1 en la raíz, es decir, en la fila superior.
    color = rampa([(0, PERLA), (0.7, MARFIL), (1, MARFIL * 0.85 + ORO * 0.15)])
    color = color * (0.985 + 0.03 * ruido(4, 64))[..., None]
    guardar("T_Prota_Cabello_Color.png", color)
    guardar("T_Prota_Cabello_Emision.png", color * 0.26 + ORO * borde(0.16)[..., None] ** 2 * 0.16)


main()
