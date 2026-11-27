"""Validación de El Rescoldo contra el controlador real de la protagonista.

Lee los valores del prefab (Assets/Personaje/Prefabs/Protagonista.prefab) y simula el salto fotograma a fotograma con la
misma física que PlayerController. Es una comprobación matemática: NO sustituye a medir los saltos en partida
(RescoldoAutotest, cuando exista la escena).

Uso: python -X utf8 Tools/Diseno/validar_rescoldo.py   (sale con código 1 si algo no cumple)
"""
import math
import os
import re
import sys
from collections import deque

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
sys.path.insert(0, os.path.join(RAIZ, "Tools", "Blender", "Rescoldo"))
import rescoldo_mapa as M  # noqa: E402

FALLOS = []
AVISOS = []


def ok(condicion, texto, aviso=False):
    marca = "OK   " if condicion else ("AVISO" if aviso else "FALLO")
    print(f"  [{marca}] {texto}")
    if not condicion:
        (AVISOS if aviso else FALLOS).append(texto)


# ---------------------------------------------------------------- controlador real

def leer_prefab():
    texto = open(os.path.join(RAIZ, "Assets", "Personaje", "Prefabs", "Protagonista.prefab"), encoding="utf-8").read()

    def campo(nombre):
        m = re.search(rf"^\s+{nombre}: ([-0-9.]+)\s*$", texto, re.M)
        if not m:
            raise KeyError(nombre)
        return float(m.group(1))

    return {
        "walk": campo("walkSpeed"), "run": campo("runSpeed"), "air": campo("airControl"), "jump": campo("jumpHeight"),
        "g": campo("gravity"), "fall": campo("fallGravityMultiplier"), "coyote": campo("coyoteTime"),
        "maxFall": campo("maxFallSpeed"), "alto": campo("m_Height"), "radio": campo("m_Radius"),
        "pendiente": campo("m_SlopeLimit"), "escalon": campo("m_StepOffset"),
    }


C = leer_prefab()


def vuelo(velocidad, desnivel, fps):
    """Distancia horizontal recorrida hasta caer a `desnivel` (relativo al despegue). None si no se alcanza."""
    dt = 1.0 / fps
    vy = math.sqrt(2 * C["jump"] * C["g"])
    y = x = 0.0
    while True:
        g = C["g"] if vy >= 0 else C["g"] * C["fall"]
        vy = max(vy - g * dt, -C["maxFall"])
        y += vy * dt
        x += velocidad * dt
        if vy < 0 and y <= desnivel:
            return x
        if vy < 0 and y < desnivel - 50:
            return None


def alcance(desnivel):
    """Alcance corriendo en el peor de los dos ritmos (30 y 60 fps), sin contar el margen del borde."""
    valores = [vuelo(C["run"], desnivel, f) for f in (30, 60)]
    if any(v is None for v in valores) or desnivel > C["jump"]:
        return None
    return min(valores)


REGLA_NIVEL, REGLA_SUBIDA, SUBIDA_MAX, MARGEN_MIN = 3.5, 3.0, 0.9, 1.0


def comprobar_saltos(nombre, piezas, respiran=()):
    """piezas: [(x, y, z, radio, ...)]. Los saltos se miden de borde a borde. respiran: índices que suben y bajan."""
    print(f"\n{nombre}")
    peor = None
    for i, (a, b) in enumerate(zip(piezas[:-1], piezas[1:])):
        etiqueta_a = a[4] if len(a) > 4 else ""
        etiqueta_b = b[4] if len(b) > 4 else ""
        if str(etiqueta_b).startswith(("Columna", "Isla")) or str(etiqueta_a).startswith("Columna"):
            continue                                   # se sube con la corriente, no saltando
        hueco = math.dist(a[:2], b[:2]) - a[3] - b[3]
        subida = b[2] - a[2]
        if i in respiran or i + 1 in respiran:
            subida += 2 * M.RESPIRACION if (i in respiran and i + 1 in respiran) else M.RESPIRACION
        regla = REGLA_NIVEL if subida <= 0.0 else REGLA_SUBIDA
        r = alcance(subida)
        margen = None if r is None else r - hueco
        bien = r is not None and subida <= SUBIDA_MAX + 1e-6 and hueco <= regla + 1e-6 and margen >= MARGEN_MIN - 1e-6
        if not bien or peor is None or (margen is not None and margen < peor[0]):
            peor = (margen if margen is not None else -99, i, hueco, subida, r)
        if not bien:
            ok(False, f"salto {i + 1}: hueco {hueco:.2f} m, subida {subida:+.2f} m, alcance {r}")
    m, i, hueco, subida, r = peor
    ok(True, f"{len(piezas) - 1} pasos; el más justo es el {i + 1}: hueco {hueco:.2f} m, subida {subida:+.2f} m, alcance {r:.2f} m, margen {m:.2f} m")


