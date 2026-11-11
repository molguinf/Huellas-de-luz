"""Vestuario y accesorios de la protagonista: vestido, falda, manto, velos, bufanda, botas y medallón.

Las telas son superficies sencillas de doble cara; las capas se separan por objeto para poder ordenarlas en Unity.
Ángulo theta: 0 delante (-Y), pi/2 a la izquierda del personaje (+X), pi detrás.
"""
import math

from mathutils import Matrix, Vector

import prota_medidas as M
from prota_geo import Pieza, suave


def direccion(theta):
    return Vector((math.sin(theta), -math.cos(theta), 0.0))


# ---------------------------------------------------------------- Manto

Z_MANTO = 1.325


def lateralidad(theta):
    return abs(math.sin(theta)) ** 1.5


def perfil_manto(theta, s):
    """Curva del manto: sale del cuello, pasa sobre el hombro y cae. Devuelve radio y altura."""
    lado = lateralidad(theta)
    r0 = math.hypot(0.088 * math.sin(theta), 0.078 * math.cos(theta))
    rc = 0.128 + (0.272 - 0.128) * lado
    zc = 1.205 + (1.325 - 1.205) * lado
    # Cuatro picos suaves en el borde, como en el concepto.
    picos = sum(math.exp(-(((theta - c + math.pi) % math.tau - math.pi) / 0.2) ** 2) for c in (1.2, math.tau - 1.2, 2.15, math.tau - 2.15))
    zh = 0.735 + 0.245 * lado + 0.022 * math.sin(5.0 * theta + 1.0) - 0.085 * picos
    rh = math.hypot(0.475 * math.sin(theta), 0.245 * math.cos(theta))
    a, b, c = (1 - s) ** 2, 2 * s * (1 - s), s * s
    return a * r0 + b * rc + c * rh, a * Z_MANTO + b * zc + c * zh


def radio_manto(theta, z):
    """Radio del manto a una altura dada. Por debajo del borde conserva el radio final, sin saltos."""
    previo = perfil_manto(theta, 0.0)
    for k in range(1, 41):
        actual = perfil_manto(theta, k / 40.0)
        if actual[1] <= z <= previo[1]:
            t = (previo[1] - z) / max(previo[1] - actual[1], 1e-5)
            return previo[0] + (actual[0] - previo[0]) * t
        previo = actual
    return previo[0] * max(0.0, 1.0 - (previo[1] - z) * 1.5)


def manto(col, material):
    p = Pieza()
    nu, nv = 76, 13
    filas = []
    for j in range(nv + 1):
        s = j / nv
        # Se abre por delante desde el medallón hacia abajo.
        abertura = 0.03 + 0.52 * suave(0.34, 1.0, s)
        fila = []
        for i in range(nu + 1):
            theta = abertura + (math.tau - 2 * abertura) * i / nu
            r, z = perfil_manto(theta, s)
            pliegue = (0.016 * math.sin(7.0 * theta + 0.6) + 0.008 * math.sin(13.0 * theta)) * s * s
            fila.append(direccion(theta) * (r + pliegue) + Vector((0.0, 0.0, z + 0.012 * s * math.sin(9.0 * theta))))
        filas.append(fila)
    p.rejilla(filas)
    return p.objeto("Prota_Manto", col, [material], (0.0, 0.0))


# ---------------------------------------------------------------- Vestido interior


