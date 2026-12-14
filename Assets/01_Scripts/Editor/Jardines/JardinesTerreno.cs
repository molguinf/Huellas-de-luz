using System.Collections.Generic;
using HuellasDeLuz.Jardines;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static HuellasDeLuz.Jardines.MundoJardines;

namespace HuellasDeLuz.EditorTools.Jardines
{
    /// <summary>
    /// Luz del sol que llega al suelo: sombra de las copas (proyectada en la dirección del sol) y sombra del relieve
    /// (paredes del cañón, cresta del desfiladero, muro del Corazón). Rejilla de 2 m sobre todo el mundo.
    /// Las copas no proyectan sombra en tiempo real (sería caro en la UHD 620): su sombra vive aquí, en color.a.
    /// </summary>
    public static class LuzSol
    {
        public static readonly Vector3 HaciaLaLuz = new Vector3(0.32f, 0.66f, 0.68f).normalized;
        const float Paso = 2f;
        static int nx, nz;
        static float[,] luz;

        public static void Reiniciar()
        {
            nx = Mathf.CeilToInt((X1 - X0) / Paso) + 1;
            nz = Mathf.CeilToInt((Z1 - Z0) / Paso) + 1;
            luz = new float[nx, nz];
            for (int i = 0; i < nx; i++)
                for (int k = 0; k < nz; k++)
                    luz[i, k] = 1f;
        }

        /// <summary>Copa en (centro, radio): su sombra cae en el suelo desplazada en contra del sol.</summary>
        public static void Copa(Vector3 centro, float radio, float densidad)
        {
            float suelo = Natural(centro.x, centro.z);
            float alto = Mathf.Max(0f, centro.y - suelo);
            Vector2 c = new Vector2(centro.x, centro.z) - new Vector2(HaciaLaLuz.x, HaciaLaLuz.z) / HaciaLaLuz.y * alto;
            float r = radio * 1.15f;
            int i0 = Mathf.Max(0, Mathf.FloorToInt((c.x - r - X0) / Paso)), i1 = Mathf.Min(nx - 1, Mathf.CeilToInt((c.x + r - X0) / Paso));
            int k0 = Mathf.Max(0, Mathf.FloorToInt((c.y - r - Z0) / Paso)), k1 = Mathf.Min(nz - 1, Mathf.CeilToInt((c.y + r - Z0) / Paso));
            // La sombra alargada (el sol está bajo): elipse estirada en la dirección de la luz.
            Vector2 eje = new Vector2(HaciaLaLuz.x, HaciaLaLuz.z).normalized;
            float estira = 1f + 0.6f * Mathf.Clamp01(alto / 30f);
            for (int i = i0; i <= i1; i++)
                for (int k = k0; k <= k1; k++)
                {
                    Vector2 p = new Vector2(X0 + i * Paso, Z0 + k * Paso) - c;
                    float a = Vector2.Dot(p, eje) / estira;
                    Vector2 perp = p - eje * Vector2.Dot(p, eje);
                    float d = Mathf.Sqrt(a * a + perp.sqrMagnitude);
                    float hueco = 0.25f + 0.75f * Mathf.PerlinNoise(p.x * 0.35f + centro.x, p.y * 0.35f + centro.z);
                    float occ = densidad * (1f - S(radio * 0.45f, r, d)) * Mathf.Lerp(1f, hueco, 0.45f);
                    luz[i, k] *= 1f - Mathf.Clamp01(occ);
                }
        }

        /// <summary>Sombra del relieve: se marcha hacia el sol sobre el relieve natural.</summary>
        public static void Relieve()
        {
            Vector3 d = HaciaLaLuz;
            for (int i = 0; i < nx; i++)
                for (int k = 0; k < nz; k++)
                {
                    float x = X0 + i * Paso, z = Z0 + k * Paso;
                    float h = Natural(x, z) + 0.5f;
                    float margen = 99f;
                    for (float t = 3f; t < 150f; t += 3f)
                    {
                        float px = x + d.x * t, pz = z + d.z * t;
                        if (px > X1 + 40f || pz > Z1 + 40f) break;
                        float y = h + d.y * t;
                        margen = Mathf.Min(margen, (y - Natural(px, pz)) / (t * 0.08f + 0.5f));
                        if (margen < -1f) break;
                    }
                    float sombra = 1f - Mathf.Clamp01(margen * 0.5f + 0.5f);
                    luz[i, k] *= 1f - 0.82f * sombra;
                }
        }

