"""Textura de la protagonista VIVA para la introducción: el mismo modelo y la misma ropa, con piel de color y ojos vivos.

Uso: python Tools/Intro/textura_protagonista_viva.py
Lee   Assets/Personaje/Unity/Textures/T_Personaje_BaseColor.png   (no se modifica)
Crea  Assets/Personaje/Intro/T_Personaje_Viva_BaseColor.png

- Piel: en la textura original es un gris oscuro neutro (rostro, orejas, manos, piernas), distinto de las telas lavanda y
  marfil. Se pasa a un moreno cálido conservando el sombreado pintado (misma luminosidad relativa).
- Ojos: los dos óvalos de luz del espíritu se pintan como ojos vivos (iris violeta, pupila, dos brillos). Cada ojo está
  en su propia isla UV, girada; las posiciones y la orientación se midieron en Blender proyectando rayos sobre el rostro
  (centro en píxeles y derivadas de la UV respecto a la cara: x hacia la derecha de la imagen, z hacia arriba).
- Un rubor muy suave bajo cada ojo.
- islas_piel.png (junto a este script) marca las islas UV que son piel de verdad (más de la mitad de sus píxeles son
  gris piel) y su margen. Sin ella, las manchas grises del interior de la capa también se volvían morenas. Se obtuvo
  una vez en Blender rasterizando las 1327 islas UV del FBX; no hace falta Blender para volver a generar la textura.
"""
import os

import numpy as np
from PIL import Image
from scipy import ndimage as nd

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
ORIGEN = os.path.join(RAIZ, "Assets", "Personaje", "Unity", "Textures", "T_Personaje_BaseColor.png")
ISLAS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "islas_piel.png")
DESTINO = os.path.join(RAIZ, "Assets", "Personaje", "Intro", "T_Personaje_Viva_BaseColor.png")

# Ojo: centro en la textura (x, y desde arriba) y derivadas píxel/metro respecto a la cara (x a la derecha, z arriba).
OJOS = [
    {"c": (4014.1, 2860.1), "dx": (981.5, 551.5), "dz": (537.7, -991.9)},
    {"c": (999.9, 3885.0), "dx": (-374.5, -1022.0), "dz": (1025.9, -434.9)},
]
RADIO = 0.0215  # radio del ojo en metros (escala del FBX)

PIEL = np.array((0.60, 0.40, 0.30))      # moreno cálido (sRGB) para el gris medio 0.5 del original
RUBOR = np.array((0.80, 0.44, 0.40))
CONTORNO = np.array((0.12, 0.07, 0.09))
IRIS_ALTO = np.array((0.20, 0.13, 0.27))
IRIS_BAJO = np.array((0.55, 0.44, 0.72))
PUPILA = np.array((0.07, 0.04, 0.09))


def main():
    im = np.asarray(Image.open(ORIGEN).convert("RGB")).astype(np.float32) / 255.0
    H, W, _ = im.shape
    mx = im.max(2)
    mn = im.min(2)
    sat = (mx - mn) / np.maximum(mx, 1e-4)
    islas = np.asarray(Image.open(ISLAS).convert("L")) > 127
    piel = (mx < 0.62) & (sat < 0.2) & islas
    # Borde suave de la máscara: los píxeles de transición se mezclan, sin dientes de sierra.
    alfa = nd.gaussian_filter(piel.astype(np.float32), 1.2)
    alfa = np.clip(alfa * 1.4, 0, 1)[..., None]
    lum = im.mean(2, keepdims=True)
    tono = PIEL * np.clip(lum / 0.5, 0.35, 1.35) ** 0.9
    out = im * (1 - alfa) + tono * alfa

    brillo = mx > 0.7
    etiquetas, _ = nd.label(brillo)
    for ojo in OJOS:
        cx, cy = ojo["c"]
        J = np.array([[ojo["dx"][0], ojo["dz"][0]], [ojo["dx"][1], ojo["dz"][1]]])  # píxel = J · (x, z)
        Jinv = np.linalg.inv(J)
        x0, x1 = int(cx - 70), int(cx + 70)
        y0, y1 = int(cy - 70), int(cy + 70)
        ys, xs = np.mgrid[y0:y1, x0:x1]
        d = np.stack([xs - cx, ys - cy], axis=-1) @ Jinv.T  # (x, z) en metros
        u = d[..., 0] / RADIO
        v = d[..., 1] / RADIO
        r = np.sqrt(u * u + (v * 0.92) ** 2)

        # El óvalo de luz original (y su halo) se cubre con piel antes de pintar el ojo.
        comp = etiquetas == etiquetas[int(cy), int(cx)]
        halo = nd.binary_dilation(comp[y0:y1, x0:x1], iterations=14)
        bloque = out[y0:y1, x0:x1]
        # Se cubre con la piel que lo rodea (su color medio), con el borde difuminado.
        anillo = nd.binary_dilation(halo, iterations=10) & ~halo & piel[y0:y1, x0:x1]
        alrededor = bloque[anillo].mean(0) if anillo.any() else PIEL
        ah = np.clip(nd.gaussian_filter(halo.astype(np.float32), 3.0) * 1.6, 0, 1)[..., None]
        bloque[:] = bloque * (1 - ah) + alrededor * ah

        # Rubor bajo el ojo, hacia fuera.
        ru = np.exp(-(((u - 0.15) / 1.3) ** 2 + ((v + 1.55) / 0.7) ** 2))[..., None] * 0.22
        bloque[:] = bloque * (1 - ru) + RUBOR * ru

        dentro = r < 1.0
        k = np.clip((v + 1) / 2, 0, 1)[..., None]
        iris = IRIS_BAJO * (1 - k) + IRIS_ALTO * k
        col = np.where((r > 0.86)[..., None], CONTORNO, iris)
        col = np.where((v > 0.62 + 0.15 * (1 - np.abs(u)))[..., None] & dentro[..., None], CONTORNO, col)  # párpado
        pup = np.sqrt((u / 0.36) ** 2 + ((v - 0.05) / 0.46) ** 2) < 1
        col = np.where(pup[..., None], PUPILA, col)
        b1 = np.sqrt(((u - 0.32) / 0.24) ** 2 + ((v - 0.30) / 0.27) ** 2) < 1
        b2 = np.sqrt(((u + 0.30) / 0.11) ** 2 + ((v + 0.40) / 0.11) ** 2) < 1
        col = np.where((b1 | b2)[..., None], np.array((1.0, 0.98, 0.95)), col)
        # Antialias del borde del ojo.
        a = np.clip((1.0 - r) / 0.08, 0, 1)[..., None]
        bloque[:] = bloque * (1 - a) + col * a
        out[y0:y1, x0:x1] = bloque

    os.makedirs(os.path.dirname(DESTINO), exist_ok=True)
    Image.fromarray((np.clip(out, 0, 1) * 255 + 0.5).astype(np.uint8)).save(DESTINO)
    print("Textura viva:", DESTINO, "piel", round(float(piel.mean()) * 100, 1), "%")


if __name__ == "__main__":
    main()
