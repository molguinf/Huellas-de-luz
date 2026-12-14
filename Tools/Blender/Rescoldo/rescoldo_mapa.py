"""El mapa de El Rescoldo (Mundo 2): una sola fuente de verdad para los planos, la validación, Blender y Unity.

Sin dependencias de Blender. Convención igual que la Bahía: +X este, +Y norte, Z arriba, en metros (en Unity: x, z, y).
El centro de la caldera es (0, 0). Diseño: Docs/MUNDO_2_DISENO.md (versión 2, tras la revisión de compatibilidad).

Todo lo que se apoya en la pared (Gran Escala, Rellano, Celdas, Fuelles, cornisas) se calcula a partir de la propia
pared con en_pared(): así nada puede quedar flotando lejos de ella.

Ejecutar con Python genera Assets/01_Scripts/Rescoldo/RescoldoMapa.g.cs en el proyecto indicado.
"""
import math
import os
import sys

# ---------------------------------------------------------------- forma de la caldera

FONDO_HERIDA = -35.0      # fondo de la grieta de brasas
R_COLUMNA = 42.0          # columna de basalto de la Fragua
R_HERIDA = 95.0           # borde exterior de la Herida
Z_FRAGUA = 90.0           # techo de la columna
Z_CHIMENEA = 210.0        # boca de la chimenea (120 m sobre la Fragua)
LIMITE_CAIDA = -20.0      # por debajo, la Herida devuelve a la protagonista (RegresoDeCeniza)


def pared(theta):
    """Radio de la cara interior de la pared, en metros. theta en radianes: 0 este, pi/2 norte."""
    return 310.0 + 12.0 * math.sin(theta * 5.0) + 8.0 * math.cos(theta * 3.0)


def altura_borde(theta):
    """Altura del borde de la caldera: 250 m al sur, 330 m al norte."""
    return 290.0 + 40.0 * math.sin(theta)


def en_pared(grados, separacion, z):
    """Punto a `separacion` metros de la cara de la pared, en el ángulo dado (grados, 0 este, 90 norte)."""
    t = math.radians(grados)
    r = pared(t) - separacion
    return (round(r * math.cos(t), 2), round(r * math.sin(t), 2), z)


def angulo(x, y):
    return math.degrees(math.atan2(y, x)) % 360.0


def distancia_a_pared(x, y):
    return pared(math.atan2(y, x)) - math.hypot(x, y)


# ---------------------------------------------------------------- Gran Escala
# Una sola diagonal de cinco tramos que cruza la pared norte: vista desde El Ojo, sube de la derecha (Rellano, al
# noreste) hacia el centro (Puerta del Alba). Diagonal y no zigzag apilado: con tramos uno encima de otro, la caída
# de Lía desde el escalón roto habría terminado en el tramo de abajo y no en el suelo, que es lo que cuenta la historia.

CONTRAHUELLA = 0.25                         # alto de cada peldaño
HUELLA = 0.433                              # fondo de cada peldaño: 30°
PELDANOS_TRAMO = 94                         # 23,5 m de subida por tramo
TRAMOS = 5
DESCANSO = 4.8                              # largo de los descansos entre tramos
ANCHO_ESCALA = 4.8
SEPARACION_ESCALA = 3.4                     # eje de la Escala respecto a la cara de la pared (va encajada en una roza)
Z_RELLANO = 200.0
LARGO_RELLANO, FONDO_RELLANO = 24.0, 14.0
DESCANSO_HUECO = 6.0                        # último descanso, antes del hueco
HUECO = 11.3                                # largo del hueco: ningún salto lo cruza (máximo 5,8 m bajando)
SUBIDA_PUERTA = 2.5                         # el Borde queda 2,5 m por encima del último descanso
BAJADA_REPISA = 4.0                         # repisa del yunque, bajo el hueco
LARGO_BORDE = 8.0
ANGULO_PUERTA = 90.0                        # la Puerta del Alba, en el centro de la pared norte

TRAMO_LARGO = PELDANOS_TRAMO * HUELLA
TRAMO_SUBIDA = PELDANOS_TRAMO * CONTRAHUELLA
Z_DESCANSO_HUECO = Z_RELLANO + TRAMOS * TRAMO_SUBIDA        # 317,5
Z_BORDE = Z_DESCANSO_HUECO + SUBIDA_PUERTA                   # 320
Z_REPISA = Z_DESCANSO_HUECO - BAJADA_REPISA                  # 313,5
Z_ESCALON_ROTO = 245.0


