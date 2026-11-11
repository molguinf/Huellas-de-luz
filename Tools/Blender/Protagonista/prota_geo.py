"""Construcción de piezas con UV y materiales: base común de ropa, cabello y accesorios."""
import math

import bmesh
import bpy
from mathutils import Vector


def suave(a, b, x):
    """Rampa suave de 0 a 1 entre a y b (admite a > b)."""
    t = min(1.0, max(0.0, (x - a) / (b - a)))
    return t * t * (3.0 - 2.0 * t)


class Pieza:
    """Malla en construcción: caras con UV por esquina e índice de material."""

    def __init__(self):
        self.v, self.f, self.uv, self.mat = [], [], [], []

    def vert(self, p):
        self.v.append(Vector(p))
        return len(self.v) - 1

    def cara(self, indices, uvs=None, mat=0):
        self.f.append(tuple(indices))
        self.uv.append(uvs or [(0.0, 0.0)] * len(indices))
        self.mat.append(mat)

    def rejilla(self, filas, cerrada=False, mat=0, u=(0.0, 1.0), v=(0.0, 1.0)):
        """filas[j][i]: j va de arriba abajo. Con cerrada, la última columna se une a la primera."""
        ids = [[self.vert(p) for p in fila] for fila in filas]
        nj, ni = len(filas), len(filas[0])
        columnas = ni if cerrada else ni - 1
        for j in range(nj - 1):
            for i in range(columnas):
                k = (i + 1) % ni
                u0 = u[0] + (u[1] - u[0]) * i / columnas
                u1 = u[0] + (u[1] - u[0]) * (i + 1) / columnas
                v0 = v[0] + (v[1] - v[0]) * j / (nj - 1)
                v1 = v[0] + (v[1] - v[0]) * (j + 1) / (nj - 1)
                self.cara((ids[j][i], ids[j][k], ids[j + 1][k], ids[j + 1][i]),
                          [(u0, 1 - v0), (u1, 1 - v0), (u1, 1 - v1), (u0, 1 - v1)], mat)
        return ids

    def tapa(self, anillo, mat=0):
        c = sum((self.v[i] for i in anillo), Vector()) / len(anillo)
        centro = self.vert(c)
        for i in range(len(anillo)):
            self.cara((anillo[i], anillo[(i + 1) % len(anillo)], centro), None, mat)

    def tubo(self, centros, secciones, lados, cerrado=False, mat=0, tapas=True, v=(0.0, 1.0)):
        """secciones(i, tangente) devuelve dos ejes ya escalados; cada anillo es elíptico."""
        filas = []
        n = len(centros)
        for i, c in enumerate(centros):
            a = centros[(i + 1) % n if cerrado else min(i + 1, n - 1)]
            b = centros[(i - 1) % n if cerrado else max(i - 1, 0)]
            ex, ey = secciones(i, (Vector(a) - Vector(b)).normalized())
            filas.append([Vector(c) + ex * math.cos(k / lados * math.tau) + ey * math.sin(k / lados * math.tau) for k in range(lados)])
        if cerrado:
            filas.append(filas[0])
        ids = self.rejilla(filas, cerrada=True, mat=mat, v=v)
        if cerrado:
            # La última fila repite la primera: las caras finales se sueldan a ella.
            primeros, ultimos = ids[0], ids[-1]
            mapa = dict(zip(ultimos, primeros))
            self.f = [tuple(mapa.get(i, i) for i in f) for f in self.f]
        elif tapas:
            self.tapa(list(reversed(ids[0])), mat)
            self.tapa(ids[-1], mat)
        return ids

    def objeto(self, nombre, coleccion, materiales, eje_normales=None):
        """Crea el objeto. eje_normales (x, y) orienta las normales hacia fuera en piezas abiertas."""
        malla = bpy.data.meshes.new(nombre)
        malla.from_pydata([tuple(p) for p in self.v], [], self.f)
        capa = malla.uv_layers.new(name="UVMap")
        for pol, uvs in zip(malla.polygons, self.uv):
            for k in range(pol.loop_total):
                capa.data[pol.loop_start + k].uv = uvs[k]
        malla.polygons.foreach_set("material_index", self.mat)
        for m in materiales:
            malla.materials.append(m)

        bm = bmesh.new()
        bm.from_mesh(malla)
        bmesh.ops.delete(bm, geom=[x for x in bm.verts if not x.link_faces], context="VERTS")
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        if eje_normales is not None:
            bm.normal_update()
            eje = Vector((eje_normales[0], eje_normales[1], 0.0))
            total = 0.0
            for f in bm.faces:
                c = f.calc_center_median()
                total += f.normal.dot(Vector((c.x, c.y, 0.0)) - eje) * f.calc_area()
            if total < 0:
                bmesh.ops.reverse_faces(bm, faces=bm.faces, flip_multires=False)
        bm.to_mesh(malla)
        bm.free()
        malla.polygons.foreach_set("use_smooth", [True] * len(malla.polygons))
        malla.update()
        objeto = bpy.data.objects.new(nombre, malla)
        coleccion.objects.link(objeto)
        return objeto