def vestido(col, material, punto_torso):
    """Sigue el torso a 7 mm y se abre en una falda corta. Comparte los huecos de los brazos con el cuerpo."""
    p = Pieza()
    margen = 0.013
    filas_cuerpo = [f for f in M.FILAS_TORSO if 0.85 <= f[1] <= 1.31]
    filas = []
    for nombre, z, cy, ancho, frente, espalda in filas_cuerpo[::-1]:
        fila = (nombre, z, cy, ancho + margen, frente + margen, espalda + margen)
        mitad = [Vector(punto_torso(fila, c)) for c in range(M.COLUMNAS_TORSO)]
        otra = [Vector((-q.x, q.y, q.z)) for q in mitad[-2:0:-1]]
        filas.append(mitad + otra)
    n = len(filas[0])
    for z, rx, ry in ((0.80, 0.150, 0.118), (0.74, 0.168, 0.136), (0.68, 0.188, 0.156), (0.625, 0.208, 0.176)):
        fila = []
        for k in range(n):
            a = k / n * math.tau
            onda = 0.008 * math.sin(6.0 * a) * suave(0.80, 0.625, z)
            fila.append(Vector((math.sin(a) * (rx + onda), -math.cos(a) * (ry + onda), z + 0.012 * math.sin(5.0 * a) * suave(0.80, 0.625, z))))
        filas.append(fila)
    ids = [[p.vert(q) for q in fila] for fila in filas]
    nombres = [f[0] for f in filas_cuerpo[::-1]]
    arriba, abajo = nombres.index(M.FILA_HOMBRO_ALTO), nombres.index(M.FILA_AXILA)
    for j in range(len(ids) - 1):
        for i in range(n):
            hueco = arriba <= j < abajo and (i in (3, 4) or i in (n - 4, n - 5))
            if hueco:
                continue
            k = (i + 1) % n
            v0, v1 = j / (len(ids) - 1), (j + 1) / (len(ids) - 1)
            p.cara((ids[j][i], ids[j][k], ids[j + 1][k], ids[j + 1][i]),
                   [(i / n, 1 - v0), ((i + 1) / n, 1 - v0), ((i + 1) / n, 1 - v1), (i / n, 1 - v1)])
    return p.objeto("Prota_Vestido", col, [material], (0.0, 0.0))


# ---------------------------------------------------------------- Falda de pétalos

Z_CINTURA_FALDA = 0.965


LARGO_FALDA = 0.62


def radio_falda(theta, z, largo=LARGO_FALDA):
    """Campana exterior de la falda; también la usan los velos para pasar por fuera."""
    t = min(1.0, max(0.0, (Z_CINTURA_FALDA - z) / largo))
    r0 = math.hypot(0.156 * math.sin(theta), 0.132 * math.cos(theta))
    rh = math.hypot(0.46 * math.sin(theta), 0.345 * math.cos(theta))
    return r0 + (rh - r0) * t ** 2.9


def petalos(p, cantidad, largo, escala, desfase, capa, v_uv):
    nu, nv = 6, 9
    paso = math.tau / cantidad
    for k in range(cantidad):
        centro = desfase + k * paso
        largo_k = largo * (0.9 + 0.1 * math.sin(k * 2.4 + capa)) * (1.0 - 0.1 * abs(math.sin(centro)))
        filas = []
        for j in range(nv + 1):
            v = j / nv
            fila = []
            for i in range(nu + 1):
                a = i / nu * 2 - 1
                theta = centro + a * paso * 0.68
                # El borde del pétalo termina en punta suave.
                z = Z_CINTURA_FALDA - largo_k * v * (1.0 - 0.2 * a * a)
                r = radio_falda(theta, z) * escala + 0.007 * (k % 2) + 0.016 * a * v + 0.012 * capa
                ondulacion = 0.012 * v * math.sin(a * 3.1 + k)
                fila.append(direccion(theta) * (r + ondulacion) + Vector((0.0, 0.0, z)))
            filas.append(fila)
        p.rejilla(filas, u=(0.0, 1.0), v=v_uv)


def falda(col, material):
    p = Pieza()
    petalos(p, 9, LARGO_FALDA, 1.0, 0.2, 0, (0.0, 1.0))
    petalos(p, 8, 0.455, 1.0, 0.55, 1, (0.0, 0.8))
    return p.objeto("Prota_Falda", col, [material], (0.0, 0.0))


# ---------------------------------------------------------------- Velos


def envolvente(theta, z):
    """Por fuera del manto y la falda, y lo bastante separado para que la mano se balancee por dentro al caminar."""
    return max(radio_manto(theta, z), radio_falda(theta, z), 0.355 * suave(1.02, 0.84, z))


