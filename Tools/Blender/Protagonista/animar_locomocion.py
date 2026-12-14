"""Rehace los ciclos Caminar y Correr de la protagonista con zancada real y los exporta para Unity.

Los clips originales de Personaje_Etapa03.fbx avanzan 0,32 m/s (caminar) y 1,04 m/s (correr), muy por debajo de la
velocidad del juego, y los pies patinan. Aquí se calcula cada fotograma a partir de la velocidad del juego: el pie de
apoyo retrocede exactamente lo que avanza el cuerpo, así que en Unity no patina con el clip a ritmo 1.

Cuerpo: trayectoria de cada pie (talón, apoyo, despegue sobre la punta, vuelo), IK analítica de dos huesos, cadera que
sube, baja, gira y se balancea, torso inclinado y contrarrotado, brazos opuestos a las piernas y cabeza estable.
Movimiento secundario (falda, poncho, pelo, alas): péndulos amortiguados que reaccionan a la aceleración de su hueso
padre, al aire de la carrera y, en la falda, al empuje de los muslos. Se simulan varios ciclos y se guarda el último,
que ya es periódico, para que el bucle no tenga salto.

El FBX original no se toca: la salida es un FBX solo con el esqueleto y los dos clips, que Unity importa como
Humanoid copiando el Avatar del modelo (ver Assets/01_Scripts/Editor/PersonajeSetup.cs).

Uso:
  blender -b --python Tools/Blender/Protagonista/animar_locomocion.py                (exporta el FBX)
  blender -b --python Tools/Blender/Protagonista/animar_locomocion.py -- --vistas DIR (además, renders de control)
"""
import math
import os
import sys

import bpy
from mathutils import Matrix, Quaternion, Vector

RAIZ = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
FBX_ENTRADA = os.path.join(RAIZ, "Assets", "Personaje", "Unity", "Personaje_Etapa03.fbx")
FBX_SALIDA = os.path.join(RAIZ, "Assets", "Personaje", "Unity", "Personaje_Etapa03_Locomocion.fbx")

FPS = 60
ALTURA_JUEGO = 1.7  # PersonajeSetup.Altura: el modelo se escala a esta altura en Unity.

# Velocidades del juego (m/s, PlayerController) y forma de cada ciclo. Distancias en unidades del modelo.
CICLOS = {
    "Caminar": dict(
        vel_juego=1.8, fotogramas=38, apoyo=0.6,  # fracción del ciclo con el pie en el suelo (>0,5: doble apoyo)
        centro=-0.01,  # desplazamiento del apoyo respecto a la cadera (negativo = adelante)
        altura_paso=0.045, pico_paso=0.35, patada=0.0,
        cadera_baja=0.018, rebote=0.012, rebote_fase=0.0, balanceo=0.010,
        giro_cadera=7.0, caida_cadera=4.0, inclinacion=4.0, contragiro=1.5,
        talon=14.0, despegue=-32.0, dedos=-25.0,
        brazo=22.0, brazo_atras=0.6, codo=18.0, codo_vaiven=8.0, brazo_baja=6.0,
        aire=3.0,
    ),
    "Correr": dict(
        vel_juego=7.0, fotogramas=27, apoyo=0.24,
        centro=0.015,
        altura_paso=0.17, pico_paso=0.42, patada=0.09,
        cadera_baja=0.045, rebote=0.018, rebote_fase=None, balanceo=0.006,
        giro_cadera=11.0, caida_cadera=3.0, inclinacion=13.0, contragiro=1.7,
        talon=4.0, despegue=-42.0, dedos=-35.0,
        brazo=40.0, brazo_atras=0.75, codo=78.0, codo_vaiven=14.0, brazo_baja=0.0,
        aire=14.0,
    ),
}

CUERPO = ["Hips", "Spine", "Spine1", "Spine2", "Neck", "Head",
          "LeftShoulder", "LeftArm", "LeftForeArm", "LeftHand",
          "RightShoulder", "RightArm", "RightForeArm", "RightHand",
          "LeftUpLeg", "LeftLeg", "LeftFoot", "LeftToeBase",
          "RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"]

FALDA = ["F", "FL", "L", "BL", "B", "BR", "R", "FR"]


def Rx(grados):
    """Giro sobre el eje lateral. Positivo: lo de arriba va hacia delante (-Y), lo de abajo hacia atrás."""
    return Matrix.Rotation(math.radians(grados), 4, "X")


