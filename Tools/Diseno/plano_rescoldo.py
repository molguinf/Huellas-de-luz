"""Plano de diseño del Mundo 2, El Rescoldo: vista desde arriba y corte norte-sur.

Solo dibuja la propuesta (no construye nada). Las coordenadas siguen la convención de la Bahía:
+X este, +Y norte, Z altura, en metros. Centro de la caldera en (0, 0).
Uso: python Tools/Diseno/plano_rescoldo.py [carpeta_salida]   (por defecto Docs/Mundo2)
"""
import os
import sys

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt  # noqa: E402
import numpy as np  # noqa: E402
from matplotlib.patches import Circle, Ellipse, FancyArrowPatch, Polygon  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
SALIDA = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, "Docs", "Mundo2")

FONDO, PARED, CENIZA, GRIETA = "#16131c", "#3a3046", "#8f8790", "#e0662f"
RUTA, OPCIONAL, ALMA, ACERTIJO, SECRETO, GUARDIAN = "#f2b84b", "#9fb7d9", "#ffffff", "#ff8a5c", "#b98cff", "#ffe9a8"

# ---------------------------------------------------------------- datos del mapa (x, y, z)
ZONAS = {
    "1 El Ojo": (40, -235, 0),
    "2 Llano de los Sentados": (-30, -170, 3),
    "3 Las Celdas": (-275, -40, 40),
    "4 La Fragua Mayor": (0, 0, 90),
    "5 Cantera de Obsidiana": (270, 30, 115),
    "6 Los Fuelles": (-190, 215, 145),
    "7 Pie de la Escala": (150, 240, 0),
    "8 Vado de Pómez": (0, 140, 130),
    "9 Gran Escala": (0, 262, 200),
    "10 El Borde / Puerta del Alba": (0, 318, 320),
}
RUTA_PRINCIPAL = [
    (40, -235), (10, -200), (-60, -170), (-150, -130), (-225, -95), (-262, -60),  # Ojo → Llano → Celdas
    (-250, -20), (-200, -12), (-120, -6), (-40, 0),  # Puente de Escoria a la Fragua
]
BORDE_HERIDA = [(10, -200), (125, -95), (150, 40), (155, 160), (150, 240)]  # Llano → Pie de la Escala, por el este
RAMA_ESTE = [(40, 0), (120, 10), (200, 22), (250, 30)]  # Puente de la Veta → Obsidiana
RAMA_NOROESTE = [(-275, 10), (-285, 70), (-268, 130), (-235, 180), (-200, 210)]  # Cornisa del Viento → Fuelles
VADO = [(0, 45), (8, 70), (-6, 96), (10, 122), (-4, 150), (12, 178), (0, 205), (0, 240)]  # tras encender la Fragua
ESCALA = [(-70, 262), (60, 270), (-50, 280), (40, 290), (-20, 300), (0, 312)]  # zigzag por la pared norte
DUCTOS = [(-200, 210), (-150, 150), (-90, 80), (-30, 20)]
VETA = [(250, 30), (200, 22), (120, 10), (40, 0)]

ALMAS = {
    "Guardián (llegada)": (52, -228),
    "Amparo": (10, -195),
    "Lía": (-282, 22),
    "Bastián": (-8, -8),
    "Vera": (285, 45),
    "Damián": (-205, 222),
    "Guardián (final)": (14, 322),
    "Ciro*": (300, 85),
    "Fermín*": (-90, -150),
}
ACERTIJOS = {
    "A1 Contrapesos": (-262, -50),
    "A2 Mirar desde su sitio": (275, 30),
    "A3 Fuelles": (-190, 205),
    "A4 La noche de la caída": (150, 240),
    "A5 Vado en la corriente": (0, 150),
    "A6 La correa": (0, 305),
}
SECRETOS = {
    "S1 La Brecha (vista de la Bahía)": (-60, -300),
    "S2 Boca de la Chimenea": (25, 18),
    "S3 Jardín de Vidrio": (305, 95),
    "S4 Registro de la Fragua (6 hojas)": (-150, -60),
    "S5 Restos del Escalón Roto": (60, 60),
}
CHECKPOINTS = [(40, -225), (-250, -70), (-60, 0), (240, 30), (-215, 190), (0, 60), (0, 250), (0, 300)]


