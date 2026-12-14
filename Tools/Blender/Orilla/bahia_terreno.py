"""La bahía en herradura: un solo terreno de acantilados, con luz horneada en los vértices.

Uso: blender -b --factory-startup --python Tools/Blender/Orilla/bahia_terreno.py
Salida: Assets/04_Models/Orilla/Bahia_Lejos.fbx, Bahia_Cerca.fbx y Assets/03_Materials/Orilla/T_Orilla_Altura.png
"""
import os
import sys

import bpy
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bahia_mapa as M  # noqa: E402
import orilla_lib as L  # noqa: E402
from orilla_lib import crestas, fbm, suave  # noqa: E402

# Farallones dentro de la bahía: dan escala y capas a media distancia. (x, y, radio, altura)
FARALLONES = ((118, 58, 13, 30), (150, 96, 9, 20), (300, 214, 15, 26), (440, 190, 18, 30), (560, 150, 24, 56), (616, 96, 15, 34), (340, -250, 40, 86), (560, -290, 26, 60))


def distancia_camino(x, y, puntos):
    """Distancia a una polilínea y altura interpolada del punto más cercano."""
    mejor = np.full(np.shape(x), 1e9)
    suma = np.zeros(np.shape(x))
    pesos = np.zeros(np.shape(x))
    for (ax, ay, az), (bx, by, bz) in zip(puntos[:-1], puntos[1:]):
        ux, uy = bx - ax, by - ay
        t = np.clip(((x - ax) * ux + (y - ay) * uy) / (ux * ux + uy * uy), 0, 1)
        d = np.hypot(x - (ax + ux * t), y - (ay + uy * t))
        mejor = np.minimum(d, mejor)
        # Media ponderada y no el tramo más cercano: en una curva cerrada no queda un escalón entre dos tramos.
        w = 1.0 / (d + 0.6) ** 4
        suma += w * (az + (bz - az) * t)
        pesos += w
    return mejor, suma / pesos


