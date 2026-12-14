using System.Collections.Generic;
using HuellasDeLuz.Jardines;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static HuellasDeLuz.Jardines.MundoJardines;

namespace HuellasDeLuz.EditorTools.Jardines
{
    /// <summary>
    /// Atmósfera del Mundo 4: rayos de sol entre las copas (láminas cruzadas), niebla baja en capas, polen y motas en los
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
            return Objeto(o, grupo, nombre, m, mat ?? Obra.Materiales[MatJ.Rayo]);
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
            return Objeto(o, grupo, nombre, m, mat ?? Obra.Materiales[MatJ.Niebla]);
        }

        public static void Construir(Dictionary<string, Obra> z, Obra entorno)
        {
            // Rayos donde se abren las copas, siguiendo el sendero (Z1, Z2) y en los claros de los acertijos.
            int nr = 0;
            foreach (Sendero s in Senderos)
            {
                if (s.Id != "Principal" && s.Id != "Brote1" && s.Id != "Mirador" && s.Id != "Orilla" && s.Id != "Estanque") continue;
                for (int i = 0; i + 1 < s.P.Length; i++)
                {
                    Vector3 a = s.P[i], b = s.P[i + 1];
                    float largo = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
                    for (float d = 0f; d < largo; d += 9f)
                    {
                        Vector3 p = Vector3.Lerp(a, b, d / largo);
                        if (p.z > 228f) continue;
                        // A un lado del sendero, donde la copa deja pasar luz.
                        float lado = (nr % 2 == 0 ? 1f : -1f) * (3f + 4f * Mathf.PerlinNoise(p.x * 0.3f, p.z * 0.3f));
                        Vector3 q = p + Vector3.Cross(Vector3.up, (b - a).normalized) * lado;
                        q.y = Altura(q.x, q.z);
                        float luz = LuzSol.En(q.x, q.z);
                        if (luz < 0.42f || luz > 0.95f) continue;
                        if (Mathf.PerlinNoise(q.x * 0.11f + 7f, q.z * 0.11f) < 0.42f) continue;
                        Obra o = z[Terreno.ZonaDe(q.z)];
                        Rayo(o, "Atmosfera/Rayos", $"Rayo_{nr++:000}", q, 2.5f + 3.5f * Mathf.PerlinNoise(q.x, q.z), 55f, 0.7f + 0.5f * luz);
                    }
                }
            }
            // Rayos fijos en los claros y en el cañón.
            (Vector2 p, float ancho, float fuerza)[] fijos =
            {
                (Brote1, 7f, 1.1f), (Brote2 + new Vector2(-4f, 2f), 6f, 1f), (Brote3, 6f, 1f), (MuroRaices + new Vector2(0f, -6f), 5f, 0.9f),
                (new Vector2(-2f, 84f), 6f, 0.9f), (new Vector2(5f, 30f), 5f, 0.8f), (new Vector2(3f, -20f), 6f, 0.9f),
                (Remanso + new Vector2(4f, 6f), 7f, 0.8f), (new Vector2(4f, 300f), 8f, 0.7f), (new Vector2(-6f, 340f), 8f, 0.7f),
            };
            foreach (var f in fijos)
            {
                Obra o = z[Terreno.ZonaDe(f.p.y)];
                Rayo(o, "Atmosfera/Rayos", $"Rayo_Claro_{nr++:000}", Suelo(f.p), f.ancho, 60f, f.fuerza);
            }

            // Niebla baja: en lo hondo del bosque (lejos del sendero), en el fondo del cañón y en los valles.
            var capas = new (Vector2 p, float y, Vector2 tam, float fuerza)[]
            {
                (new Vector2(-38f, 20f), 2.5f, new Vector2(40f, 60f), 0.6f), (new Vector2(36f, 40f), 2.5f, new Vector2(40f, 60f), 0.6f),
                (new Vector2(-40f, 100f), 3f, new Vector2(40f, 50f), 0.55f), (new Vector2(30f, 100f), 3f, new Vector2(36f, 40f), 0.5f),
                (new Vector2(-20f, -60f), 3f, new Vector2(80f, 40f), 0.6f), (new Vector2(-45f, 175f), 2f, new Vector2(30f, 50f), 0.5f),
                (new Vector2(0f, 300f), 2.2f, new Vector2(30f, 70f), 0.45f), (new Vector2(-2f, 355f), 2.5f, new Vector2(30f, 40f), 0.5f),
            };
            foreach (var c in capas)
            {
                Obra o = z[Terreno.ZonaDe(c.p.y)];
                Capa(o, "Atmosfera/Niebla", $"Niebla_{c.p.x:0}_{c.p.y:0}", new Vector3(c.p.x, Natural(c.p.x, c.p.y) + c.y, c.p.y), c.tam, c.fuerza);
            }
            // Mares de niebla: el valle del mirador y el gran valle del norte (se ven desde arriba).
            Capa(z["Z2_Sendero"], "Atmosfera/Niebla", "Niebla_ValleMirador", new Vector3(95f, -22f, 168f), new Vector2(100f, 110f), 0.75f, Obra.Materiales[MatJ.Niebla]);
            Capa(entorno, "Atmosfera/Niebla", "Niebla_ValleNorte", new Vector3(0f, -50f, 760f), new Vector2(700f, 300f), 0.35f);
            Capa(entorno, "Atmosfera/Niebla", "Niebla_ValleNorte2", new Vector3(-100f, -36f, 980f), new Vector2(800f, 300f), 0.3f);

            // Polen y motas doradas en los claros con sol; motas verdes en el bosque hondo.
            Color oro = new Color(1f, 0.86f, 0.55f), perla = new Color(0.95f, 0.95f, 0.85f), verde = new Color(0.7f, 1f, 0.65f);
            var motas = new (string id, Vector2 p, Vector3 caja, Color a, Color b, float ritmo)[]
            {
                ("Motas_Llegada", Llegada + new Vector2(0, 10), new Vector3(30, 10, 40), oro, perla, 10),
                ("Motas_Bosque", new Vector2(0, 50), new Vector3(60, 14, 90), verde, oro, 14),
                ("Motas_Brote1", Brote1, new Vector3(20, 8, 20), oro, perla, 8),
                ("Motas_Sendero", new Vector2(0, 170), new Vector3(60, 12, 80), oro, perla, 14),
                ("Motas_Canon", new Vector2(0, 300), new Vector3(30, 20, 120), perla, verde, 12),
                ("Motas_Cabecera", new Vector2(5, 415), new Vector3(60, 20, 40), oro, perla, 10),
            };
            foreach (var m in motas)
            {
                Obra o = z[Terreno.ZonaDe(m.p.y)];
                Particulas(o.Grupo("Atmosfera/Motas"), m.id, Suelo(m.p) + Vector3.up * m.caja.y * 0.4f, m.caja, m.a, m.b, m.ritmo,
                    new Vector2(0.05f, 0.12f), new Vector2(9f, 15f), -0.004f, 200, MatParticula);
            }
            // Hojas que caen despacio con el viento (bosque y sendero).
            foreach (var h in new[] { (new Vector2(0, 20), 70f), (new Vector2(0, 100), 60f), (new Vector2(5, 160), 50f), (new Vector2(0, 270), 30f) })
            {
                Obra o = z[Terreno.ZonaDe(h.Item1.y)];
                ParticleSystem ps = Particulas(o.Grupo("Atmosfera/Hojas"), $"Hojas_{h.Item1.y:0}", Suelo(h.Item1) + Vector3.up * 22f, new Vector3(h.Item2, 6f, 70f),
                    C(0.62f, 0.66f, 0.25f), C(0.85f, 0.70f, 0.30f), 4f, new Vector2(0.10f, 0.18f), new Vector2(14f, 20f), 0.012f, 90, MatHojaCae, true, MallaHoja);
                var vel = ps.velocityOverLifetime;
                vel.enabled = true;
                vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
                vel.y = new ParticleSystem.MinMaxCurve(-0.6f, -0.3f);
                vel.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
            }

            Lejos(entorno);
        }

        // ------------------------------------------------------------------ paisaje lejano

        static float Montes(float x, float z)
        {
            float r = 0f, a = 1f, f = 0.0016f;
            for (int i = 0; i < 4; i++)
            {
                float n = Mathf.PerlinNoise(x * f + 31.7f * i, z * f + 11.3f * i);
                r += (1f - Mathf.Abs(n * 2f - 1f)) * a;
                a *= 0.5f;
                f *= 2.1f;
            }
            return r / 1.875f;
        }

        /// <summary>Eje del río del valle del norte.</summary>
        public static float Rio(float z) => 40f * Mathf.Sin(z * 0.009f + 0.6f) + 25f * Mathf.Sin(z * 0.021f);

        public static float AlturaLejos(float x, float z)
        {
            float cx = Mathf.Clamp(x, X0, X1), cz = Mathf.Clamp(z, Z0, Z1);
            float d = Vector2.Distance(new Vector2(x, z), new Vector2(cx, cz));
            float cerca = Natural(cx, cz);
            float base_;
            if (z > Z1) base_ = Mathf.Lerp(-66f, 40f, S(380f, 900f, z - Z1)) + 380f * S(500f, 1300f, z - Z1) * Montes(x, z);
            else base_ = 70f + 260f * S(200f, 900f, d) * Montes(x, z) + 40f * Montes(x * 2f, z * 2f);
            // El valle del norte se abre hacia los lados como un gran cuenco verde.
            if (z > 560f) base_ = Mathf.Lerp(base_, Mathf.Min(base_, -55f + 0.08f * Mathf.Abs(x)), (1f - S(250f, 700f, Mathf.Abs(x))) * (1f - S(300f, 800f, z - Z1)));
            // El valle del mirador sigue abierto hacia el este: una llanura verde que baja suave y, muy lejos, colinas.
            if (x > X1 - 10f)
            {
                float k = (1f - S(70f, 260f, Mathf.Abs(z - 170f))) * (1f - S(700f, 1500f, x - X1));
                base_ = Mathf.Lerp(base_, -26f + 0.02f * (x - X1) + 6f * Montes(x * 3f, z * 3f), k);
            }
            float h = Mathf.Lerp(cerca, base_, S(0f, 220f, d)) - 1.2f * (1f - S(0f, 30f, d));
            if (z > Z1) h -= 3f * (1f - S(6f, 16f, Mathf.Abs(x - Rio(z)))) * S(Z1, Z1 + 30f, z);
            return h;
        }

        static void Lejos(Obra o)
        {
            Material mat = Obra.Materiales[MatJ.Lejos];
            const float paso = 20f;
            float x0 = -1600f, x1 = 1600f, z0 = -1300f, z1 = 2300f;
            int bloques = 4;
            float anchoB = (x1 - x0) / bloques, largoB = (z1 - z0) / bloques;
            for (int bi = 0; bi < bloques; bi++)
                for (int bk = 0; bk < bloques; bk++)
                {
                    float bx = x0 + bi * anchoB, bz = z0 + bk * largoB;
                    int n = Mathf.RoundToInt(anchoB / paso), m = Mathf.RoundToInt(largoB / paso);
                    var v = new List<Vector3>();
                    var c = new List<Color>();
                    var u1 = new List<Vector4>();
                    var u2 = new List<Vector4>();
                    var t = new List<int>();
                    Vector3 org = new Vector3(bx + anchoB * 0.5f, 0, bz + largoB * 0.5f);
                    for (int k = 0; k <= m; k++)
                        for (int i = 0; i <= n; i++)
                        {
                            float x = bx + i * paso, z = bz + k * paso;
                            float h = AlturaLejos(x, z);
                            v.Add(new Vector3(x, h, z) - org);
                            float hx = AlturaLejos(x + 6f, z) - AlturaLejos(x - 6f, z), hz = AlturaLejos(x, z + 6f) - AlturaLejos(x, z - 6f);
                            float pend = Mathf.Sqrt(hx * hx + hz * hz) / 12f;
                            float rr = Mathf.PerlinNoise(x * 0.01f, z * 0.01f);
                            Color col = Color.Lerp(C(0.16f, 0.30f, 0.13f), C(0.24f, 0.40f, 0.16f), rr);
                            col = Color.Lerp(col, C(0.42f, 0.55f, 0.24f), S(180f, 320f, h) * 0.7f);
                            col = Color.Lerp(col, C(0.40f, 0.42f, 0.38f), S(0.9f, 1.6f, pend));
                            col.a = 1f;
                            c.Add(col);
                            u1.Add(Vector4.zero);
                            u2.Add(new Vector4(0, 0, 0, -1));
                        }
                    for (int k = 0; k < m; k++)
                        for (int i = 0; i < n; i++)
                        {
                            float x = bx + (i + 0.5f) * paso, z = bz + (k + 0.5f) * paso;
                            // Hueco donde está el mundo jugable (se solapa un poco por debajo del borde).
                            if (x > X0 + paso && x < X1 - paso && z > Z0 + paso && z < Z1 - paso) continue;
                            int a = k * (n + 1) + i, b = a + 1, d = a + n + 1, e = d + 1;
                            t.Add(a); t.Add(d); t.Add(e);
                            t.Add(a); t.Add(e); t.Add(b);
                        }
                    if (t.Count == 0) continue;
                    var mesh = new Mesh { name = $"Lejos_{bi}_{bk}", indexFormat = IndexFormat.UInt32 };
                    mesh.SetVertices(v);
                    mesh.SetColors(c);
                    mesh.SetUVs(1, u1);
                    mesh.SetUVs(2, u2);
                    mesh.SetTriangles(t, 0);
                    mesh.RecalculateNormals();
                    mesh.RecalculateBounds();
                    GameObject go = Objeto(o, "Lejos", mesh.name, mesh, mat);
                    go.transform.position = org;
                    o.Triangulos += t.Count / 3;
                }

            // Mar de copas en el valle del norte y en las laderas cercanas: bosquecillos con prados entre medias.
            var p = new Pieza("Copas_Lejanas", new Vector3(0, -60, 800)) { Sombras = false };
            Malla copa = p[MatJ.Copa];
            for (float x = -520f; x < 520f; x += 17f)
                for (float z = 596f; z < 1250f; z += 17f)
                {
                    float jx = Mathf.PerlinNoise(x * 0.3f, z * 0.3f) * 14f, jz = Mathf.PerlinNoise(z * 0.3f, x * 0.3f) * 14f;
                    float px = x + jx, pz = z + jz;
                    if (Mathf.Abs(px) < 145f && pz < Z1 - 2f) continue;
                    float bosquecillo = Mathf.PerlinNoise(px * 0.008f + 3f, pz * 0.008f);
                    if (bosquecillo < 0.42f) continue;                      // prados abiertos
                    if (Mathf.Abs(px - Rio(pz)) < 22f) continue;            // orillas del río
                    float h = AlturaLejos(px, pz);
                    if (h > 160f) continue;
                    float r = 6f + 7f * Mathf.PerlinNoise(px * 0.05f, pz * 0.05f);
                    copa.Col = Color.Lerp(C(0.20f, 0.38f, 0.16f), C(0.40f, 0.56f, 0.22f), Mathf.PerlinNoise(px * 0.02f, pz * 0.02f));
                    if (Mathf.PerlinNoise(px * 0.07f, pz * 0.07f) > 0.72f) copa.Col = C(0.84f, 0.80f, 0.90f);   // algún árbol de flor
                    copa.Luz = 1f;
                    copa.Bola(new Vector3(px, h + r * 0.9f, pz), new Vector3(r, r * 0.75f, r), 4, 7,
                        d => 0.85f + 0.25f * Mathf.PerlinNoise(d.x * 2f + px, d.z * 2f + pz));
                    Malla tronco = p[MatJ.Corteza];
                    tronco.Col = C(0.36f, 0.32f, 0.26f);
                    tronco.Tubo(new[] { new Vector3(px, h - 1f, pz), new Vector3(px, h + r * 0.5f, pz) }, new[] { r * 0.09f, r * 0.06f }, 4, false);
                }
            o.Cerrar(p, "Lejos");

            // El río del valle: serpentea hacia el norte, con reflejos del cielo.
            var rio = new List<Vector3>();
            var anchoRio = new List<float>();
            for (float z = 598f; z < 1300f; z += 8f)
            {
                float x = Rio(z);
                rio.Add(new Vector3(x, AlturaLejos(x, z) + 0.8f, z));
                anchoRio.Add(10f + 6f * Mathf.Sin(z * 0.013f));
            }
            for (int k = 1; k < rio.Count; k++) if (rio[k].y > rio[k - 1].y + 0.5f) rio[k] = new Vector3(rio[k].x, rio[k - 1].y + 0.5f, rio[k].z);
            Agua.Pieza(o, "Lejos", "Rio_Valle", Agua.Lamina("Rio_Valle", rio, anchoRio, rio[0], null, 2), rio[0], Obra.Materiales[MatJ.Agua]);

            // Cascadas lejanas en las montañas del norte.
            float[] xs = { -260f, -90f, 140f, 330f };
            int i2 = 0;
            foreach (float x in xs)
            {
                float zc = 1050f + 60f * Mathf.Sin(x);
                float hTop = AlturaLejos(x, zc);
                var pts = new List<Vector3>();
                var anch = new List<float>();
                for (int k = 0; k <= 12; k++)
                {
                    float t = k / 12f;
                    float zz = zc - t * 120f;
                    float hh = Mathf.Max(AlturaLejos(x, zz) + 3f, hTop - t * (hTop - AlturaLejos(x, zc - 120f)));
                    pts.Add(new Vector3(x, hh, zz));
                    anch.Add(Mathf.Lerp(6f, 14f, t));
                }
                Vector3 org = pts[0];
                Agua.Pieza(o, "Lejos", $"Cascada_Lejana_{i2++}", Agua.Lamina($"Cascada_Lejana_{i2}", pts, anch, org, Vector3.right, 1), org, Obra.Materiales[MatJ.Cascada]);
            }
        }
    }
}