def linea(ax, pts, color, ancho=2.6, estilo="-", alfa=1.0, z=4):
    p = np.array(pts, float)
    ax.plot(p[:, 0], p[:, 1], estilo, color=color, lw=ancho, alpha=alfa, zorder=z, solid_capstyle="round")


def plano():
    fig, ax = plt.subplots(figsize=(13, 13), dpi=110)
    fig.patch.set_facecolor(FONDO)
    ax.set_facecolor(FONDO)

    # Pared de la caldera: anillo irregular, más alta al norte.
    ang = np.linspace(0, 2 * np.pi, 400)
    r_in = 310 + 12 * np.sin(ang * 5) + 8 * np.cos(ang * 3)
    r_out = r_in + 70
    ax.fill(np.r_[r_out * np.cos(ang), (r_in * np.cos(ang))[::-1]], np.r_[r_out * np.sin(ang), (r_in * np.sin(ang))[::-1]], color=PARED, zorder=1)
    ax.fill(r_in * np.cos(ang), r_in * np.sin(ang), color="#211c29", zorder=1)
    # La Brecha: muesca en la pared sur.
    ax.add_patch(Polygon([(-80, -340), (-40, -340), (-52, -300), (-70, -300)], color=FONDO, zorder=2))

    # Llano de ceniza y la Herida (grieta de brasas) alrededor de la columna central.
    ax.add_patch(Ellipse((-10, -165), 330, 150, color=CENIZA, alpha=0.18, zorder=2))
    ax.add_patch(Circle((0, 0), 95, color=GRIETA, alpha=0.22, zorder=2))
    ax.add_patch(Circle((0, 0), 95, fill=False, ec=GRIETA, lw=1.5, ls="--", zorder=2))
    ax.add_patch(Circle((0, 0), 42, color="#4a3f52", zorder=3))
    ax.add_patch(Circle((0, 0), 12, color="#1a1520", ec=RUTA, lw=1.2, zorder=3))  # chimenea

    # Celdas (pared oeste), Obsidiana (este), Fuelles (noroeste), Escala (norte).
    ax.add_patch(Polygon([(-312, -130), (-250, -125), (-240, 50), (-305, 60)], color="#5b4e66", alpha=0.75, zorder=3))
    ax.add_patch(Polygon([(240, -70), (305, -80), (312, 130), (250, 120)], color="#2c2a3e", ec="#7d6fb0", lw=1.2, zorder=3))
    ax.add_patch(Polygon([(-235, 180), (-170, 190), (-160, 240), (-225, 248)], color="#5b4e66", alpha=0.75, zorder=3))
    ax.add_patch(Polygon([(-90, 250), (90, 250), (60, 318), (-60, 318)], color="#5b4e66", alpha=0.55, zorder=3))

    # Islas de pómez (hundidas en la Herida antes; flotan después).
    for i, (x, y) in enumerate(VADO[:-1]):
        ax.add_patch(Circle((x, y), 7 + (i % 3) * 2, color="#cfc4b8", alpha=0.8, zorder=5))
    for x, y, r in ((70, 120, 9), (-60, 110, 8), (40, 185, 7), (-45, 200, 10), (90, 70, 6)):
        ax.add_patch(Circle((x, y), r, color="#cfc4b8", alpha=0.35, zorder=5))

    linea(ax, DUCTOS, "#9fb7d9", 3.5, ":", 0.8)
    linea(ax, VETA, GRIETA, 5, "-", 0.55)
    linea(ax, RUTA_PRINCIPAL, RUTA)
    linea(ax, RAMA_ESTE, RUTA)
    linea(ax, BORDE_HERIDA, RUTA)
    linea(ax, RAMA_NOROESTE, RUTA)
    linea(ax, VADO, RUTA, 2.6, "--")
    linea(ax, ESCALA, RUTA, 3)
    linea(ax, [(-262, -60), (-150, -220), (-75, -300)], OPCIONAL, 1.8, "--")  # Senda de la Brecha
    linea(ax, [(285, 45), (305, 95)], OPCIONAL, 1.8, "--")
    linea(ax, [(0, 45), (25, 18)], OPCIONAL, 1.8, "--")

    desplazar = {"1 El Ojo": (-75, -45), "5 Cantera de Obsidiana": (-10, 70), "7 Pie de la Escala": (55, -55)}
    for n, (x, y, z) in ZONAS.items():
        dx, dy = desplazar.get(n, (0, 0))
        x, y = x + dx, y + dy
        ax.text(x, y + 16, f"{n}\n{z} m", color="#f4ecff", fontsize=10.5, ha="center", va="bottom", weight="bold", zorder=9,
                bbox=dict(boxstyle="round,pad=0.25", fc="#16131ccc", ec="none"))
    for n, (x, y) in ALMAS.items():
        c = GUARDIAN if n.startswith("Guardián") else ALMA
        ax.scatter([x], [y], s=70, color=c, ec="#16131c", zorder=10, marker="o")
        ax.text(x + 7, y - 4, n, color=c, fontsize=8.5, zorder=10, va="top")
    for n, (x, y) in ACERTIJOS.items():
        ax.scatter([x], [y], s=110, color=ACERTIJO, marker="D", ec="#16131c", zorder=10)
        ax.text(x - 7, y + 3, n, color=ACERTIJO, fontsize=8.5, ha="right", zorder=10)
    for n, (x, y) in SECRETOS.items():
        ax.scatter([x], [y], s=110, color=SECRETO, marker="*", zorder=10)
        ax.text(x + 7, y + 3, n, color=SECRETO, fontsize=8.5, zorder=10)
    for x, y in CHECKPOINTS:
        ax.scatter([x], [y], s=40, color="#7fe0c4", marker="s", zorder=9)

    ax.add_patch(FancyArrowPatch((330, 300), (330, 350), arrowstyle="-|>", mutation_scale=18, color="#f4ecff"))
    ax.text(330, 355, "N", color="#f4ecff", ha="center", fontsize=12, weight="bold")
    ax.plot([-330, -230], [-365, -365], color="#f4ecff", lw=3)
    ax.text(-280, -358, "100 m", color="#f4ecff", ha="center", fontsize=9)

    leyenda = [("Ruta principal", RUTA, "-"), ("Vado (solo tras encender la Fragua)", RUTA, "--"), ("Opcional", OPCIONAL, "--"),
               ("Veta de brasas (tras A2)", GRIETA, "-"), ("Ductos de los Fuelles (tras A3)", "#9fb7d9", ":")]
    for i, (t, c, s) in enumerate(leyenda):
        y = 375 - i * 16
        ax.plot([-385, -355], [y, y], s, color=c, lw=3)
        ax.text(-348, y, t, color="#f4ecff", fontsize=9, va="center")
    simbolos = [("o", ALMA, "Alma (* opcional)"), ("o", GUARDIAN, "Guardián"), ("D", ACERTIJO, "Acertijo"), ("*", SECRETO, "Secreto"), ("s", "#7fe0c4", "Checkpoint")]
    for i, (m, c, t) in enumerate(simbolos):
        y = 375 - i * 16
        ax.scatter([105], [y], marker=m, color=c, s=60)
        ax.text(115, y, t, color="#f4ecff", fontsize=9, va="center")

    ax.text(0, -385, "El Pie de la Escala está en el suelo de la caldera, unos 200 m por debajo de la Escala y al este de ella.",
            color="#9a90a6", fontsize=9, ha="center")
    ax.set_xlim(-400, 400)
    ax.set_ylim(-395, 395)
    ax.set_aspect("equal")
    ax.axis("off")
    ax.set_title("Mundo 2 · El Rescoldo — plano desde arriba (propuesta)", color="#f4ecff", fontsize=15, pad=12)
    fig.savefig(os.path.join(SALIDA, "plano_rescoldo.png"), facecolor=FONDO, bbox_inches="tight")
    plt.close(fig)


