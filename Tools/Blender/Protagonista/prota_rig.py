"""Esqueleto humanoide compatible con Unity y pesos de todas las piezas.

Los nombres siguen la convención de Unity para que el Avatar se mapee solo. Hips es la pelvis.
Los pesos se calculan de forma analítica a partir de la anatomía: son deterministas, simétricos y, al
regenerar el modelo, no hay que repintarlos.
"""
import bpy
from mathutils import Vector

import prota_medidas as M
from prota_geo import suave

DEDOS = ("Thumb", "Index", "Middle", "Ring", "Little")
FALANGES = ("Proximal", "Intermediate", "Distal")
HOMBRO = Vector(M.HOMBRO)
DIR_BRAZO = Vector(M.direccion_brazo())
T_CODO = M.LONGITUD_BRAZO
T_MUNECA = M.LONGITUD_BRAZO + M.LONGITUD_ANTEBRAZO
T_NUDILLOS = M.SECCIONES_PALMA[-1][0]
CADERA = Vector((0.082, 0.004, 0.800))
RODILLA = Vector((0.093, -0.004, 0.430))
TOBILLO = Vector((0.122, 0.0, 0.088))
BOLA = Vector((0.131, -0.078, 0.022))
PUNTA = Vector((0.141, -0.170, 0.022))

# Tronco: de abajo arriba, cada hueso domina a su altura.
TRONCO = ((0.86, "Hips"), (0.98, "Spine"), (1.09, "Chest"), (1.22, "UpperChest"), (1.345, "Neck"), (1.405, "Head"))


def en_brazo(t):
    return HOMBRO + DIR_BRAZO * t


def huesos_lado(dedos_centros):
    """Definición del lado izquierdo: nombre, cabeza, cola, padre."""
    h = [
        ("LeftShoulder", Vector((0.024, 0.006, 1.280)), HOMBRO, "UpperChest"),
        ("LeftUpperArm", HOMBRO, en_brazo(T_CODO), "LeftShoulder"),
        ("LeftLowerArm", en_brazo(T_CODO), en_brazo(T_MUNECA), "LeftUpperArm"),
        ("LeftHand", en_brazo(T_MUNECA), en_brazo(T_NUDILLOS), "LeftLowerArm"),
        ("LeftUpperLeg", CADERA, RODILLA, "Hips"),
        ("LeftLowerLeg", RODILLA, TOBILLO, "LeftUpperLeg"),
        ("LeftFoot", TOBILLO, BOLA, "LeftLowerLeg"),
        ("LeftToes", BOLA, PUNTA, "LeftFoot"),
    ]
    for dedo in DEDOS:
        c = dedos_centros[dedo]
        # Centros: raíz, 0.14, 0.34, 0.44, 0.66, 0.76, punta. Los nudillos caen entre los pares de bucles.
        j1, j2 = (c[2] + c[3]) * 0.5, (c[4] + c[5]) * 0.5
        padre = "LeftHand"
        for falange, (a, b) in zip(FALANGES, ((c[0], j1), (j1, j2), (j2, c[6]))):
            nombre = f"Left{dedo}{falange}"
            h.append((nombre, a, b, padre))
            padre = nombre
    return h


