"""Proporciones de la protagonista de Huellas de luz. Todas las medidas están en metros.

Es el único archivo que hay que tocar para corregir la anatomía: la geometría se deriva de estas tablas.

Convenciones (las mismas que el kit del Mundo 1):
- Z hacia arriba, el personaje mira hacia -Y, origen entre los pies con las suelas en Z = 0.
- Se modela el lado izquierdo del personaje (+X); el derecho lo genera el modificador Mirror.
"""
import math

# Proporción general: unas 6 cabezas, joven adulta de cabeza relativamente grande.
ALTURA = 1.66
ALTURA_CABEZA = ALTURA / 6.0
Z_MENTON = ALTURA - ALTURA_CABEZA

# Torso, cuello y cabeza: una fila por sección, de la pelvis a la coronilla.
# (nombre, z, centro y, semiancho, semifondo delantero, semifondo trasero)
FILAS_TORSO = [
    ("pelvis_base", 0.800, 0.004, 0.133, 0.080, 0.092),
    ("cadera", 0.860, 0.006, 0.137, 0.084, 0.106),
    ("bajo_vientre", 0.925, 0.002, 0.118, 0.078, 0.092),
    ("cintura", 0.990, -0.004, 0.090, 0.064, 0.064),
    ("costillas_bajas", 1.055, -0.006, 0.098, 0.072, 0.066),
    ("costillas", 1.120, -0.006, 0.112, 0.088, 0.074),
    ("axila", 1.175, -0.004, 0.120, 0.092, 0.082),
    ("hombro_bajo", 1.213, 0.000, 0.132, 0.082, 0.080),
    ("hombro_medio", 1.248, 0.004, 0.136, 0.070, 0.074),
    ("hombro_alto", 1.276, 0.008, 0.124, 0.058, 0.064),
    ("trapecio", 1.304, 0.012, 0.084, 0.046, 0.052),
    ("cuello_base", 1.330, 0.012, 0.050, 0.042, 0.046),
    ("cuello", 1.352, 0.008, 0.041, 0.039, 0.041),
    ("cuello_alto", 1.372, 0.002, 0.042, 0.042, 0.042),
    ("menton", Z_MENTON + 0.006, -0.016, 0.054, 0.070, 0.050),
    ("mandibula", 1.425, -0.016, 0.078, 0.086, 0.078),
    ("mejilla", 1.470, -0.014, 0.096, 0.098, 0.096),
    ("sien", 1.525, -0.012, 0.106, 0.106, 0.110),
    ("frente", 1.580, -0.012, 0.102, 0.102, 0.114),
    ("craneo", 1.620, -0.012, 0.082, 0.084, 0.096),
    ("craneo_alto", 1.641, -0.012, 0.050, 0.052, 0.060),
]
Z_CORONILLA = ALTURA

# Sección más cuadrada que una elipse: da hombros y cadera, no un tubo.
EXPONENTE_TORSO = 2.5
COLUMNAS_TORSO = 9  # media sección, de delante (0) a atrás (8)

# Hueco del hombro: 2 columnas por 3 filas, un contorno de 10 vértices para el brazo.
FILA_AXILA = "axila"
FILA_HOMBRO_ALTO = "hombro_alto"
COLUMNAS_HOMBRO = (3, 5)

# Brazo en A-Pose.
ANGULO_BRAZO = 46.0  # grados bajo la horizontal
ADELANTO_BRAZO = 0.05  # componente hacia delante de la dirección del brazo
HOMBRO = (0.150, 0.004, 1.232)
LONGITUD_BRAZO = 0.235
LONGITUD_ANTEBRAZO = 0.217
GIRO_MANO = 38.0  # grados de la palma hacia delante, repartidos por el antebrazo

# El arranque sigue una curva suave del contorno del torso a la dirección del brazo.
ARRANQUE_FIN = 0.078  # distancia desde el hombro a la que termina la curva
# Secciones del arranque: (posición en la curva 0-1, semialto, semifondo, redondez 0-1)
ARRANQUE_BRAZO = [
    (0.34, 0.054, 0.050, 0.50),
    (0.67, 0.049, 0.047, 0.85),
    (1.00, 0.044, 0.044, 1.00),
]
# Secciones del brazo: (distancia desde el hombro, semialto, semifondo)
SECCIONES_BRAZO = [
    (0.115, 0.040, 0.040),
    (0.160, 0.036, 0.036),
    (0.207, 0.032, 0.031),
    (0.223, 0.030, 0.029),  # codo: tres bucles
    (0.235, 0.030, 0.028),
    (0.247, 0.030, 0.029),
    (0.282, 0.032, 0.031),
    (0.337, 0.029, 0.028),
    (0.392, 0.024, 0.024),
    (0.436, 0.019, 0.022),  # muñeca: tres bucles
    (0.452, 0.017, 0.023),
    (0.466, 0.017, 0.025),
]
# Palma: (distancia, semiancho, semigrosor). Sección plana de 5 + 5 vértices.
SECCIONES_PALMA = [
    (0.482, 0.030, 0.0135),
    (0.510, 0.036, 0.0140),
    (0.537, 0.038, 0.0110),
]
# Dedos, de meñique a índice: (longitud, abertura en grados, radio)
DEDOS = [
    (0.044, 15.0, 0.0062),
    (0.056, 5.0, 0.0068),
    (0.062, -4.0, 0.0070),
    (0.055, -14.0, 0.0068),
]
# Posición de las secciones del dedo: bucles a ambos lados de cada nudillo.
TRAMOS_DEDO = (0.14, 0.34, 0.44, 0.66, 0.76, 1.0)
CURVA_DEDO = 7.0  # grados de flexión relajada por tramo
# Nace casi perpendicular a la palma y se curva hacia los dedos: si saliera oblicuo atravesaría la palma.
PULGAR = (0.054, -62.0, 0.0085)
CURVA_PULGAR = 20.0  # grados por nudillo