        public static float En(float x, float z)
        {
            if (luz == null) return 1f;
            float fx = Mathf.Clamp((x - X0) / Paso, 0, nx - 1.001f), fz = Mathf.Clamp((z - Z0) / Paso, 0, nz - 1.001f);
            int i = (int)fx, k = (int)fz;
            float u = fx - i, v = fz - k;
            return Mathf.Lerp(Mathf.Lerp(luz[i, k], luz[i + 1, k], u), Mathf.Lerp(luz[i, k + 1], luz[i + 1, k + 1], u), v);
        }

        /// <summary>Luz a una altura sobre el suelo: dentro de las copas llega más (para hojas, helechos, troncos).</summary>
        public static float En(Vector3 p)
        {
            float suelo = Natural(p.x, p.z);
            float alto = Mathf.Max(0f, p.y - suelo);
            return Mathf.Lerp(En(p.x, p.z), 1f, S(4f, 40f, alto) * 0.7f);
        }
    }

    /// <summary>Relieve en trozos de 40 m con color de vértice, luz que llega y colisión.</summary>
    public static class Terreno
    {
        public const float Trozo = 40f;

        public static Color C(float r, float g, float b) => new Color(r, g, b).linear;

        static readonly Color Musgo = C(0.36f, 0.52f, 0.22f);
        static readonly Color MusgoHondo = C(0.26f, 0.40f, 0.17f);
        static readonly Color MusgoClaro = C(0.56f, 0.68f, 0.28f);
        static readonly Color Hojarasca = C(0.52f, 0.44f, 0.29f);
        static readonly Color Tierra = C(0.58f, 0.48f, 0.34f);
        static readonly Color Piedra = C(0.47f, 0.47f, 0.42f);
        static readonly Color Cauce = C(0.62f, 0.60f, 0.53f);
        static readonly Color Pradera = C(0.46f, 0.64f, 0.26f);
        static readonly Color RocaHumeda = C(0.42f, 0.45f, 0.39f);

        public static string ZonaDe(float z) => z < 120f ? "Z1_Bosque" : z < 228f ? "Z2_Sendero" : z < 440f ? "Z3_Canon" : "Z4_Corazon";

        /// <summary>Distancia al sendero más cercano y su id (para el color de la tierra pisada).</summary>
        static float DistSendero(float x, float z, out bool tallado)
        {
            float d = float.MaxValue;
            tallado = true;
            Vector2 p = new Vector2(x, z);
            foreach (Sendero s in Senderos)
            {
                for (int i = 0; i + 1 < s.P.Length; i++)
                {
                    if (s.Puentes.Contains(i)) continue;
                    float e = DistSegmento(p, new Vector2(s.P[i].x, s.P[i].z), new Vector2(s.P[i + 1].x, s.P[i + 1].z), out _) - s.Ancho;
                    if (e < d) { d = e; tallado = s.Tallar; }
                }
            }
            return d;
        }

