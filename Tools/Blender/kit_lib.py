"""Utilidades de modelado por script para el kit de Huellas de luz (Blender 4.3, sin interfaz).

Convención de los modelos:
- Color por vértice en linear; alfa = 1 - balanceo por viento.
- UV0.x = intensidad de emisión.
- Un único material en Unity: toda la información visual va en los vértices.
"""
import math
import os
import random

import bmesh
import bpy
from mathutils import Matrix, Vector, noise

STONE = (0.62, 0.60, 0.55)
STONE_DK = (0.36, 0.35, 0.36)
STONE_LT = (0.76, 0.73, 0.66)
GOLD = (0.95, 0.66, 0.24)
MOSS = (0.20, 0.32, 0.16)
ROCK = (0.27, 0.27, 0.31)
ROCK_DK = (0.15, 0.15, 0.19)
BARK = (0.17, 0.12, 0.10)
BARK_ASH = (0.25, 0.24, 0.25)
LEAF = (0.22, 0.42, 0.20)
LEAF_LT = (0.42, 0.58, 0.24)
BLOSSOM = (0.95, 0.52, 0.60)
CRYSTAL = (0.40, 0.72, 0.95)
CLOTH = (0.10, 0.11, 0.17)
CLOTH_LT = (0.42, 0.40, 0.46)
SKIN = (0.72, 0.56, 0.45)
WHITE = (0.92, 0.90, 0.86)

OUT_DIR = None


class Part:
    """Malla en construcción con capas de color y emisión."""

    def __init__(self, seed=1):
        self.bm = bmesh.new()
        self.col = self.bm.loops.layers.float_color.new("Col")
        self.uv = self.bm.loops.layers.uv.new("UVMap")
        self.rnd = random.Random(seed)

    def paint(self, faces, color, emission=0.0, sway=0.0, vary=0.06):
        """Pinta caras con una variación aleatoria por grupo."""
        k = 1.0 + self.rnd.uniform(-vary, vary)
        rgba = (color[0] * k, color[1] * k, color[2] * k, 1.0 - sway)
        for f in faces:
            for loop in f.loops:
                loop[self.col] = rgba
                loop[self.uv].uv = (emission, 0.0)

    def geom(self, ret):
        return [g for g in ret if isinstance(g, bmesh.types.BMFace)]

    def box(self, center, size, color, rot=(0, 0, 0), jitter=0.0, emission=0.0, bevel=0.0, vary=0.06, sway=0.0):
        r = bmesh.ops.create_cube(self.bm, size=1.0)
        verts = r["verts"]
        mat = (Matrix.Translation(Vector(center))
               @ Matrix.Rotation(rot[2], 4, "Z") @ Matrix.Rotation(rot[1], 4, "Y") @ Matrix.Rotation(rot[0], 4, "X")
               @ Matrix.Diagonal((size[0], size[1], size[2], 1)))
        bmesh.ops.transform(self.bm, matrix=mat, verts=verts)
        if jitter > 0:
            for v in verts:
                v.co += Vector((self.rnd.uniform(-jitter, jitter), self.rnd.uniform(-jitter, jitter), self.rnd.uniform(-jitter, jitter)))
        faces = list({f for v in verts for f in v.link_faces})
        if bevel > 0:
            edges = list({e for f in faces for e in f.edges})
            res = bmesh.ops.bevel(self.bm, geom=edges + verts, offset=bevel, segments=1, affect="EDGES", profile=0.5)
            faces = list({f for v in verts if v.is_valid for f in v.link_faces}) + res.get("faces", [])
            faces = list(set(faces))
        self.paint(faces, color, emission, sway, vary)
        return faces

    def cyl(self, center, r1, r2, h, color, seg=10, emission=0.0, rot=None, sway=0.0, vary=0.06, jitter=0.0):
        r = bmesh.ops.create_cone(self.bm, cap_ends=True, cap_tris=False, segments=seg, radius1=r1, radius2=r2, depth=h)
        verts = r["verts"]
        m = Matrix.Translation(Vector(center) + Vector((0, 0, h * 0.5 if rot is None else 0)))
        if rot is not None:
            m = m @ rot
        bmesh.ops.transform(self.bm, matrix=m, verts=verts)
        if jitter > 0:
            for v in verts:
                v.co += Vector((self.rnd.uniform(-jitter, jitter), self.rnd.uniform(-jitter, jitter), self.rnd.uniform(-jitter, jitter) * 0.4))
        faces = list({f for v in verts for f in v.link_faces})
        self.paint(faces, color, emission, sway, vary)
        return faces

    def ico(self, center, radius, color, sub=2, squash=(1, 1, 1), rough=0.0, emission=0.0, sway=0.0, seed=0.0, vary=0.06):
        r = bmesh.ops.create_icosphere(self.bm, subdivisions=sub, radius=radius)
        verts = r["verts"]
        for v in verts:
            if rough > 0:
                n = noise.noise(v.co * (1.6 / radius) + Vector((seed, seed * 2, -seed)))
                v.co *= 1.0 + n * rough
            v.co = Vector((v.co.x * squash[0], v.co.y * squash[1], v.co.z * squash[2])) + Vector(center)
        faces = list({f for v in verts for f in v.link_faces})
        self.paint(faces, color, emission, sway, vary)
        return faces

    def tube(self, points, radii, color, seg=6, sway_fn=None, emission=0.0):
        """Tubo por una polilínea (ramas, tallos, cintas)."""
        rings = []
        for i, p in enumerate(points):
            p = Vector(p)
            d = (Vector(points[min(i + 1, len(points) - 1)]) - Vector(points[max(i - 1, 0)])).normalized()
            up = Vector((0, 0, 1)) if abs(d.z) < 0.95 else Vector((1, 0, 0))
            a = d.cross(up).normalized()
            b = d.cross(a).normalized()
            ring = []
            for s in range(seg):
                t = s / seg * math.tau
                ring.append(self.bm.verts.new(p + (a * math.cos(t) + b * math.sin(t)) * radii[i]))
            rings.append(ring)
        faces = []
        for i in range(len(rings) - 1):
            for s in range(seg):
                f = self.bm.faces.new((rings[i][s], rings[i][(s + 1) % seg], rings[i + 1][(s + 1) % seg], rings[i + 1][s]))
                faces.append(f)
        faces.append(self.bm.faces.new(list(reversed(rings[0]))))
        faces.append(self.bm.faces.new(rings[-1]))
        self.bm.normal_update()
        self.paint(faces, color, emission, 0.0)
        if sway_fn:
            for f in faces:
                for loop in f.loops:
                    c = list(loop[self.col])
                    c[3] = 1.0 - sway_fn(loop.vert.co)
                    loop[self.col] = c
        return faces

    def ribbon(self, points, width, color, emission=0.0, sway_fn=None, normal=(0, 1, 0)):
        """Cinta plana de dos caras."""
        n = Vector(normal)
        left, right = [], []
        for i, p in enumerate(points):
            p = Vector(p)
            d = (Vector(points[min(i + 1, len(points) - 1)]) - Vector(points[max(i - 1, 0)])).normalized()
            s = d.cross(n).normalized() * width[i] * 0.5
            left.append(self.bm.verts.new(p - s))
            right.append(self.bm.verts.new(p + s))
        faces = []
        for i in range(len(points) - 1):
            faces.append(self.bm.faces.new((left[i], right[i], right[i + 1], left[i + 1])))
        for i in range(len(points) - 1):
            l2 = self.bm.verts.new(left[i].co)
            r2 = self.bm.verts.new(right[i].co)
            l3 = self.bm.verts.new(left[i + 1].co)
            r3 = self.bm.verts.new(right[i + 1].co)
            faces.append(self.bm.faces.new((r2, l2, l3, r3)))
        self.bm.normal_update()
        self.paint(faces, color, emission)
        if sway_fn:
            for f in faces:
                for loop in f.loops:
                    c = list(loop[self.col])
                    c[3] = 1.0 - sway_fn(loop.vert.co)
                    loop[self.col] = c
        return faces

    def to_object(self, name, origin=(0, 0, 0), parent=None):
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        mesh = bpy.data.meshes.new(name)
        bmesh.ops.translate(self.bm, vec=-Vector(origin), verts=self.bm.verts)
        self.bm.to_mesh(mesh)
        self.bm.free()
        obj = bpy.data.objects.new(name, mesh)
        obj.location = origin
        bpy.context.collection.objects.link(obj)
        if parent is not None:
            obj.parent = parent
            world = Vector((0, 0, 0))
            node = parent
            while node is not None:
                world += node.location
                node = node.parent
            obj.location = Vector(origin) - world
        return obj