def Ry(grados):
    """Giro sobre el eje frontal. Positivo: lo que está a la izquierda (+X) baja."""
    return Matrix.Rotation(math.radians(grados), 4, "Y")


def Rz(grados):
    return Matrix.Rotation(math.radians(grados), 4, "Z")


def T(v):
    return Matrix.Translation(v)


def suave(t):
    t = min(max(t, 0.0), 1.0)
    return t * t * (3.0 - 2.0 * t)


def mezcla_min_jerk(t):
    t = min(max(t, 0.0), 1.0)
    return t * t * t * (10.0 - 15.0 * t + 6.0 * t * t)


def actualizar():
    bpy.context.view_layer.update()


# ------------------------------------------------------------------------------------------------ escena

def importar():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=FBX_ENTRADA)
    arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    for a in list(bpy.data.actions):
        bpy.data.actions.remove(a)
    if arm.animation_data is None:
        arm.animation_data_create()
    for pb in arm.pose.bones:
        pb.rotation_mode = "QUATERNION"
    alto = max((o.matrix_world @ v.co).z for o in bpy.data.objects if o.type == "MESH" for v in o.data.vertices)
    bpy.context.scene.render.fps = FPS
    return arm, ALTURA_JUEGO / alto


def reposo(arm):
    for pb in arm.pose.bones:
        pb.location = (0.0, 0.0, 0.0)
        pb.rotation_quaternion = Quaternion()
        pb.scale = (1.0, 1.0, 1.0)


def poner(pb, matriz):
    """Coloca el hueso con una matriz en espacio de armadura. Su padre ya debe estar actualizado."""
    pb.matrix = matriz
    actualizar()


def girar_en_sitio(pb, d):
    """Aplica el giro d (espacio de armadura) alrededor de la cabeza del hueso, sobre su pose actual."""
    m = pb.matrix.copy()
    h = m.to_translation()
    poner(pb, T(h) @ d @ T(-h) @ m)


# ------------------------------------------------------------------------------------------------ piernas

class Pierna:
    def __init__(self, arm, lado):
        b = arm.data.bones
        self.lado = lado
        self.muslo, self.rodilla_b, self.pie, self.dedo = (lado + n for n in ("UpLeg", "Leg", "Foot", "ToeBase"))
        self.cadera0 = b[self.muslo].head_local.copy()
        self.rodilla0 = b[self.rodilla_b].head_local.copy()
        self.tobillo0 = b[self.pie].head_local.copy()
        self.bola0 = b[self.dedo].head_local.copy()
        self.talon0 = Vector((self.tobillo0.x, self.tobillo0.y + 0.032, 0.0))
        self.l1 = (self.rodilla0 - self.cadera0).length
        self.l2 = (self.tobillo0 - self.rodilla0).length
        self.rot_muslo0 = b[self.muslo].matrix_local.to_3x3()
        self.rot_rodilla0 = b[self.rodilla_b].matrix_local.to_3x3()
        self.rot_pie0 = b[self.pie].matrix_local.to_3x3()
        self.rot_dedo0 = b[self.dedo].matrix_local.to_3x3()
        self.recortes = 0

    def tobillo(self, avance, altura, angulo):
        """Tobillo para un pie que estaría plano en (avance, altura), girado `angulo` grados (positivo: punta arriba)
        sobre el talón, o sobre la bola del pie si la punta baja."""
        pivote = self.talon0 if angulo > 0 else self.bola0
        p = pivote + Vector((0.0, avance, altura))
        return p + (Rx(-angulo).to_3x3() @ (self.tobillo0 - pivote))

    @staticmethod
    def marco(d, n):
        d = d.normalized()
        n = (n - n.dot(d) * d).normalized()
        return Matrix((n, d, n.cross(d))).transposed()

    def resolver(self, arm, objetivo, angulo_pie, angulo_dedo):
        """IK de dos huesos con la rodilla hacia delante. Devuelve el ángulo del muslo (positivo: adelante)."""
        pbs = arm.pose.bones
        h = pbs[self.muslo].head.copy()
        a = objetivo.copy()
        d = (a - h).length
        alcance = (self.l1 + self.l2) * 0.9995
        if d > alcance:
            self.recortes += 1
            a = h + (a - h) * (alcance / d)
            d = alcance
        d = max(d, abs(self.l1 - self.l2) + 1e-4)
        u = (a - h) / d
        polo = Vector((0.04 if self.lado == "Left" else -0.04, -1.0, 0.0))
        p = (polo - polo.dot(u) * u).normalized()
        x = (self.l1 ** 2 - self.l2 ** 2 + d * d) / (2.0 * d)
        y = math.sqrt(max(self.l1 ** 2 - x * x, 0.0))
        k = h + u * x + p * y
        normal = u.cross(p)

        u0 = (self.tobillo0 - self.cadera0).normalized()
        p0 = Vector((0.0, -1.0, 0.0))
        p0 = (p0 - p0.dot(u0) * u0).normalized()
        normal0 = u0.cross(p0)

        r = self.marco(k - h, normal) @ self.marco(self.rodilla0 - self.cadera0, normal0).transposed()
        poner(pbs[self.muslo], T(h) @ (r @ self.rot_muslo0).to_4x4())
        r = self.marco(a - k, normal) @ self.marco(self.tobillo0 - self.rodilla0, normal0).transposed()
        poner(pbs[self.rodilla_b], T(pbs[self.rodilla_b].head) @ (r @ self.rot_rodilla0).to_4x4())
        poner(pbs[self.pie], T(pbs[self.pie].head) @ (Rx(-angulo_pie).to_3x3() @ self.rot_pie0).to_4x4())
        poner(pbs[self.dedo], T(pbs[self.dedo].head)
              @ (Rx(-(angulo_pie + angulo_dedo)).to_3x3() @ self.rot_dedo0).to_4x4())
        muslo = (k - h).normalized()
        return math.degrees(math.atan2(-muslo.y, -muslo.z))


