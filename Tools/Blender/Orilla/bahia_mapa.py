"""El mapa jugable de la bahía: una sola fuente de verdad para Blender y para Unity.

Sin dependencias de Blender. Convención: +X este, +Y norte, Z arriba (en Unity: x, z, y).
Ejecutar con Python genera Assets/01_Scripts/World/BahiaMapa.g.cs en el proyecto indicado.
"""
import os
import sys

# Caminos tallados en el terreno: (nombre, semiancho, ladera, [(x, y, z), ...]).
CAMINOS = (
    # De la playa al Paso de los Caminantes: sendero excavado en el acantilado, con la bahía al lado.
    ("Paso", 2.6, 7.0, ((-14, 70, 3.5), (-22, 100, 4), (-22, 135, 5), (-18, 165, 8), (-12, 190, 15), (0, 214, 22), (22, 240, 32), (52, 262, 44), (78, 281, 60))),
    # De la marisma al gran arco y a la Villa.
    ("Subida_Villa", 3.0, 7.0, ((158, 316, 60), (190, 322, 64), (220, 322, 70), (250, 312, 78), (276, 298, 86), (296, 288, 88))),
    # Ronda por el sur del basamento del reloj: une la plaza con el extremo este de la terraza.
    ("Ronda_Sur", 2.8, 6.0, ((344, 240, 88), (372, 224, 88), (404, 232, 88), (424, 252, 88))),
    # De la ronda a los Jardines.
    ("Subida_Jardines", 2.8, 6.0, ((424, 252, 88), (428, 290, 89.5), (431, 310, 90.5), (436, 330, 92), (450, 342, 95), (478, 346, 101), (494, 345, 106), (512, 342, 106))),
    # Paseo de los Jardines: de la entrada al Estanque, subiendo la terraza a pie.
    ("Paseo_Jardines", 2.4, 5.0, ((512, 342, 106), (530, 336, 106), (570, 334, 106), (588, 338, 108), (604, 340, 110), (630, 342, 118), (636, 340, 118))),
    # De la plaza al puerto.
    ("Bajada_Puerto", 3.4, 6.0, ((336, 240, 88), (322, 228, 75), (305, 223, 64), (303, 210, 62), (326, 199, 46), (332, 200, 45), (346, 210, 34), (364, 207, 24), (380, 214, 13), (396, 208, 4))),
    # Bajamar: solo existe cuando las nubes se retiran. Une el puerto con la boca de las Galerías.
    ("Bajamar", 3.4, 3.0, ((414, 218, 4), (426, 240, -4), (462, 268, -13), (505, 283, -14), (530, 276, -14), (556, 268, -14), (580, 256, -14), (603, 245, -14), (622, 232, -14), (634, 239, -14), (630, 252, -14))),
    # Barra de la Orilla: lengua de arena que une la playa con los farallones a media marea.
    ("Barra", 2.6, 3.0, ((62, 34, -5), (92, 46, -6.5), (112, 54, -6.5))),
    # Cabo del Faro: de la grieta al pie de la rampa.
    ("Cabo", 3.0, 6.0, ((712, 46, 112), (740, 16, 112), (757, 2, 112))),
)

# Explanadas: (nombre, x, y, semieje x, semieje y, ladera, z).
PLAZAS = (
    ("Marisma", 112, 300, 56, 36, 7, 52),
    ("Plaza_Reloj", 312, 268, 56, 34, 8, 88),
    ("Jardines", 566, 330, 66, 30, 12, 106),
    ("Terraza_Alta", 600, 340, 30, 18, 8, 110),
    # Balcón del cuarto partidor, asomado al oeste.
    ("Balcon_Partidor", 498, 328, 15, 12, 5, 106),
    ("Estanque", 640, 352, 26, 18, 8, 118),
    # Rellano del primer partidor, a media subida del paseo.
    ("Rellano_P1", 612, 350, 9, 8, 4, 112.6),
    # Rincón del árbol de Rocío, al norte de la entrada. A la altura de los Jardines: el agua no sube.
    ("Rincon_Arbol", 510, 352, 18, 13, 5, 105.95),
    ("Puerto", 396, 202, 30, 16, 6, 4),
    ("Darsena", 424, 200, 9, 7, 2, -24),
    ("Boca_Galerias", 630, 250, 11, 11, 5, -14),
)

# Agujeros en el terreno: la roca se abre para entrar a las Galerías y salir por la grieta. (x0, x1, y0, y1)
AGUJEROS = (
    (624, 636, 258, 268),
    (706, 718, 54, 66),
)