def _radio_escala(grados):
    return pared(math.radians(grados)) - SEPARACION_ESCALA


def _avanzar(grados, metros):
    """Ángulo al que se llega recorriendo `metros` por el eje de la Escala (positivo hacia la Puerta)."""
    paso = 0.01 if metros >= 0 else -0.01
    hecho = 0.0
    while abs(hecho) < abs(metros):
        r = _radio_escala(grados)
        hecho += abs(math.radians(paso)) * r * (1 if metros >= 0 else -1)
        grados += paso
    return grados


# Recorrido de la Escala por su eje, desde el arranque del primer tramo (s = 0) hasta el centro de la Puerta.
PERFIL = []   # (nombre, s_inicio, s_fin, z_inicio, z_fin)
_s = 0.0
for _i in range(TRAMOS):
    _z0 = Z_RELLANO + _i * TRAMO_SUBIDA
    PERFIL.append((f"Tramo_{_i + 1}", _s, _s + TRAMO_LARGO, _z0, _z0 + TRAMO_SUBIDA))
    _s += TRAMO_LARGO
    if _i < TRAMOS - 1:
        PERFIL.append((f"Descanso_{_i + 1}", _s, _s + DESCANSO, _z0 + TRAMO_SUBIDA, _z0 + TRAMO_SUBIDA))
        _s += DESCANSO
PERFIL.append(("Descanso_Hueco", _s, _s + DESCANSO_HUECO, Z_DESCANSO_HUECO, Z_DESCANSO_HUECO))
_s += DESCANSO_HUECO
PERFIL.append(("Hueco", _s, _s + HUECO, Z_DESCANSO_HUECO, Z_BORDE))
_s += HUECO
PERFIL.append(("Borde", _s, _s + LARGO_BORDE, Z_BORDE, Z_BORDE))
S_PUERTA = _s + LARGO_BORDE / 2.0
LARGO_ESCALA = S_PUERTA

ANGULO_ARRANQUE = _avanzar(ANGULO_PUERTA, -S_PUERTA)


def escala(s, separacion=SEPARACION_ESCALA):
    """Punto del eje de la Escala a s metros del arranque del primer tramo (z de su suelo)."""
    g = _avanzar(ANGULO_ARRANQUE, s)
    z = Z_RELLANO
    for nombre, a, b, za, zb in PERFIL:
        if a <= s <= b:
            # En el hueco no hay suelo: se devuelve la altura del último descanso.
            z = za if nombre == "Hueco" else za + (zb - za) * (s - a) / max(b - a, 1e-6)
            break
        if s > b:
            z = zb
    p = en_pared(g, separacion, 0.0)
    return (p[0], p[1], round(z, 2))


def _s_de_z(z):
    for n, a, b, za, zb in PERFIL:
        if n.startswith("Tramo") and za <= z <= zb:
            return a + (z - za) / CONTRAHUELLA * HUELLA
    raise ValueError(z)


S_ESCALON_ROTO = _s_de_z(Z_ESCALON_ROTO)
ANGULO_ESCALON_ROTO = _avanzar(ANGULO_ARRANQUE, S_ESCALON_ROTO)
ANGULO_RELLANO = _avanzar(ANGULO_ARRANQUE, -LARGO_RELLANO / 2.0)

# ---------------------------------------------------------------- sitios (nombre, x, y, z)

ESCALON_ROTO = escala(S_ESCALON_ROTO)
PIE_ESCALA = en_pared(ANGULO_ESCALON_ROTO, 14.0, 0.0)       # donde cayó Lía: justo debajo del escalón roto
RESTOS_ESCALON = en_pared(ANGULO_ESCALON_ROTO, 5.0, 0.0)
RELLANO = en_pared(ANGULO_RELLANO, FONDO_RELLANO / 2.0 + 1.0, Z_RELLANO)
RELLANO_FRENTE = en_pared(ANGULO_RELLANO, FONDO_RELLANO + 1.0, Z_RELLANO)
PUERTA = escala(S_PUERTA)
CELDA_LIA = en_pared(175.6, 6.0, 80.0)
CELDAS_PIE = en_pared(186.0, 24.0, 6.0)
CELDAS_NIVEL_60 = en_pared(179.0, 9.0, 60.0)
CELDAS_NIVEL_80_SUR = en_pared(193.0, 6.0, 80.0)
FUELLES = en_pared(133.0, 18.0, 145.0)
DAMIAN = en_pared(133.5, 8.0, 145.0)
BRECHA = en_pared(258.7, 2.0, 120.0)

