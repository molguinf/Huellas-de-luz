using System.Collections.Generic;
using HuellasDeLuz.Reino;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static HuellasDeLuz.Reino.MundoReino;

namespace HuellasDeLuz.EditorTools.Reino
{
    /// <summary>
    /// Atmósfera del Mundo 6: rayos de sol entre las copas (láminas cruzadas), niebla baja en capas, polen y motas en los
    /// claros, hojas que caen, bruma al pie de las cascadas y el paisaje lejano (montañas, valle del norte con su mar
    /// de copas y cascadas lejanas). Todo barato: láminas aditivas y pocas partículas por sistema.
    /// </summary>
    public static class Ambiente
    {
        public static Material MatParticula, MatHojaCae;
        public static Mesh MallaHoja;

        static Color C(float r, float g, float b) => Terreno.C(r, g, b);

        // ------------------------------------------------------------------ partículas

        public static ParticleSystem Particulas(Transform padre, string nombre, Vector3 pos, Vector3 caja, Color a, Color b,
            float ritmo, Vector2 tam, Vector2 vida, float gravedad, int max, Material mat, bool activo = true, Mesh malla = null)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = true;
            main.loop = true;
            main.prewarm = true;
            main.duration = 10f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(vida.x, vida.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(tam.x, tam.y);
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = gravedad;
            main.maxParticles = max;
            if (malla != null)
            {
                main.startRotation3D = true;
                main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                var rot = ps.rotationOverLifetime;
                rot.enabled = true;
                rot.separateAxes = true;
                rot.x = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);
                rot.y = new ParticleSystem.MinMaxCurve(-1f, 1f);
                rot.z = new ParticleSystem.MinMaxCurve(-2f, 2f);
            }
            var em = ps.emission;
            em.rateOverTime = ritmo;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = caja;
            var ruido = ps.noise;
            ruido.enabled = true;
            ruido.strength = malla != null ? 0.6f : 0.25f;
            ruido.frequency = 0.2f;
            ruido.quality = ParticleSystemNoiseQuality.Low;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            if (malla != null)
            {
                r.renderMode = ParticleSystemRenderMode.Mesh;
                r.mesh = malla;
                r.alignment = ParticleSystemRenderSpace.World;
            }
            else
                r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.maxParticleSize = 0.5f;
            go.SetActive(activo);
            return ps;
        }