def velo(p, centro, abertura, z_fin, u):
    """Paño que cae por fuera del manto y la falda y termina en punta."""
    nu, nv = 9, 20
    z_ini = 1.285
    filas = []
    for j in range(nv + 1):
        v = j / nv
        z = z_ini + (z_fin - z_ini) * v
        ancho = abertura * (0.22 + 0.78 * suave(0.0, 0.5, v)) * (1.0 - suave(0.74, 1.0, v) ** 1.5 * 0.97)
        fila = []
        for i in range(nu + 1):
            a = i / nu * 2 - 1
            theta = centro + a * ancho + (-0.12 * math.copysign(1.0, centro - math.pi) * v * v if abs(centro - math.pi) > 0.01 else 0.0)
            onda = 0.010 * math.sin(a * 4.0 + v * 7.0)
            r = envolvente(theta, z) + 0.016 + onda * v
            fila.append(direccion(theta) * r + Vector((0.0, 0.0, z + 0.05 * a * a * v)))
        filas.append(fila)
    p.rejilla(filas, u=u)


def velos(col, material):
    p = Pieza()
    velo(p, 0.60, 0.42, 0.29, (0.0, 0.33))
    velo(p, math.tau - 0.60, 0.42, 0.34, (0.33, 0.66))
    velo(p, math.pi, 0.72, 0.36, (0.66, 1.0))
    return p.objeto("Prota_Velos", col, [material], (0.0, 0.0))


# ---------------------------------------------------------------- Bufanda


def vuelta(p, z, rx, ry, grosor, inclinacion, cy=0.012):
    n = 30
    centros = []
    for k in range(n):
        a = k / n * math.tau
        centros.append(Vector((math.sin(a) * rx, cy - math.cos(a) * ry, z + inclinacion * math.cos(a) + 0.004 * math.sin(3 * a))))

    def seccion(i, tangente):
        arriba = Vector((0, 0, 1))
        fuera = tangente.cross(arriba).normalized()
        arriba = fuera.cross(tangente).normalized()
        return fuera * grosor * 0.86, arriba * grosor

    p.tubo(centros, seccion, 8, cerrado=True)


def cola_bufanda(p, signo):
    puntos = [(0.100, 0.070, 1.300), (0.205, 0.120, 1.255), (0.330, 0.150, 1.170), (0.455, 0.165, 1.075), (0.570, 0.150, 0.985)]
    nv, filas = 16, []
    for j in range(nv + 1):
        t = j / nv * (len(puntos) - 1)
        k = min(int(t), len(puntos) - 2)
        f = t - k
        a, b = Vector(puntos[k]), Vector(puntos[k + 1])
        c = a.lerp(b, suave(0, 1, f) * 0.5 + f * 0.5)
        c.z += 0.016 * math.sin(j * 0.9)
        v = j / nv
        ancho = 0.026 + 0.040 * suave(0.05, 0.9, v)
        lado = Vector((0.18, 0.1, 1.0)).normalized()
        nu = 4
        fila = []
        for i in range(nu + 1):
            a2 = i / nu * 2 - 1
            q = c + lado * a2 * ancho + Vector((0, 0.012 * math.sin(a2 * 3 + j * 0.8), 0))
            if j == nv:
                q.x -= 0.022 * math.cos(a2 * 4.0)
            fila.append(Vector((q.x * signo, q.y, q.z)))
        filas.append(fila)
    p.rejilla(filas)


def bufanda(col, material):
    p = Pieza()
    vuelta(p, 1.352, 0.082, 0.080, 0.031, 0.006)
    vuelta(p, 1.318, 0.128, 0.106, 0.034, 0.012)
    vuelta(p, 1.289, 0.168, 0.132, 0.028, 0.020)
    cola_bufanda(p, 1.0)
    cola_bufanda(p, -1.0)
    return p.objeto("Prota_Bufanda", col, [material])