def crear_esqueleto(coleccion, dedos_centros):
    datos = bpy.data.armatures.new("Prota_Esqueleto")
    datos.display_type = "STICK"
    arm = bpy.data.objects.new("Prota_Esqueleto", datos)
    coleccion.objects.link(arm)
    bpy.context.view_layer.objects.active = arm
    arm.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    eb = datos.edit_bones

    centrales = [
        ("Root", Vector((0, 0, 0)), Vector((0, 0, 0.12)), None),
        ("Hips", Vector((0, 0.004, 0.84)), Vector((0, 0.0, 0.93)), "Root"),
        ("Spine", Vector((0, 0.0, 0.93)), Vector((0, -0.004, 1.04)), "Hips"),
        ("Chest", Vector((0, -0.004, 1.04)), Vector((0, -0.004, 1.15)), "Spine"),
        ("UpperChest", Vector((0, -0.004, 1.15)), Vector((0, 0.010, 1.30)), "Chest"),
        ("Neck", Vector((0, 0.010, 1.30)), Vector((0, 0.002, 1.395)), "UpperChest"),
        ("Head", Vector((0, 0.002, 1.395)), Vector((0, -0.012, 1.63)), "Neck"),
    ]
    for nombre, cabeza, cola, padre in centrales:
        b = eb.new(nombre)
        b.head, b.tail = cabeza, cola
        b.align_roll(Vector((0, -1, 0)))
        if padre:
            b.parent = eb[padre]
            b.use_connect = (eb[padre].tail - cabeza).length < 1e-5

    for nombre, cabeza, cola, padre in huesos_lado(dedos_centros):
        for lado in ("Left", "Right"):
            s = 1.0 if lado == "Left" else -1.0
            b = eb.new(nombre.replace("Left", lado))
            b.head = Vector((cabeza.x * s, cabeza.y, cabeza.z))
            b.tail = Vector((cola.x * s, cola.y, cola.z))
            b.align_roll(Vector((0, -1, 0)) if "Leg" in nombre or "Foot" in nombre or "Toes" in nombre else Vector((0, 0, 1)))
            p = eb[padre.replace("Left", lado)]
            b.parent = p
            b.use_connect = (p.tail - b.head).length < 1e-5
    eb["Root"].use_deform = False
    bpy.ops.object.mode_set(mode="OBJECT")
    return arm


# ---------------------------------------------------------------- Campos de peso


def tronco(z):
    if z <= TRONCO[0][0]:
        return {TRONCO[0][1]: 1.0}
    if z >= TRONCO[-1][0]:
        return {TRONCO[-1][1]: 1.0}
    for (z0, a), (z1, b) in zip(TRONCO, TRONCO[1:]):
        if z0 <= z <= z1:
            t = suave(z0, z1, z)
            return {a: 1.0 - t, b: t}
    return {"Hips": 1.0}


def mezclar(*partes):
    r = {}
    for factor, pesos in partes:
        if factor <= 0.0:
            continue
        for k, w in pesos.items():
            r[k] = r.get(k, 0.0) + factor * w
    return r


def campo_brazo(t):
    s1 = suave(T_CODO - 0.03, T_CODO + 0.03, t)
    s2 = suave(T_MUNECA - 0.016, T_MUNECA + 0.02, t)
    return {"LeftUpperArm": 1 - s1, "LeftLowerArm": s1 * (1 - s2), "LeftHand": s2}


def campo_pierna(p):
    s1 = suave(RODILLA.z + 0.055, RODILLA.z - 0.055, p.z)
    s2 = suave(TOBILLO.z + 0.03, TOBILLO.z - 0.015, p.z)
    pie = {"LeftFoot": 1.0}
    dedos = suave(BOLA.y + 0.022, BOLA.y - 0.022, p.y)
    if dedos > 0:
        pie = {"LeftFoot": 1 - dedos, "LeftToes": dedos}
    return mezclar((1 - s1, {"LeftUpperLeg": 1.0}), (s1 * (1 - s2), {"LeftLowerLeg": 1.0}), (s2, pie))


def distancia_segmento(p, a, b):
    ab = b - a
    t = max(0.0, min(1.0, (p - a).dot(ab) / ab.length_squared))
    return (a + ab * t - p).length


def campo_dedo(p, dedo, centros):
    c = centros
    j1, j2 = (c[2] + c[3]) * 0.5, (c[4] + c[5]) * 0.5
    r = {}
    for falange, (a, b) in zip(FALANGES, ((c[0], j1), (j1, j2), (j2, c[6]))):
        r[f"Left{dedo}{falange}"] = 1.0 / (distancia_segmento(p, a, b) + 1e-4) ** 6
    return r


def clave(p):
    return (round(p.x, 5), round(p.y, 5), round(p.z, 5))


def pesos_cuerpo(p, zona, dedo_centros):
    """Pesos del lado izquierdo del cuerpo. Los vértices del plano central reparten con el derecho."""
    if zona in DEDOS:
        return campo_dedo(p, zona, dedo_centros[zona])
    if zona == "brazo":
        t = (p - HOMBRO).dot(DIR_BRAZO)
        b = suave(-0.03, 0.06, t)
        return mezclar((1 - b, {"LeftShoulder": 1.0}), (b, campo_brazo(t)))

    base = tronco(p.z)
    if zona == "pierna" or p.z < 0.90:
        k = 1.0 if zona == "pierna" and p.z < 0.74 else suave(0.905, 0.76, p.z)
        base = mezclar((1 - k, base), (k, campo_pierna(p)))
    hombro = suave(0.045, 0.125, p.x) * suave(1.12, 1.20, p.z) * suave(1.335, 1.29, p.z)
    if hombro > 0:
        base = mezclar((1 - hombro, base), (hombro, {"LeftShoulder": 1.0}))
    return base


