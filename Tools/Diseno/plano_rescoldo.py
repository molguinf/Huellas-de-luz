"""Planos de diseño del Mundo 2, El Rescoldo (versión 2, tras la revisión de compatibilidad).

Solo dibuja; no construye nada. Todos los datos salen de Tools/Blender/Rescoldo/rescoldo_mapa.py, la misma fuente que usan
la validación (validar_rescoldo.py), Blender y Unity. Convención de la Bahía: +X este, +Y norte, Z altura, en metros.
Uso: python Tools/Diseno/plano_rescoldo.py [carpeta_salida]   (por defecto Docs/Mundo2)
Genera plano_rescoldo.png (desde arriba), alzado_pared_norte.png y perfil_vado.png.
"""
import math
import os
import sys

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt  # noqa: E402
import numpy as np  # noqa: E402
from matplotlib.patches import Circle, Polygon, Rectangle  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
sys.path.insert(0, os.path.join(ROOT, "Tools", "Blender", "Rescoldo"))
import rescoldo_mapa as M  # noqa: E402

SALIDA = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, "Docs", "Mundo2")

FONDO, PARED, SUELO, GRIETA = "#16131c", "#3a3046", "#211c29", "#e0662f"
RUTA, OPCIONAL, ALMA, ACERTIJO, SECRETO, GUARDIAN = "#f2b84b", "#9fb7d9", "#ffffff", "#ff8a5c", "#b98cff", "#ffe9a8"
GUIADO, POMEZ, TEXTO, GRIS = "#7fe0c4", "#cfc4b8", "#f4ecff", "#9a90a6"