def trayectoria_pie(c, q, zancada, apoyo_largo):
    """Pie en la fase q (0 = contacto). Devuelve (avance, altura, ángulo del pie, ángulo de los dedos).
    Avance positivo = hacia atrás, porque el cuerpo avanza hacia -Y."""
    D = c["apoyo"]
    inicio = c["centro"] - apoyo_largo / 2.0
    fin = c["centro"] + apoyo_largo / 2.0
    if q < D:
        s = q / D
        avance = inicio + apoyo_largo * s
        # Talón al tocar, pie plano, y el talón se levanta en el último tercio del apoyo.
        plano = 0.18
        alza = 0.62 if c["apoyo"] > 0.5 else 0.45
        if s < plano:
            ang = c["talon"] * (1.0 - suave(s / plano))
            dedos = 0.0
        elif s < alza:
            ang = 0.0
            dedos = 0.0
        else:
            t = (s - alza) / (1.0 - alza)
            ang = c["despegue"] * t * t
            dedos = -ang * 0.95
        return avance, 0.0, ang, max(dedos, 0.0)
    s = (q - D) / (1.0 - D)
    # Vuelo: de detrás a delante, con despeje del suelo y, al correr, el talón recogido hacia atrás.
    avance = fin + (inicio - fin) * mezcla_min_jerk(s) + c["patada"] * math.sin(math.pi * min(s / 0.75, 1.0)) * (1 - s)
    pico = c["pico_paso"]
    sube = math.sin(math.pi * 0.5 * min(s / pico, 1.0)) if s < pico else math.cos(math.pi * 0.5 * (s - pico) / (1 - pico))
    altura = c["altura_paso"] * sube
    if s < 0.25:
        ang = c["despegue"] + (c["dedos"] - c["despegue"]) * suave(s / 0.25)
    else:
        ang = c["dedos"] + (c["talon"] - c["dedos"]) * suave((s - 0.25) / 0.75)
    dedos = -c["despegue"] * 0.95 * (1.0 - suave(s / 0.2))
    return avance, altura, ang, max(dedos, 0.0)


# ------------------------------------------------------------------------------------------------ cuerpo

