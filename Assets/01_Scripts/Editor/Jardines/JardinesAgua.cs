using System.Collections.Generic;
using HuellasDeLuz.Jardines;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static HuellasDeLuz.Jardines.MundoJardines;

namespace HuellasDeLuz.EditorTools.Jardines
{
    /// <summary>
    /// Agua del Mundo 4. Láminas a lo largo de una línea (uv.x a lo ancho, uv.y recorrido 0..1) para arroyos, acequias,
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

        public static void Construir(Dictionary<string, Obra> z)
        {
            Material agua = Obra.Materiales[MatJ.Agua], cascada = Obra.Materiales[MatJ.Cascada];

            // Z2: el arroyo del Sendero de la Luz, de las colinas del oeste al borde del mirador, y su cascada al valle.
            {
                Obra o = z["Z2_Sendero"];
                var c = new List<Vector3>();
                var w = new List<float>();
                for (float x = -66f; x <= 46.5f; x += 2f) Rio(c, w, x, EjeArroyo(x), 3.6f + 0.6f * Mathf.Sin(x * 0.13f), 0.75f);
                // El agua nunca sube río abajo (los escalones son pequeños saltos).
                for (int i = 1; i < c.Count; i++) if (c[i].y > c[i - 1].y) c[i] = new Vector3(c[i].x, c[i - 1].y, c[i].z);
                Vector3 org = c[c.Count / 2];
                Pieza(o, "Agua", "Arroyo", Lamina("Arroyo", c, w, org, null, 3), org, agua);
                Vector3 labio = c[c.Count - 1];
                var caida = Caida(labio, Vector3.right, labio.y - Altura(58f, labio.z) - 0.3f, 6f, 16, 0.6f);
                Vector3 oc = caida[0];
                Pieza(o, "Agua", "Cascada_Mirador", Lamina("Cascada_Mirador", caida, Anchos(caida.Count, 3.4f, 5.5f), oc, Vector3.forward, 3), oc, cascada);
                Vector3 pie = caida[caida.Count - 1];
                Vector3 centroPoza = new Vector3(pie.x + 3f, Altura(pie.x + 3f, pie.z) + 0.6f, pie.z);
                Pieza(o, "Agua", "Poza_Mirador", Disco("Poza_Mirador", centroPoza, 7f, 6f, pie, centroPoza), centroPoza, agua);
                Ambiente.Espuma(o, "Atmosfera", pie + Vector3.up * 0.5f, 3.5f, 1f, "Bruma_Mirador");
            }
            // Z1: el estanque del bosque.
            {
                Obra o = z["Z1_Bosque"];
                Vector2 e = new Vector2(-31f, 58f);
                Vector3 c = new Vector3(e.x, Altura(e.x, e.y) + 1.05f, e.y);
                Pieza(o, "Agua", "Estanque_Bosque", Disco("Estanque_Bosque", c, 7.2f, 6.4f, c, c, 6, 26, a => 0.92f + 0.1f * Mathf.Sin(a * 3f)), c, agua);
            }
            // Z3: el agua del acertijo A1 (empieza seca).
            {
                Obra o = z["Z3_Canon"];
                const string g = "Agua/A1";
                // Fuente del manantial y acequia hasta el arco.
                Vector3 fuente = new Vector3(Fuente.x, CotaManantial - 0.55f, Fuente.y);
                Pieza(o, g, "A1_Fuente", Disco("A1_Fuente", fuente, 4.2f, 4.2f, new Vector3(Lirio1.x, 0, Lirio1.z), fuente, 5, 22), fuente, MatA1Agua);
                // Sale del borde de la fuente, pasa al norte del sendero y llega al canal del arco a su misma altura: el agua
                // se ve correr todo el tiempo, sin tramos que se metan bajo la meseta.
                var a1 = new List<Vector3>();
                Vector2[] ca = { Fuente + new Vector2(-3.6f, 1.4f), AcequiaCodo, AcequiaArco };
                float largo = Vector2.Distance(ca[0], ca[1]) + Vector2.Distance(ca[1], ca[2]), hecho = 0f;
                for (int s = 0; s < 2; s++)
                {
                    float tramo = Vector2.Distance(ca[s], ca[s + 1]);
                    int pasos = Mathf.Max(2, Mathf.CeilToInt(tramo / 1.5f));
                    for (int i = s == 0 ? 0 : 1; i <= pasos; i++)
                    {
                        Vector2 p = Vector2.Lerp(ca[s], ca[s + 1], i / (float)pasos);
                        float t = (hecho + tramo * i / pasos) / largo;
                        a1.Add(new Vector3(p.x, CotaManantial - 0.45f - 0.07f * t, p.y));
                    }
                    hecho += tramo;
                }
                Pieza(o, g, "A1_Acequia1", Lamina("A1_Acequia1", a1, Anchos(a1.Count, 1.6f, 1.4f), a1[0]), a1[0], MatA1Agua);
                // Por el canal del arco (lado norte del paso), bajando de 50 a 44.
                var arco = new List<Vector3>();
                for (int i = 0; i <= 10; i++)
                {
                    float t = i / 10f;
                    arco.Add(new Vector3(Mathf.Lerp(AcequiaArco.x, -2.5f, t), Mathf.Lerp(CotaManantial - 0.64f, 43.8f, t) + 0.12f, 426.9f));
                }
                Pieza(o, g, "A1_AguaArco", Lamina("A1_AguaArco", arco, Anchos(arco.Count, 0.9f, 0.9f), arco[0]), arco[0], MatA1Agua);
                // Pequeña cascada del extremo del arco a la Balsa.
                var pc = Caida(new Vector3(-3.2f, 43.95f, 426.9f), new Vector3(-1f, 0, -0.15f), 43.95f - (CotaBalsa - 0.3f), 1.4f, 6, 0.25f);
                Pieza(o, g, "A1_CascadaPequena", Lamina("A1_CascadaPequena", pc, Anchos(pc.Count, 1.0f, 1.6f), pc[0], new Vector3(0.15f, 0, -1f).normalized), pc[0], MatA1Cascada);
                // La Balsa alta.
                Vector3 balsa = new Vector3(CentroBalsa.x, CotaBalsa - 0.35f, CentroBalsa.y);
                Pieza(o, g, "A1_Balsa", Disco("A1_Balsa", balsa, 8.4f, 8f, pc[pc.Count - 1], balsa, 6, 28, a => 0.9f + 0.08f * Mathf.Sin(a * 4f)), balsa, MatA1Agua);
                // De la balsa al labio.
                var a2 = new List<Vector3>();
                for (int i = 0; i <= 8; i++)
                {
                    Vector2 p = Vector2.Lerp(CentroBalsa + new Vector2(2f, -4f), new Vector2(LabioCascada.x, 399.4f), i / 8f);
                    a2.Add(new Vector3(p.x, CotaBalsa - 0.4f - 0.15f * i / 8f, p.y));
                }
                Pieza(o, g, "A1_Acequia2", Lamina("A1_Acequia2", a2, Anchos(a2.Count, 1.8f, 2.6f), a2[0]), a2[0], MatA1Agua);
                // La cascada madre: de la balsa (40 m) a la Poza (8,6 m).
                var madre = Caida(new Vector3(LabioCascada.x, CotaBalsa - 0.5f, 399.2f), Vector3.back, CotaBalsa - 0.5f - CotaPoza, 3.5f, 22, 0.8f);
                Pieza(o, g, "A1_CascadaMadre", Lamina("A1_CascadaMadre", madre, Anchos(madre.Count, 3.0f, 6.5f), madre[0], Vector3.right, 4), madre[0], MatA1Cascada);
                // La Poza: lámina que sube desde el fondo (la lógica mueve su altura).
                Vector3 poza = new Vector3(CentroPoza.x, CotaPoza, CentroPoza.y + 2f);
                var gp = Pieza(o, g, "A1_Poza", Disco("A1_Poza", poza, 22f, 20f, madre[madre.Count - 1], poza, 9, 32), poza, MatA1Agua);
                // El cauce: de la Poza al Remanso.
                var cc = new List<Vector3>();
                var cw = new List<float>();
                for (float zz = 372f; zz >= 246f; zz -= 2f)
                {
                    float x = EjeCauce(zz);
                    Rio(cc, cw, x, zz, 3.4f + 0.5f * Mathf.Sin(zz * 0.11f), 0.95f);
                }
                for (int i = 1; i < cc.Count; i++) if (cc[i].y > cc[i - 1].y) cc[i] = new Vector3(cc[i].x, cc[i - 1].y - 0.01f, cc[i].z);
                Pieza(o, g, "A1_Cauce", Lamina("A1_Cauce", cc, cw, cc[0], null, 3), cc[0], MatA1Agua);
                Vector3 rem = new Vector3(Remanso.x, Altura(Remanso.x, Remanso.y) + 1.25f, Remanso.y);
                Pieza(o, g, "A1_Remanso", Disco("A1_Remanso", rem, 8.6f, 8.2f, cc[cc.Count - 1], rem, 6, 28, a => 0.88f + 0.1f * Mathf.Sin(a * 3f + 1f)), rem, MatA1Agua);
                // El Velo: cae por la pared oeste por delante de la bajada (aparece con la Balsa llena).
                Vector3 vt = new Vector3(CaraCanon(356f, -1) - 1.5f, 0f, 356f);
                vt.y = Altura(vt.x - 3f, vt.z) - 0.5f;
                var velo = Caida(vt, Vector3.right, vt.y - 11f, 5.5f, 20, 0.6f);
                Pieza(o, g, "A1_Velo", Lamina("A1_Velo", velo, Anchos(velo.Count, 1.6f, 3.8f), velo[0], Vector3.forward, 2), velo[0], MatA1Cascada);
                Ambiente.Espuma(o, g + "/Brumas", madre[madre.Count - 1] + Vector3.up * 0.4f, 4.5f, 1.2f, "A1_BrumaMadre", false);
                Ambiente.Espuma(o, g + "/Brumas", velo[velo.Count - 1] + Vector3.up * 0.4f, 2.5f, 0.7f, "A1_BrumaVelo", false);
                Ambiente.Espuma(o, g + "/Brumas", pc[pc.Count - 1] + Vector3.up * 0.3f, 1.3f, 0.5f, "A1_BrumaPequena", false);
            }
            // Z4: la cascada del Corazón resbala por el muro hasta el estanque.
            {
                Obra o = z["Z4_Corazon"];
                Vector2 dir = (Estanque - new Vector2(Arbol.x, Arbol.z)).normalized;
                Vector2 arriba = new Vector2(Arbol.x, Arbol.z) + dir * 64f;
                Vector3 desde = new Vector3(arriba.x, Altura(arriba.x, arriba.y) + 0.2f, arriba.y);
                Vector2 abajo = Estanque - dir * 4.5f;
                Vector3 hasta = new Vector3(abajo.x, Altura(Estanque.x, Estanque.y) + 1.1f, abajo.y);
                var cae = SobreLaRoca(desde, hasta, 26, 0.35f);
                Vector3 lado = Vector3.Cross(Vector3.up, new Vector3(dir.x, 0, dir.y)).normalized;
                Pieza(o, "Agua", "Cascada_Corazon", Lamina("Cascada_Corazon", cae, Anchos(cae.Count, 2.4f, 4.2f), cae[0], lado, 3), cae[0], cascada);
                Vector3 c = new Vector3(Estanque.x, Altura(Estanque.x, Estanque.y) + 1.15f, Estanque.y);
                Pieza(o, "Agua", "Estanque_Corazon", Disco("Estanque_Corazon", c, 6.6f, 6.2f, hasta, c, 6, 26, a => 0.92f + 0.08f * Mathf.Sin(a * 3f)), c, agua);
                Ambiente.Espuma(o, "Atmosfera", hasta + Vector3.up * 0.3f, 2.2f, 0.6f, "Bruma_Corazon");
            }
        }
    }
}