def lado_derecho(pesos):
    return {k.replace("Left", "Right"): w for k, w in pesos.items()}


def repartir_central(pesos):
    """En x = 0 cada hueso lateral se reparte entre los dos lados."""
    r = {}
    for k, w in pesos.items():
        if k.startswith("Left"):
            r[k] = r.get(k, 0.0) + w * 0.5
            d = k.replace("Left", "Right")
            r[d] = r.get(d, 0.0) + w * 0.5
        else:
            r[k] = r.get(k, 0.0) + w
    return r


def por_lado(pesos, x):
    """Aplica unos pesos del lado izquierdo a cualquier x, con transición en el centro."""
    s = suave(-0.05, 0.05, x)
    return mezclar((s, pesos), (1 - s, lado_derecho(pesos)))


def falda_pesos(p, z_alto, z_bajo, fuerza):
    """Telas de la cintura para abajo: siguen a la pelvis y, cada vez más, al muslo de su lado.

    Por detrás siguen menos al muslo: el muslo sube hacia delante y la tela trasera se rasgaría entre los dos lados.
    """
    f = fuerza * suave(z_alto, z_bajo, p.z) * (1.0 - 0.45 * suave(0.0, 0.14, p.y))
    s = suave(-0.13, 0.13, p.x)
    return mezclar((1 - f, tronco(min(max(p.z, 0.86), 1.22))), (f * s, {"LeftUpperLeg": 1.0}), (f * (1 - s), {"RightUpperLeg": 1.0}))


def manto_pesos(p):
    """El manto cuelga del pecho; lo que está sobre el brazo lo acompaña para que el brazo no lo perfore."""
    q = Vector((abs(p.x), p.y, p.z))
    distancia = distancia_segmento(q, HOMBRO, en_brazo(0.56))
    brazo = 0.94 * suave(0.30, 0.07, distancia) * suave(0.07, 0.17, q.x)
    hombro = suave(0.08, 0.17, q.x) * (1 - brazo) * 0.7
    base = tronco(min(max(p.z, 0.98), 1.22))
    inferior = suave(0.92, 0.72, p.z)
    if inferior > 0:
        base = mezclar((1 - inferior, base), (inferior, falda_pesos(p, 0.92, 0.72, 0.5)))
    t = (q - HOMBRO).dot(DIR_BRAZO)
    antebrazo = 0.3 * suave(T_CODO, T_CODO + 0.09, t)
    lateral = por_lado({"LeftUpperArm": 1 - antebrazo, "LeftLowerArm": antebrazo}, p.x)
    clavicula = por_lado({"LeftShoulder": 1.0}, p.x)
    return mezclar((1 - brazo - hombro, base), (brazo, lateral), (hombro, clavicula))


def bufanda_pesos(p):
    if abs(p.x) > 0.16 or p.y > 0.10 and abs(p.x) > 0.11:
        cola = suave(0.16, 0.45, abs(p.x)) * 0.35
        return mezclar((1 - cola, {"UpperChest": 1.0}), (cola, por_lado({"LeftShoulder": 1.0}, p.x)))
    t = suave(1.30, 1.365, p.z)
    return {"UpperChest": 1 - t, "Neck": t}


def botas_pesos(p):
    ladoizq = p.x > 0
    q = Vector((abs(p.x), p.y, p.z))
    w = campo_pierna(q) if p.z < RODILLA.z - 0.05 else {"LeftLowerLeg": 1.0}
    return w if ladoizq else lado_derecho(w)


def escribir_pesos(objeto, lista):
    """Normaliza, limita a 4 influencias (el máximo de Unity por defecto) y escribe los grupos."""
    grupos = {}
    for i, pesos in enumerate(lista):
        mejores = sorted(pesos.items(), key=lambda kv: -kv[1])[:4]
        mejores = [(k, w) for k, w in mejores if w > 0.01]
        total = sum(w for _, w in mejores)
        for k, w in mejores:
            if k not in grupos:
                grupos[k] = objeto.vertex_groups.new(name=k)
            grupos[k].add([i], w / total, "REPLACE")