SITIOS = (
    ("Ojo", 40.0, -235.0, 0.0),
    ("Guardian_Llegada", 52.0, -228.0, 0.0),
    ("Amparo", 10.0, -195.0, 1.0),
    ("Fermin", -90.0, -150.0, 2.0),
    ("Llano", -30.0, -170.0, 3.0),
    ("Celdas_Pie", *CELDAS_PIE),
    ("Celdas_Nivel_60", *CELDAS_NIVEL_60),
    ("Celdas_Nivel_80_Sur", *CELDAS_NIVEL_80_SUR),
    ("Celda_Lia", *CELDA_LIA),
    ("Fragua", 0.0, 0.0, Z_FRAGUA),
    ("Bastian", -8.0, -8.0, Z_FRAGUA),
    ("Fragua_Oeste", -42.0, 0.0, Z_FRAGUA),
    ("Fragua_Este", 42.0, 0.0, Z_FRAGUA),
    ("Fragua_Norte", 0.0, 40.0, Z_FRAGUA),
    ("Chimenea_Boca", 0.0, 8.5, Z_CHIMENEA),           # en el borde de la boca, sobre el eje de la Fragua
    ("Obsidiana_Entrada", 240.0, 25.0, 100.0),
    ("Obsidiana_Alta", 285.0, 60.0, 150.0),
    ("Vera", 285.0, 45.0, 115.0),
    ("Jardin_Vidrio", 305.0, 95.0, 105.0),
    ("Fuelles", *FUELLES),
    ("Damian", *DAMIAN),
    ("Pie_Escala", *PIE_ESCALA),
    ("Restos_Escalon", *RESTOS_ESCALON),
    ("Escalon_Roto", *ESCALON_ROTO),
    ("Rellano", *RELLANO),
    ("Rellano_Frente", *RELLANO_FRENTE),
    ("Puerta_Alba", *PUERTA),
    ("Guardian_Borde", PUERTA[0] + 6.0, PUERTA[1] - 2.0, Z_BORDE),
    ("Brecha", *BRECHA),
)
S = {n: (x, y, z) for n, x, y, z in SITIOS}

# ---------------------------------------------------------------- caminos (nombre, ancho, [(x, y, z), ...])
# 4,8 m es el ancho de referencia (el mínimo de la Bahía). Los puentes, sobre el vacío, 6 m.


def por_pared(g0, g1, separacion, z0, z1, n=12):
    return [en_pared(g0 + (g1 - g0) * i / n, separacion, z0 + (z1 - z0) * i / n) for i in range(n + 1)]


CAMINOS = (
    ("Senda_Amparo", 4.8, [S["Ojo"], (10, -200, 0.5), (-60, -170, 1), (-150, -130, 2), (-225, -95, 4), CELDAS_PIE]),
    ("Puente_Escoria", 6.0, [CELDAS_NIVEL_60, (-200, -3, 66), (-120, -1, 76), S["Fragua_Oeste"]]),
    ("Puente_Veta", 6.0, [S["Fragua_Este"], (120, 8, 93), (200, 20, 97), S["Obsidiana_Entrada"]]),
    ("Cornisa_Viento", 4.8, por_pared(175.6, 136.0, 4.0, 80.0, 145.0, 16)),
    ("Senda_Brecha", 4.8, por_pared(193.0, 257.0, 4.0, 80.0, 120.0, 16) + [BRECHA]),
    ("Borde_Herida", 4.8, [(10, -200, 0.5), (125, -95, 0), (150, 40, 0), (155, 160, 0), PIE_ESCALA]),
)

# Toboganes de ceniza: viajes guiados de bajada (sistema propio de El Rescoldo).
TOBOGANES = (
    # Se abre con A2: de la Cantera al Borde de la Herida, en espiral por la cara de la cantera.
    ("Tobogan_Cantera", [(248, 20, 90), (235, -40, 62), (195, -70, 32), (150, -55, 6), (140, -30, 0)]),
    # Se abre con A3: de los Fuelles al Pie de la Escala, por el pie de la pared norte.
    ("Tobogan_Fuelles", por_pared(133.0, 118.0, 32.0, 145.0, 118.0, 3) + por_pared(112.0, ANGULO_ESCALON_ROTO + 3.0, 26.0, 100.0, 4.0, 10) + [PIE_ESCALA]),
)

