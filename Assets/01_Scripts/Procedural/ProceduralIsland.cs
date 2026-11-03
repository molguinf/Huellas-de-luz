using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HuellasDeLuz.Procedural
{
    /// <summary>
    /// Isla flotante generada a partir de parámetros y semilla (GDD §9.4): contorno irregular, superficie
    /// transitable con relieve, acantilado estratificado y base rocosa con vetas luminosas.
    /// La escena solo guarda los parámetros; la malla se reconstruye idéntica al cargar.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class ProceduralIsland : MonoBehaviour
    {
        [Serializable]
        public struct Mound
        {
            public Vector2 center;
            public float radius;
            public float height;
        }

        [Serializable]
        public struct Flat
        {
            public Vector2 center;
            public float radius;
            public float height;
        }

        [Serializable]
        public class Path
        {
            public Vector2[] points;
            public float width = 3f;
        }

        [Header("Forma")]
        public int seed = 1;
        public float radius = 30f;
        [Range(0f, 0.5f)] public float irregularity = 0.2f;
        public float depth = 40f;
        public float topNoise = 0.7f;
        [Tooltip("Distancia aproximada entre vértices: menor es más detallado.")]
        public float resolution = 2.4f;
        public bool walkable = true;

        [Header("Relieve diseñado a mano")]
        public List<Mound> mounds = new List<Mound>();
        public List<Flat> flats = new List<Flat>();
        public List<Path> paths = new List<Path>();

        [Header("Color")]
        public Color ground = new Color(0.27f, 0.34f, 0.2f);
        public Color groundAlt = new Color(0.36f, 0.34f, 0.22f);
        public Color path = new Color(0.6f, 0.56f, 0.46f);
        public Color cliff = new Color(0.33f, 0.31f, 0.33f);
        public Color underside = new Color(0.14f, 0.14f, 0.19f);
        public Color vein = new Color(0.4f, 0.72f, 0.95f);

        Mesh mesh;
        float offsetX, offsetZ;

        void OnEnable() => Generate();

        void OnDestroy()
        {
            if (mesh == null)
                return;
            if (Application.isPlaying)
                Destroy(mesh);
            else
                DestroyImmediate(mesh);
        }

        void PrepareNoise()
        {
            var random = new System.Random(seed);
            offsetX = (float)random.NextDouble() * 900f;
            offsetZ = (float)random.NextDouble() * 900f;
        }

        float Outline(float angle)
        {
            float a = Mathf.PerlinNoise(offsetX + Mathf.Cos(angle) * 1.3f + 3f, offsetZ + Mathf.Sin(angle) * 1.3f + 3f) - 0.5f;
            float b = Mathf.PerlinNoise(offsetZ + Mathf.Cos(angle) * 3.2f + 7f, offsetX + Mathf.Sin(angle) * 3.2f + 7f) - 0.5f;
            return radius * (1f + (a * 1.6f + b * 0.7f) * irregularity * 2f);
        }

        /// <summary>Altura local de la superficie en (x, z). Determinista: sirve para colocar objetos.</summary>
        public float Height(float x, float z)
        {
            if (offsetX == 0f)
                PrepareNoise();
            float h = (Mathf.PerlinNoise(offsetX + x * 0.045f, offsetZ + z * 0.045f) - 0.5f) * 2f * topNoise
                      + (Mathf.PerlinNoise(offsetZ + x * 0.16f, offsetX + z * 0.16f) - 0.5f) * 0.5f * topNoise;

            foreach (Mound m in mounds)
            {
                float d = Vector2.Distance(new Vector2(x, z), m.center) / m.radius;
                if (d < 1f)
                    h += m.height * Mathf.SmoothStep(1f, 0f, d);
            }
            foreach (Flat f in flats)
            {
                float d = Vector2.Distance(new Vector2(x, z), f.center);
                float k = 1f - Mathf.SmoothStep(0f, 1f, (d - f.radius) / 3.5f);
                h = Mathf.Lerp(h, f.height, Mathf.Clamp01(k));
            }
            return h;
        }

        /// <summary>Distancia al camino más cercano en unidades de su anchura (menor que 1: sobre el camino).</summary>
        public float PathFactor(float x, float z)
        {
            float best = float.MaxValue;
            var p = new Vector2(x, z);
            foreach (Path route in paths)
            {
                if (route.points == null)
                    continue;
                for (int i = 0; i + 1 < route.points.Length; i++)
                {
                    Vector2 a = route.points[i], ab = route.points[i + 1] - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 0.0001f));
                    best = Mathf.Min(best, Vector2.Distance(p, a + ab * t) / (route.width * 0.5f));
                }
            }
            return best;
        }

        /// <summary>Punto del borde real de la isla en una dirección (mundo). Sirve para conectar salientes y puentes.</summary>
        public Vector3 EdgePoint(Vector3 direction)
        {
            if (offsetX == 0f)
                PrepareNoise();
            direction.y = 0f;
            direction.Normalize();
            float r = Outline(Mathf.Atan2(direction.z, direction.x));
            Vector3 local = direction * r;
            return transform.position + new Vector3(local.x, Height(local.x * 0.9f, local.z * 0.9f), local.z);
        }

        /// <summary>Indica si un punto local cae sobre la isla con margen hasta el borde.</summary>
        public bool Inside(float x, float z, float margin = 1.5f)
        {
            if (offsetX == 0f)
                PrepareNoise();
            float angle = Mathf.Atan2(z, x);
            return new Vector2(x, z).magnitude < Outline(angle) - margin;
        }

        public void Generate()
        {
            PrepareNoise();
            var vertices = new List<Vector3>();
            var colors = new List<Color>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            int segments = Mathf.Clamp(Mathf.RoundToInt(radius * 6.28f / resolution), 12, 160);
            int rings = Mathf.Clamp(Mathf.RoundToInt(radius / resolution), 3, 44);
            int sideRings = Mathf.Clamp(Mathf.RoundToInt(depth / (resolution * 1.5f)), 5, 22);

            var outline = new float[segments];
            for (int s = 0; s < segments; s++)
                outline[s] = Outline(s / (float)segments * Mathf.PI * 2f);

            Vector3 Top(int ring, int s)
            {
                float f = ring / (float)rings;
                float angle = (s % segments) / (float)segments * Mathf.PI * 2f + (ring % 2) * (Mathf.PI / segments);
                float r = outline[s % segments] * f;
                float x = Mathf.Cos(angle) * r, z = Mathf.Sin(angle) * r;
                float rim = Mathf.SmoothStep(0f, 1f, (f - 0.93f) / 0.07f);
                return new Vector3(x, Height(x, z) - rim * 0.5f, z);
            }

            Vector3 Side(int ring, int s)
            {
                float t = ring / (float)sideRings;
                float angle = (s % segments) / (float)segments * Mathf.PI * 2f;
                float n = Mathf.PerlinNoise(offsetX + Mathf.Cos(angle) * 2.4f + t * 3f, offsetZ + Mathf.Sin(angle) * 2.4f - t * 3f);
                float n2 = Mathf.PerlinNoise(offsetZ + s * 0.31f, offsetX + ring * 0.77f);
                float shrink = Mathf.Lerp(1.03f, 0.06f, Mathf.Pow(t, 0.72f)) * (0.72f + n * 0.56f);
                float r = outline[s % segments] * shrink;
                float y = -depth * t * (0.72f + n2 * 0.56f) - 0.4f;
                float x = Mathf.Cos(angle) * r, z = Mathf.Sin(angle) * r;
                return new Vector3(x, Mathf.Min(y, Height(x, z) - 0.8f), z);
            }

            // Superficie.
            Vector3 center = new Vector3(0f, Height(0f, 0f), 0f);
            for (int s = 0; s < segments; s++)
                Tri(vertices, colors, uvs, triangles, center, Top(1, s + 1), Top(1, s), true);
            for (int r = 1; r < rings; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    Vector3 a = Top(r, s), b = Top(r, s + 1), c = Top(r + 1, s), d = Top(r + 1, s + 1);
                    Tri(vertices, colors, uvs, triangles, a, b, c, true);
                    Tri(vertices, colors, uvs, triangles, b, d, c, true);
                }
            }

            // Acantilado y base: une el borde superior con los anillos inferiores.
            for (int s = 0; s < segments; s++)
            {
                Vector3 a = Top(rings, s), b = Top(rings, s + 1), c = Side(1, s), d = Side(1, s + 1);
                Tri(vertices, colors, uvs, triangles, a, b, c, false);
                Tri(vertices, colors, uvs, triangles, b, d, c, false);
            }
            for (int r = 1; r < sideRings; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    Vector3 a = Side(r, s), b = Side(r, s + 1), c = Side(r + 1, s), d = Side(r + 1, s + 1);
                    Tri(vertices, colors, uvs, triangles, a, b, c, false);
                    Tri(vertices, colors, uvs, triangles, b, d, c, false);
                }
            }

            if (mesh == null)
            {
                mesh = new Mesh { name = "Isla_" + name, hideFlags = HideFlags.DontSave, indexFormat = IndexFormat.UInt32 };
            }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = mesh;

            if (walkable)
            {
                var collider = GetComponent<MeshCollider>();
                if (collider == null)
                    collider = gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = null;
                collider.sharedMesh = mesh;
            }
        }

        void Tri(List<Vector3> v, List<Color> c, List<Vector2> u, List<int> t, Vector3 a, Vector3 b, Vector3 d, bool top)
        {
            // El orden de los vértices depende de la dirección del anillo; se corrige con la normal esperada.
            Vector3 n = Vector3.Cross(b - a, d - a);
            Vector3 mid = (a + b + d) / 3f;
            bool flip = top ? n.y < 0f : Vector3.Dot(n, new Vector3(mid.x, 0f, mid.z)) < 0f;
            if (flip)
            {
                (b, d) = (d, b);
                n = -n;
            }

            float slope = n.normalized.y;
            Color color;
            float glow = 0f;
            if (top && slope > 0.72f)
            {
                float k = Mathf.PerlinNoise(offsetX + mid.x * 0.09f, offsetZ + mid.z * 0.09f);
                color = Color.Lerp(ground, groundAlt, Mathf.SmoothStep(0.35f, 0.7f, k));
                float p = PathFactor(mid.x, mid.z);
                float edge = Mathf.PerlinNoise(mid.x * 0.5f, mid.z * 0.5f) * 0.5f;
                if (p < 1f + edge)
                    color = Color.Lerp(path, color, Mathf.SmoothStep(0.55f, 1f + edge, p));
            }
            else
            {
                // Estratos horizontales de roca que oscurecen hacia abajo.
                float strata = Mathf.PerlinNoise(mid.y * 0.42f + offsetX, 3.1f);
                float below = Mathf.Clamp01(-mid.y / Mathf.Max(depth * 0.6f, 1f));
                color = Color.Lerp(cliff, underside, below) * (0.78f + strata * 0.5f);
                color.a = 1f;
                if (!top && mid.y < -2f)
                {
                    float veins = Mathf.PerlinNoise(offsetZ + mid.x * 0.12f + mid.y * 0.1f, offsetX + mid.z * 0.12f);
                    if (veins > 0.76f && Vector3.Cross(b - a, d - a).magnitude < 14f)
                    {
                        color = vein;
                        glow = 0.8f;
                    }
                }
            }

            int i = v.Count;
            v.Add(a);
            v.Add(b);
            v.Add(d);
            c.Add(color);
            c.Add(color);
            c.Add(color);
            var uv = new Vector2(glow, 0f);
            u.Add(uv);
            u.Add(uv);
            u.Add(uv);
            t.Add(i);
            t.Add(i + 1);
            t.Add(i + 2);
        }
    }
}