def posar_cuerpo(arm, piernas, c, fase, apoyo_largo):
    """Pose del cuerpo en la fase (0-1; 0 = contacto del pie izquierdo). Devuelve los ángulos de los muslos."""
    pbs = arm.pose.bones
    reposo(arm)
    actualizar()
    w = 2.0 * math.pi * fase
    # Adelanto de cada pierna (1 = muslo adelante): el izquierdo está delante al tocar el suelo.
    adelante_izq = math.cos(w)

    # Cadera: sube y baja dos veces por ciclo, se balancea hacia el pie de apoyo, gira con la pierna que avanza.
    if c["rebote_fase"] is None:
        # Al correr, lo más bajo es a mitad del apoyo y lo más alto en el vuelo.
        rebote = -c["rebote"] * math.cos(4.0 * math.pi * (fase - c["apoyo"] / 2.0))
    else:
        # Al caminar, lo más alto es a mitad del apoyo (pierna vertical) y lo más bajo en el doble apoyo.
        rebote = c["rebote"] * math.cos(4.0 * math.pi * (fase - c["apoyo"] / 2.0))
    dz = -c["cadera_baja"] + rebote
    dx = c["balanceo"] * math.sin(w + 0.4)
    giro = -c["giro_cadera"] * adelante_izq
    caida = -c["caida_cadera"] * math.sin(w)

    hips = pbs["Hips"]
    m = hips.matrix.copy()
    h = m.to_translation()
    poner(hips, T(h + Vector((dx, 0.0, dz))) @ Rz(giro) @ Ry(caida) @ T(-h) @ m)

    angulos = {}
    for pierna in piernas:
        q = (fase - (0.0 if pierna.lado == "Left" else 0.5)) % 1.0
        avance, alt, ang, dedos = trayectoria_pie(c, q, None, apoyo_largo)
        objetivo = pierna.tobillo(avance, alt, ang)
        angulos[pierna.lado] = pierna.resolver(arm, objetivo, ang, dedos)

    # Torso: se inclina, gira al revés que la cadera y compensa la caída lateral.
    for n, peso in (("Spine", 0.3), ("Spine1", 0.35), ("Spine2", 0.35)):
        girar_en_sitio(pbs[n], Rz(-giro * c["contragiro"] * peso) @ Ry(-caida * 0.8 * peso) @ Rx(c["inclinacion"] * peso))
    # Cabeza estable: deshace la inclinación y el giro acumulados.
    girar_en_sitio(pbs["Neck"], Rz(giro * (c["contragiro"] - 1.0) * 0.5) @ Rx(-c["inclinacion"] * 0.45))
    girar_en_sitio(pbs["Head"], Rz(giro * (c["contragiro"] - 1.0) * 0.4) @ Rx(-c["inclinacion"] * 0.4)
                   @ Rx(1.5 * math.sin(2 * w)))

    # Brazos: el izquierdo va con la pierna derecha. Positivo = mano adelante.
    for lado, signo in (("Left", -1.0), ("Right", 1.0)):
        vaiven = signo * adelante_izq  # 1 = brazo adelante
        ang = c["brazo"] * (vaiven if vaiven > 0 else vaiven * c["brazo_atras"])
        baja = c["brazo_baja"] * (1 if lado == "Left" else -1)
        girar_en_sitio(pbs[lado + "Arm"], Rx(-ang) @ Ry(baja))
        brazo = pbs[lado + "Arm"]
        d = (brazo.tail - brazo.head).normalized()
        eje = d.cross(Vector((0.0, -1.0, 0.0))).normalized()
        codo = c["codo"] + c["codo_vaiven"] * vaiven
        girar_en_sitio(pbs[lado + "ForeArm"], Matrix.Rotation(math.radians(codo), 4, eje))
        girar_en_sitio(pbs[lado + "Hand"], Matrix.Rotation(math.radians(codo * 0.15), 4, eje))
    return angulos


# ------------------------------------------------------------------------------------------------ secundario

class Pendulo:
    """Dos ángulos (cabeceo sobre X, alabeo sobre Y) con muelle y amortiguación."""

    def __init__(self, nombre, rigidez, amortiguacion, inercia, objetivo):
        self.nombre = nombre
        self.k = rigidez
        self.c = amortiguacion
        self.inercia = inercia
        self.objetivo = objetivo  # función (fotograma) -> (cabeceo, alabeo)
        self.ang = Vector((0.0, 0.0))
        self.vel = Vector((0.0, 0.0))

    def paso(self, dt, forzado, objetivo):
        acel = (objetivo - self.ang) * self.k - self.vel * self.c + forzado * self.inercia
        self.vel += acel * dt
        self.ang += self.vel * dt


def secundarios(arm):
    nombres = [pb.name for pb in arm.pose.bones if pb.name.split("_")[0] in ("Skirt", "Poncho", "Hair", "Wing")]
    return nombres