        public static Color ColorSuelo(float x, float z, float h, Vector3 n, float luz)
        {
            float pend = Mathf.Acos(Mathf.Clamp01(n.y)) * Mathf.Rad2Deg;
            float r1 = Mathf.PerlinNoise(x * 0.06f + 100f, z * 0.06f), r2 = Mathf.PerlinNoise(x * 0.23f, z * 0.23f + 50f);
            Color c = Color.Lerp(MusgoHondo, Musgo, r1);
            c = Color.Lerp(c, MusgoClaro, S(0.55f, 1f, luz) * 0.55f * r2);
            // Hojarasca bajo los gigantes del bosque.
            if (z < 228f) c = Color.Lerp(c, Hojarasca, S(0.55f, 0.75f, r2) * (1f - luz) * 0.6f);
            // Pradera del Corazón y de los claros.
            if (z > 440f) c = Color.Lerp(c, Pradera, 0.55f + 0.3f * r1);
            // Fondo del cañón: musgo húmedo y piedra suelta.
            if (z > 228f && z < 440f)
            {
                c = Color.Lerp(c, RocaHumeda, S(0.6f, 0.8f, r2) * 0.35f);
                float cauce = Mathf.Abs(x - EjeCauce(z));
                float enCauce = (1f - S(2.2f, 4.2f, cauce)) * S(246f, 252f, z) * (1f - S(368f, 373f, z));
                c = Color.Lerp(c, Cauce, enCauce * 0.85f);
                c = Color.Lerp(c, Cauce, (1f - S(5f, 9f, D(x, z, Remanso))) * 0.8f);
                if (h < 8.6f && z > 362f) c = Color.Lerp(c, Cauce * 0.85f, 0.8f);
            }
            // Arroyo del bosque: piedras claras.
            if (z > 165f && z < 200f && x < 47f && Mathf.Abs(z - EjeArroyo(x)) < 3.2f) c = Color.Lerp(c, Piedra, 0.7f);
            // Cabecera: lecho de la balsa y la fuente.
            if (z > 398f && z < 436f && h > 38f && h < 52f)
            {
                c = Color.Lerp(c, Cauce, (1f - S(5.5f, 8f, D(x, z, CentroBalsa))) * 0.8f);
                c = Color.Lerp(c, Cauce, (1f - S(3.5f, 5f, D(x, z, Fuente))) * 0.8f);
            }
            // Sendero de tierra con bordes de musgo.
            float ds = DistSendero(x, z, out bool tallado);
            float pisado = (1f - S(-0.9f, 0.4f, ds + 0.35f * (r2 - 0.5f))) * (tallado ? 1f : 0f);
            c = Color.Lerp(c, Color.Lerp(Tierra, Hojarasca, r1 * 0.5f), pisado * 0.85f);
            // Roca en lo empinado (el sombreador añade estratos).
            c = Color.Lerp(c, RocaHumeda, S(38f, 52f, pend));
            return c;
        }

        static Vector3 Normal(float x, float z, float e)
        {
            float hx = Altura(x + e, z) - Altura(x - e, z), hz = Altura(x, z + e) - Altura(x, z - e);
            return new Vector3(-hx, 2f * e, -hz).normalized;
        }

        public static void Construir(Dictionary<string, Obra> zonas, Obra entorno)
        {
            int ci = Mathf.CeilToInt((X1 - X0) / Trozo), ck = Mathf.CeilToInt((Z1 - Z0) / Trozo);
            for (int i = 0; i < ci; i++)
                for (int k = 0; k < ck; k++)
                {
                    float x0 = X0 + i * Trozo, z0 = Z0 + k * Trozo;
                    float cx = x0 + Trozo * 0.5f, cz = z0 + Trozo * 0.5f;
                    // Resolución fina cerca de los senderos; gruesa en las laderas y los valles que solo se ven.
                    float dmin = float.MaxValue;
                    for (int a = 0; a <= 4; a++)
                        for (int b = 0; b <= 4; b++)
                            dmin = Mathf.Min(dmin, DistanciaSendero(x0 + a * 10f, z0 + b * 10f));
                    float paso = dmin < 22f ? 1.25f : 2.5f;
                    string zona = ZonaDe(Mathf.Clamp(cz, Z0, Z1));
                    Obra o = zonas.TryGetValue(zona, out Obra oz) ? oz : entorno;
                    Trozar(o, $"Terreno_{i:00}_{k:00}", x0, z0, paso);
                }
        }