# Pierna: (z, centro x, centro y, semiancho, semifondo delantero, semifondo trasero, inclinación, giro)
# La inclinación levanta el lado exterior de la sección, para dar el pliegue de la ingle.
SECCIONES_PIERNA = [
    (0.750, 0.072, 0.008, 0.067, 0.078, 0.098, 0.030, 0.0),
    (0.685, 0.076, 0.006, 0.062, 0.074, 0.082, 0.012, 0.0),
    (0.605, 0.082, 0.002, 0.055, 0.067, 0.066, 0.0, 0.0),
    (0.525, 0.087, 0.000, 0.049, 0.057, 0.051, 0.0, 0.0),
    (0.472, 0.091, 0.000, 0.045, 0.050, 0.044, 0.0, 0.0),
    (0.450, 0.092, 0.000, 0.043, 0.049, 0.041, 0.0, 0.0),  # rodilla: tres bucles
    (0.430, 0.093, 0.000, 0.042, 0.048, 0.040, 0.0, 0.0),
    (0.410, 0.094, 0.000, 0.041, 0.045, 0.042, 0.0, 0.0),
    (0.385, 0.096, 0.002, 0.041, 0.040, 0.048, 0.0, 0.0),
    (0.330, 0.100, 0.004, 0.044, 0.038, 0.058, 0.0, 0.0),
    (0.270, 0.104, 0.004, 0.040, 0.034, 0.052, 0.0, 0.0),
    (0.200, 0.110, 0.002, 0.031, 0.029, 0.037, 0.0, 0.0),
    (0.140, 0.116, 0.000, 0.025, 0.025, 0.028, 0.0, 0.0),
    (0.105, 0.120, 0.000, 0.023, 0.025, 0.026, 0.0, 0.0),  # tobillo: tres bucles
    (0.088, 0.122, 0.000, 0.025, 0.027, 0.028, 0.0, 0.0),
    (0.072, 0.122, 0.000, 0.029, 0.036, 0.034, 0.0, 3.0),
    (0.052, 0.122, 0.000, 0.036, 0.078, 0.044, 0.0, 6.0),
    (0.032, 0.122, 0.000, 0.042, 0.124, 0.049, 0.0, 6.0),
    (0.012, 0.122, 0.000, 0.045, 0.150, 0.051, 0.0, 6.0),
    (0.000, 0.122, 0.000, 0.042, 0.146, 0.048, 0.0, 6.0),
]
# La base de la pelvis no es plana: el centro baja y el lado sube.
CAIDA_INGLE = 0.022

# Puntos de articulación para el futuro esqueleto (solo guías; no hay rigging en este módulo).


def direccion_brazo():
    a = math.radians(ANGULO_BRAZO)
    x, y, z = math.cos(a), -ADELANTO_BRAZO, -math.sin(a)
    n = math.sqrt(x * x + y * y + z * z)
    return (x / n, y / n, z / n)


def articulaciones():
    d = direccion_brazo()

    def en_brazo(t):
        return tuple(HOMBRO[i] + d[i] * t for i in range(3))

    return {
        "Cabeza": (0.0, -0.012, Z_MENTON + 0.03),
        "Cuello": (0.0, 0.010, 1.335),
        "Pecho": (0.0, 0.0, 1.15),
        "Cintura": (0.0, 0.004, 0.99),
        "Pelvis": (0.0, 0.0, 0.86),
        "Hombro_L": HOMBRO,
        "Codo_L": en_brazo(LONGITUD_BRAZO),
        "Muneca_L": en_brazo(LONGITUD_BRAZO + LONGITUD_ANTEBRAZO),
        "Cadera_L": (0.082, 0.0, 0.80),
        "Rodilla_L": (0.093, 0.0, 0.43),
        "Tobillo_L": (0.122, 0.0, 0.088),
    }


# Colocación de la pose A en Blender: el mentón de la imagen coincide con Z_MENTON y la suela con Z = 0.
REF_POSE_A = "personaje_pose_A.png"
REF_HOJA = "personaje_original.png"
REF_PIXEL_SUELA = 1322
REF_PIXEL_MENTON = 342