def simular_secundario(c, cabezas, muslos, vel_modelo, dt):
    """Ángulos (cabeceo, alabeo) por hueso secundario y fotograma, ya periódicos."""
    n = len(next(iter(cabezas.values())))
    # Aceleración de la base de cada hueso (diferencias centrales, ciclo periódico).
    acel = {}
    for nombre, pos in cabezas.items():
        acel[nombre] = [(pos[(i + 1) % n] - 2.0 * pos[i] + pos[i - 1]) / (dt * dt) for i in range(n)]

    aire = c["aire"]
    pendulos = {}
    for nombre in cabezas:
        partes = nombre.split("_")
        grupo = partes[0]
        segundo = partes[-1] == "2"
        if grupo == "Skirt":
            pieza = partes[1]

            def obj(i, pieza=pieza, segundo=segundo):
                izq, der = muslos[i]["Left"], muslos[i]["Right"]
                lado = {"FL": izq, "L": izq, "BL": izq, "FR": der, "R": der, "BR": der}.get(pieza)
                if pieza in ("F", "B"):
                    lado = izq if abs(izq) > abs(der) else der
                cab = aire * 0.5
                if pieza in ("F", "FL", "FR"):
                    cab -= max(0.0, lado - 4.0) * (0.75 if pieza == "F" else 0.85)
                elif pieza in ("B", "BL", "BR"):
                    cab += max(0.0, -lado - 2.0) * (0.55 if pieza == "B" else 0.65)
                else:
                    cab -= lado * 0.2
                return Vector((cab * (0.5 if segundo else 1.0), 0.0))
            pendulos[nombre] = Pendulo(nombre, 900.0 if not segundo else 500.0, 38.0, 55.0, obj)
        elif grupo == "Poncho":
            def obj(i, segundo=segundo):
                return Vector((aire * (0.7 if segundo else 1.0), 0.0))
            pendulos[nombre] = Pendulo(nombre, 260.0, 14.0, 90.0, obj)
        elif grupo == "Hair":
            def obj(i, segundo=segundo):
                return Vector((aire * 0.9, 0.0))
            pendulos[nombre] = Pendulo(nombre, 180.0, 9.0, 120.0, obj)
        else:  # Wing
            def obj(i):
                return Vector((aire * 0.35, 0.0))
            pendulos[nombre] = Pendulo(nombre, 320.0, 12.0, 60.0, obj)

    resultado = {nombre: [None] * n for nombre in pendulos}
    sub = 8
    ciclos = 8
    for ciclo in range(ciclos):
        for i in range(n):
            for nombre, p in pendulos.items():
                a = acel[nombre][i]
                grupo = nombre.split("_")[0]
                if grupo == "Wing":
                    # Aleteo: la punta se queda atrás en vertical (cuerpo baja -> punta sube).
                    forzado = Vector((a.y * 1.0, a.z * 1.0))
                else:
                    # Lo que cuelga se retrasa: si la base acelera hacia delante (-Y), el extremo va hacia atrás.
                    forzado = Vector((-a.y, a.x))
                padre = nombre[:-1] + "1" if nombre.endswith("_2") else None
                if padre in pendulos:
                    forzado = forzado - pendulos[padre].vel * 0.0
                for _ in range(sub):
                    p.paso(dt / sub, forzado * 0.01, p.objetivo(i))
                if ciclo == ciclos - 1:
                    resultado[nombre][i] = p.ang.copy()
    return resultado


def aplicar_secundario(arm, nombre, ang):
    pb = arm.pose.bones[nombre]
    grupo = nombre.split("_")[0]
    cab, alab = ang.x, ang.y
    if grupo == "Wing":
        izq = "_L_" in nombre
        d = Ry(-cab if izq else cab) @ Rx(alab * 0.3)
    else:
        d = Rx(cab) @ Ry(alab)
    girar_en_sitio(pb, d)


# ------------------------------------------------------------------------------------------------ clips