# ---------------------------------------------------------------- Botas

GIRO_PIE = math.radians(6.0)
DIR_PIE = Vector((math.sin(GIRO_PIE), -math.cos(GIRO_PIE), 0.0))
LADO_PIE = Vector((math.cos(GIRO_PIE), math.sin(GIRO_PIE), 0.0))
TOBILLO = Vector((0.122, 0.0, 0.088))


def seccion_bota(d, ancho, alto, base):
    """Anillo del pie: suela plana y empeine redondeado."""
    centro = Vector((TOBILLO.x, 0.0, 0.0)) + DIR_PIE * d
    lados, puntos = 12, []
    for k in range(lados):
        a = k / lados * math.tau
        s, c = math.sin(a), math.cos(a)
        z = base + (alto * max(s, 0.0) ** 0.8 if s > 0 else 0.0)
        puntos.append(centro + LADO_PIE * (ancho * math.copysign(abs(c) ** 0.8, c)) + Vector((0, 0, z)))
    return puntos


def bota(p, signo, mat, mat_lazo):
    def espejo(q):
        return Vector((q.x * signo, q.y, q.z))

    tabla = [(-0.068, 0.030, 0.050, 0.012), (-0.062, 0.044, 0.078, 0.0), (-0.040, 0.054, 0.098, 0.0), (0.000, 0.056, 0.110, 0.0), (0.040, 0.056, 0.092, 0.0),
             (0.078, 0.055, 0.074, 0.0), (0.098, 0.056, 0.066, 0.0), (0.118, 0.056, 0.062, 0.0), (0.146, 0.055, 0.058, 0.0), (0.168, 0.047, 0.050, 0.002),
             (0.180, 0.032, 0.036, 0.010)]
    filas = [[espejo(q) for q in seccion_bota(d, a, h, b)] for d, a, h, b in tabla]
    if signo < 0:
        filas = [fila[::-1] for fila in filas]
    ids = p.rejilla(filas, cerrada=True, mat=mat, v=(0.0, 0.6))
    p.tapa(list(reversed(ids[0])), mat)
    p.tapa(ids[-1], mat)

    # Caña: del tobillo al remate superior, con un pliegue.
    filas = []
    tramo = [(0.238, 0.046, 0.048), (0.228, 0.050, 0.052), (0.214, 0.044, 0.050), (0.18, 0.037, 0.043), (0.14, 0.035, 0.037), (0.10, 0.035, 0.038), (0.07, 0.040, 0.046)]
    cx = {0.238: 0.106, 0.228: 0.106, 0.214: 0.109, 0.18: 0.113, 0.14: 0.116, 0.10: 0.120, 0.07: 0.122}
    for z, rx, ry in tramo:
        fila = []
        for k in range(12):
            a = k / 12 * math.tau
            fila.append(espejo(Vector((cx[z] + math.cos(a) * rx, 0.004 + math.sin(a) * ry, z))))
        filas.append(fila if signo > 0 else fila[::-1])
    p.rejilla(filas, cerrada=True, mat=mat, v=(0.6, 1.0))

    # Tira cruzada sobre el empeine, tapa la unión entre caña y pie.
    for z, inclinacion in ((0.108, 0.018), (0.092, -0.016)):
        n = 20
        centros = []
        for k in range(n):
            a = k / n * math.tau
            r = 0.058
            centros.append(espejo(Vector((0.122 + math.cos(a) * r, 0.002 + math.sin(a) * (r + 0.006), z + inclinacion * math.sin(a)))))

        def seccion(i, tangente):
            fuera = tangente.cross(Vector((0, 0, 1))).normalized()
            return fuera * 0.003, Vector((0, 0, 0.007))

        p.tubo(centros, seccion, 4, cerrado=True, mat=mat_lazo)