def tallar(x, y, h):
    """Caminos y explanadas: un corte estrecho en la roca aprobada. La silueta de la bahía no cambia."""
    for _, cx, cy, rx, ry, ladera, z in M.PLAZAS:
        d = np.sqrt(((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2)
        borde = 1.0 + 0.16 * (fbm(x, y, 30, 77, 3) - 0.5)
        k = 1 - suave(borde, borde + ladera / min(rx, ry), d)
        h = h * (1 - k) + (z + 0.5 * (fbm(x, y, 12, 78, 2) - 0.5) * (1 - suave(0.0, 1.0, 1 - d))) * k
    for _, ancho, ladera, puntos in M.CAMINOS:
        d, z = distancia_camino(x, y, puntos)
        k = 1 - suave(ancho, ancho + ladera, d)
        h = h * (1 - k) + z * k
    return h


def lejos_de_caminos(x, y, margen=5.5):
    x, y = np.array([float(x)]), np.array([float(y)])
    for _, ancho, _, puntos in M.CAMINOS:
        if distancia_camino(x, y, puntos)[0][0] < ancho + margen:
            return False
    for _, cx, cy, rx, ry, _, _ in M.PLAZAS:
        if ((x[0] - cx) / (rx + margen)) ** 2 + ((y[0] - cy) / (ry + margen)) ** 2 < 1:
            return False
    return True


def altura(x, y):
    """Altura del terreno en metros, con caminos y explanadas tallados."""
    return tallar(x, y, altura_base(x, y))


def altura_base(x, y):
    """Terreno aprobado de la bahía, antes de tallar. El nivel medio de las nubes es z = 0."""
    wx = x + 60 * (fbm(x, y, 340, 3, 3) - 0.5)
    wy = y + 60 * (fbm(x, y, 340, 9, 3) - 0.5)
    dx, dy = (wx - L.CENTRO[0]) / L.RADIOS[0], (wy - L.CENTRO[1]) / L.RADIOS[1]
    r = np.sqrt(dx * dx + dy * dy)
    ang = np.arctan2(dy, dx)  # 0 este, pi/2 norte, pi oeste
    # Ensenadas y cabos: la orilla interior no es una elipse limpia.
    borde = 1.0 + 0.2 * (fbm(ang * 90.0, r * 0, 80, 5, 4) - 0.5) + 0.05 * np.sin(ang * 7.0 + 1.0)
    tierra = suave(borde, borde + 0.34, r)

    # Altura de la orilla: baja junto a la protagonista, sube por el norte y culmina en el cabo.
    t = np.clip((np.pi - np.where(ang < -1.2, ang + 2 * np.pi, ang)) / np.pi, -0.2, 1.3)  # 0 oeste, 1 este
    base = 26 + 96 * suave(0.05, 0.42, t) + 40 * suave(0.72, 1.0, t)
    # Hacia el sur, al abrirse la bahía, el terreno se hunde en el mar de nubes: solo quedan las dos puntas.
    boca = suave(-110, 10, y + 26 * np.sin(x * 0.011))
    punta_faro = np.exp(-(((x - L.FARO[0]) / 92) ** 2 + ((y - L.FARO[1]) / 86) ** 2))
    punta_inicio = np.exp(-(((x + 90) / 150) ** 2 + ((y + 70) / 150) ** 2))
    boca = np.maximum(boca, np.maximum(punta_faro, punta_inicio) ** 0.5)

    # Cordilleras detrás: capas de cumbres que suben hacia el norte y el este.
    fuera = np.clip(r - borde - 0.34, 0, None)
    sierra = (1 - np.exp(-fuera * 1.15)) * (170 + 250 * crestas(x + 300, y, 520, 21, 5)) * suave(0.0, 0.8, fuera)

    # El este queda abierto: el faro se recorta contra el cielo, en la punta de una península.
    norte = suave(0.22, 0.85, np.where(ang < -1.2, ang + 2 * np.pi, ang))
    abierto = np.maximum(norte, punta_faro ** 0.5)
    tierra = tierra * abierto
    sierra = sierra * norte

    h = tierra * (base * (0.72 + 0.56 * fbm(x, y, 150, 7, 4))) + sierra
    h = h * boca - 44 * (1 - tierra * boca)

    # Farallones: agujas irregulares con varias puntas.
    for fx, fy, fr, fh in FARALLONES:
        rad = fr * (0.5 + 0.7 * crestas(x, y, 46, abs(int(fx)) + 5, 3) + 0.42 * crestas(x, y, 15, abs(int(fy)) + 9, 3))
        d = np.sqrt((x - fx) ** 2 + (y - fy) ** 2) / rad
        cima = 0.3 + 1.05 * crestas(x + fx, y, 26, abs(int(fy)) + 300, 4)
        pico = (1 - suave(0.42, 1.1, d)) ** 0.7 * (fh * cima + 44)
        h = np.maximum(h, pico - 44)

    # Barrancos y estratos: lo que hace que la piedra se lea como acantilado.
    roca = np.clip(h / 40.0, 0, 1)
    h = h + roca * 46 * (crestas(wx, wy, 130, 41, 5) - 0.55) + roca * 16 * (fbm(x, y, 26, 44, 3) - 0.5)
    paso = 9.0 + 7.0 * fbm(x, y, 210, 45, 2)
    esc = np.floor(h / paso) * paso
    frac = (h - esc) / paso
    h = np.where(h > 3, esc + paso * frac ** 2.6 * 0.9 + (h - esc) * 0.1, h)

    # Terraza del cabo y del reloj: planas arriba y cortadas a pico por los lados, con el borde roto.
    for (cx, cy), z, rad in ((L.FARO, L.Z_CABO, 84.0), (L.RELOJ, L.Z_RELOJ, 74.0)):
        d = np.sqrt((x - cx) ** 2 + (y - cy) ** 2) / (0.62 + 0.86 * crestas(x, y, 74, 88, 5))
        # Escalones de roca al pie: el cabo baja por bancales rotos, no como un cilindro.
        for f, zz in ((1.62, z * 0.22), (1.3, z * 0.52)):
            b = 1 - suave(rad * f, rad * (f + 0.16), d)
            h = np.maximum(h, -44 * (1 - b) + zz * b + b * 18 * (crestas(x, y, 44, 90, 4) - 0.5))
        k = 1 - suave(rad, rad * 1.12, d)
        h = np.maximum(h, h * (1 - k) + z * k)
        arriba = 1 - suave(rad * 0.72, rad * 0.86, d)
        h = h * (1 - arriba) + z * arriba

    # La playa: rampa suave hacia las nubes; el acantilado queda detrás, al oeste y al noroeste.
    px, py = x + 10, y - 2
    dentro = np.exp(-((px / 118) ** 2 + (py / 96) ** 2) ** 1.4)
    playa = 1.5 - (px - 8) * 0.075 + 1.6 * (fbm(x, y, 34, 61, 4) - 0.5) + 0.6 * (fbm(x, y, 7, 62, 3) - 0.5) - suave(30, 92, px + 12 * fbm(x, y, 60, 63, 2)) * 42
    return h * (1 - dentro) + playa * dentro


def colores(x, y, h, nz):
    """Albedo por pendiente y altura."""
    pendiente = 1 - nz
    tono = fbm(x, y, 46, 71, 4)
    banda = 0.5 + 0.5 * np.sin(h * 0.62 + 5 * fbm(x, y, 90, 72, 3))
    roca = L.BASALTO[None, :] * (1 - tono[:, None]) + L.PIEDRA[None, :] * tono[:, None]
    roca = roca * (0.84 + 0.3 * banda[:, None])
    musgo = suave(0.34, 0.12, pendiente) * suave(0.25, 0.65, fbm(x, y, 22, 73, 4))
    arena = suave(9.0, 4.0, h) * suave(0.4, 0.14, pendiente)
    cumbre = suave(240, 420, h)
    c = roca * (1 - musgo[:, None]) + L.MUSGO[None, :] * musgo[:, None]
    c = c * (1 - arena[:, None]) + L.ARENA[None, :] * arena[:, None]
    return c * (1 - cumbre[:, None]) + L.PIEDRA_CLARA[None, :] * cumbre[:, None]


def normales(H, paso):
    gx, gy = np.gradient(H, paso)
    n = np.stack((-gx, -gy, np.ones_like(H)), axis=-1)
    return n / np.linalg.norm(n, axis=-1, keepdims=True)


def visibilidad(H, paso):
    """Sombra del sol: marcha sobre el campo de alturas hacia el sol. 0 en sombra, 1 al sol."""
    s = L.sol()
    v = np.ones_like(H)
    plano = np.hypot(s[0], s[1])
    dx, dy, pendiente = s[0] / plano, s[1] / plano, s[2] / plano
    ii, jj = np.indices(H.shape)
    d = paso
    while d < 260:
        a = np.clip((ii + dx * d / paso).astype(np.int64), 0, H.shape[0] - 1)
        b = np.clip((jj + dy * d / paso).astype(np.int64), 0, H.shape[1] - 1)
        exceso = H[a, b] - (H + d * pendiente)
        v = np.minimum(v, 1 - suave(0.0, 6.0 + d * 0.05, exceso))
        d = d * 1.16 + paso
    return v


def desenfoque(H, radio):
    r = H.copy()
    for eje in (0, 1):
        n = r.shape[eje]
        cero = np.zeros_like(np.take(r, [0], axis=eje))
        c = np.cumsum(np.concatenate((cero, r), axis=eje), axis=eje)
        i = np.arange(n)
        a, b = np.clip(i - radio, 0, n), np.clip(i + radio + 1, 0, n)
        ancho = (b - a).astype(np.float64).reshape((-1, 1) if eje == 0 else (1, -1))
        r = (np.take(c, b, axis=eje) - np.take(c, a, axis=eje)) / ancho
    return r


def campos(xs, ys, paso):
    X, Y = np.meshgrid(xs, ys, indexing="ij")
    H = altura(X, Y)
    N = normales(H, paso)
    vis = visibilidad(H, paso)
    ao = np.clip(1 - (desenfoque(H, max(2, int(24 / paso))) - H) / 16.0, 0.3, 1.0)
    c = colores(X.ravel(), Y.ravel(), H.ravel(), N[..., 2].ravel())
    # Los caminos se gastan: la tierra pisada y las losas se leen desde lejos.
    pisado = np.zeros(X.shape)
    for _, ancho, _, puntos in M.CAMINOS:
        d, _ = distancia_camino(X, Y, puntos)
        pisado = np.maximum(pisado, 1 - suave(ancho * 0.8, ancho + 1.5, d))
    pisado = pisado.ravel()
    c = c * (1 - pisado[:, None] * 0.7) + L.PIEDRA_CLARA[None, :] * 0.62 * pisado[:, None] * 0.7
    arena_abierta = suave(12.0, 5.0, H).ravel()
    alfa = (0.15 + 0.85 * vis).ravel() * ao.ravel()
    alfa = alfa + (0.82 - alfa) * arena_abierta * 0.8
    return X, Y, H, np.concatenate((c, alfa[:, None]), axis=1).reshape(X.shape + (4,))


def en_agujero(X, Y):
    m = np.zeros(X.shape, dtype=bool)
    for x0, x1, y0, y1 in M.AGUJEROS:
        m |= (X > x0) & (X < x1) & (Y > y0) & (Y < y1)
    return m


def rejilla(nombre, X, Y, H, C):
    verts = np.stack((X.ravel(), Y.ravel(), H.ravel()), axis=1)
    idx = np.arange(X.size).reshape(X.shape)
    caras = np.stack((idx[:-1, :-1], idx[1:, :-1], idx[1:, 1:], idx[:-1, 1:]), axis=-1).reshape(-1, 4)
    # La roca se abre donde se entra a las Galerías.
    cx, cy = (X[:-1, :-1] + X[1:, 1:]).ravel() / 2, (Y[:-1, :-1] + Y[1:, 1:]).ravel() / 2
    return L.malla_color(nombre, verts, caras[~en_agujero(cx, cy)], C.reshape(-1, 4))


def construir_colision(losetas):
    """Colisión basta de lo que no tiene loseta. No se dibuja: evita topes contra la malla lejana."""
    paso = 12.0
    xs = np.arange(-560.0, 1500.0 + paso, paso)
    ys = np.arange(-420.0, 1500.0 + paso, paso)
    X, Y = np.meshgrid(xs, ys, indexing="ij")
    H = altura(X, Y)
    m = np.zeros(X.shape, dtype=bool)
    for r in losetas:
        m |= (X > r[0] - paso) & (X < r[1] + paso) & (Y > r[2] - paso) & (Y < r[3] + paso)
    d = ORILLA_DETALLE
    m |= (X > d[0] - paso) & (X < d[1] + paso) & (Y > d[2] - paso) & (Y < d[3] + paso)
    # Las Galerías pasan por debajo de la bahía: ahí tampoco debe quedar colisión.
    m |= (X > 646) & (X < 742) & (Y > 36) & (Y < 304)
    # Bajo las losetas se hunde por debajo de todo: no debe asomar dentro de las Galerías.
    H = np.where(m, np.minimum(H - 60.0, -120.0), H)
    C = np.zeros(X.shape + (4,))
    rejilla("Bahia_Colision", X, Y, H, C)


# Mundo caminable: losetas de 2 m de paso solo donde el jugador puede estar.
MUNDO = (-40.0, 880.0, -200.0, 440.0)
TAM_LOSETA, PASO_LOSETA = 64.0, 2.0
ORILLA_DETALLE = (-170.0, 150.0, -150.0, 170.0)


def losetas_activas():
    """Devuelve la lista de rectángulos (x0, x1, y0, y1) con zona jugable."""
    x0, x1, y0, y1 = MUNDO
    xs = np.arange(x0, x1, 8.0)
    ys = np.arange(y0, y1, 8.0)
    X, Y = np.meshgrid(xs, ys, indexing="ij")
    interes = np.zeros(X.shape, dtype=bool)
    for _, ancho, ladera, puntos in M.CAMINOS:
        d, _ = distancia_camino(X, Y, puntos)
        interes |= d < ancho + ladera + 22
    for _, cx, cy, rx, ry, ladera, _ in M.PLAZAS:
        interes |= ((X - cx) / (rx + ladera + 22)) ** 2 + ((Y - cy) / (ry + ladera + 22)) ** 2 < 1
    interes |= np.hypot(X - L.FARO[0], Y - L.FARO[1]) < 150
    interes |= np.hypot(X - L.RELOJ[0], Y - L.RELOJ[1]) < 110
    res = []
    n = int(TAM_LOSETA)
    for tx in np.arange(x0, x1, TAM_LOSETA):
        for ty in np.arange(y0, y1, TAM_LOSETA):
            r = (tx, tx + TAM_LOSETA, ty, ty + TAM_LOSETA)
            dentro_orilla = r[0] >= ORILLA_DETALLE[0] and r[1] <= ORILLA_DETALLE[1] and r[2] >= ORILLA_DETALLE[2] and r[3] <= ORILLA_DETALLE[3]
            if not dentro_orilla and np.any(interes[(X >= r[0]) & (X < r[1]) & (Y >= r[2]) & (Y < r[3])] if False else interes & (X >= r[0]) & (X < r[1]) & (Y >= r[2]) & (Y < r[3])):
                res.append(r)
    return res


def bajo_detalle(X, Y, losetas):
    """Máscara de la malla lejana que queda bajo una loseta: se hunde para no pelearse con ella.
    El margen de 5 m solo se deja en el borde exterior de la zona jugable. Antes se dejaba en el borde de cada
    loseta, y en las juntas entre dos losetas vecinas la malla lejana asomaba por encima del camino (pulido 2026-11-27)."""
    def dentro(xx, yy):
        m = np.zeros(X.shape, dtype=bool)
        for r in losetas:
            # Inclusivo: un vértice justo en la junta entre dos losetas pertenece a las dos.
            m |= (xx >= r[0]) & (xx <= r[1]) & (yy >= r[2]) & (yy <= r[3])
        return m

    m = dentro(X, Y)
    for dx, dy in ((5, 0), (-5, 0), (0, 5), (0, -5), (3.6, 3.6), (-3.6, 3.6), (3.6, -3.6), (-3.6, -3.6)):
        m &= dentro(X + dx, Y + dy)
    return m


def construir_losetas(losetas):
    x0, x1, y0, y1 = MUNDO
    p = PASO_LOSETA
    xs = np.arange(x0, x1 + p, p, dtype=np.float64)
    ys = np.arange(y0, y1 + p, p, dtype=np.float64)
    X, Y, H, C = campos(xs, ys, p)
    for k, r in enumerate(losetas):
        i0, i1 = int((r[0] - x0) / p), int((r[1] - x0) / p) + 1
        j0, j1 = int((r[2] - y0) / p), int((r[3] - y0) / p) + 1
        rejilla(f"Loseta_{k:03d}", X[i0:i1, j0:j1], Y[i0:i1, j0:j1], H[i0:i1, j0:j1], C[i0:i1, j0:j1])
    print("ORILLA losetas", len(losetas))


def construir(nombre, x0, x1, y0, y1, paso, recorte=None, losetas=()):
    xs = np.arange(x0, x1 + paso, paso, dtype=np.float64)
    ys = np.arange(y0, y1 + paso, paso, dtype=np.float64)
    X, Y = np.meshgrid(xs, ys, indexing="ij")
    H = altura(X, Y)
    N = normales(H, paso)
    vis = visibilidad(H, paso)
    ao = np.clip(1 - (desenfoque(H, max(2, int(24 / paso))) - H) / 16.0, 0.3, 1.0)
    c = colores(X.ravel(), Y.ravel(), H.ravel(), N[..., 2].ravel())
    arena_abierta = suave(12.0, 5.0, H).ravel()
    alfa = (0.15 + 0.85 * vis).ravel() * ao.ravel()
    alfa = alfa + (0.82 - alfa) * arena_abierta * 0.8  # en la playa la sombra lejana se leería como un reflejo
    if recorte is not None:
        # Bajo la zona detallada se hunde: evita que las dos mallas se peleen.
        rx0, rx1, ry0, ry1 = recorte
        H = np.where((X > rx0) & (X < rx1) & (Y > ry0) & (Y < ry1), H - 6.0, H)
    if len(losetas):
        # 10 m: los caminos tallados (como la Bajamar) son más estrechos que la rejilla de 6 m y la malla lejana
        # tapaba el fondo. Sobre las Galerías solo 5 m, para no asomar dentro de las cuevas (pulido 2026-11-27).
        galerias = (X > 646) & (X < 742) & (Y > 36) & (Y < 304)
        H = np.where(bajo_detalle(X, Y, losetas), H - np.where(galerias, 5.0, 10.0), H)
    verts = np.stack((X.ravel(), Y.ravel(), H.ravel()), axis=1)
    idx = np.arange(X.size).reshape(X.shape)
    caras = np.stack((idx[:-1, :-1], idx[1:, :-1], idx[1:, 1:], idx[:-1, 1:]), axis=-1).reshape(-1, 4)
    return L.malla_color(nombre, verts, caras, np.concatenate((c, alfa[:, None]), axis=1))


def mapa_alturas():
    """Vista cenital para el shader del mar: sabe dónde está la orilla sin pedir la profundidad de la cámara."""
    tam, x0, x1, y0, y1 = 1024, -200.0, 1000.0, -300.0, 700.0
    X, Y = np.meshgrid(np.linspace(x0, x1, tam), np.linspace(y0, y1, tam), indexing="xy")
    v = np.clip((altura(X, Y) + 50.0) / 100.0, 0, 1).astype(np.float32)
    im = bpy.data.images.new("Altura", tam, tam, alpha=False, float_buffer=True)
    im.colorspace_settings.name = "Non-Color"
    im.pixels.foreach_set(np.dstack((v, v, v, np.ones_like(v))).ravel())
    im.filepath_raw = os.path.join(L.PROYECTO, "Assets", "03_Materials", "Orilla", "T_Orilla_Altura.png")
    im.file_format = "PNG"
    im.save()


def main():
    L.limpiar()
    cerca = ORILLA_DETALLE
    losetas = losetas_activas()
    construir("Bahia_Lejos", -560.0, 1500.0, -420.0, 1500.0, 6.0, cerca, losetas)
    L.exportar("Bahia_Lejos")
    L.limpiar()
    construir_losetas(losetas)
    L.exportar("Bahia_Detalle")
    L.limpiar()
    construir_colision(losetas)
    L.exportar("Bahia_Colision")
    L.limpiar()
    construir("Bahia_Cerca", cerca[0] - 4, cerca[1] + 4, cerca[2] - 4, cerca[3] + 4, 1.0)
    L.exportar("Bahia_Cerca")
    mapa_alturas()


if os.path.basename(sys.argv[-1]) == "bahia_terreno.py":
    main()