# Corriente caliente: viajes guiados de subida (tras encender la Fragua; quedan para siempre).
ARRANQUE_VADO = (30.0, 70.0, 130.0)
ASCENSOS = (
    # El momento bello del mundo: recoge a la protagonista donde se descubrió la verdad y la lleva sobre la Herida.
    ("Ascenso_Pie", [PIE_ESCALA, (PIE_ESCALA[0] - 10, PIE_ESCALA[1] - 30, 40), (110, 170, 105), (70, 110, 128), ARRANQUE_VADO]),
    # Segunda entrada, para quien vuelve desde el Llano o las Celdas: del techo de la Fragua al arranque.
    ("Ascenso_Fragua", [S["Fragua_Norte"], (18, 52, 112), ARRANQUE_VADO]),
)

# ---------------------------------------------------------------- Vado de Pómez
# Cada piedra: (x, y, z de su cara superior, radio, tramo). Las columnas suben casi todo; los saltos son obstáculos.
# Reglas (Docs/MUNDO_2_DISENO.md §15.1): hueco de borde a borde ≤ 3,5 m a nivel o bajando, ≤ 3,0 m subiendo,
# subida ≤ 0,9 m por salto. Las piedras que respiran (tramo 2) se miden en su peor fase.

RESPIRACION = 0.4          # las piedras del tramo 2 suben y bajan ±0,4 m, en fases opuestas una de otra
COLUMNA_SUBIDA = 27.0
R_COLUMNA_CORRIENTE = 3.0


def _ruta(puntos, distancias):
    """Puntos a lo largo de una polilínea, a las distancias dadas desde su inicio."""
    tramos = []
    acumulado = 0.0
    for a, b in zip(puntos[:-1], puntos[1:]):
        largo = math.dist(a, b)
        tramos.append((a, b, acumulado, largo))
        acumulado += largo
    res = []
    for d in distancias:
        for a, b, ini, largo in tramos:
            if d <= ini + largo or (a, b) == (tramos[-1][0], tramos[-1][1]):
                t = (d - ini) / largo
                res.append((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t))
                break
    return res, acumulado


def _vado():
    # Eje del Vado en planta: del arranque, sobre la Herida, en curva hacia el Rellano.
    eje = [ARRANQUE_VADO[:2], (37, 121), (58, 164), (100, 186), (150, 196), RELLANO_FRENTE[:2]]
    especificacion = []                     # (radio, hueco borde a borde, subida, tramo)
    especificacion.append((6.0, 0.0, 0.0, "Arranque"))
    for i, (r, g, dz) in enumerate([(3.2, 2.0, 0.5), (3.0, 2.2, 0.5), (3.0, 2.4, 0.4), (2.8, 2.5, 0.5), (2.8, 2.6, 0.5), (2.6, 2.8, 0.6), (2.6, 2.8, 0.5), (3.6, 3.0, 0.4)]):
        especificacion.append((r, g, dz, "1"))
    for r, g, dz in [(2.8, 2.4, 0.1), (2.8, 2.5, 0.1), (2.6, 2.5, 0.1), (2.6, 2.6, 0.1), (2.6, 2.6, 0.1), (2.6, 2.7, 0.1), (2.6, 2.7, 0.1), (4.0, 2.6, 0.1)]:
        especificacion.append((r, g, dz, "2"))
    # Tramo 3: columna 1 desde la última piedra del tramo 2, Isla de la Corriente, dos saltos, columna 2.
    especificacion.append((R_COLUMNA_CORRIENTE, 0.0, 0.0, "Columna_1"))
    especificacion.append((6.0, 0.0, COLUMNA_SUBIDA, "Isla_Corriente"))
    especificacion.append((2.8, 2.2, 0.4, "3"))
    especificacion.append((3.2, 2.4, 0.4, "3"))
    especificacion.append((R_COLUMNA_CORRIENTE, 0.0, 0.0, "Columna_2"))
    especificacion.append((5.0, 0.0, COLUMNA_SUBIDA, "Isla_Alta"))
    for r, g, dz in [(2.2, 2.4, 0.8), (2.2, 2.6, 0.8), (2.0, 2.7, 0.8), (2.0, 2.8, 0.8), (2.0, 2.8, 0.8), (2.0, 2.9, 0.8), (2.0, 2.9, 0.8), (2.0, 2.8, 0.8), (2.2, 2.6, 0.8), (5.0, 2.5, 0.8)]:
        especificacion.append((r, g, dz, "4"))
    distancias, d, z = [], 0.0, ARRANQUE_VADO[2]
    zs, previo = [], None
    for r, g, dz, tramo in especificacion:
        if previo is None:
            d = 0.0
        elif tramo.startswith("Columna"):
            d += previo + r                 # la columna toca la piedra de la que se entra
        elif tramo.startswith("Isla"):
            d += previo + r                 # la isla de arriba toca la columna por fuera
        else:
            d += previo + g + r
        z += dz
        distancias.append(d)
        zs.append(z)
        previo = r
    puntos, largo = _ruta(eje, distancias)
    # La última piedra toca el frente del Rellano: si no cabe, el eje es demasiado corto.
    sobra = largo - (distancias[-1] + especificacion[-1][0])
    if sobra < 0 or sobra > 6.0:
        raise ValueError(f"Vado: el eje mide {largo:.1f} m y las piedras piden {distancias[-1] + especificacion[-1][0]:.1f} m")
    piedras = []
    for (x, y), z, (r, g, dz, tramo) in zip(puntos, zs, especificacion):
        piedras.append((round(x, 2), round(y, 2), round(z, 2), r, tramo))
    return piedras, eje, largo