def crear_clip(arm, escala, nombre, c):
    n = c["fotogramas"]
    dt = 1.0 / FPS
    vel = c["vel_juego"] / escala
    periodo = n * dt
    apoyo_largo = vel * periodo * c["apoyo"]
    piernas = [Pierna(arm, "Left"), Pierna(arm, "Right")]
    sec = secundarios(arm)

    # 1) Cuerpo: se guarda la pose local de cada hueso y la posición de la base de cada hueso secundario.
    poses = []
    muslos = []
    cabezas = {s: [] for s in sec}
    for i in range(n):
        fase = i / n
        muslos.append(posar_cuerpo(arm, piernas, c, fase, apoyo_largo))
        poses.append({b: (arm.pose.bones[b].location.copy(), arm.pose.bones[b].rotation_quaternion.copy())
                      for b in CUERPO})
        for s in sec:
            cabezas[s].append(arm.pose.bones[s].head.copy())

    # 2) Secundario.
    angulos = simular_secundario(c, cabezas, muslos, vel, dt)

    # 3) Fotogramas clave: 1..n+1, el último repite el primero para cerrar el bucle.
    accion = bpy.data.actions.new(nombre)
    accion.use_fake_user = True
    arm.animation_data.action = accion
    previas = {}
    orden = sorted(sec, key=lambda s: s.endswith("_2"))
    for i in range(n + 1):
        j = i % n
        reposo(arm)
        for b, (loc, rot) in poses[j].items():
            pb = arm.pose.bones[b]
            pb.location = loc
            pb.rotation_quaternion = rot
        actualizar()
        for s in orden:
            aplicar_secundario(arm, s, angulos[s][j])
        for pb in arm.pose.bones:
            q = pb.rotation_quaternion.copy()
            if pb.name in previas:
                q.make_compatible(previas[pb.name])
            pb.rotation_quaternion = q
            previas[pb.name] = q
            for dato in ("location", "rotation_quaternion", "scale"):
                pb.keyframe_insert(dato, frame=i + 1, group=pb.name)
    for fc in accion.fcurves:
        for k in fc.keyframe_points:
            k.interpolation = "LINEAR"

    recortes = sum(p.recortes for p in piernas)
    print(f"CLIP {nombre}: {n} fotogramas a {FPS} fps ({periodo:.3f} s), {c['vel_juego']} m/s en el juego = "
          f"{vel:.3f} u/s en el modelo, zancada {vel * periodo:.3f} u, apoyo {apoyo_largo:.3f} u, "
          f"pasos/s {2 / periodo:.2f}, recortes IK {recortes}")
    return accion


# ------------------------------------------------------------------------------------------------ control

def vistas(arm, acciones, carpeta):
    """Renders de control: perfil y frente en varias fases de cada clip."""
    os.makedirs(carpeta, exist_ok=True)
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.render.resolution_x = 360
    sc.render.resolution_y = 420
    sc.display.shading.light = "STUDIO"
    sc.display.shading.color_type = "MATERIAL"
    cam_data = bpy.data.cameras.new("cam")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = 1.3
    cam = bpy.data.objects.new("cam", cam_data)
    sc.collection.objects.link(cam)
    sc.camera = cam
    suelo = bpy.data.meshes.new("suelo")
    suelo.from_pydata([(-2, -2, 0), (2, -2, 0), (2, 2, 0), (-2, 2, 0)], [], [(0, 1, 2, 3)])
    sc.collection.objects.link(bpy.data.objects.new("suelo", suelo))
    for accion in acciones:
        arm.animation_data.action = accion
        ini, fin = (int(x) for x in accion.frame_range)
        n = fin - ini
        for vista, pos, rot in (("lado", (2.5, 0.0, 0.55), (math.pi / 2, 0, math.pi / 2)),
                                ("frente", (0.0, -2.5, 0.55), (math.pi / 2, 0, 0))):
            cam.location = pos
            cam.rotation_euler = rot
            for k in range(8):
                sc.frame_set(ini + round(k * n / 8))
                sc.render.filepath = os.path.join(carpeta, f"{accion.name}_{vista}_{k}.png")
                bpy.ops.render.render(write_still=True)


def exportar(arm, acciones):
    bpy.ops.object.select_all(action="DESELECT")
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    arm.animation_data.action = None
    reposo(arm)
    for o in bpy.data.objects:
        if o.type == "MESH":
            o.hide_set(False)
    # FBX_SCALE_ALL, igual que el modelo: con FBX_SCALE_NONE la armadura sale a escala 100, el Avatar copiado
    # del modelo no encaja con esas unidades y en Unity el cuerpo sube varios metros al caminar.
    bpy.ops.export_scene.fbx(
        filepath=FBX_SALIDA, use_selection=True, object_types={"ARMATURE"},
        add_leaf_bones=False, bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=True, bake_anim_force_startend_keying=True, bake_anim_step=1.0,
        bake_anim_simplify_factor=0.0, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z", axis_up="Y", armature_nodetype="NULL", primary_bone_axis="Y", secondary_bone_axis="X")
    print("FBX", FBX_SALIDA)


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    arm, escala = importar()
    print(f"ESCALA modelo -> juego: {escala:.4f}")
    acciones = [crear_clip(arm, escala, nombre, c) for nombre, c in CICLOS.items()]
    if "--vistas" in args:
        vistas(arm, acciones, args[args.index("--vistas") + 1])
    if "--sin-exportar" not in args:
        exportar(arm, acciones)


main()