def radio_pierna(z, a):
    """Superficie de la pantorrilla (centro x, radio) a una altura, leída de la tabla del cuerpo."""
    tabla = sorted(M.SECCIONES_PIERNA, key=lambda s: s[0])
    for s0, s1 in zip(tabla, tabla[1:]):
        if s0[0] <= z <= s1[0]:
            t = (z - s0[0]) / (s1[0] - s0[0])
            cx = s0[1] + (s1[1] - s0[1]) * t
            cy = s0[2] + (s1[2] - s0[2]) * t
            ancho = s0[3] + (s1[3] - s0[3]) * t
            frente = s0[4] + (s1[4] - s0[4]) * t
            espalda = s0[5] + (s1[5] - s0[5]) * t
            return Vector((cx + ancho * math.cos(a), cy + (frente if math.sin(a) < 0 else espalda) * math.sin(a), z))
    return Vector((0, 0, z))


def lazos_pierna(p, signo, mat):
    """Dos cintas que se cruzan en la pierna, de la bota a bajo la rodilla."""
    for sentido, fase in ((1, 0.0), (-1, math.pi)):
        n = 46
        filas = []
        for k in range(n + 1):
            t = k / n
            z = 0.22 + 0.17 * t
            a = fase + sentido * t * math.tau * 1.25
            fila = []
            for d in (-0.0075, 0.0075):
                q = radio_pierna(z + d, a)
                q += Vector((math.cos(a), math.sin(a), 0)) * 0.0055
                fila.append(Vector((q.x * signo, q.y, q.z)))
            filas.append(fila)
        p.rejilla(filas, mat=mat)


def botas(col, material, material_lazo):
    p = Pieza()
    for signo in (1.0, -1.0):
        bota(p, signo, 0, 1)
        lazos_pierna(p, signo, 1)
    return p.objeto("Prota_Botas", col, [material, material_lazo])


# ---------------------------------------------------------------- Medallón

# Va por delante del manto, colgando de la bufanda.
MEDALLON_CENTRO = Vector((0.0, -(radio_manto(0.0, 1.170) + 0.030), 1.170))


def medallon(col, oro, fondo, huella):
    """Objeto independiente con el origen en su centro. Mira hacia -Y."""
    p = Pieza()
    r = 0.048
    n = 32
    # Aro de oro.
    centros = [Vector((math.cos(k / n * math.tau) * r, 0, math.sin(k / n * math.tau) * r)) for k in range(n)]

    def seccion(i, tangente):
        fuera = Vector((centros[i].x, 0, centros[i].z)).normalized()
        return fuera * 0.0055, Vector((0, 0.0055, 0))

    p.tubo(centros, seccion, 6, cerrado=True, mat=0)
    # Disco.
    anillo = [p.vert((math.cos(k / n * math.tau) * r, -0.001, math.sin(k / n * math.tau) * r)) for k in range(n)]
    p.tapa(anillo, 1)
    # Huella: almohadilla y cuatro dedos, en relieve.
    pads = [((0.0, -0.011), 0.0185, 0.0150)] + [((x * 0.024, z * 0.024), 0.0066, 0.0088) for x, z in ((-0.86, 0.32), (-0.32, 0.92), (0.32, 0.92), (0.86, 0.32))]
    for (x, z), rx, rz in pads:
        m = 16
        anillo = [p.vert((x + math.cos(k / m * math.tau) * rx, -0.0045, z + math.sin(k / m * math.tau) * rz)) for k in range(m)]
        p.tapa(anillo, 2)
    # Anilla y cordón hacia la bufanda.
    centros = [Vector((math.cos(k / 16 * math.tau) * 0.012, 0, r + 0.014 + math.sin(k / 16 * math.tau) * 0.012)) for k in range(16)]

    def seccion2(i, tangente):
        fuera = Vector((centros[i].x, 0, centros[i].z - r - 0.014)).normalized()
        return fuera * 0.0028, Vector((0, 0.0028, 0))

    p.tubo(centros, seccion2, 5, cerrado=True, mat=0)
    objeto = p.objeto("Prota_Medallon", col, [oro, fondo, huella])
    objeto.location = MEDALLON_CENTRO
    return objeto