PIEDRAS, EJE_VADO, LARGO_EJE_VADO = _vado()

# Llegada: escalones tallados en el frente del Rellano, desde la última piedra hasta z = 200.
Z_LLEGADA = PIEDRAS[-1][2]
PELDANOS_LLEGADA = round((Z_RELLANO - Z_LLEGADA) / CONTRAHUELLA)

# ---------------------------------------------------------------- saltos opcionales
# Cada lista: repisas (x, y, z de su cara superior, radio). Se validan con las mismas reglas que el Vado.


def repisas_en_pared(g0, g1, separacion, z0, z1, n, radio):
    return [(*en_pared(g0 + (g1 - g0) * i / (n - 1), separacion, round(z0 + (z1 - z0) * i / (n - 1), 2))[:2],
             round(z0 + (z1 - z0) * i / (n - 1), 2), radio) for i in range(n)]


# Senda de la Brecha: la senda se corta entre 244° y 248° y ahí hay tres saltos sencillos, a la altura de la propia senda.
def _z_senda_brecha(g):
    return round(80.0 + 40.0 * (g - 193.0) / (257.0 - 193.0), 2)


SALTOS_BRECHA = repisas_en_pared(244.0, 248.0, 4.0, _z_senda_brecha(244.0), _z_senda_brecha(248.0), 4, 2.6)
# Trozo del Escalón Roto (S5): un saliente a 6 m sobre el Pie, en la misma pared desde la que cayó. Siete repisas.
SALTOS_TROZO = repisas_en_pared(ANGULO_ESCALON_ROTO - 1.0, ANGULO_ESCALON_ROTO - 6.8, 3.0, 0.8, 6.0, 7, 1.5)
TROZO_ESCALON = (SALTOS_TROZO[-1][0], SALTOS_TROZO[-1][1], SALTOS_TROZO[-1][2])

# ---------------------------------------------------------------- A0: costras junto a la senda de Amparo
# Placas de ceniza sobre un hueco de 1 m (diseño §7 A0). A 6,5–8,5 m del eje de la senda (2–4 m fuera de su borde),
# entre el Ojo y Amparo, alternando lados, y siempre dentro del radio provisional de 70 m alrededor del Ojo.
PROFUNDIDAD_COSTRA = 1.0