def skin_part(name, verts, edges, radii, color, subdiv=1, origin=(0, 0, 0), sway_fn=None, emission=0.0, colors_fn=None):
    """Malla orgánica a partir de un esqueleto (modificador Skin), para animales y personajes."""
    mesh = bpy.data.meshes.new(name + "_esq")
    mesh.from_pydata([tuple(v) for v in verts], edges, [])
    mesh.update()
    obj = bpy.data.objects.new(name + "_esq", mesh)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    skin = obj.modifiers.new("Skin", "SKIN")
    obj.modifiers.new("Sub", "SUBSURF").levels = subdiv
    skin.use_smooth_shade = False
    data = mesh.skin_vertices[0].data
    for i, r in enumerate(radii):
        rr = r if isinstance(r, (tuple, list)) else (r, r)
        data[i].radius = rr
    data[0].use_root = True

    depsgraph = bpy.context.evaluated_depsgraph_get()
    evaluated = obj.evaluated_get(depsgraph)
    baked = bpy.data.meshes.new_from_object(evaluated)
    bpy.data.objects.remove(obj)

    part = Part()
    part.bm.from_mesh(baked)
    part.col = part.bm.loops.layers.float_color.get("Col") or part.bm.loops.layers.float_color.new("Col")
    part.uv = part.bm.loops.layers.uv.get("UVMap") or part.bm.loops.layers.uv.new("UVMap")
    for f in part.bm.faces:
        f.smooth = False
        c = colors_fn(f.calc_center_median()) if colors_fn else color
        part.paint([f], c, emission, 0.0, vary=0.0)
        if sway_fn:
            for loop in f.loops:
                cc = list(loop[part.col])
                cc[3] = 1.0 - sway_fn(loop.vert.co)
                loop[part.col] = cc
    return part


def clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()
    for m in list(bpy.data.meshes):
        bpy.data.meshes.remove(m)


def export(name):
    path = os.path.join(OUT_DIR, name + ".fbx")
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH", "EMPTY"},
        mesh_smooth_type="FACE", use_mesh_modifiers=True, colors_type="LINEAR", add_leaf_bones=False,
        bake_anim=False, path_mode="AUTO")
    tris = sum(len(o.data.polygons) for o in bpy.data.objects if o.type == "MESH")
    print(f"KIT {name}: {tris} caras")
    clear_scene()


# ------------------------------------------------------------------ Elementos de arquitectura

def masonry_wall(p, width, height, thick, center=(0, 0, 0), block=(0.95, 0.46), broken=None, hole=None, color=STONE):
    """Muro de sillares. broken(x) devuelve la altura máxima en x; hole(x, z) excluye bloques."""
    rows = int(height / block[1])
    for r in range(rows):
        z = (r + 0.5) * block[1]
        x = -width * 0.5 + (0 if r % 2 == 0 else -block[0] * 0.5)
        while x < width * 0.5:
            w = block[0] * p.rnd.uniform(0.8, 1.2)
            x0, x1 = max(x, -width * 0.5), min(x + w, width * 0.5)
            cx = (x0 + x1) * 0.5
            x += w
            if x1 - x0 < 0.12:
                continue
            if broken and z > broken(cx):
                continue
            if hole and hole(cx, z):
                continue
            c = color if p.rnd.random() > 0.12 else STONE_DK
            p.box((center[0] + cx, center[1], center[2] + z),
                  (x1 - x0 - 0.03, thick * p.rnd.uniform(0.92, 1.05), block[1] - 0.03), c, jitter=0.012)


def column(p, x, y, z, radius, height, drums=5, broken=False, color=STONE):
    """Columna de tambores con basa y capitel."""
    p.cyl((x, y, z), radius * 1.45, radius * 1.3, 0.22, STONE_DK, seg=10)
    zz = z + 0.22
    h = height / drums
    for i in range(drums):
        if broken and i == drums - 1:
            break
        o = p.rnd.uniform(-0.03, 0.03)
        p.cyl((x + o, y - o, zz), radius, radius * 0.96, h - 0.02, color, seg=10, jitter=0.008)
        zz += h
    if not broken:
        p.cyl((x, y, zz), radius * 1.0, radius * 1.5, 0.26, color, seg=10)
        p.box((x, y, zz + 0.34), (radius * 3.1, radius * 3.1, 0.16), STONE_DK)


def ogive_points(span, height, n):
    """Mitad derecha de un arco apuntado, desde el arranque hasta la clave."""
    r = (span * span * 0.25 + height * height) / span
    cx = r - span * 0.5
    pts = []
    a1 = math.atan2(height, r - span * 0.5)
    for i in range(n + 1):
        a = a1 * i / n
        pts.append((-cx + r * math.cos(a) * 1.0, r * math.sin(a)))
    return pts


def arch(p, span, spring, rise, thick, center=(0, 0, 0), n=7, color=STONE, keystone=True):
    """Arco apuntado de dovelas sobre dos jambas; se abre en el eje X."""
    pts = ogive_points(span, rise, n)
    for sign in (1, -1):
        for i in range(n):
            a = pts[i]
            b = pts[i + 1]
            mx, mz = (a[0] + b[0]) * 0.5, (a[1] + b[1]) * 0.5
            ang = math.atan2(b[1] - a[1], b[0] - a[0])
            seg = math.dist(a, b)
            p.box((center[0] + sign * mx * 1.0 + sign * 0.22, center[1], center[2] + spring + mz),
                  (seg + 0.05, thick, 0.5), color, rot=(0, -ang * sign, 0), jitter=0.01)
    if keystone:
        p.box((center[0], center[1], center[2] + spring + rise + 0.12), (0.5, thick * 1.2, 0.72), GOLD, emission=0.35)


def paw(p, center, size, color=GOLD, emission=1.0, plane="xz", depth=0.06):
    """Relieve de una huella: almohadilla y cuatro dedos."""
    def place(u, v):
        if plane == "xz":
            return (center[0] + u, center[1], center[2] + v)
        return (center[0] + u, center[1] + v, center[2])

    sq = (1.0, depth / size, 0.9) if plane == "xz" else (1.0, 0.9, depth / size)
    p.ico(place(0, -size * 0.2), size * 0.5, color, sub=2, squash=sq, emission=emission, vary=0)
    for u, v in ((-0.52, 0.32), (-0.2, 0.62), (0.2, 0.62), (0.52, 0.32)):
        p.ico(place(u * size, v * size), size * 0.21, color, sub=1, squash=(1, depth / size * 2, 1.25) if plane == "xz" else (1, 1.25, depth / size * 2), emission=emission, vary=0)