def pendiente_max(puntos):
    peor = 0.0
    for a, b in zip(puntos[:-1], puntos[1:]):
        d = math.dist(a[:2], b[:2])
        if d > 0.01:
            peor = max(peor, math.degrees(math.atan2(abs(b[2] - a[2]), d)))
    return peor


def largo(puntos):
    return sum(math.dist(a, b) for a, b in zip(puntos[:-1], puntos[1:]))


# ---------------------------------------------------------------- informe

def main():
    print("Controlador (leído del prefab):", ", ".join(f"{k} {v:g}" for k, v in C.items()))
    print("Alcance corriendo, peor caso entre 30 y 60 fps, de centro a centro:")
    for dz in (-4, -2, 0, 0.4, 0.8, 0.9, 1.2):
        print(f"  desnivel {dz:+.1f} m → {alcance(dz):.2f} m")
    techo = C["jump"] + C["escalon"]

    # --- Vado
    respiran = [i for i, p in enumerate(M.PIEDRAS) if p[4] == "2"]
    comprobar_saltos("Vado de Pómez (todas las piedras; tramo 2 en su peor fase)", M.PIEDRAS, respiran)
    z_saltos = sum(max(0, b[2] - a[2]) for a, b in zip(M.PIEDRAS[:-1], M.PIEDRAS[1:]) if not str(b[4]).startswith("Isla"))
    print(f"  Altura: arranque {M.ARRANQUE_VADO[2]} m → última piedra {M.Z_LLEGADA} m; las columnas suben {2 * M.COLUMNA_SUBIDA:.0f} m"
          f" y los saltos {z_saltos:.1f} m. Llegada: {M.PELDANOS_LLEGADA} peldaños hasta el Rellano ({M.Z_RELLANO} m).")
    ok(M.PELDANOS_LLEGADA * M.CONTRAHUELLA == M.Z_RELLANO - M.Z_LLEGADA, "la llegada al Rellano se hace con peldaños exactos")
    saltos = sum(1 for a, b in zip(M.PIEDRAS[:-1], M.PIEDRAS[1:]) if not str(b[4]).startswith(("Columna", "Isla")) and not str(a[4]).startswith("Columna"))
    ok(saltos <= 30, f"{saltos} saltos obligatorios en el Vado (el Campanario de la Bahía tiene 31 en total)")
    ok(z_saltos <= 0.35 * (M.Z_LLEGADA - M.ARRANQUE_VADO[2]), "las columnas hacen la mayor parte de la subida")
    for p in M.PIEDRAS:
        if math.hypot(p[0], p[1]) < 14.0 + p[3]:
            ok(False, f"una piedra choca con la chimenea: {p}")

    # --- Saltos opcionales
    comprobar_saltos("Senda de la Brecha (opcional)", M.SALTOS_BRECHA)
    comprobar_saltos("Subida al Trozo del Escalón (opcional; la primera repisa sube 0,8 m desde el suelo)", M.SALTOS_TROZO)
    ok(M.SALTOS_TROZO[0][2] <= SUBIDA_MAX, "a la primera repisa se sube desde el suelo del Pie con un salto corto")

    # --- Gran Escala
    print("\nGran Escala")
    ok(M.CONTRAHUELLA <= C["escalon"] - 0.1, f"peldaño de {M.CONTRAHUELLA} m: se sube andando (el controlador sube {C['escalon']} m sin saltar)")
    inclinacion = math.degrees(math.atan2(M.CONTRAHUELLA, M.HUELLA))
    ok(inclinacion <= C["pendiente"] - 10, f"inclinación {inclinacion:.1f}° (límite {C['pendiente']:g}°)")
    ok(M.ANCHO_ESCALA >= 4.8, f"ancho {M.ANCHO_ESCALA} m")
    for nombre, a, b, za, zb in M.PERFIL:
        print(f"    {nombre:15s} s {a:6.1f} → {b:6.1f} m   z {za:6.1f} → {zb:6.1f} m   largo {b - a:5.1f} m")
    g0 = M.ANGULO_ARRANQUE
    print(f"  Recorre la pared norte de {g0:.1f}° a {M.ANGULO_PUERTA:.0f}°: {M.LARGO_ESCALA:.0f} m por su eje, {M.TRAMOS * M.PELDANOS_TRAMO} peldaños.")
    separaciones = [M.distancia_a_pared(*M.escala(s)[:2]) for s in range(0, int(M.LARGO_ESCALA), 2)]
    ok(max(separaciones) - min(separaciones) < 0.05 and abs(separaciones[0] - M.SEPARACION_ESCALA) < 0.05,
       f"toda la Escala va a {M.SEPARACION_ESCALA} m de la pared (cara interior a {M.SEPARACION_ESCALA - M.ANCHO_ESCALA / 2:.1f} m, encajada en una roza)")
    ok(M.distancia_a_pared(*M.RELLANO[:2]) <= M.FONDO_RELLANO, f"Rellano apoyado en la pared: su centro está a {M.distancia_a_pared(*M.RELLANO[:2]):.1f} m de ella y mide {M.LARGO_RELLANO} × {M.FONDO_RELLANO} m")

    print("\nA6: el hueco del último escalón")
    max_horizontal = alcance(-M.BAJADA_REPISA) + C["coyote"] * C["run"]
    ok(M.HUECO > max_horizontal + 2.0, f"hueco de {M.HUECO} m: el mejor salto, incluso bajando y con el margen del borde, llega a {max_horizontal:.1f} m")
    ok(M.SUBIDA_PUERTA > techo + 0.5, f"el Borde está {M.SUBIDA_PUERTA} m más alto: el salto llega a {C['jump']} m y el escalón a {C['escalon']} m ({techo:.1f} m)")
    ok(M.BAJADA_REPISA < 16.0, f"caer a la repisa son {M.BAJADA_REPISA} m: no salta la recuperación (16 m) y no hace daño")
    forjados = (M.Z_BORDE - M.Z_REPISA) / M.CONTRAHUELLA
    ok(abs(forjados - round(forjados)) < 1e-6 and round(forjados) * M.HUELLA <= M.HUECO + 0.01,
       f"el tramo forjado sube de la repisa al Borde con {round(forjados)} peldaños ({round(forjados) * M.HUELLA:.1f} m, cabe en el hueco)")

    # --- Pie de la Escala y la caída de Lía
    print("\nLa caída de Lía")
    rx, ry, rz = M.ESCALON_ROTO
    d_pie = math.dist(M.PIE_ESCALA[:2], (rx, ry))
    ok(d_pie <= 12.0, f"el Pie está a {d_pie:.1f} m en planta del escalón roto (z {rz} m); los restos a {math.dist(M.RESTOS_ESCALON[:2], (rx, ry)):.1f} m")
    debajo = []
    # El propio tramo no cuenta: sus peldaños de abajo están al lado, no debajo. Sí cuentan el resto de la Escala,
    # las piedras, el Rellano y cualquier camino que pase por debajo.
    for s10 in range(0, int(M.LARGO_ESCALA * 10)):
        s = s10 / 10
        x, y, z = M.escala(s)
        if abs(s - M.S_ESCALON_ROTO) > M.ANCHO_ESCALA + 4.0 and math.dist((x, y), (rx, ry)) < M.ANCHO_ESCALA + 2 and z < rz:
            debajo.append(round(s, 1))
    for nombre, ancho, puntos in M.CAMINOS:
        for p in puntos:
            if math.dist(p[:2], (rx, ry)) < ancho + 2 and 1.0 < p[2] < rz:
                debajo.append(nombre)
    for p in M.PIEDRAS:
        if math.dist(p[:2], (rx, ry)) < p[3] + 4 and p[2] < rz:
            debajo.append(p)
    if math.dist(M.RELLANO[:2], (rx, ry)) < M.LARGO_RELLANO:
        debajo.append("Rellano")
    ok(not debajo, "bajo el escalón roto no hay nada hasta el suelo: Lía cae al Pie" + (f" (choca con {debajo[:3]})" if debajo else ""))

    # --- Apoyos en la pared
    print("\nApoyo en la pared (distancia de la cara interior)")
    for nombre, (x, y, z), maximo in (("Celda de Lía", M.CELDA_LIA, 8), ("Celdas, nivel 60", M.CELDAS_NIVEL_60, 12), ("Brecha", M.BRECHA, 3),
                                       ("Fuelles (terraza tallada)", M.FUELLES, 30), ("Celdas, pie (terraza)", M.CELDAS_PIE, 30)):
        ok(M.distancia_a_pared(x, y) <= maximo, f"{nombre}: {M.distancia_a_pared(x, y):.1f} m")
    for nombre, ancho, puntos in M.CAMINOS:
        if nombre in ("Cornisa_Viento", "Senda_Brecha"):
            d = max(M.distancia_a_pared(p[0], p[1]) for p in puntos)
            ok(d <= 6.0, f"{nombre}: nunca a más de {d:.1f} m de la pared")

    # --- Caminos
    print("\nCaminos (ancho de referencia 4,8 m; pendiente cómoda ≤ 20°)")
    for nombre, ancho, puntos in M.CAMINOS:
        p = pendiente_max(puntos)
        ok(ancho >= 4.8 and p <= 20.0, f"{nombre:15s} {largo(puntos):6.0f} m, {ancho} m de ancho, pendiente máxima {p:4.1f}°, corriendo {largo(puntos) / C['run']:4.0f} s")
    for nombre, puntos in M.TOBOGANES:
        p = pendiente_max(puntos)
        ok(p <= 35.0, f"{nombre:15s} {largo(puntos):6.0f} m, pendiente máxima {p:4.1f}°, a 13 m/s unos {largo(puntos) / 13:3.0f} s (guiado)")
    for nombre, puntos in M.ASCENSOS:
        print(f"  [GUIADO] {nombre:15s} {largo(puntos):6.0f} m, de {puntos[0][2]:g} a {puntos[-1][2]:g} m")

    # --- Conexiones por estado de la partida
    print("\nConexiones")
    conexiones(techo)

    # --- Tiempos de recorrido
    print("\nRecorridos clave, corriendo (sin acertijos)")
    borde = dict((n, p) for n, _, p in M.CAMINOS)["Borde_Herida"]
    antes_obs = largo(dict((n, p) for n, _, p in M.CAMINOS)["Puente_Veta"]) + largo(dict((n, p) for n, _, p in M.CAMINOS)["Puente_Escoria"]) + 282 + largo(borde)
    tob = dict(M.TOBOGANES)
    resto = largo([tob["Tobogan_Cantera"][-1], (150, 40, 0), (155, 160, 0), M.PIE_ESCALA])
    print(f"  Obsidiana → Pie: antes ~{antes_obs:.0f} m a pie ({antes_obs / C['run'] / 60:.1f} min); ahora tobogán {largo(tob['Tobogan_Cantera']):.0f} m + {resto:.0f} m a pie (~{largo(tob['Tobogan_Cantera']) / 13 + resto / C['run']:.0f} s)")
    print(f"  Fuelles → Pie: tobogán {largo(tob['Tobogan_Fuelles']):.0f} m (~{largo(tob['Tobogan_Fuelles']) / 13:.0f} s)")
    print(f"  Pie → Vado: ascenso guiado {largo(dict(M.ASCENSOS)['Ascenso_Pie']):.0f} m (antes, ~1 km de vuelta a pie hasta la Fragua)")

    # --- Vista de El Ojo
    print("\nEl Ojo: ángulos sobre el horizonte (ojos a 1,55 m)")
    ox, oy, oz = M.S["Ojo"]
    for nombre, (x, y, z) in (("Boca de la chimenea", M.S["Chimenea_Boca"]), ("Escalón roto", M.ESCALON_ROTO), ("Puerta del Alba", M.PUERTA),
                              ("Borde norte", (0, 322, M.altura_borde(math.pi / 2))), ("Rellano", M.RELLANO)):
        d = math.dist((ox, oy), (x, y))
        print(f"  {nombre:20s} a {d:5.0f} m, {math.degrees(math.atan2(z - 1.55, d)):4.1f}°")
    print("  La cámara de juego (52° de campo vertical, contrapicado máximo ~12°) llega a ~38°.")

    print(f"\nResultado: {len(FALLOS)} fallos, {len(AVISOS)} avisos. Recuerda: esto es una simulación, no una prueba en partida.")
    return 1 if FALLOS else 0