def _costras_a0():
    puntos = [p for n, a, p in CAMINOS if n == "Senda_Amparo"][0]
    sitios = []
    tramos = [(puntos[0], puntos[1], (13.0, 20.0, 27.0, 34.0, 41.0)), (puntos[1], puntos[2], (9.0, 17.0, 25.0))]
    k = 0
    for a, b, distancias in tramos:
        ax, ay, bx, by = a[0], a[1], b[0], b[1]
        largo = math.hypot(bx - ax, by - ay)
        ux, uy = (bx - ax) / largo, (by - ay) / largo
        for d in distancias:
            lado = 1 if k % 2 == 0 else -1
            sep = 6.5 + 2.0 * ((k * 37) % 5) / 4.0
            x, y = ax + ux * d - uy * sep * lado, ay + uy * d + ux * sep * lado
            radio = (1.6, 1.9, 2.2)[k % 3]
            if math.hypot(x - S["Ojo"][0], y - S["Ojo"][1]) < 62.0:
                sitios.append((round(x, 2), round(y, 2), radio))
            k += 1
    # Costras transitablemente esquivables, después de hablar con Amparo.
    a, b = puntos[1:3]
    ux, uy = (b[0] - a[0]), (b[1] - a[1])
    largo = math.hypot(ux, uy)
    ux, uy = ux / largo, uy / largo
    for d, lado, r in ((24, -1, 2.15), (37, 1, 2.25)):
        sep = 5.9 * lado
        sitios.append((round(a[0] + ux * d - uy * sep, 2), round(a[1] + uy * d + ux * sep, 2), r))
    return sitios


COSTRAS_A0 = _costras_a0()

# ---------------------------------------------------------------- puntos de control y recuperación

CHECKPOINTS = (
    ("CP_Ojo", 40.0, -226.0, 0.0),
    ("CP_Celdas", *CELDAS_PIE),
    ("CP_Fragua", -20.0, -10.0, Z_FRAGUA),
    ("CP_Obsidiana", *S["Obsidiana_Entrada"]),
    ("CP_Fuelles", *FUELLES),
    ("CP_Pie", *PIE_ESCALA),
    ("CP_Vado_Arranque", *ARRANQUE_VADO),
    ("CP_Vado_Isla", *[p for p in PIEDRAS if p[4] == "Isla_Corriente"][0][:3]),
    ("CP_Vado_Alto", *[p for p in PIEDRAS if p[4] == "Isla_Alta"][0][:3]),
    ("CP_Rellano", *RELLANO),
    ("CP_Escala_Medio", *escala([a for n, a, b, za, zb in PERFIL if n == "Descanso_2"][0] + DESCANSO / 2)),
    ("CP_Descanso_Hueco", *escala([a for n, a, b, za, zb in PERFIL if n == "Descanso_Hueco"][0] + DESCANSO_HUECO / 2)),
)


# ---------------------------------------------------------------- exportación a Unity

def v3(p):
    return f"new Vector3({p[0]}f, {p[2]}f, {p[1]}f)"


def exportar_cs(proyecto):
    L = ["// Generado por Tools/Blender/Rescoldo/rescoldo_mapa.py. No editar a mano.", "using UnityEngine;", "",
         "namespace HuellasDeLuz.Rescoldo", "{", "    public static class RescoldoMapa", "    {"]
    for n, x, y, z in SITIOS:
        L.append(f"        public static readonly Vector3 {n} = {v3((x, y, z))};")
    for n, x, y, z in CHECKPOINTS:
        L.append(f"        public static readonly Vector3 {n} = {v3((x, y, z))};")
    for n, ancho, puntos in CAMINOS:
        L.append(f"        public static readonly Vector3[] {n} = {{ {', '.join(v3(p) for p in puntos)} }};")
    L.append(f"        public const float LimiteCaida = {LIMITE_CAIDA}f;")
    L.append("        /// <summary>A0: centro de cada costra (x, 0, y del mapa) y su radio.</summary>")
    L.append(f"        public static readonly Vector3[] Costras_A0 = {{ {', '.join(v3((x, y, 0.0)) for x, y, r in COSTRAS_A0)} }};")
    L.append(f"        public static readonly float[] Costras_A0_Radio = {{ {', '.join(f'{r}f' for x, y, r in COSTRAS_A0)} }};")
    L.append(f"        public const float ProfundidadCostra = {PROFUNDIDAD_COSTRA}f;")
    L += ["    }", "}", ""]
    carpeta = os.path.join(proyecto, "Assets", "01_Scripts", "Rescoldo")
    os.makedirs(carpeta, exist_ok=True)
    with open(os.path.join(carpeta, "RescoldoMapa.g.cs"), "w", encoding="utf-8") as f:
        f.write("\n".join(L))


if __name__ == "__main__":
    exportar_cs(sys.argv[1])
