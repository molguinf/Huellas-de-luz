using System.Collections.Generic;
using HuellasDeLuz.Reino;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static HuellasDeLuz.Reino.MundoReino;

namespace HuellasDeLuz.EditorTools.Reino
{
    /// <summary>
    /// Agua del Mundo 6. Láminas a lo largo de una línea (uv.x a lo ancho, uv.y recorrido 0..1) para arroyos, acequias,
    /// cauces y cascadas; discos para pozas y estanques. El agua del acertijo A1 usa materiales propios que empiezan
    /// secos (_Llenado 0 / _Presencia 0): la lógica (A1AguaQueVuelve) los llena en orden.
    /// </summary>
    public static class Agua
    {
        public static Material MatA1Agua, MatA1Cascada;

        /// <summary>Lámina que sigue una línea. lado: dirección del ancho (null = horizontal perpendicular).</summary>
        public static Mesh Lamina(string nombre, IList<Vector3> centro, IList<float> ancho, Vector3 origen, Vector3? lado = null, int filasAncho = 2, Color? color = null)
        {
            int n = centro.Count;
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var col = new List<Color>();
            var nor = new List<Vector3>();
            var t = new List<int>();
            float total = 0f;
            var acum = new float[n];
            for (int i = 1; i < n; i++)
            {
                total += Vector3.Distance(centro[i], centro[i - 1]);
                acum[i] = total;
            }
            for (int i = 0; i < n; i++)
            {
                Vector3 tan = (i == 0 ? centro[1] - centro[0] : i == n - 1 ? centro[n - 1] - centro[n - 2] : centro[i + 1] - centro[i - 1]);
                Vector3 l = lado ?? Vector3.Cross(Vector3.up, new Vector3(tan.x, 0f, tan.z)).normalized;
                Vector3 nn = Vector3.Cross(tan, l).normalized;
                if (nn.y < 0f && !lado.HasValue) nn = -nn;
                for (int j = 0; j <= filasAncho; j++)
                {
                    float u = j / (float)filasAncho;
                    v.Add(centro[i] + l * ancho[i] * (u - 0.5f) - origen);
                    uv.Add(new Vector2(u, acum[i] / Mathf.Max(total, 0.01f)));
                    Color c = color ?? Color.white;
                    // Los extremos se funden.
                    c.a = Mathf.Min(1f, S(0f, 0.04f, acum[i] / Mathf.Max(total, 0.01f)) + 0.3f) * (lado.HasValue ? 1f : 1f);
                    col.Add(c);
                    nor.Add(nn);
                }
            }
            int fila = filasAncho + 1;
            for (int i = 0; i < n - 1; i++)
                for (int j = 0; j < filasAncho; j++)
                {
                    int a = i * fila + j, b = a + 1, c = a + fila, d = c + 1;
                    t.Add(a); t.Add(c); t.Add(b);
                    t.Add(b); t.Add(c); t.Add(d);
                }
            var m = new Mesh { name = nombre };
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetColors(col);
            m.SetNormals(nor);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Disco de agua (uv.y = distancia al punto de entrada normalizada, para el frente de llenado).</summary>
        public static Mesh Disco(string nombre, Vector3 centro, float radioX, float radioZ, Vector3 entrada, Vector3 origen, int anillos = 8, int lados = 28, System.Func<float, float> borde = null)
        {
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var col = new List<Color>();
            var t = new List<int>();
            float maxD = Mathf.Max(radioX, radioZ) * 2f;
            for (int k = 0; k <= anillos; k++)
                for (int i = 0; i < lados; i++)
                {
                    float a = i * Mathf.PI * 2f / lados;
                    float r = k / (float)anillos * (borde != null ? borde(a) : 1f);
                    Vector3 p = centro + new Vector3(Mathf.Cos(a) * radioX * r, 0f, Mathf.Sin(a) * radioZ * r);
                    v.Add(p - origen);
                    float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(entrada.x, entrada.z)) / maxD;
                    uv.Add(new Vector2(0.5f + 0.5f * Mathf.Cos(a) * r, Mathf.Clamp01(d)));
                    col.Add(Color.white);
                    if (k == 0) break;
                }
            // Centro (índice 0) y anillos de 1..anillos con «lados» vértices.
            for (int i = 0; i < lados; i++)
            {
                int a = 1 + i, b = 1 + (i + 1) % lados;
                t.Add(0); t.Add(b); t.Add(a);
            }
            for (int k = 1; k < anillos; k++)
                for (int i = 0; i < lados; i++)
                {
                    int a = 1 + (k - 1) * lados + i, b = 1 + (k - 1) * lados + (i + 1) % lados;
                    int c = a + lados, d = b + lados;
                    t.Add(a); t.Add(b); t.Add(c);
                    t.Add(b); t.Add(d); t.Add(c);
                }
            var m = new Mesh { name = nombre };
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetColors(col);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        public static GameObject Pieza(Obra o, string grupo, string nombre, Mesh mesh, Vector3 origen, Material mat)
        {
            o.Guardar(mesh);
            o.Triangulos += mesh.triangles.Length / 3;
            var go = new GameObject(nombre);
            go.transform.SetParent(o.Grupo(grupo), false);
            go.transform.position = origen;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = true;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go;
        }

        /// <summary>Línea de un río: cada punto a la cota del lecho + profundidad.</summary>
        static void Rio(List<Vector3> c, List<float> w, float x, float z, float ancho, float sobre)
        {
            float h = float.MaxValue;
            // El nivel del agua: el punto más bajo cerca del eje + lámina.
            for (int i = -2; i <= 2; i++) h = Mathf.Min(h, Altura(x + i * 0.6f, z));
            c.Add(new Vector3(x, h + sobre, z));
            w.Add(ancho);
        }

        /// <summary>Cascada que cae libre desde el labio y no atraviesa la roca.</summary>
        public static List<Vector3> Caida(Vector3 labio, Vector3 dirSalida, float caida, float avance, int pasos, float separacion = 0.5f)
        {
            var pts = new List<Vector3>();
            dirSalida.y = 0f;
            dirSalida.Normalize();
            for (int i = 0; i <= pasos; i++)
            {
                float t = i / (float)pasos;
                Vector3 p = labio + dirSalida * (avance * Mathf.Sqrt(t) + 0.6f * t) + Vector3.down * caida * t;
                float suelo = Altura(p.x, p.z) + separacion;
                // Si la roca sobresale, el agua resbala por encima.
                if (p.y < suelo && i > 0 && i < pasos) p.y = suelo;
                pts.Add(p);
            }
            return pts;
        }

        /// <summary>Cascada que resbala por la pared, pegada a la roca.</summary>
        public static List<Vector3> SobreLaRoca(Vector3 desde, Vector3 hasta, int pasos, float separacion = 0.35f)
        {
            var pts = new List<Vector3>();
            for (int i = 0; i <= pasos; i++)
            {
                float t = i / (float)pasos;
                Vector3 p = Vector3.Lerp(desde, hasta, t);
                p.y = Mathf.Max(Altura(p.x, p.z) + separacion, i == 0 ? desde.y : -999f);
                pts.Add(p);
            }
            return pts;
        }

        static List<float> Anchos(int n, float a0, float a1)
        {
            var l = new List<float>();
            for (int i = 0; i < n; i++) l.Add(Mathf.Lerp(a0, a1, i / (float)Mathf.Max(1, n - 1)));
            return l;
        }

        // ------------------------------------------------------------------ construcción

        /// <summary>Arroyo a lo largo de una polilínea hasta el borde de la isla; devuelve el labio (donde cae) o null.</summary>
        static Vector3? Arroyo(Obra o, string nombre, Vector2[] linea, float ancho, Material mat)
        {
            var c = new List<Vector3>();
            var w = new List<float>();
            Vector3? labio = null;
            float ultimo = float.MaxValue;
            for (int i = 0; i + 1 < linea.Length && labio == null; i++)
            {
                float l = Vector2.Distance(linea[i], linea[i + 1]);
                int n = Mathf.Max(1, Mathf.CeilToInt(l / 2f));
                for (int k = 0; k < n; k++)
                {
                    Vector2 q = Vector2.Lerp(linea[i], linea[i + 1], k / (float)n);
                    IslaEn(q.x, q.y, out float dentro);
                    if (dentro < 2.5f) { labio = c.Count > 0 ? c[c.Count - 1] : (Vector3?)null; break; }
                    float h = float.MaxValue;
                    for (int j = -2; j <= 2; j++) h = Mathf.Min(h, Altura(q.x + j * 0.5f, q.y));
                    // El agua siempre baja (aunque el lecho tenga una arruga).
                    float y = Mathf.Min(h + 0.38f, ultimo);
                    ultimo = y;
                    c.Add(new Vector3(q.x, y, q.y));
                    w.Add(ancho * (0.85f + 0.3f * Mathf.PerlinNoise(q.x * 0.1f, q.y * 0.1f)));
                }
            }
            if (c.Count < 2) return null;
            Vector3 origen = c[c.Count / 2];
            Pieza(o, "Agua", nombre, Lamina(nombre, c, w, origen, null, 3), origen, mat);
            if (labio == null) labio = c[c.Count - 1];
            return labio;
        }

        /// <summary>Caída libre desde el labio de una isla hasta el mar de nubes.</summary>
        static void CaidaAlVacio(Obra o, string nombre, Vector3 labio, Vector3 dir, float ancho, Material mat, float hasta = 2f)
        {
            float caida = labio.y - hasta;
            var pts = new List<Vector3>();
            dir.y = 0f;
            dir.Normalize();
            for (int i = 0; i <= 18; i++)
            {
                float t = i / 18f;
                Vector3 p = labio + dir * (3f * Mathf.Sqrt(t) + 2f * t) + Vector3.down * caida * t * t * 0.4f + Vector3.down * caida * t * 0.6f;
                float suelo = Natural(p.x, p.z) + 0.4f;
                if (p.y < suelo && i > 0 && i < 18) p.y = suelo;
                pts.Add(p);
            }
            var anchos = Anchos(pts.Count, ancho, ancho * 1.9f);
            Pieza(o, "Agua", nombre, Lamina(nombre, pts, anchos, pts[0], Vector3.Cross(Vector3.up, dir), 3), pts[0], mat);
        }

        static Vector3 Plano(Vector3 v) => new Vector3(v.x, 0f, v.z);

        public static void Construir(Dictionary<string, Obra> z)
        {
            Material agua = Obra.Materiales[MatR.Agua], cascada = Obra.Materiales[MatR.Cascada];

            // Z2: dos arroyos que nacen en las colinas y caen al mar de nubes.
            {
                Obra o = z["Z2_Praderas"];
                Vector3? l1 = Arroyo(o, "Arroyo_Oeste", ArroyoOeste, 2.2f, agua);
                if (l1.HasValue) CaidaAlVacio(o, "Caida_Oeste", l1.Value, Plano(new Vector3(ArroyoOeste[4].x - ArroyoOeste[3].x, 0, ArroyoOeste[4].y - ArroyoOeste[3].y)), 2.4f, cascada);
                Vector3? l2 = Arroyo(o, "Arroyo_Central", ArroyoCentral, 2.4f, agua);
                if (l2.HasValue) CaidaAlVacio(o, "Caida_Central", l2.Value, Vector3.right, 2.6f, cascada);
                // Manantiales: un disco pequeño donde nace cada arroyo.
                foreach (var (nombre, p) in new[] { ("Manantial_Oeste", ArroyoOeste[0]), ("Manantial_Central", ArroyoCentral[0]) })
                {
                    Vector3 c = new Vector3(p.x, Altura(p.x, p.y) + 0.3f, p.y);
                    Pieza(o, "Agua", nombre, Disco(nombre, c, 2.2f, 2.2f, c, c, 3, 16), c, agua);
                }
            }

            // Z3: la cascada de la terraza, el río del valle y su caída, las dos cascadas del este con sus pozas.
            {
                Obra o = z["Z3_Valle"];
                float rio0 = EjeRio(528f);
                var arriba = new Vector3(-43.5f, CotaTerraza + 0.3f, 529f);
                var abajo = new Vector3(-31f, 0f, 528.5f);
                abajo.y = Altura(abajo.x, abajo.z) + 0.3f;
                var cae = SobreLaRoca(arriba, abajo, 14, 0.4f);
                Pieza(o, "Agua", "Cascada_Terraza", Lamina("Cascada_Terraza", cae, Anchos(cae.Count, 3.2f, 4.4f), cae[0], Vector3.forward, 3), cae[0], cascada);
                // Del pie de la cascada al río.
                var c = new List<Vector3>();
                var w = new List<float>();
                float ultimo = float.MaxValue;
                void Punto(float x, float zz, float an)
                {
                    float h = float.MaxValue;
                    for (int j = -2; j <= 2; j++) h = Mathf.Min(h, Altura(x + j * 0.6f, zz));
                    float y = Mathf.Min(h + 0.42f, ultimo);
                    ultimo = y;
                    c.Add(new Vector3(x, y, zz));
                    w.Add(an);
                }
                for (float x = -31f; x < rio0 - 1f; x += 2f) Punto(x, 528.5f, 3.6f);
                float labioRio = 0f;
                for (float zz = 529f; zz <= 660f; zz += 2f)
                {
                    IslaEn(EjeRio(zz), zz, out float dentro);
                    if (dentro < 2.5f) { labioRio = zz; break; }
                    Punto(EjeRio(zz), zz, 4.4f + 0.8f * Mathf.Sin(zz * 0.07f));
                }
                Vector3 orR = c[c.Count / 2];
                Pieza(o, "Agua", "Rio", Lamina("Rio", c, w, orR, null, 4), orR, agua);
                Vector3 l = c[c.Count - 1];
                CaidaAlVacio(o, "Caida_Rio", l, new Vector3(EjeRio(l.z + 2f) - EjeRio(l.z), 0, 2f), 4.6f, cascada);

                int k = 1;
                foreach (Vector2 poza in new[] { PozaEste1, PozaEste2 })
                {
                    float nivel = Altura(poza.x, poza.y) + 1.05f;
                    var cpoza = new Vector3(poza.x, nivel, poza.y);
                    Pieza(o, "Agua", $"Poza_Este{k}", Disco($"Poza_Este{k}", cpoza, 5.2f, 5.2f, cpoza, cpoza, 4, 24,
                        a => 1f + 0.08f * Mathf.Sin(a * 3f + k)), cpoza, agua);
                    // La cascada baja por la pared desde la meseta.
                    Vector3 cima = new Vector3(poza.x + 16f, 0f, poza.y + (k == 1 ? -2f : 2f));
                    cima.y = Altura(cima.x, cima.z) + 0.3f;
                    var pts = SobreLaRoca(cima, new Vector3(poza.x + 3.5f, 0f, poza.y), 16, 0.45f);
                    Pieza(o, "Agua", $"Cascada_Este{k}", Lamina($"Cascada_Este{k}", pts, Anchos(pts.Count, 2.4f, 3.6f), pts[0], Vector3.forward, 3), pts[0], cascada);
                    k++;
                }

                // A1: la cascada que despierta junto al puente de las estrellas (empieza ausente).
                Vector3 fuente = CascadaA1;
                Vector3 labio = fuente;
                for (float zz = fuente.z; zz > fuente.z - 14f; zz -= 0.5f)
                {
                    IslaEn(fuente.x, zz, out float dentro);
                    if (dentro < 1.5f) { labio = new Vector3(fuente.x, Altura(fuente.x, zz + 0.5f) + 0.3f, zz + 0.5f); break; }
                }
                var arroyoA1 = new List<Vector3> { fuente, Vector3.Lerp(fuente, labio, 0.5f) + Vector3.up * 0.05f, labio };
                var pA1 = new List<Vector3>(arroyoA1);
                var caidaA1 = new List<Vector3>();
                float caida = labio.y - 2f;
                for (int i = 1; i <= 18; i++)
                {
                    float t = i / 18f;
                    Vector3 q = labio + Vector3.back * (2.5f * Mathf.Sqrt(t) + 1.5f * t) + Vector3.down * caida * t;
                    float suelo = Natural(q.x, q.z) + 0.4f;
                    if (q.y < suelo && i < 18) q.y = suelo;
                    pA1.Add(q);
                }
                GameObject go = Pieza(o, "Agua", "A1_Cascada", Lamina("A1_Cascada", pA1, Anchos(pA1.Count, 2.2f, 4.2f), fuente, Vector3.right, 3), fuente, MatA1Cascada);
                go.SetActive(false);
                Ambiente.Espuma(o, "Agua", new Vector3(fuente.x, 14f, labio.z - 5f), 4f, 1.2f, "A1_Bruma", false);
            }

            // Z4: el lago de cristal del jardín.
            {
                Obra o = z["Z4_Jardin"];
                var c = new Vector3(Lago.x, CotaJardin - 0.6f, Lago.y);
                Pieza(o, "Agua", "Lago_Jardin", Disco("Lago_Jardin", c, 10.2f, 10.2f, c, c, 6, 36, a => 1f + 0.06f * Mathf.Sin(a * 4f) + 0.04f * Mathf.Sin(a * 7f)), c, agua);
            }
        }
    }
}