# Sitios con nombre: (nombre, x, y, z). Se exportan a Unity.
SITIOS = (
    ("Despertar", 0, 1, 2.0),
    ("Faro", 722, -58, 109),
    ("Reloj", 352, 318, 88),
    ("Umbral", 790, 40, 430),
    # Orilla
    ("Guardian_Inicio", -7, 14, 2.0),
    ("Piedra_Orilla", -15, 56, 3.4),
    ("Banco_Orilla", 8, -30, 2.2),
    ("Pagina_Orilla", -34, -30, 5.5),
    ("Barca_Vestigio", 1, -14, 2.0),
    # Paso
    ("Piedra_Paso", -14, 188, 14.6),
    ("Banco_Paso", 6, 222, 24),
    ("Pagina_Paso", 28, 246, 34.5),
    ("Tadeo", 70.6, 275.6, 55.5),
    ("Marisma_Entrada", 80, 283, 60.2),
    ("Marisma_Salida", 156, 315, 60.2),
    # Villa
    ("Gran_Arco", 190, 322, 64),
    ("Piedra_Marisma", 164, 318, 60.4),
    ("Piedra_Villa", 292, 286, 88),
    ("Eloy", 312, 282, 88),
    ("Cerradura", 322, 289, 88),
    ("Carillon", 280, 262, 88),
    ("Mesa", 288, 300, 88),
    ("Pagina_Villa", 289, 301, 88.9),
    ("Fuente", 306, 262, 88),
    ("Banco_Villa", 300, 240, 88),
    # Puerto
    ("Piedra_Puerto", 388, 200, 4.2),
    ("Mural", 372, 196, 4.5),
    ("Argolla", 433, 200, 2.9),
    ("Barca", 424, 200, 0),
    ("Muelle_Cabeza", 398, 186, 4),
    ("Muelle_Fin", 398, 122, -17),
    ("Carta", 398, 124, -16.3),
    ("Capilla", 448, 176, 2.8),
    # Campanario
    ("Isla_Noa", 452, 236, 96),
    ("Escala_Pie", 427, 253, 88),
    ("Escala_Cima", 439.5, 241.5, 96),
    ("Noa", 449, 233, 96),
    ("Cuerdas", 452, 246, 96),
    ("Piedra_Campanario", 446, 241, 96),
    ("Campana_1", 486, 262, 102),
    ("Campana_2", 474, 198, 103),
    ("Campana_3", 516, 204, 111),
    ("Campana_4", 548, 240, 121),
    ("Pagina_Campanario", 546, 243, 121.3),
    # Jardines
    ("Piedra_Jardines", 518, 340, 106),
    ("Alba", 636, 340, 118),
    ("Arbol_Rocio", 505, 356, 106.15),
    # Origen y recorrido del agua: manantial entre rocas, estanque, poza al pie del árbol.
    ("Estanque_Centro", 644, 352, 118),
    ("Manantial", 653.9, 360.7, 122.75),
    ("Poza_Arbol", 505, 352, 105.95),
    ("Banco_Jardines", 588, 312, 106),
    ("Pagina_Jardines", 546, 293, 104.4),
    # Galerías
    ("Reja", 630, 257, -14),
    ("Nicho_Ascua", 696, 256, -41),
    ("Grieta", 712, 60, -50),
    ("Cueva_Bruma", 664, 196, -54),
    # Cabo y faro
    ("Salida_Grieta", 712, 44, 112),
    ("Piedra_Cabo", 722, 30, 112),
    ("Banco_Cabo", 770, 60, 112),
    ("Rampa_Pie", 757, 2, 112),
    ("Rampa_Inicio", 738.6, -33, 142),
    ("Terraza", 722, -58, 258),
    ("Guardian_Final", 738, -44, 258),
)

# Eje de las Galerías, para la Llamada y las pruebas.
GALERIA = ((630, 256, -15), (632, 268, -18), (644, 280, -24), (660, 282, -32), (674, 276, -40), (690, 262, -41), (702, 240, -46), (702, 226, -54), (702, 205, -56), (703, 183, -56), (704, 158, -56), (704, 140, -56), (705, 118, -56), (707, 94, -56), (709, 78, -54), (712, 62, -52))

def cadena(a, b, n, ra=0.0, rb=0.0):
    """Peñascos de paso entre dos puntos. Separación y subida medidas para el salto: unos 4 m corriendo y 1,4 m de altura.
    ra y rb: radio de las plataformas de los extremos; los peñascos empiezan y acaban en su borde, no dentro."""
    res = []
    dx, dy = b[0] - a[0], b[1] - a[1]
    largo = (dx * dx + dy * dy) ** 0.5
    ux, uy = dx / largo, dy / largo
    a = (a[0] + ux * ra, a[1] + uy * ra, a[2])
    b = (b[0] - ux * rb, b[1] - uy * rb, b[2])
    dx, dy = b[0] - a[0], b[1] - a[1]
    largo = (dx * dx + dy * dy) ** 0.5
    lx, ly = -dy / largo, dx / largo
    import math
    for i in range(1, n + 1):
        t = i / (n + 1)
        o = math.sin(i * 1.9) * 0.6
        res.append((a[0] + dx * t + lx * o, a[1] + dy * t + ly * o, a[2] + (b[2] - a[2]) * t))
    return res