def corte():
    """Corte norte-sur por el centro: muestra el ascenso, de la ceniza al borde."""
    fig, ax = plt.subplots(figsize=(14, 6), dpi=110)
    fig.patch.set_facecolor(FONDO)
    ax.set_facecolor(FONDO)
    y = np.linspace(-390, 390, 400)
    suelo = np.where(np.abs(y) < 95, -35 + 30 * (np.abs(y) / 95) ** 2, 0)
    suelo = np.where(np.abs(y) < 42, 90, suelo)  # columna de la Fragua
    pared = np.where(y > 300, 330, np.where(y < -300, 250, np.nan))
    ax.fill_between(y, -60, suelo, color="#2a2333")
    ax.fill_between(y, -60, np.nan_to_num(pared, nan=-60), color=PARED)
    ax.fill_between([-95, 95], -60, [-5, -5], color=GRIETA, alpha=0.18)
    ax.add_patch(Polygon([(-12, 90), (12, 90), (8, 210), (-8, 210)], color="#4a3f52"))  # chimenea

    pts = [(-235, 0, "1 Ojo"), (-170, 3, "2 Llano"), (-40, 60, "3 Celdas*"), (0, 90, "4 Fragua"), (30, 115, "5 Obsidiana*"),
           (215, 145, "6 Fuelles*"), (285, 0, "7 Pie de la Escala"), (140, 130, "8 Vado"), (262, 200, "9 Escala"), (318, 320, "10 Borde")]
    for yy, z, n in pts:
        ax.scatter([yy], [z], color=RUTA, s=50, zorder=5)
        ax.text(yy, z + 10, n, color="#f4ecff", fontsize=9, ha="center")
    # Vado: islas que suben con la corriente.
    for k, yy in enumerate(np.linspace(45, 235, 8)):
        z0, z1 = -20 + k * 2, 95 + k * 16
        ax.plot([yy, yy], [z0, z1], ":", color="#cfc4b8", lw=1)
        ax.add_patch(Ellipse((yy, z1), 14, 4, color="#cfc4b8"))
        ax.add_patch(Ellipse((yy, z0), 14, 4, color="#cfc4b8", alpha=0.35))
    ax.plot([300, 305, 300, 306, 300, 310, 318], [170, 195, 220, 245, 270, 300, 320], color=RUTA, lw=3)
    ax.scatter([303], [245], color=GRIETA, s=90, marker="x", zorder=6)
    ax.text(312, 245, "Escalón Roto", color=GRIETA, fontsize=9, va="center")
    ax.annotate("", xy=(0, 260), xytext=(0, 215), arrowprops=dict(arrowstyle="-|>", color=GRIETA, lw=2))
    ax.text(10, 232, "corriente caliente", color=GRIETA, fontsize=9)
    ax.text(-380, 300, "* Celdas, Obsidiana y Fuelles están en otras paredes:\n  se proyectan en este corte por su altura.", color="#9a90a6", fontsize=8.5)
    ax.set_xlim(-400, 400)
    ax.set_ylim(-60, 360)
    ax.set_xlabel("Sur ← metros → Norte", color="#f4ecff")
    ax.set_ylabel("Altura (m)", color="#f4ecff")
    ax.tick_params(colors="#9a90a6")
    for s in ax.spines.values():
        s.set_color("#3a3046")
    ax.set_title("Corte sur-norte: subir desde la ceniza hasta el borde", color="#f4ecff", fontsize=13)
    fig.savefig(os.path.join(SALIDA, "corte_rescoldo.png"), facecolor=FONDO, bbox_inches="tight")
    plt.close(fig)


if __name__ == "__main__":
    os.makedirs(SALIDA, exist_ok=True)
    plano()
    corte()
    print("planos en", SALIDA)