def conexiones(techo):
    """Grafo de lugares con la condición que abre cada paso. Se comprueba qué se alcanza en cada estado."""
    # (desde, hasta, condición, de_ida_y_vuelta)
    A = [
        ("Ojo", "Llano", None, True), ("Llano", "Celdas_Pie", None, True), ("Llano", "Pie", None, True),       # Senda y Borde de la Herida
        ("Celdas_Pie", "Celdas_60", "A1", True), ("Celdas_60", "Celda_Lia", "A1", True),                   # ascensores de contrapeso
        ("Celdas_60", "Fragua", None, True), ("Fragua", "Obsidiana", None, True),                          # Escoria y Veta
        ("Obsidiana", "Jardin", "A2", True), ("Celda_Lia", "Fuelles", None, True), ("Celda_Lia", "Brecha", None, True),
        ("Obsidiana", "Pie", "A2", False), ("Fuelles", "Pie", "A3", False),                                # toboganes
        ("Pie", "Vado", "Fragua", True), ("Fragua", "Vado", "Fragua", True),                               # corriente: sube y baja
        ("Vado", "Chimenea", "Fragua", True), ("Vado", "Rellano", "Fragua", True),
        ("Rellano", "Descanso_Hueco", "Forja", True), ("Descanso_Hueco", "Borde", "A6", True),
        ("Pie", "Trozo", None, True),
    ]
    estados = [
        ("Inicio", set()), ("Tras A1", {"A1"}), ("Tras A1 y A2", {"A1", "A2"}), ("Tras A1 y A3", {"A1", "A3"}),
        ("Fragua encendida (tras A4)", {"A1", "A2", "A3", "A4", "Fragua"}),
        ("Escalones forjados", {"A1", "A2", "A3", "A4", "Fragua", "Forja"}), ("Tras A6", {"A1", "A2", "A3", "A4", "Fragua", "Forja", "A6"}),
    ]
    necesita = {"A1": "Celdas_Pie", "A2": "Obsidiana", "A3": "Fuelles", "A4": "Pie", "A5": "Vado", "A6": "Descanso_Hueco", "Salida": "Borde"}
    siguiente = {"Inicio": "A1", "Tras A1": "A2", "Tras A1 y A2": "A3", "Tras A1 y A3": "A2", "Fragua encendida (tras A4)": "A5",
                 "Escalones forjados": "A6", "Tras A6": "Salida"}
    for estado, banderas in estados:
        vistos, cola = {"Ojo"}, deque(["Ojo"])
        while cola:
            n = cola.popleft()
            for a, b, cond, doble in A:
                if cond is not None and cond not in banderas:
                    continue
                for x, y in ((a, b), (b, a)) if doble else ((a, b),):
                    if x == n and y not in vistos:
                        vistos.add(y)
                        cola.append(y)
        objetivo = necesita[siguiente[estado]]
        ok(objetivo in vistos, f"{estado:28s} alcanza {len(vistos):2d} lugares; el siguiente objetivo ({siguiente[estado]}, en {objetivo}) se alcanza")
        if "Fragua" not in banderas:
            ok("Vado" not in vistos and "Rellano" not in vistos, f"{estado:28s} el Vado sigue cerrado: no se puede adelantar la historia")
        if "A6" not in banderas:
            ok("Borde" not in vistos, f"{estado:28s} el Borde sigue cerrado hasta forjar la correa")
        # Nada queda sin vuelta: desde cada lugar alcanzado se puede volver al Ojo.
        for lugar in vistos:
            vuelta, cola2 = {lugar}, deque([lugar])
            while cola2:
                n = cola2.popleft()
                for a, b, cond, doble in A:
                    if cond is not None and cond not in banderas:
                        continue
                    for x, y in ((a, b), (b, a)) if doble else ((a, b),):
                        if x == n and y not in vuelta:
                            vuelta.add(y)
                            cola2.append(y)
            if "Ojo" not in vuelta:
                ok(False, f"{estado}: desde {lugar} no se puede volver")


if __name__ == "__main__":
    sys.exit(main())