_S = {n: (x, y, z) for n, x, y, z in SITIOS}
_I = _S["Isla_Noa"]
CADENAS = (
    ("Uno", cadena((_I[0] + 10, _I[1] + 8, _I[2]), _S["Campana_1"], 6, 0, 6.5)),
    ("Dos", cadena((_I[0] + 4, _I[1] - 11, _I[2]), _S["Campana_2"], 7, 0, 6.5)),
    ("Tres", cadena(_S["Campana_2"], _S["Campana_3"], 8, 6.5, 6.5)),
    ("Cuatro", cadena(_S["Campana_3"], _S["Campana_4"], 10, 6.5, 7.5)),
)

# Canales de los Jardines: (nombre, [(x, y, z), ...]). Se leen en el suelo antes de tocar nada.
CANALES = (
    # Sale por la compuerta del estanque y baja en cascada la ladera hasta el rellano del primer partidor.
    ("Estanque_P1", ((633.0, 351.3, 118.0), (612, 350, 112.6))),
    # Los dos que llegan al árbol mueren en la poza; el que sigue sale de ella.
    ("P1_Arbol", ((612, 350, 112.6), (600, 352, 110.2), (574, 351, 110), (562, 350, 106.6), (548, 350, 106.2), (516, 352.2, 106.0), (508.0, 352.3, 105.95))),
    ("P1_T1", ((612, 350, 112.6), (604, 336, 110.2), (590, 328, 110), (576, 324, 108.2), (562, 322, 106.4))),
    ("P2_Desague", ((562, 322, 106.4), (570, 310, 106.2), (578, 299.8, 106))),
    ("P2_T2", ((562, 322, 106.4), (546, 322, 106.3), (530, 320, 106.2))),
    ("P3_Acueducto", ((530, 320, 106.2), (526, 312, 106), (521, 307.5, 105.9))),
    ("P3_Arbol", ((530, 320, 106.2), (518, 328, 106.2), (508, 342, 106.0), (505.9, 349.1, 105.95))),
    ("Arbol_P4", ((502.3, 350.7, 105.95), (498, 344, 106.2), (496, 336, 106.1), (496, 328, 106.1))),
    ("P4_Acueducto", ((496, 328, 106.1), (510, 316, 106), (521, 307.5, 105.9))),
    ("P4_Desague", ((496, 328, 106.1), (490, 323.5, 105.9), (486.8, 320.6, 105.8))),
    # Caño de piedra que salva el acantilado y vierte en el acueducto.
    ("Cano_Acueducto", ((521, 307.5, 105.9), (521, 300, 105.1), (521, 292.6, 104.6))),
)
PARTIDORES = (("P1", 612, 350, 112.6), ("P2", 562, 322, 106.4), ("P3", 530, 320, 106.2), ("P4", 496, 328, 106.1))


def v3(p):
    return f"new Vector3({p[0]}f, {p[2]}f, {p[1]}f)"


def exportar_cs(proyecto):
    lineas = ["// Generado por Tools/Blender/Orilla/bahia_mapa.py. No editar a mano.", "using UnityEngine;", "", "namespace HuellasDeLuz.World", "{",
              "    public static class BahiaMapa", "    {"]
    for n, x, y, z in SITIOS:
        lineas.append(f"        public static readonly Vector3 {n} = {v3((x, y, z))};")
    for n, _, _, puntos in CAMINOS:
        lineas.append(f"        public static readonly Vector3[] {n} = {{ {', '.join(v3(p) for p in puntos)} }};")
    for n, puntos in CADENAS:
        lineas.append(f"        public static readonly Vector3[] Cadena_{n} = {{ {', '.join(v3((round(p[0], 2), round(p[1], 2), round(p[2], 2))) for p in puntos)} }};")
    lineas.append(f"        public static readonly Vector3[] Galeria = {{ {', '.join(v3(p) for p in GALERIA)} }};")
    for n, puntos in CANALES:
        lineas.append(f"        public static readonly Vector3[] Canal_{n} = {{ {', '.join(v3(p) for p in puntos)} }};")
    for n, x, y, z in PARTIDORES:
        lineas.append(f"        public static readonly Vector3 Partidor_{n} = {v3((x, y, z))};")
    lineas += ["    }", "}", ""]
    ruta = os.path.join(proyecto, "Assets", "01_Scripts", "World", "BahiaMapa.g.cs")
    with open(ruta, "w", encoding="utf-8") as f:
        f.write("\n".join(lineas))


if __name__ == "__main__":
    exportar_cs(sys.argv[1])