        /// <summary>Bruma al pie de una cascada.</summary>
        public static ParticleSystem Espuma(Obra o, string grupo, Vector3 pos, float radio, float fuerza, string nombre = "Bruma", bool activo = true)
        {
            ParticleSystem ps = Particulas(o.Grupo(grupo), nombre, pos, new Vector3(radio, 0.6f, radio),
                new Color(0.55f, 0.60f, 0.58f, 0.22f), new Color(0.70f, 0.74f, 0.70f, 0.3f), 14f * fuerza, new Vector2(1.2f, 2.8f) * Mathf.Sqrt(fuerza),
                new Vector2(2f, 3.5f), -0.02f, (int)(90 * fuerza), MatParticula, activo);
            var main = ps.main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Hemisphere;
            sh.radius = radio * 0.5f;
            sh.scale = Vector3.one;
            var tamVida = ps.sizeOverLifetime;
            tamVida.enabled = true;
            tamVida.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 1.6f));
            return ps;
        }

        // ------------------------------------------------------------------ rayos y niebla

        static Mesh Lamina(string nombre, Vector3 desde, Vector3 hasta, float ancho, Vector3 lado, Color c)
        {
            var m = new Mesh { name = nombre };
            Vector3 l = lado.normalized * ancho * 0.5f;
            Vector3 l2 = Vector3.Cross(lado, (hasta - desde)).normalized * ancho * 0.5f;
            m.vertices = new[] { desde - l, desde + l, hasta + l, hasta - l, desde - l2, desde + l2, hasta + l2, hasta - l2 };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1), new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            m.colors = new[] { c, c, c, c, c, c, c, c };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7 };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        static GameObject Objeto(Obra o, string grupo, string nombre, Mesh mesh, Material mat)
        {
            o.Guardar(mesh);
            var go = new GameObject(nombre);
            go.transform.SetParent(o.Grupo(grupo), false);
            go.transform.position = Vector3.zero;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go;
        }

        /// <summary>Rayo de sol que baja en la dirección de la luz hasta <paramref name="suelo"/>.</summary>
        public static GameObject Rayo(Obra o, string grupo, string nombre, Vector3 suelo, float ancho, float largo, float fuerza = 1f, Material mat = null)
        {
            Vector3 arriba = suelo + LuzSol.HaciaLaLuz * largo;
            Vector3 lado = Vector3.Cross(LuzSol.HaciaLaLuz, Vector3.up);
            Mesh m = Lamina(nombre, suelo - LuzSol.HaciaLaLuz * 2f - Vector3.zero, arriba, ancho, lado, new Color(1, 1, 1, fuerza));
            return Objeto(o, grupo, nombre, m, mat ?? Obra.Materiales[MatR.Rayo]);
        }

        static GameObject Capa(Obra o, string grupo, string nombre, Vector3 centro, Vector2 tam, float fuerza, Material mat = null)
        {
            var m = new Mesh { name = nombre };
            const int n = 4;
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var c = new List<Color>();
            var t = new List<int>();
            for (int i = 0; i <= n; i++)
                for (int k = 0; k <= n; k++)
                {
                    v.Add(centro + new Vector3((i / (float)n - 0.5f) * tam.x, 0f, (k / (float)n - 0.5f) * tam.y));
                    uv.Add(new Vector2(i / (float)n, k / (float)n));
                    c.Add(new Color(1, 1, 1, fuerza));
                }
            for (int i = 0; i < n; i++)
                for (int k = 0; k < n; k++)
                {
                    int a = i * (n + 1) + k, b = a + 1, d = a + n + 1, e = d + 1;
                    t.Add(a); t.Add(b); t.Add(e);
                    t.Add(a); t.Add(e); t.Add(d);
                }
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetColors(c);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return Objeto(o, grupo, nombre, m, mat ?? Obra.Materiales[MatR.Niebla]);
        }

        // ------------------------------------------------------------------ nubes

        /// <summary>Lámina grande del mar de nubes (rejilla n×n; el sombreador trabaja en coordenadas del mundo).</summary>
        static GameObject Mar(Obra o, string nombre, Vector3 centro, Vector2 tam, float densidad, Color tinte, int n = 12)
        {
            var m = new Mesh { name = nombre };
            var v = new List<Vector3>();
            var c = new List<Color>();
            var t = new List<int>();
            for (int i = 0; i <= n; i++)
                for (int k = 0; k <= n; k++)
                {
                    float u = i / (float)n - 0.5f, w = k / (float)n - 0.5f;
                    v.Add(new Vector3(u * tam.x, 0f, w * tam.y));
                    // Se funde en los bordes de la lámina.
                    float borde = Mathf.Clamp01((0.5f - Mathf.Max(Mathf.Abs(u), Mathf.Abs(w))) * 8f);
                    Color col = tinte;
                    col.a = densidad * borde;
                    c.Add(col);
                }
            for (int i = 0; i < n; i++)
                for (int k = 0; k < n; k++)
                {
                    int a = i * (n + 1) + k, b = a + 1, d = a + n + 1, e = d + 1;
                    t.Add(a); t.Add(b); t.Add(e);
                    t.Add(a); t.Add(e); t.Add(d);
                }
            m.SetVertices(v);
            m.SetColors(c);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.bounds = new Bounds(Vector3.zero, new Vector3(tam.x, 40f, tam.y));
            GameObject go = Objeto(o, "Atmosfera/Nubes", nombre, m, Obra.Materiales[MatR.MarNube]);
            go.transform.position = centro;
            return go;
        }

        /// <summary>Cúmulo: racimo de esferas blandas, más ancho que alto, con la base plana.</summary>
        public static void Cumulo(Malla m, Vector3 c, float tam, int semilla, Color tinte, float densidad = 1f)
        {
            var azar = new System.Random(semilla);
            float A() => (float)azar.NextDouble();
            m.Col = new Color(tinte.r, tinte.g, tinte.b, densidad);
            int n = 4 + (int)(A() * 5);
            for (int i = 0; i < n; i++)
            {
                float ang = A() * Mathf.PI * 2f, dist = A() * tam * 1.1f;
                float r = tam * (0.45f + 0.45f * A()) * (1f - dist / (tam * 2.4f));
                Vector3 p = c + new Vector3(Mathf.Cos(ang) * dist * 1.4f, r * 0.35f + A() * tam * 0.25f, Mathf.Sin(ang) * dist * 0.8f);
                m.Bola(p, new Vector3(r * 1.25f, r * 0.85f, r), 5, 9, d => d.y < -0.35f ? 0.55f + 0.45f * (1f + d.y) : 1f);
            }
            // Corona alta (el sol la dora).
            m.Bola(c + Vector3.up * tam * 0.75f, new Vector3(tam * 0.7f, tam * 0.55f, tam * 0.6f), 5, 9);
        }

        static void Nubes(Obra entorno, Dictionary<string, Obra> z)
        {
            // El mar de nubes: tres capas que tapan el vacío, más densas cuanto más abajo.
            Mar(entorno, "MarDeNubes_Alto", new Vector3(0f, CotaNubes, 600f), new Vector2(5200f, 5200f), 0.85f, Color.white);
            Mar(entorno, "MarDeNubes_Medio", new Vector3(0f, CotaNubes - 9f, 600f), new Vector2(5200f, 5200f), 1f, new Color(1f, 0.95f, 0.95f));
            Mar(entorno, "MarDeNubes_Hondo", new Vector3(0f, CotaNubes - 22f, 600f), new Vector2(5200f, 5200f), 1f, new Color(0.95f, 0.9f, 1f));

            // Cúmulos: algunos cerca del puente (bajo el tablero), grandes bancos en el horizonte.
            var cerca = new (Vector3 p, float tam)[]
            {
                (new Vector3(-70f, 14f, 40f), 16f), (new Vector3(80f, 18f, 95f), 20f), (new Vector3(-95f, 22f, 150f), 22f),
                (new Vector3(60f, 10f, 200f), 14f), (new Vector3(-48f, 6f, 230f), 12f), (new Vector3(120f, 26f, 30f), 26f),
                (new Vector3(-150f, 30f, 260f), 28f), (new Vector3(170f, 20f, 520f), 30f), (new Vector3(-160f, 16f, 700f), 30f),
                (new Vector3(180f, 24f, 780f), 26f), (new Vector3(-30f, 8f, 660f), 9f), (new Vector3(40f, 8f, 664f), 10f),
                (new Vector3(-200f, 34f, 960f), 34f), (new Vector3(210f, 30f, 1040f), 34f), (new Vector3(0f, 10f, -90f), 18f),
            };
            int k = 0;
            var p1 = new Pieza("Cumulos_Cerca", new Vector3(0f, 20f, 400f)) { Sombras = false };
            foreach (var c in cerca)
                Cumulo(p1[MatR.Nube], c.p, c.tam, 100 + k++, Color.Lerp(Color.white, new Color(1f, 0.92f, 0.9f), (k % 3) * 0.4f));
            entorno.Cerrar(p1, "Atmosfera/Nubes");
            var p2 = new Pieza("Cumulos_Horizonte", new Vector3(0f, 40f, 800f)) { Sombras = false };
            var azar = new System.Random(77);
            for (int i = 0; i < 34; i++)
            {
                float ang = (float)azar.NextDouble() * Mathf.PI * 2f;
                float dist = 650f + (float)azar.NextDouble() * 900f;
                Vector3 c = new Vector3(Mathf.Cos(ang) * dist * 1.2f, -10f + (float)azar.NextDouble() * 60f, 520f + Mathf.Sin(ang) * dist);
                // Delante del sol, se abre un pasillo: el santuario y el amanecer se ven limpios.
                if (Mathf.Abs(c.x) < 260f && c.z > 900f) continue;
                Cumulo(p2[MatR.Nube], c, 50f + (float)azar.NextDouble() * 70f, 300 + i, Color.Lerp(Color.white, new Color(1f, 0.9f, 0.92f), (float)azar.NextDouble() * 0.6f));
            }
            // Dos cúmulos que enmarcan el santuario.
            Cumulo(p2[MatR.Nube], MundoReino.Santuario + new Vector3(-260f, -50f, -60f), 90f, 901, new Color(1f, 0.94f, 0.9f));
            Cumulo(p2[MatR.Nube], MundoReino.Santuario + new Vector3(280f, -40f, -40f), 100f, 902, new Color(1f, 0.92f, 0.94f));
            entorno.Cerrar(p2, "Atmosfera/Nubes");
        }

        // ------------------------------------------------------------------ islas lejanas

        static void Islas(Obra o)
        {
            var azar = new System.Random(5);
            float A() => (float)azar.NextDouble();
            var islas = new (Vector3 p, float r)[]
            {
                (new Vector3(-260f, 30f, 120f), 34f), (new Vector3(300f, 40f, 260f), 46f), (new Vector3(-340f, 55f, 520f), 60f),
                (new Vector3(360f, 35f, 640f), 52f), (new Vector3(-300f, 20f, 860f), 40f), (new Vector3(320f, 50f, 980f), 55f),
                (new Vector3(-520f, 70f, 1250f), 80f), (new Vector3(560f, 60f, 1300f), 85f), (new Vector3(-180f, 25f, -160f), 30f),
                (new Vector3(220f, 45f, -120f), 38f), (new Vector3(-120f, 15f, 1180f), 28f), (new Vector3(150f, 22f, 1220f), 30f),
            };
            int n = 0;
            foreach (var isla in islas)
            {
                var p = new Pieza($"Isla_Lejana_{n++}", isla.p) { Sombras = false };
                Malla m = p[MatR.Lejos];
                float r = isla.r;
                // Peñón: arriba hierba dorada, los lados marfil, abajo lavanda que se pierde en las nubes.
                m.Col = C(0.88f, 0.80f, 0.72f);
                m.Bola(isla.p + Vector3.down * r * 0.25f, new Vector3(r, r * 1.3f, r * 0.85f), 7, 14,
                    d => d.y > 0.1f ? 0.32f + 0.05f * Mathf.PerlinNoise(d.x * 4f, d.z * 4f) : 1f + 0.2f * Mathf.PerlinNoise(d.x * 3f + n, d.z * 3f) + (d.y < -0.5f ? -0.3f * (d.y + 0.5f) : 0f));
                m.Col = C(0.62f, 0.74f, 0.42f);
                m.Bola(isla.p + Vector3.up * r * 0.08f, new Vector3(r * 1.02f, r * 0.16f, r * 0.87f), 3, 14);
                // Árboles en flor (copas redondas) y, a veces, un templete blanco.
                int arboles = 3 + (int)(A() * 6);
                for (int i = 0; i < arboles; i++)
                {
                    float a = A() * Mathf.PI * 2f, d = A() * r * 0.7f;
                    Vector3 b = isla.p + new Vector3(Mathf.Cos(a) * d, r * 0.2f, Mathf.Sin(a) * d * 0.8f);
                    float h = r * (0.18f + 0.12f * A());
                    m.Col = C(0.55f, 0.42f, 0.36f);
                    m.Caja(b + Vector3.up * h * 0.4f, new Vector3(h * 0.08f, h * 0.8f, h * 0.08f));
                    m.Col = A() < 0.5f ? C(0.98f, 0.84f, 0.88f) : C(0.96f, 0.94f, 0.86f);
                    m.Bola(b + Vector3.up * h * 0.95f, new Vector3(h * 0.55f, h * 0.42f, h * 0.55f), 4, 8);
                }
                if (n % 3 == 1)
                {
                    Malla piedra = p[MatR.Piedra];
                    Vector3 b = isla.p + Vector3.up * r * 0.18f;
                    for (int c = 0; c < 6; c++)
                    {
                        float a = c * Mathf.PI / 3f;
                        piedra.Col = Arquitectura.Perla;
                        piedra.Caja(b + new Vector3(Mathf.Cos(a) * r * 0.12f, r * 0.1f, Mathf.Sin(a) * r * 0.12f), new Vector3(r * 0.02f, r * 0.2f, r * 0.02f));
                    }
                    piedra.Bola(b + Vector3.up * r * 0.22f, new Vector3(r * 0.15f, r * 0.1f, r * 0.15f), 4, 10, d => d.y < 0f ? 0.05f : 1f);
                }
                // Una caída de agua del borde, a veces.
                if (n % 2 == 0)
                {
                    Malla agua = p[MatR.Cascada];
                    Vector3 l = isla.p + new Vector3(r * 0.85f, r * 0.05f, 0f);
                    agua.Col = Color.white;
                    agua.Quad(l + new Vector3(0, 0, -r * 0.06f), l + new Vector3(0, 0, r * 0.06f), l + new Vector3(r * 0.08f, -r * 1.4f, r * 0.12f), l + new Vector3(r * 0.08f, -r * 1.4f, -r * 0.12f), Vector3.right);
                }
                o.Cerrar(p, "Lejos");
            }
        }

        // ------------------------------------------------------------------ luz y partículas

        public static void Construir(Dictionary<string, Obra> z, Obra entorno)
        {
            Nubes(entorno, z);
            Islas(entorno);

            // Rayos de sol: a contraluz sobre el puente, en las praderas, el jardín y el prado.
            int nr = 0;
            var rayos = new (Vector2 p, float ancho, float fuerza)[]
            {
                (new Vector2(-14f, 60f), 8f, 0.7f), (new Vector2(16f, 140f), 9f, 0.7f), (new Vector2(-18f, 210f), 8f, 0.7f),
                (new Vector2(-30f, 330f), 10f, 0.8f), (new Vector2(40f, 390f), 10f, 0.8f), (new Vector2(10f, 300f), 8f, 0.7f),
                (new Vector2(20f, 560f), 7f, 0.8f), (new Vector2(-40f, 600f), 8f, 0.7f),
                (new Vector2(-6f, 742f), 9f, 0.9f), (new Vector2(18f, 760f), 7f, 0.8f),
                (new Vector2(-30f, 920f), 12f, 0.7f), (new Vector2(36f, 960f), 12f, 0.7f),
            };
            foreach (var r in rayos)
            {
                Obra o = z[Terreno.ZonaDe(r.p.y)];
                Vector3 pie = Suelo(r.p);
                if (pie.y < 10f) pie.y = CotaPuente - 10f;
                Rayo(o, "Atmosfera/Rayos", $"Rayo_{nr++:00}", pie, r.ancho, 80f, r.fuerza);
            }

            // Motas doradas y perla que flotan; pétalos que vuelan con el viento.
            Color oro = new Color(1f, 0.86f, 0.58f), perla = new Color(1f, 0.96f, 0.9f), rosa = new Color(1f, 0.84f, 0.88f), celeste = new Color(0.82f, 0.9f, 1f);
            var motas = new (string id, Vector2 p, Vector3 caja, Color a, Color b, float ritmo)[]
            {
                ("Motas_Llegada", Llegada, new Vector3(30, 8, 30), oro, perla, 8),
                ("Motas_Puente", new Vector2(0, 126), new Vector3(30, 14, 260), oro, perla, 22),
                ("Motas_Praderas", new Vector2(0, 360), new Vector3(150, 12, 180), oro, celeste, 22),
                ("Motas_Valle", new Vector2(0, 575), new Vector3(80, 18, 150), perla, celeste, 16),
                ("Motas_Jardin", new Vector2(0, 738), new Vector3(90, 14, 100), oro, rosa, 14),
                ("Motas_Prado", new Vector2(0, 940), new Vector3(200, 12, 220), oro, perla, 22),
            };
            foreach (var m in motas)
            {
                Obra o = z[Terreno.ZonaDe(m.p.y)];
                Particulas(o.Grupo("Atmosfera/Motas"), m.id, Suelo(m.p) + Vector3.up * m.caja.y * 0.45f, m.caja, m.a, m.b, m.ritmo,
                    new Vector2(0.05f, 0.13f), new Vector2(10f, 16f), -0.004f, 260, MatParticula);
            }
            foreach (var h in new[] { (new Vector2(0, 360), 140f, 160f, 5f), (new Vector2(0, 940), 180f, 200f, 6f), (new Vector2(0, 575), 70f, 120f, 3f) })
            {
                Obra o = z[Terreno.ZonaDe(h.Item1.y)];
                ParticleSystem ps = Particulas(o.Grupo("Atmosfera/Petalos"), $"Petalos_{h.Item1.y:0}", Suelo(h.Item1) + Vector3.up * 10f, new Vector3(h.Item2, 5f, h.Item3),
                    C(1f, 0.86f, 0.9f), C(1f, 0.97f, 0.92f), h.Item4, new Vector2(0.07f, 0.12f), new Vector2(14f, 20f), 0.01f, 120, MatHojaCae, true, MallaHoja);
                var vel = ps.velocityOverLifetime;
                vel.enabled = true;
                vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
                vel.y = new ParticleSystem.MinMaxCurve(-0.4f, -0.15f);
                vel.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.0f);
            }
        }
    }
}