        static void Trozar(Obra o, string nombre, float x0, float z0, float paso)
        {
            int n = Mathf.RoundToInt(Trozo / paso);
            int fila = n + 1;
            var v = new List<Vector3>(fila * fila + n * 8);
            var nor = new List<Vector3>(v.Capacity);
            var col = new List<Color>(v.Capacity);
            var u1 = new List<Vector4>(v.Capacity);
            var u2 = new List<Vector4>(v.Capacity);
            var t = new List<int>(n * n * 6 + n * 24);
            Vector3 origen = new Vector3(x0 + Trozo * 0.5f, 0f, z0 + Trozo * 0.5f);
            float[,] alt = new float[fila, fila];
            for (int a = 0; a <= n; a++)
                for (int b = 0; b <= n; b++)
                    alt[a, b] = Altura(x0 + a * paso, z0 + b * paso);
            float minY = float.MaxValue, maxY = float.MinValue;
            for (int b = 0; b <= n; b++)
                for (int a = 0; a <= n; a++)
                {
                    float x = x0 + a * paso, z = z0 + b * paso, h = alt[a, b];
                    minY = Mathf.Min(minY, h);
                    maxY = Mathf.Max(maxY, h);
                    Vector3 nn = Normal(x, z, paso * 0.5f);
                    float luz = LuzSol.En(x, z);
                    Color c = ColorSuelo(x, z, h, nn, luz);
                    c.a = luz;
                    v.Add(new Vector3(x, h, z) - origen);
                    nor.Add(nn);
                    col.Add(c);
                    u1.Add(new Vector4(0f, 0f, z > 440f ? 1f : 0f, 0f));
                    u2.Add(new Vector4(0, 0, 0, -1));
                }
            for (int b = 0; b < n; b++)
                for (int a = 0; a < n; a++)
                {
                    int i0 = b * fila + a, i1 = i0 + 1, i2 = i0 + fila, i3 = i2 + 1;
                    // Diagonal que sigue la forma (evita crestas falsas).
                    if (Mathf.Abs(alt[a, b] - alt[a + 1, b + 1]) < Mathf.Abs(alt[a + 1, b] - alt[a, b + 1]))
                    {
                        t.Add(i0); t.Add(i2); t.Add(i3);
                        t.Add(i0); t.Add(i3); t.Add(i1);
                    }
                    else
                    {
                        t.Add(i0); t.Add(i2); t.Add(i1);
                        t.Add(i1); t.Add(i2); t.Add(i3);
                    }
                }
            // Faldón hacia abajo en el borde: tapa las grietas entre trozos de distinta resolución.
            void Falda(int ia, int ib)
            {
                int k = v.Count;
                v.Add(v[ia] + Vector3.down * 1.5f); nor.Add(nor[ia]); col.Add(col[ia]); u1.Add(u1[ia]); u2.Add(u2[ia]);
                v.Add(v[ib] + Vector3.down * 1.5f); nor.Add(nor[ib]); col.Add(col[ib]); u1.Add(u1[ib]); u2.Add(u2[ib]);
                t.Add(ia); t.Add(ib); t.Add(k + 1);
                t.Add(ia); t.Add(k + 1); t.Add(k);
                t.Add(ia); t.Add(k + 1); t.Add(ib);
                t.Add(ia); t.Add(k); t.Add(k + 1);
            }
            for (int a = 0; a < n; a++)
            {
                Falda(a, a + 1);
                Falda(n * fila + a, n * fila + a + 1);
                Falda(a * fila, (a + 1) * fila);
                Falda(a * fila + n, (a + 1) * fila + n);
            }
            for (int i = 0; i < u1.Count; i++)
            {
                Vector4 q = u1[i];
                q.w = (v[i].y - minY) / Mathf.Max(0.01f, maxY - minY);
                u1[i] = q;
            }
            var mesh = new Mesh { name = nombre, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(v);
            mesh.SetNormals(nor);
            mesh.SetColors(col);
            mesh.SetUVs(1, u1);
            mesh.SetUVs(2, u2);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            o.Guardar(mesh);
            o.Triangulos += t.Count / 3;
            Obra.TriangulosTotales += t.Count / 3;

            var go = new GameObject(nombre);
            go.transform.SetParent(o.Grupo("Terreno"), false);
            go.transform.position = origen;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Obra.Materiales[MatJ.Suelo];
            r.shadowCastingMode = maxY - minY > 6f ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
        }
    }
}