ZONAS = {
    "1 El Ojo": M.S["Ojo"], "2 Llano de los Sentados": M.S["Llano"], "3 Las Celdas": M.CELDAS_PIE, "4 La Fragua Mayor": M.S["Fragua"],
    "5 Cantera de Obsidiana": M.S["Obsidiana_Entrada"], "6 Los Fuelles": M.FUELLES, "7 Pie de la Escala": M.PIE_ESCALA,
    "8 Vado de Pómez": M.PIEDRAS[len(M.PIEDRAS) // 2][:3], "9 Gran Escala": M.escala(M.LARGO_ESCALA / 2), "10 El Borde": M.PUERTA,
}
ALMAS = {"Guardián (llegada)": M.S["Guardian_Llegada"], "Amparo": M.S["Amparo"], "Lía": M.CELDA_LIA, "Bastián": M.S["Bastian"],
         "Vera": M.S["Vera"], "Damián": M.DAMIAN, "Guardián (final)": M.S["Guardian_Borde"], "Ciro*": M.S["Jardin_Vidrio"], "Fermín*": M.S["Fermin"]}
ACERTIJOS = {"A1": M.CELDAS_NIVEL_60, "A2": M.S["Vera"], "A3": M.FUELLES, "A4": M.PIE_ESCALA, "A5": M.PIEDRAS[20][:3],
             "A6": M.escala([a for n, a, b, za, zb in M.PERFIL if n == "Hueco"][0])}
SECRETOS = {"S1 La Brecha": M.BRECHA, "S2 Boca de la Chimenea": M.S["Chimenea_Boca"], "S3 Jardín de Vidrio": M.S["Jardin_Vidrio"],
            "S5 Trozo del Escalón": M.TROZO_ESCALON}


def linea(ax, pts, color, ancho=2.6, estilo="-", alfa=1.0, z=4):
    p = np.array([q[:2] for q in pts], float)
    ax.plot(p[:, 0], p[:, 1], estilo, color=color, lw=ancho, alpha=alfa, zorder=z, solid_capstyle="round")


def plano():
    fig, ax = plt.subplots(figsize=(14, 14), dpi=110)
    fig.patch.set_facecolor(FONDO)
    ax.set_facecolor(FONDO)

    ang = np.linspace(0, 2 * np.pi, 720)
    r_in = np.array([M.pared(a) for a in ang])
    r_out = r_in + 70
    ax.fill(np.r_[r_out * np.cos(ang), (r_in * np.cos(ang))[::-1]], np.r_[r_out * np.sin(ang), (r_in * np.sin(ang))[::-1]], color=PARED, zorder=1)
    ax.fill(r_in * np.cos(ang), r_in * np.sin(ang), color=SUELO, zorder=1)
    g = math.radians(258.7)
    bx, by = M.BRECHA[:2]
    ax.add_patch(Polygon([(bx - 9, by + 2), (bx + 9, by + 2), (bx + 14, by - 72), (bx - 14, by - 72)], color=FONDO, zorder=2))

    ax.add_patch(Circle((0, 0), M.R_HERIDA, color=GRIETA, alpha=0.20, zorder=2))
    ax.add_patch(Circle((0, 0), M.R_HERIDA, fill=False, ec=GRIETA, lw=1.5, ls="--", zorder=2))
    ax.add_patch(Circle((0, 0), M.R_COLUMNA, color="#4a3f52", zorder=3))
    ax.add_patch(Circle((0, 0), 12, color="#1a1520", ec=RUTA, lw=1.2, zorder=3))

    # Terrazas talladas al pie de la pared (Celdas y Fuelles) y la cantera.
    for g0, g1, prof in ((168, 200, 30), (127, 140, 32)):
        a = np.radians(np.linspace(g0, g1, 30))
        ri = np.array([M.pared(t) for t in a])
        ax.fill(np.r_[ri * np.cos(a), ((ri - prof) * np.cos(a))[::-1]], np.r_[ri * np.sin(a), ((ri - prof) * np.sin(a))[::-1]], color="#5b4e66", alpha=0.75, zorder=3)
    ax.add_patch(Polygon([(240, -70), (305, -80), (318, 125), (250, 118)], color="#2c2a3e", ec="#7d6fb0", lw=1.2, zorder=3))

    # Gran Escala, Rellano y Borde, pegados a la pared.
    s = np.linspace(0, M.LARGO_ESCALA, 400)
    e = np.array([M.escala(v)[:2] for v in s])
    ax.plot(e[:, 0], e[:, 1], color=RUTA, lw=4.5, zorder=6, solid_capstyle="butt")
    hueco = [a for n, a, b, za, zb in M.PERFIL if n == "Hueco"][0]
    h = np.array([M.escala(v)[:2] for v in np.linspace(hueco, hueco + M.HUECO, 20)])
    ax.plot(h[:, 0], h[:, 1], color=FONDO, lw=5, zorder=7)
    a = np.radians(np.linspace(M.ANGULO_RELLANO - 2.3, M.ANGULO_RELLANO + 2.3, 20))
    ri = np.array([M.pared(t) for t in a])
    ax.fill(np.r_[(ri - 1) * np.cos(a), ((ri - 1 - M.FONDO_RELLANO) * np.cos(a))[::-1]], np.r_[(ri - 1) * np.sin(a), ((ri - 1 - M.FONDO_RELLANO) * np.sin(a))[::-1]],
            color=RUTA, alpha=0.6, zorder=6)
    rx, ry, _ = M.ESCALON_ROTO
    ax.scatter([rx], [ry], s=120, color=GRIETA, marker="x", zorder=9, lw=2.5)

    # Vado: piedras a su radio real, columnas de corriente.
    for x, y, z, r, tramo in M.PIEDRAS:
        if tramo.startswith("Columna"):
            ax.add_patch(Circle((x, y), r, color=GUIADO, alpha=0.55, zorder=5))
        else:
            ax.add_patch(Circle((x, y), r, color=POMEZ, alpha=0.9, zorder=5))
    linea(ax, M.EJE_VADO, RUTA, 1.2, ":", 0.8)

    for _, ancho, pts in M.CAMINOS:
        opcional = _ == "Senda_Brecha"
        linea(ax, pts, OPCIONAL if opcional else RUTA, 1.8 if opcional else 2.6, "--" if opcional else "-")
    for _, pts in M.TOBOGANES:
        linea(ax, pts, GUIADO, 2.2, "--")
    for _, pts in M.ASCENSOS:
        linea(ax, pts, GUIADO, 2.2, ":")
    linea(ax, [(250, 30), (200, 20), (120, 8), (42, 0)], GRIETA, 5, "-", 0.45, 3)                # veta de brasas
    linea(ax, [M.FUELLES, (-150, 150), (-90, 80), (-30, 20)], "#9fb7d9", 3.0, ":", 0.6, 3)      # ductos
    for p in M.SALTOS_BRECHA + M.SALTOS_TROZO:
        ax.add_patch(Circle(p[:2], p[3], color=OPCIONAL, alpha=0.8, zorder=5))

    desplazar = {"1 El Ojo": (-80, -30), "5 Cantera de Obsidiana": (-10, 70), "7 Pie de la Escala": (-95, -30), "9 Gran Escala": (-70, 30),
                 "10 El Borde": (0, 30), "8 Vado de Pómez": (-85, 5), "6 Los Fuelles": (40, -40), "3 Las Celdas": (60, 0)}
    for n, (x, y, z) in ZONAS.items():
        dx, dy = desplazar.get(n, (0, 0))
        ax.text(x + dx, y + dy + 14, f"{n}\n{z:.0f} m", color=TEXTO, fontsize=10, ha="center", va="bottom", weight="bold", zorder=11,
                bbox=dict(boxstyle="round,pad=0.25", fc="#16131ccc", ec="none"))
    for n, (x, y, z) in ALMAS.items():
        c = GUARDIAN if n.startswith("Guardián") else ALMA
        ax.scatter([x], [y], s=60, color=c, ec="#16131c", zorder=10)
        ax.text(x + 7, y - 4, n, color=c, fontsize=8, zorder=10, va="top")
    for n, (x, y, z) in ACERTIJOS.items():
        ax.scatter([x], [y], s=100, color=ACERTIJO, marker="D", ec="#16131c", zorder=10)
        ax.text(x - 7, y + 4, n, color=ACERTIJO, fontsize=9, ha="right", zorder=10, weight="bold")
    for n, (x, y, z) in SECRETOS.items():
        ax.scatter([x], [y], s=110, color=SECRETO, marker="*", zorder=10)
        ax.text(x + 7, y + 3, n, color=SECRETO, fontsize=8, zorder=10)
    for n, x, y, z in M.CHECKPOINTS:
        ax.scatter([x], [y], s=30, color="#7fe0c4", marker="s", zorder=9, ec="#16131c")

    ax.text(rx + 8, ry - 14, "escalón roto (245 m)", color=GRIETA, fontsize=8.5, zorder=11)
    ax.plot([-360, -260], [-385, -385], color=TEXTO, lw=3)
    ax.text(-310, -378, "100 m", color=TEXTO, ha="center", fontsize=9)
    ax.annotate("N", xy=(360, 360), xytext=(360, 320), color=TEXTO, ha="center", fontsize=12, weight="bold",
                arrowprops=dict(arrowstyle="-|>", color=TEXTO))
    leyenda = [("Ruta principal y caminos (4,8 m; puentes 6 m)", RUTA, "-"), ("Opcional", OPCIONAL, "--"), ("Tobogán de ceniza (bajada guiada)", GUIADO, "--"),
               ("Corriente (subida guiada, ida y vuelta)", GUIADO, ":"), ("Veta de brasas (tras A2)", GRIETA, "-")]
    for i, (t, c, st) in enumerate(leyenda):
        y = 392 - i * 15
        ax.plot([-395, -365], [y, y], st, color=c, lw=3)
        ax.text(-358, y, t, color=TEXTO, fontsize=8.5, va="center")
    simbolos = [("o", ALMA, "Alma (* opcional)"), ("D", ACERTIJO, "Acertijo"), ("*", SECRETO, "Secreto"), ("s", "#7fe0c4", "Punto de control"),
                ("o", POMEZ, "Piedra de pómez (a escala)"), ("o", GUIADO, "Columna de corriente")]
    for i, (m, c, t) in enumerate(simbolos):
        y = 392 - i * 15
        ax.scatter([150], [y], marker=m, color=c, s=50)
        ax.text(160, y, t, color=TEXTO, fontsize=8.5, va="center")
    ax.set_xlim(-405, 405)
    ax.set_ylim(-400, 405)
    ax.set_aspect("equal")
    ax.axis("off")
    ax.set_title("Mundo 2 · El Rescoldo — plano desde arriba (versión 2, validada contra el controlador)", color=TEXTO, fontsize=14, pad=12)
    fig.savefig(os.path.join(SALIDA, "plano_rescoldo.png"), facecolor=FONDO, bbox_inches="tight")
    plt.close(fig)


def alzado():
    """La pared norte desplegada, vista desde dentro de la caldera: metros de arco (oeste a la izquierda) contra altura."""
    fig, ax = plt.subplots(figsize=(16, 7.5), dpi=110)
    fig.patch.set_facecolor(FONDO)
    ax.set_facecolor(FONDO)

    def arco(grados):
        # 0 en la Puerta (90°); positivo hacia el este, que desde dentro de la caldera, mirando al norte, queda a la derecha.
        return -(math.radians(grados) - math.pi / 2) * 305.0

    g = np.linspace(30, 150, 300)
    borde = np.array([M.altura_borde(math.radians(v)) for v in g])
    xs = np.array([arco(v) for v in g])
    ax.fill_between(xs, 0, borde, color=PARED)
    ax.fill_between(xs, -12, 0, color=SUELO)

    s = np.linspace(0, M.LARGO_ESCALA, 600)
    pts = [M.escala(v) for v in s]
    xe = [arco(M.angulo(p[0], p[1])) for p in pts]
    ze = [p[2] for p in pts]
    hueco = [a for n, a, b, za, zb in M.PERFIL if n == "Hueco"][0]
    en_hueco = [(hueco <= v <= hueco + M.HUECO) for v in s]
    for i in range(len(s) - 1):
        if not en_hueco[i]:
            antes = s[i] <= M.S_ESCALON_ROTO
            ax.plot(xe[i:i + 2], ze[i:i + 2], color=RUTA if antes else "#b38a3a", lw=4 if antes else 3, solid_capstyle="butt",
                    alpha=1 if antes else 0.55)
    xr = arco(M.angulo(*M.ESCALON_ROTO[:2]))
    ax.scatter([xr], [M.Z_ESCALON_ROTO], color=GRIETA, s=140, marker="x", lw=3, zorder=6)
    ax.annotate("escalón roto, 245 m", (xr, M.Z_ESCALON_ROTO), (xr - 40, M.Z_ESCALON_ROTO - 40), color=GRIETA, fontsize=9,
                arrowprops=dict(arrowstyle="-", color=GRIETA))
    ax.plot([xr, xr], [M.Z_ESCALON_ROTO - 3, 2], ":", color=GRIETA, lw=1.4)
    ax.text(xr + 4, 110, "la caída de Lía:\nnada debajo hasta el suelo", color=GRIETA, fontsize=8.5)
    xp = arco(M.angulo(*M.PIE_ESCALA[:2]))
    ax.scatter([xp], [0], color=ACERTIJO, marker="D", s=90, zorder=6)
    ax.text(xp, -9, "7 Pie de la Escala (A4)", color=ACERTIJO, fontsize=9, ha="center")
    xl = arco(M.ANGULO_RELLANO)
    ax.add_patch(Rectangle((xl - M.LARGO_RELLANO / 2, M.Z_RELLANO - 3), M.LARGO_RELLANO, 3, color=RUTA))
    ax.text(xl, M.Z_RELLANO - 14, "Rellano 200 m", color=TEXTO, fontsize=9, ha="center")
    xh = arco(M.angulo(*M.escala(hueco + M.HUECO / 2)[:2]))
    ax.text(xh, M.Z_BORDE + 8, "A6: hueco 11,3 m · Borde +2,5 m · repisa −4 m", color=ACERTIJO, fontsize=8.5, ha="center")
    xb = arco(M.ANGULO_PUERTA)
    ax.add_patch(Rectangle((xb - 4, M.Z_BORDE), 1.6, 14, color=GUARDIAN))
    ax.add_patch(Rectangle((xb + 2.4, M.Z_BORDE), 1.6, 14, color=GUARDIAN))
    ax.text(xb, M.Z_BORDE + 22, "10 Puerta del Alba, 320 m", color=GUARDIAN, fontsize=9, ha="center")
    tob = [p for n, p in M.TOBOGANES if n == "Tobogan_Fuelles"][0]
    ax.plot([arco(M.angulo(p[0], p[1])) for p in tob], [p[2] for p in tob], "--", color=GUIADO, lw=2)
    ax.text(arco(120), 128, "tobogán de los Fuelles", color=GUIADO, fontsize=8.5)
    xf = arco(M.angulo(*M.FUELLES[:2]))
    ax.scatter([xf], [M.FUELLES[2]], color=ACERTIJO, marker="D", s=80)
    ax.text(xf, M.FUELLES[2] + 8, "6 Fuelles 145 m", color=TEXTO, fontsize=9, ha="center")
    for n, a, b, za, zb in M.PERFIL:
        if n.startswith("Tramo"):
            x = arco(M.angulo(*M.escala((a + b) / 2)[:2]))
            ax.text(x, (za + zb) / 2 + 9, n.replace("_", " "), color=GRIS, fontsize=8, ha="center")
    ax.set_xlim(arco(150), arco(30))
    ax.set_ylim(-14, 345)
    ax.set_xlabel("metros a lo largo de la pared (vista desde dentro: oeste a la izquierda, este a la derecha)", color=TEXTO)
    ax.set_ylabel("altura (m)", color=TEXTO)
    ax.tick_params(colors=GRIS)
    for sp in ax.spines.values():
        sp.set_color(PARED)
    ax.set_title(f"Alzado de la pared norte: la Gran Escala, una diagonal de 5 tramos ({M.TRAMOS * M.PELDANOS_TRAMO} peldaños de 0,25 × 0,433 m, 30°)",
                 color=TEXTO, fontsize=12.5)
    fig.savefig(os.path.join(SALIDA, "alzado_pared_norte.png"), facecolor=FONDO, bbox_inches="tight")
    plt.close(fig)


def perfil_vado():
    fig, ax = plt.subplots(figsize=(16, 6), dpi=110)
    fig.patch.set_facecolor(FONDO)
    ax.set_facecolor(FONDO)
    d = 0.0
    previo = None
    colores = {"Arranque": RUTA, "1": POMEZ, "2": "#e7c7a0", "3": POMEZ, "4": "#d9d2c9"}
    for x, y, z, r, tramo in M.PIEDRAS:
        if previo is not None:
            d += math.dist(previo[:2], (x, y))
        if tramo.startswith("Columna"):
            ax.add_patch(Rectangle((d - r, z), 2 * r, M.COLUMNA_SUBIDA, color=GUIADO, alpha=0.35))
            ax.text(d, z + M.COLUMNA_SUBIDA / 2, f"columna\n+{M.COLUMNA_SUBIDA:.0f} m", color=GUIADO, fontsize=8.5, ha="center", va="center")
        else:
            alto = 1.2 if not tramo.startswith(("Isla", "Arranque")) else 2.5
            ax.add_patch(Rectangle((d - r, z - alto), 2 * r, alto, color=colores.get(tramo, POMEZ)))
            if tramo == "2":
                ax.plot([d, d], [z - M.RESPIRACION, z + M.RESPIRACION], color=GRIETA, lw=1.2)
        previo = (x, y, z)
    ax.add_patch(Rectangle((d + 5.4, M.Z_RELLANO - 3), 22, 3, color=RUTA))
    ax.text(d + 16, M.Z_RELLANO + 2, "Rellano 200 m\n(10 peldaños)", color=TEXTO, fontsize=9, ha="center")
    for x0, y0, t in ((-6, 136, "Arranque 130 m (llega el ascenso desde el Pie)"), (8, 124, "Tramo 1: piedras quietas, huecos 2,0–3,0 m, ≤ +0,5 m"),
                      (66, 145, "Tramo 2: piedras que respiran ±0,4 m\n(en fase opuesta; peor caso +0,9 m)"), (150, 166, "Tramo 3: Isla de la Corriente"),
                      (190, 204, "Tramo 4: piedras pequeñas, huecos ≤ 2,9 m, +0,8 m")):
        ax.text(x0, y0, t, color=TEXTO, fontsize=8.5)
    ax.set_xlim(-10, d + 35)
    ax.set_ylim(122, 212)
    ax.set_xlabel("metros recorridos sobre el Vado", color=TEXTO)
    ax.set_ylabel("altura (m)", color=TEXTO)
    ax.tick_params(colors=GRIS)
    for sp in ax.spines.values():
        sp.set_color(PARED)
    ax.set_title("Perfil del Vado: las columnas suben 54 m y los saltos solo 13,5 m (alturas reales; horizontal y vertical a distinta escala)",
                 color=TEXTO, fontsize=12)
    fig.savefig(os.path.join(SALIDA, "perfil_vado.png"), facecolor=FONDO, bbox_inches="tight")
    plt.close(fig)


if __name__ == "__main__":
    os.makedirs(SALIDA, exist_ok=True)
    plano()
    alzado()
    perfil_vado()
    print("planos en", SALIDA)