def suavizar_pesos(objeto, lista, pasadas):
    """Promedia con los vecinos: evita saltos y estiramientos en telas."""
    vecinos = [[] for _ in lista]
    for e in objeto.data.edges:
        a, b = e.vertices
        vecinos[a].append(b)
        vecinos[b].append(a)
    for _ in range(pasadas):
        nueva = []
        for i, pesos in enumerate(lista):
            if not vecinos[i]:
                nueva.append(pesos)
                continue
            r = {k: w * 0.5 for k, w in pesos.items()}
            parte = 0.5 / len(vecinos[i])
            for n in vecinos[i]:
                for k, w in lista[n].items():
                    r[k] = r.get(k, 0.0) + w * parte
            nueva.append(r)
        lista = nueva
    return lista


def vincular(objeto, arm, despues_de=None):
    """Añade el modificador Armature; en el cuerpo va antes de la subdivisión."""
    mod = objeto.modifiers.new("Esqueleto", "ARMATURE")
    mod.object = arm
    mod.use_vertex_groups = True
    objeto.parent = arm
    if despues_de:
        while objeto.modifiers.find("Esqueleto") > objeto.modifiers.find(despues_de) + 1:
            bpy.context.view_layer.objects.active = objeto
            bpy.ops.object.modifier_move_up(modifier="Esqueleto")
    return mod


def pesar_cuerpo(cuerpo, arm, zonas, dedo_centros):
    # Los dedos forman parte del brazo: se asignan después para que la zona más concreta prevalezca.
    mapa = {}
    for zona in sorted(zonas, key=lambda z: z in DEDOS):
        for q in zonas[zona]:
            mapa[clave(q)] = zona
    lista = [pesos_cuerpo(v.co, mapa.get(clave(v.co), "torso"), dedo_centros) for v in cuerpo.data.vertices]
    # Una pasada de suavizado quita los pellizcos del hombro; el reparto central va después para no romper la simetría.
    lista = suavizar_pesos(cuerpo, lista, 1)
    lista = [repartir_central(w) if abs(v.co.x) < 1e-6 else w for w, v in zip(lista, cuerpo.data.vertices)]
    escribir_pesos(cuerpo, lista)
    # Mirror solo voltea un grupo si ya existe el del lado contrario.
    for g in list(cuerpo.vertex_groups):
        if g.name.startswith("Left") and g.name.replace("Left", "Right") not in cuerpo.vertex_groups:
            cuerpo.vertex_groups.new(name=g.name.replace("Left", "Right"))
    vincular(cuerpo, arm, "Simetria")


def pesar_pieza(objeto, arm, funcion, pasadas=0):
    lista = [funcion(objeto.matrix_world @ v.co) for v in objeto.data.vertices]
    if pasadas:
        lista = suavizar_pesos(objeto, lista, pasadas)
    escribir_pesos(objeto, lista)
    vincular(objeto, arm)


def ocultar_bajo_bota(cuerpo, z):
    """El pie queda dentro de la bota: se oculta con Mask, sin borrar geometría, para que no asome al flexionar."""
    grupo = cuerpo.vertex_groups.new(name="Oculto_Bajo_Bota")
    grupo.add([v.index for v in cuerpo.data.vertices if v.co.z < z], 1.0, "REPLACE")
    mascara = cuerpo.modifiers.new("Oculto", "MASK")
    mascara.vertex_group = grupo.name
    mascara.invert_vertex_group = True
    bpy.context.view_layer.objects.active = cuerpo
    bpy.ops.object.modifier_move_up(modifier="Oculto")


def vincular_a_hueso(objeto, arm, hueso):
    """Mantiene el objeto independiente, colgado de un hueso: en Unity será hijo de esa articulación."""
    bpy.context.view_layer.update()
    mundo = objeto.matrix_world.copy()
    objeto.parent = arm
    objeto.parent_type = "BONE"
    objeto.parent_bone = hueso
    bpy.context.view_layer.update()
    objeto.matrix_world = mundo
