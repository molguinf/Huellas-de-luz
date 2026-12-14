using System;
using System.Collections.Generic;
using HuellasDeLuz.EditorTools.Reino;
using HuellasDeLuz.Intro;
using UnityEngine;
using UnityEngine.Rendering;
using Random = System.Random;

namespace HuellasDeLuz.EditorTools.Intro
{
    /// <summary>
    /// Los decorados de la introducción, hechos por código con las mismas piezas que el Reino (Obra, Pieza, Malla):
    /// el prado del atardecer (escenas 1 y 3), la habitación (2 y 5) y la clínica (4). Es el mundo de los vivos: cálido,
    /// material y sencillo, sin la luz espiritual de los mundos, pero con la misma mano (formas blandas, lavanda, marfil y
    /// oro). Las medidas que usa la dirección (alturas de la cama y la camilla, orígenes) están en <see cref="Decorado"/>.
    /// </summary>
    public static class IntroDecorados
    {
        public static Material Vivo, Doble, Hierba, Copa, Haz, Mota;

        static Color L(float r, float g, float b) => new Color(r, g, b).linear;

        static GameObject Hacer(Obra o, string grupo, string nombre, Vector3 pivote, Action<Pieza> f, bool sombras = true)
        {
            var p = new Pieza(nombre, pivote, 0f) { Sombras = sombras };
            f(p);
            return o.Cerrar(p, grupo, false);
        }

        /// <summary>Caja redondeada (superelipsoide): colchones, cojines, mantas.</summary>
        static void Blando(Malla m, Vector3 centro, Vector3 radios, float giroY = 0f, float p = 5f, int filas = 8, int lados = 14)
        {
            m.Bola(centro, radios, filas, lados, d => Mathf.Pow(Mathf.Pow(Mathf.Abs(d.x), p) + Mathf.Pow(Mathf.Abs(d.y), p) + Mathf.Pow(Mathf.Abs(d.z), p), -1f / p),
                Quaternion.Euler(0f, giroY, 0f));
        }

        // ================================================================ el prado

        /// <summary>Altura del prado: llano en el centro (donde juegan), colinas suaves alrededor.</summary>
        public static float AlturaPradera(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z);
            float colinas = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(28f, 100f, r)) * 13f;
            float ondas = (Mathf.PerlinNoise(x * 0.03f + 3.1f, z * 0.03f + 7.7f) - 0.5f) * 2f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(24f, 50f, r)) * 3.5f;
            return colinas + ondas;
        }

        // Donde se tumban o se arrodillan: allí la hierba es corta para que se vean.
        static readonly Vector2[] Claros = { new Vector2(0f, 0.6f), new Vector2(19.1f, 1.8f), new Vector2(-7f, -5f), new Vector2(10f, 1f) };

        static float Corta(float x, float z)
        {
            float k = 1f;
            foreach (Vector2 c in Claros)
                k = Mathf.Min(k, Mathf.Lerp(0.3f, 1f, Mathf.InverseLerp(1.4f, 3.2f, Vector2.Distance(c, new Vector2(x, z)))));
            return k;
        }

        public static Transform Pradera(Obra o, Vector3 O, out GameObject luces)
        {
            var origen = o.Punto("Puntos", "Origen_Pradera", O);
            var azar = new Random(11);
            float A() => (float)azar.NextDouble();

            // Suelo: una malla propia, con colores suaves que se mezclan (verde de prado, rubio de sol, lavanda a lo lejos).
            const int n = 121;
            const float paso = 2f;
            var v = new Vector3[n * n];
            var c = new Color[n * n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float x = (i - n / 2) * paso, z = (j - n / 2) * paso;
                    v[j * n + i] = O + new Vector3(x, AlturaPradera(x, z), z);
                    float r = Mathf.Sqrt(x * x + z * z);
                    float manchas = Mathf.PerlinNoise(x * 0.06f + 20f, z * 0.06f - 4f);
                    Color verde = Color.Lerp(new Color(0.40f, 0.52f, 0.32f), new Color(0.62f, 0.64f, 0.38f), manchas);
                    Color lejos = Color.Lerp(verde, new Color(0.58f, 0.58f, 0.66f), Mathf.InverseLerp(40f, 115f, r));
                    c[j * n + i] = new Color(lejos.r, lejos.g, lejos.b).linear;
                    c[j * n + i].a = 1f;
                }
            var t = new List<int>();
            for (int j = 0; j < n - 1; j++)
                for (int i = 0; i < n - 1; i++)
                {
                    int a = j * n + i;
                    t.AddRange(new[] { a, a + n, a + n + 1, a, a + n + 1, a + 1 });
                }
            var suelo = new Mesh { name = "Intro_Pradera_Suelo", indexFormat = IndexFormat.UInt32 };
            var local = new Vector3[v.Length];
            for (int k = 0; k < v.Length; k++) local[k] = v[k] - O;
            suelo.vertices = local;
            suelo.colors = c;
            suelo.SetUVs(1, new List<Vector4>(new Vector4[v.Length]));
            suelo.triangles = t.ToArray();
            suelo.RecalculateNormals();
            suelo.RecalculateBounds();
            o.Guardar(suelo);
            var gs = new GameObject("Suelo_Pradera");
            gs.transform.SetParent(o.Grupo("Terreno"), false);
            gs.transform.position = O;
            gs.AddComponent<MeshFilter>().sharedMesh = suelo;
            var rs = gs.AddComponent<MeshRenderer>();
            rs.sharedMaterial = Vivo;
            rs.shadowCastingMode = ShadowCastingMode.Off;

            // Hierba: briznas que se mecen, más densas cerca; cortas en los claros donde descansan.
            for (int sector = 0; sector < 6; sector++)
            {
                int s0 = sector;
                Hacer(o, "Plantas", "Hierba_" + sector, O, p =>
                {
                    Malla m = p[Hierba];
                    for (int k = 0; k < 2600; k++)
                    {
                        float ang = (s0 + A()) / 6f * Mathf.PI * 2f;
                        float r = Mathf.Pow(A(), 0.8f) * 38f;
                        float x = Mathf.Cos(ang) * r, z = Mathf.Sin(ang) * r;
                        float y = AlturaPradera(x, z);
                        float h = Mathf.Lerp(0.16f, 0.42f, A()) * Corta(x, z);
                        float w = Mathf.Lerp(0.025f, 0.05f, A());
                        float g = A() * Mathf.PI;
                        Vector3 b = O + new Vector3(x, y - 0.02f, z);
                        Vector3 lado = new Vector3(Mathf.Cos(g), 0f, Mathf.Sin(g)) * w;
                        Vector3 punta = b + new Vector3(Mathf.Cos(g + 1.3f) * h * 0.25f, h, Mathf.Sin(g + 1.3f) * h * 0.25f);
                        Color pie = L(0.30f, 0.42f, 0.24f), tip = Color.Lerp(L(0.62f, 0.70f, 0.40f), L(0.80f, 0.74f, 0.46f), A());
                        m.TriVivo(b - lado, b + lado, punta, pie, pie, tip, 0f, 0f, 1f);
                    }
                }, false);
            }

            // Flores blancas, lavanda y de oro pálido, como en el prado de la referencia.
            Color[] petalos = { L(0.97f, 0.95f, 0.92f), L(0.97f, 0.95f, 0.92f), L(0.80f, 0.74f, 0.96f), L(1f, 0.88f, 0.62f) };
            for (int sector = 0; sector < 4; sector++)
            {
                int s0 = sector;
                Hacer(o, "Plantas", "Flores_" + sector, O, p =>
                {
                    Malla m = p[Doble];
                    for (int k = 0; k < 420; k++)
                    {
                        float ang = (s0 + A()) / 4f * Mathf.PI * 2f;
                        float r = 1.5f + Mathf.Pow(A(), 0.9f) * 34f;
                        float x = Mathf.Cos(ang) * r, z = Mathf.Sin(ang) * r;
                        float y = AlturaPradera(x, z);
                        float h = Mathf.Lerp(0.18f, 0.36f, A()) * Mathf.Lerp(0.6f, 1f, Corta(x, z));
                        Vector3 b = O + new Vector3(x, y, z);
                        Vector3 centro = b + new Vector3((A() - 0.5f) * 0.06f, h, (A() - 0.5f) * 0.06f);
                        Color tallo = L(0.34f, 0.46f, 0.26f);
                        m.TriVivo(b + Vector3.right * 0.008f, b - Vector3.right * 0.008f, centro, tallo, tallo, tallo, 0f, 0f, 0.8f);
                        Color pc = petalos[azar.Next(petalos.Length)];
                        float tam = Mathf.Lerp(0.035f, 0.065f, A());
                        float giro = A() * Mathf.PI * 2f;
                        for (int q = 0; q < 5; q++)
                        {
                            float a0 = giro + q * Mathf.PI * 0.4f;
                            Vector3 d0 = new Vector3(Mathf.Cos(a0 - 0.28f), 0.18f, Mathf.Sin(a0 - 0.28f)) * tam;
                            Vector3 d1 = new Vector3(Mathf.Cos(a0 + 0.28f), 0.18f, Mathf.Sin(a0 + 0.28f)) * tam;
                            m.TriVivo(centro, centro + d0, centro + d1, pc, pc, pc, 0.8f, 1f, 1f);
                        }
                        m.Emision = 0.35f;
                        Color oro = L(1f, 0.80f, 0.40f);
                        m.TriVivo(centro + new Vector3(-0.012f, 0.012f, -0.008f), centro + new Vector3(0.012f, 0.012f, -0.008f), centro + new Vector3(0f, 0.014f, 0.014f), oro, oro, oro, 0.8f, 0.8f, 0.8f);
                        m.Emision = 0f;
                    }
                }, false);
            }

            // Árboles de copa blanda (algunos en flor) y arbustos.
            var arboles = new (Vector2 p, float tam, bool flor)[]
            {
                (new Vector2(-15f, 11f), 1.1f, false), (new Vector2(-24f, 26f), 1.5f, true), (new Vector2(13f, 27f), 1.3f, false),
                (new Vector2(33f, 15f), 1.6f, true), (new Vector2(-13f, -19f), 1.2f, true), (new Vector2(27f, -12f), 1.3f, false),
                (new Vector2(-34f, -4f), 1.7f, false), (new Vector2(6f, -30f), 1.4f, false), (new Vector2(44f, 38f), 2.2f, true),
                (new Vector2(-46f, 40f), 2.1f, false),
            };
            int ia = 0;
            foreach (var (p2, tam, flor) in arboles)
            {
                Vector3 pie = O + new Vector3(p2.x, AlturaPradera(p2.x, p2.y) - 0.1f, p2.y);
                Hacer(o, "Flora", "Arbol_" + ia++, pie, p =>
                {
                    Malla tr = p[Vivo, true];
                    tr.Col = L(0.46f, 0.38f, 0.36f);
                    tr.Tubo(new List<Vector3> { pie, pie + new Vector3(0.2f, 2.2f, 0.1f) * tam, pie + new Vector3(-0.1f, 4.2f, 0.2f) * tam },
                        new List<float> { 0.32f * tam, 0.22f * tam, 0.15f * tam }, 8, false);
                    Malla co = p[Copa, true];
                    co.Balanceo = 0.25f;
                    for (int b = 0; b < 7; b++)
                    {
                        float an = b / 7f * Mathf.PI * 2f + A();
                        Vector3 cc = pie + new Vector3(Mathf.Cos(an) * 1.3f, 4.4f + A() * 1.2f, Mathf.Sin(an) * 1.3f) * tam;
                        co.Col = flor ? Color.Lerp(L(0.96f, 0.86f, 0.90f), L(0.88f, 0.80f, 0.96f), A()) : Color.Lerp(L(0.46f, 0.60f, 0.36f), L(0.66f, 0.72f, 0.46f), A());
                        co.Bola(cc, new Vector3(1.5f, 1.15f, 1.5f) * tam * Mathf.Lerp(0.8f, 1.15f, A()), 6, 10);
                    }
                    co.Col = flor ? L(0.98f, 0.90f, 0.93f) : L(0.70f, 0.76f, 0.50f);
                    co.Bola(pie + new Vector3(0f, 5.6f, 0f) * tam, new Vector3(1.6f, 1.2f, 1.6f) * tam, 6, 10);
                });
            }
            for (int k = 0; k < 26; k++)
            {
                float an = A() * Mathf.PI * 2f, r = 10f + A() * 40f;
                float x = Mathf.Cos(an) * r, z = Mathf.Sin(an) * r;
                if (z > -3f && z < 8f && x > -10f && x < 24f) continue;
                Vector3 pie = O + new Vector3(x, AlturaPradera(x, z), z);
                Hacer(o, "Flora", "Arbusto_" + k, pie, p =>
                {
                    Malla m = p[Copa, true];
                    m.Balanceo = 0.15f;
                    float s = Mathf.Lerp(0.5f, 1.1f, A());
                    for (int b = 0; b < 3; b++)
                    {
                        m.Col = Color.Lerp(L(0.42f, 0.56f, 0.34f), L(0.60f, 0.66f, 0.42f), A());
                        m.Bola(pie + new Vector3((b - 1) * 0.5f, 0.35f, A() * 0.3f) * s, new Vector3(0.7f, 0.55f, 0.6f) * s, 5, 9);
                    }
                });
            }

            // Ruinas blancas lejanas: arcos sobre las colinas (la estética fantástica del juego, ya en el mundo de los vivos).
            var arcos = new (Vector2 p, float giro, float tam)[]
            {
                (new Vector2(-8f, 62f), 10f, 1.4f), (new Vector2(14f, 70f), -15f, 1.8f), (new Vector2(40f, 58f), -40f, 1.3f),
                (new Vector2(-40f, 66f), 30f, 1.6f), (new Vector2(28f, 84f), 0f, 2.2f),
            };
            int ir = 0;
            foreach (var (p2, giro, tam) in arcos)
            {
                Vector3 pie = O + new Vector3(p2.x, AlturaPradera(p2.x, p2.y) - 0.3f, p2.y);
                Hacer(o, "Rocas", "Arco_" + ir++, pie, p =>
                {
                    Malla m = p[Vivo];
                    m.Col = L(0.93f, 0.89f, 0.86f);
                    Quaternion q = Quaternion.Euler(0f, giro, 0f);
                    float sep = 2.2f * tam, alto = 4.2f * tam, g = 0.45f * tam;
                    foreach (float s in new[] { -1f, 1f })
                    {
                        Vector3 col = pie + q * new Vector3(s * sep, 0f, 0f);
                        m.Caja(col + Vector3.up * alto * 0.5f, new Vector3(g * 2f, alto, g * 2f), giro);
                        m.Caja(col + Vector3.up * (alto + 0.12f * tam), new Vector3(g * 2.5f, 0.24f * tam, g * 2.5f), giro);
                    }
                    var pts = new List<Vector3>();
                    var rad = new List<float>();
                    for (int k = 0; k <= 10; k++)
                    {
                        float a = Mathf.PI * k / 10f;
                        pts.Add(pie + q * new Vector3(-Mathf.Cos(a) * sep, alto + Mathf.Sin(a) * sep * 0.8f, 0f));
                        rad.Add(g * 0.9f);
                    }
                    m.Tubo(pts, rad, 4, true);
                });
            }

            // Polen en el aire, muy poco: un brillo cálido alrededor de ellas.
            var grupoLuces = o.Grupo("Luces").gameObject;
            Motas(grupoLuces.transform, "Polen", O + new Vector3(8f, 1.2f, 2f), new Vector3(34f, 2.2f, 22f), new Color(1f, 0.86f, 0.6f, 0.9f), 260, 0.025f, 0.06f);
            luces = grupoLuces;
            return origen;
        }

        // ================================================================ la habitación

        /// <summary>Paredes con un hueco de ventana (en el plano de la pared, de x0 a x1 y de y0 a y1).</summary>
        static void ParedConVentana(Malla m, Func<float, float, Vector3> punto, float ancho, float alto, float grosor, Vector3 normal,
            float x0, float x1, float y0, float y1)
        {
            void Panel(float a0, float a1, float b0, float b1)
            {
                if (a1 - a0 < 0.001f || b1 - b0 < 0.001f) return;
                Vector3 c = punto((a0 + a1) * 0.5f, (b0 + b1) * 0.5f);
                Vector3 ex = (punto(a1, 0f) - punto(a0, 0f)) * 0.5f;
                m.Caja(c, ex, Vector3.up * (b1 - b0) * 0.5f, normal * grosor * 0.5f);
            }
            Panel(-ancho * 0.5f, x0, 0f, alto);
            Panel(x1, ancho * 0.5f, 0f, alto);
            Panel(x0, x1, 0f, y0);
            Panel(x0, x1, y1, alto);
        }

        public static Transform Habitacion(Obra o, Vector3 O, out GameObject lucesTarde, out GameObject lucesNoche)
        {
            var origen = o.Punto("Puntos", "Origen_Habitacion", O);
            const float H = 2.8f;
            Color paredC = L(0.87f, 0.81f, 0.84f), zocalo = L(0.68f, 0.60f, 0.72f), moldura = L(0.96f, 0.93f, 0.90f);

            Hacer(o, "Rocas", "Suelo_Madera", O, p =>
            {
                Malla m = p[Vivo];
                int k = 0;
                for (float z = -2.6f; z < 2.6f; z += 0.2f, k++)
                {
                    m.Col = k % 3 == 0 ? L(0.60f, 0.45f, 0.36f) : k % 3 == 1 ? L(0.56f, 0.42f, 0.34f) : L(0.63f, 0.48f, 0.38f);
                    m.Caja(O + new Vector3(0f, -0.02f, z + 0.1f), new Vector3(6.2f, 0.04f, 0.195f));
                }
            });
            Hacer(o, "Rocas", "Paredes", O, p =>
            {
                Malla m = p[Vivo];
                m.Col = paredC;
                // Fondo (z = +2.5) con la ventana sobre la cama.
                ParedConVentana(m, (a, b) => O + new Vector3(a, b, 2.58f), 6.4f, H, 0.16f, Vector3.forward, -2.2f, -0.6f, 0.95f, 2.35f);
                m.Caja(O + new Vector3(-3.08f, H * 0.5f, 0f), new Vector3(0.16f, H, 5.4f));
                m.Caja(O + new Vector3(3.08f, H * 0.5f, 0f), new Vector3(0.16f, H, 5.4f));
                m.Caja(O + new Vector3(0f, H * 0.5f, -2.58f), new Vector3(6.4f, H, 0.16f));
                m.Col = L(0.92f, 0.88f, 0.88f);
                m.Caja(O + new Vector3(0f, H + 0.08f, 0f), new Vector3(6.4f, 0.16f, 5.4f));
                m.Col = zocalo;
                m.Caja(O + new Vector3(0.9f, 0.45f, 2.48f), new Vector3(4.2f, 0.9f, 0.04f));
                m.Caja(O + new Vector3(-2.98f, 0.45f, -0.6f), new Vector3(0.04f, 0.9f, 3.8f));
                m.Caja(O + new Vector3(2.98f, 0.45f, 0f), new Vector3(0.04f, 0.9f, 5f));
                m.Col = moldura;
                m.Caja(O + new Vector3(0.9f, 0.92f, 2.46f), new Vector3(4.2f, 0.05f, 0.06f));
                m.Caja(O + new Vector3(2.96f, 0.92f, 0f), new Vector3(0.06f, 0.05f, 5f));
                m.Caja(O + new Vector3(-2.96f, 0.92f, -0.6f), new Vector3(0.06f, 0.05f, 3.8f));
                // Vigas.
                m.Col = L(0.62f, 0.50f, 0.44f);
                for (float x = -2.2f; x <= 2.3f; x += 1.5f)
                    m.Caja(O + new Vector3(x, H - 0.08f, 0f), new Vector3(0.14f, 0.16f, 5.2f));
            });

            // Ventana: marco, cruz y alféizar; cortinas lavanda que dejan pasar la luz.
            Hacer(o, "Rocas", "Ventana", O, p =>
            {
                Malla m = p[Vivo];
                m.Col = moldura;
                float x0 = -2.2f, x1 = -0.6f, y0 = 0.95f, y1 = 2.35f, z = 2.5f;
                m.Caja(O + new Vector3((x0 + x1) * 0.5f, y0 - 0.03f, z - 0.06f), new Vector3(x1 - x0 + 0.2f, 0.06f, 0.24f));
                m.Caja(O + new Vector3((x0 + x1) * 0.5f, y1 + 0.03f, z), new Vector3(x1 - x0 + 0.12f, 0.06f, 0.1f));
                m.Caja(O + new Vector3(x0 - 0.03f, (y0 + y1) * 0.5f, z), new Vector3(0.06f, y1 - y0, 0.1f));
                m.Caja(O + new Vector3(x1 + 0.03f, (y0 + y1) * 0.5f, z), new Vector3(0.06f, y1 - y0, 0.1f));
                m.Caja(O + new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, z), new Vector3(0.04f, y1 - y0, 0.05f));
                m.Caja(O + new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.55f, z), new Vector3(x1 - x0, 0.04f, 0.05f));
                m.Caja(O + new Vector3((x0 + x1) * 0.5f, y1 + 0.18f, z - 0.12f), new Vector3(x1 - x0 + 0.9f, 0.03f, 0.03f));
                Malla cort = p[Doble];
                foreach (float lado in new[] { -1f, 1f })
                {
                    float bx = lado < 0 ? x0 - 0.38f : x1 + 0.38f;
                    var rej = new Vector3[7, 2];
                    for (int i = 0; i < 7; i++)
                        for (int j = 0; j < 2; j++)
                            rej[i, j] = O + new Vector3(bx - 0.25f + i * 0.085f, j == 0 ? 0.55f : y1 + 0.18f, z - 0.14f + Mathf.Sin(i * 1.7f) * 0.05f);
                    cort.Col = L(0.78f, 0.72f, 0.92f);
                    cort.Rejilla(rej, Vector3.back);
                }
            });
            // Fuera: un árbol en flor y una colina, para que la ventana no dé al vacío.
            Hacer(o, "Flora", "Fuera_Arbol", O + new Vector3(-1.6f, 0f, 7f), p =>
            {
                Malla m = p[Copa, true];
                m.Balanceo = 0.2f;
                var az = new Random(5);
                for (int b = 0; b < 6; b++)
                {
                    m.Col = Color.Lerp(L(0.96f, 0.86f, 0.90f), L(0.62f, 0.72f, 0.48f), (float)az.NextDouble() * 0.6f);
                    m.Bola(O + new Vector3(-2.6f + b * 0.9f, 3.0f + (float)az.NextDouble() * 1.2f, 7f + (float)az.NextDouble() * 2f), new Vector3(1.4f, 1.1f, 1.2f), 6, 10);
                }
                Malla g = p[Vivo, true];
                g.Col = L(0.52f, 0.62f, 0.40f);
                g.Bola(O + new Vector3(0f, -2.5f, 16f), new Vector3(22f, 4f, 9f), 6, 16);
            });

            // La cama: cabecero contra la pared izquierda; colchón, manta lavanda que cae por delante y dos almohadas.
            Hacer(o, "Rocas", "Cama", O, p =>
            {
                Malla m = p[Vivo];
                float x0 = -3f, x1 = -0.95f, z0 = Decorado.CamaBorde, z1 = 2.05f, cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f;
                float e = Decorado.CamaAltura - 0.42f;   // cama alta: la manta a la altura de su mano
                m.Col = L(0.66f, 0.50f, 0.40f);
                m.Caja(O + new Vector3(cx, 0.14f + e * 0.5f, cz), new Vector3(x1 - x0, 0.24f + e, z1 - z0));
                m.Caja(O + new Vector3(x0 + 0.06f, 0.55f + e * 0.5f, cz), new Vector3(0.1f, 1.1f + e, z1 - z0 + 0.06f));
                m.Caja(O + new Vector3(x1 - 0.04f, 0.32f + e * 0.5f, cz), new Vector3(0.08f, 0.5f + e, z1 - z0 + 0.06f));
                Malla s = p[Vivo, true];
                s.Col = L(0.96f, 0.94f, 0.92f);
                Blando(s, O + new Vector3(cx, 0.33f + e, cz), new Vector3((x1 - x0) * 0.5f - 0.04f, 0.09f, (z1 - z0) * 0.5f - 0.02f));
                s.Col = L(0.74f, 0.68f, 0.90f);
                Blando(s, O + new Vector3(cx + 0.25f, Decorado.CamaAltura - 0.04f, cz - 0.03f), new Vector3((x1 - x0) * 0.5f - 0.25f, 0.05f, (z1 - z0) * 0.5f + 0.04f), 0f, 4f);
                Blando(s, O + new Vector3(cx + 0.25f, 0.27f + e, z0 - 0.02f), new Vector3((x1 - x0) * 0.5f - 0.25f, 0.16f, 0.035f), 0f, 4f);
                s.Col = L(0.98f, 0.96f, 0.93f);
                Blando(s, O + new Vector3(x0 + 0.38f, 0.5f + e, cz - 0.36f), new Vector3(0.24f, 0.08f, 0.32f), 8f, 3f);
                Blando(s, O + new Vector3(x0 + 0.38f, 0.5f + e, cz + 0.36f), new Vector3(0.24f, 0.08f, 0.32f), -6f, 3f);
            });

            // Mesilla con lámpara, alfombra, estante con libros y plantas, cuadros, la camita de la perrita y su pelota.
            Hacer(o, "Rocas", "Muebles", O, p =>
            {
                Malla m = p[Vivo];
                m.Col = L(0.70f, 0.55f, 0.44f);
                m.Caja(O + new Vector3(-0.45f, 0.3f, 2.12f), new Vector3(0.5f, 0.6f, 0.42f));
                m.Col = L(0.80f, 0.68f, 0.52f);
                m.Torno(new[] { new Vector2(0.07f, 0f), new Vector2(0.06f, 0.18f), new Vector2(0.02f, 0.2f), new Vector2(0.015f, 0.34f) }, 10, new Marco(O + new Vector3(-0.45f, 0.6f, 2.12f)));
                m.Col = L(0.98f, 0.92f, 0.80f);
                m.Emision = 0.55f;
                m.Torno(new[] { new Vector2(0.16f, 0.3f), new Vector2(0.11f, 0.52f) }, 14, new Marco(O + new Vector3(-0.45f, 0.6f, 2.12f)));
                m.Emision = 0f;
                // Estante en la pared derecha.
                m.Col = L(0.66f, 0.52f, 0.42f);
                foreach (float y in new[] { 1.1f, 1.6f })
                    m.Caja(O + new Vector3(2.85f, y, 0.4f), new Vector3(0.28f, 0.04f, 1.6f));
                var az = new Random(3);
                Color[] libros = { L(0.62f, 0.52f, 0.78f), L(0.86f, 0.70f, 0.52f), L(0.56f, 0.66f, 0.74f), L(0.90f, 0.84f, 0.76f), L(0.74f, 0.50f, 0.50f) };
                float zz = -0.3f;
                while (zz < 0.9f)
                {
                    float w = 0.04f + (float)az.NextDouble() * 0.04f, h = 0.2f + (float)az.NextDouble() * 0.1f;
                    m.Col = libros[az.Next(libros.Length)];
                    m.Caja(O + new Vector3(2.84f, 1.12f + h * 0.5f, zz), new Vector3(0.2f, h, w));
                    zz += w + 0.005f;
                }
                // Cuadros en la pared del fondo.
                m.Col = moldura;
                m.Caja(O + new Vector3(0.9f, 1.75f, 2.47f), new Vector3(0.7f, 0.55f, 0.04f));
                m.Caja(O + new Vector3(1.85f, 1.6f, 2.47f), new Vector3(0.45f, 0.45f, 0.04f));
                m.Col = L(0.94f, 0.78f, 0.62f);
                m.Caja(O + new Vector3(0.9f, 1.75f, 2.445f), new Vector3(0.6f, 0.45f, 0.02f));
                m.Col = L(0.70f, 0.78f, 0.90f);
                m.Caja(O + new Vector3(1.85f, 1.6f, 2.445f), new Vector3(0.36f, 0.36f, 0.02f));
                // Macetas.
                m.Col = L(0.86f, 0.70f, 0.60f);
                m.Torno(new[] { new Vector2(0.09f, 0f), new Vector2(0.12f, 0.16f) }, 10, new Marco(O + new Vector3(2.84f, 1.62f, 0.75f)), null, true);
                m.Torno(new[] { new Vector2(0.16f, 0f), new Vector2(0.2f, 0.34f) }, 12, new Marco(O + new Vector3(2.5f, 0f, -1.9f)), null, true);
                Malla s = p[Vivo, true];
                s.Col = L(0.48f, 0.62f, 0.40f);
                s.Bola(O + new Vector3(2.84f, 1.86f, 0.75f), new Vector3(0.16f, 0.14f, 0.16f), 5, 8);
                s.Bola(O + new Vector3(2.5f, 0.68f, -1.9f), new Vector3(0.36f, 0.42f, 0.36f), 6, 10);
                // Alfombra ovalada.
                s.Col = L(0.92f, 0.88f, 0.84f);
                s.Bola(O + new Vector3(-0.9f, 0.005f, -0.25f), new Vector3(1.35f, 0.012f, 0.95f), 3, 24);
                s.Col = L(0.70f, 0.64f, 0.86f);
                s.Bola(O + new Vector3(-0.9f, 0.002f, -0.25f), new Vector3(1.48f, 0.01f, 1.06f), 3, 24);
                // Camita de la perrita (vacía, también en la última escena) y su pelota.
                s.Col = L(0.80f, 0.72f, 0.66f);
                s.Torno(new[] { new Vector2(0.32f, 0f), new Vector2(0.45f, 0.06f), new Vector2(0.46f, 0.16f), new Vector2(0.38f, 0.2f), new Vector2(0.3f, 0.1f), new Vector2(0f, 0.08f) },
                    18, new Marco(O + new Vector3(2.1f, 0f, 1.75f)));
                s.Col = L(0.96f, 0.62f, 0.42f);
                s.Bola(O + new Vector3(1.55f, 0.06f, 1.25f), Vector3.one * 0.06f, 6, 10);
            });

            // Haces de luz por la ventana: tarde (cálido) y noche (azul).
            Vector3[] ventana =
            {
                O + new Vector3(-2.2f, 0.95f, 2.5f), O + new Vector3(-0.6f, 0.95f, 2.5f), O + new Vector3(-0.6f, 2.35f, 2.5f), O + new Vector3(-2.2f, 2.35f, 2.5f),
            };
            Transform tarde = o.Grupo("Luces/Tarde"), noche = o.Grupo("Luces/Noche");
            HazDeLuz(o, "Luces/Tarde", "Haz_Tarde", ventana, Quaternion.Euler(30f, 196f, 0f) * Vector3.forward, 3.6f, new Color(1f, 0.80f, 0.55f), 0.22f);
            HazDeLuz(o, "Luces/Noche", "Haz_Noche", ventana, Quaternion.Euler(36f, 172f, 0f) * Vector3.forward, 3.4f, new Color(0.55f, 0.66f, 1f), 0.14f);
            o.LuzPuntual("Lampara", O + new Vector3(-0.45f, 1.05f, 2.0f), new Color(1f, 0.78f, 0.52f), 4.5f, 1.4f, null, tarde);
            o.LuzPuntual("Rebote_Ventana", O + new Vector3(-1.4f, 1.0f, 1.0f), new Color(1f, 0.82f, 0.62f), 4.5f, 0.7f, null, tarde);
            o.LuzPuntual("Relleno", O + new Vector3(1.4f, 1.8f, -1.6f), new Color(0.95f, 0.85f, 0.82f), 6f, 0.35f, null, tarde);
            o.LuzPuntual("Luna_Ventana", O + new Vector3(-1.4f, 1.3f, 1.4f), new Color(0.5f, 0.62f, 1f), 4f, 0.55f, null, noche);
            o.LuzPuntual("Luna_Relleno", O + new Vector3(1.2f, 1.6f, -1.6f), new Color(0.35f, 0.45f, 0.85f), 6f, 0.18f, null, noche);
            Motas(tarde, "Polvo_Tarde", O + new Vector3(-1.4f, 1.1f, 1.3f), new Vector3(1.6f, 1.6f, 2f), new Color(1f, 0.85f, 0.6f, 0.8f), 70, 0.008f, 0.018f);
            Motas(noche, "Polvo_Noche", O + new Vector3(-1.4f, 1.1f, 1.3f), new Vector3(1.6f, 1.6f, 2f), new Color(0.6f, 0.72f, 1f, 0.6f), 40, 0.007f, 0.014f);
            lucesTarde = tarde.gameObject;
            lucesNoche = noche.gameObject;
            return origen;
        }

        // ================================================================ la clínica

        public static Transform Clinica(Obra o, Vector3 O, out GameObject luces)
        {
            var origen = o.Punto("Puntos", "Origen_Clinica", O);
            const float H = 2.7f;
            Hacer(o, "Rocas", "Suelo_Baldosas", O, p =>
            {
                Malla m = p[Vivo];
                for (int i = 0; i < 12; i++)
                    for (int j = 0; j < 10; j++)
                    {
                        m.Col = (i + j) % 2 == 0 ? L(0.82f, 0.82f, 0.86f) : L(0.75f, 0.76f, 0.82f);
                        m.Caja(O + new Vector3(-3f + 0.25f + i * 0.5f, -0.02f, -2.5f + 0.25f + j * 0.5f), new Vector3(0.49f, 0.04f, 0.49f));
                    }
            });
            Hacer(o, "Rocas", "Paredes", O, p =>
            {
                Malla m = p[Vivo];
                m.Col = L(0.86f, 0.91f, 0.89f);
                ParedConVentana(m, (a, b) => O + new Vector3(3.08f, b, -a), 5.4f, H, 0.16f, Vector3.right, -1.5f, -0.1f, 0.9f, 2.2f);
                m.Caja(O + new Vector3(-3.08f, H * 0.5f, 0f), new Vector3(0.16f, H, 5.4f));
                m.Caja(O + new Vector3(0f, H * 0.5f, 2.58f), new Vector3(6.4f, H, 0.16f));
                m.Caja(O + new Vector3(0f, H * 0.5f, -2.58f), new Vector3(6.4f, H, 0.16f));
                m.Col = L(0.94f, 0.95f, 0.95f);
                m.Caja(O + new Vector3(0f, H + 0.08f, 0f), new Vector3(6.4f, 0.16f, 5.4f));
                m.Col = L(0.70f, 0.80f, 0.80f);
                m.Caja(O + new Vector3(0f, 0.5f, 2.48f), new Vector3(6f, 1f, 0.04f));
                m.Caja(O + new Vector3(-2.98f, 0.5f, 0f), new Vector3(0.04f, 1f, 5f));
                m.Caja(O + new Vector3(2.98f, 0.45f, 0f), new Vector3(0.04f, 0.9f, 5f));
                // Puerta en la pared izquierda.
                m.Col = L(0.92f, 0.92f, 0.90f);
                m.Caja(O + new Vector3(-2.96f, 1.05f, -1.4f), new Vector3(0.06f, 2.1f, 1.0f));
                m.Col = L(0.72f, 0.66f, 0.80f);
                m.Caja(O + new Vector3(-2.94f, 1.0f, -1.4f), new Vector3(0.04f, 1.95f, 0.85f));
            });
            // Ventana con persianas entreabiertas: la luz entra en franjas.
            Hacer(o, "Rocas", "Ventana", O, p =>
            {
                Malla m = p[Vivo];
                m.Col = L(0.96f, 0.96f, 0.95f);
                float z0 = 0.1f, z1 = 1.5f, y0 = 0.9f, y1 = 2.2f, x = 2.98f;
                m.Caja(O + new Vector3(x - 0.06f, y0 - 0.03f, (z0 + z1) * 0.5f), new Vector3(0.22f, 0.06f, z1 - z0 + 0.2f));
                for (float y = y0 + 0.1f; y < y1; y += 0.13f)
                    m.Caja(O + new Vector3(x - 0.02f, y, (z0 + z1) * 0.5f), new Vector3(0.012f, 0.06f, z1 - z0), 0f);
            });
            // La camilla baja, acolchada, con una mantita; armario y encimera con frascos; taburete; fonendoscopio colgado.
            Hacer(o, "Rocas", "Camilla", O, p =>
            {
                Malla m = p[Vivo];
                float e = Decorado.CamillaAltura - 0.46f;   // camilla de altura normal: a la altura de su mano
                m.Col = L(0.78f, 0.80f, 0.84f);
                foreach (var (dx, dz) in new[] { (-0.6f, -0.3f), (0.6f, -0.3f), (-0.6f, 0.3f), (0.6f, 0.3f) })
                    m.Caja(O + new Vector3(dx, 0.18f + e * 0.5f, 0.95f + dz), new Vector3(0.05f, 0.36f + e, 0.05f));
                Malla s = p[Vivo, true];
                s.Col = L(0.70f, 0.68f, 0.80f);
                Blando(s, O + new Vector3(0f, 0.39f + e, 0.95f), new Vector3(0.72f, 0.06f, 0.4f));
                s.Col = L(0.96f, 0.93f, 0.86f);
                Blando(s, O + new Vector3(0.05f, Decorado.CamillaAltura - 0.02f, 0.97f), new Vector3(0.5f, 0.03f, 0.3f), 4f, 4f);
            });
            Hacer(o, "Rocas", "Mobiliario", O, p =>
            {
                Malla m = p[Vivo];
                m.Col = L(0.90f, 0.92f, 0.94f);
                m.Caja(O + new Vector3(-0.6f, 0.45f, 2.22f), new Vector3(3.6f, 0.9f, 0.56f));
                m.Col = L(0.80f, 0.86f, 0.90f);
                for (int i = 0; i < 6; i++)
                    m.Caja(O + new Vector3(-2.1f + i * 0.6f, 0.45f, 1.935f), new Vector3(0.54f, 0.8f, 0.02f));
                m.Col = L(0.72f, 0.66f, 0.80f);
                m.Caja(O + new Vector3(-0.6f, 0.92f, 2.2f), new Vector3(3.7f, 0.04f, 0.62f));
                m.Col = L(0.90f, 0.92f, 0.94f);
                m.Caja(O + new Vector3(-0.6f, 1.75f, 2.35f), new Vector3(3.2f, 0.04f, 0.3f));
                var az = new Random(9);
                Color[] frascos = { L(0.62f, 0.78f, 0.86f), L(0.92f, 0.84f, 0.62f), L(0.80f, 0.70f, 0.92f), L(0.94f, 0.94f, 0.94f) };
                for (int i = 0; i < 9; i++)
                {
                    m.Col = frascos[az.Next(frascos.Length)];
                    float r = 0.05f + (float)az.NextDouble() * 0.03f, h = 0.12f + (float)az.NextDouble() * 0.1f;
                    m.Torno(new[] { new Vector2(r, 0f), new Vector2(r, h), new Vector2(r * 0.6f, h + 0.02f) }, 10, new Marco(O + new Vector3(-2f + i * 0.33f, 1.77f, 2.35f)), null, true);
                }
                // Taburete.
                m.Col = L(0.62f, 0.64f, 0.70f);
                m.Torno(new[] { new Vector2(0.03f, 0f), new Vector2(0.03f, 0.42f) }, 8, new Marco(O + new Vector3(1.25f, 0f, 0.1f)));
                m.Col = L(0.72f, 0.66f, 0.80f);
                m.Torno(new[] { new Vector2(0.2f, 0.42f), new Vector2(0.2f, 0.48f) }, 16, new Marco(O + new Vector3(1.25f, 0f, 0.1f)), null, true);
                // Cartel con una huella en la pared izquierda.
                m.Col = L(0.98f, 0.96f, 0.92f);
                m.Caja(O + new Vector3(-2.96f, 1.6f, 0.8f), new Vector3(0.03f, 0.8f, 0.6f));
                Malla s = p[Vivo, true];
                s.Col = L(0.86f, 0.66f, 0.50f);
                s.Bola(O + new Vector3(-2.94f, 1.5f, 0.8f), new Vector3(0.02f, 0.11f, 0.12f), 4, 10);
                foreach (var (dy, dz) in new[] { (0.16f, -0.12f), (0.21f, -0.04f), (0.21f, 0.04f), (0.16f, 0.12f) })
                    s.Bola(O + new Vector3(-2.94f, 1.5f + dy, 0.8f + dz), new Vector3(0.02f, 0.045f, 0.04f), 4, 8);
                // Planta y fonendoscopio.
                s.Col = L(0.48f, 0.62f, 0.44f);
                s.Bola(O + new Vector3(0.95f, 1.12f, 2.2f), new Vector3(0.18f, 0.2f, 0.18f), 5, 9);
                Malla t = p[Vivo, true];
                t.Col = L(0.30f, 0.32f, 0.38f);
                var pts = new List<Vector3>();
                var rad = new List<float>();
                for (int k = 0; k <= 14; k++)
                {
                    float a = k / 14f * Mathf.PI * 1.6f;
                    pts.Add(O + new Vector3(1.9f + Mathf.Sin(a) * 0.14f, 1.45f - (1f - Mathf.Cos(a)) * 0.22f, 2.45f));
                    rad.Add(0.009f);
                }
                t.Tubo(pts, rad, 5, true);
                t.Col = L(0.75f, 0.76f, 0.80f);
                t.Bola(pts[pts.Count - 1] + Vector3.down * 0.02f, new Vector3(0.035f, 0.035f, 0.015f), 4, 10);
            });

            Transform luces_ = o.Grupo("Luces/Clinica");
            Vector3 d = Quaternion.Euler(30f, 270f, 0f) * Vector3.forward;
            Vector3[] ventana = { O + new Vector3(3f, 0.9f, -1.5f + 1.6f), O + new Vector3(3f, 0.9f, 1.5f), O + new Vector3(3f, 2.2f, 1.5f), O + new Vector3(3f, 2.2f, 0.1f) };
            HazDeLuz(o, "Luces/Clinica", "Haz_Clinica", ventana, d, 3.4f, new Color(0.85f, 0.92f, 1f), 0.16f);
            o.LuzPuntual("Techo", O + new Vector3(0f, 2.4f, 0.4f), new Color(0.90f, 0.95f, 1f), 6f, 0.75f, null, luces_);
            o.LuzPuntual("Calida", O + new Vector3(-1.6f, 1.25f, 2.0f), new Color(1f, 0.82f, 0.62f), 3.5f, 0.6f, null, luces_);
            Motas(luces_, "Polvo_Clinica", O + new Vector3(1.4f, 1.2f, 0.8f), new Vector3(2f, 1.4f, 1.6f), new Color(0.85f, 0.92f, 1f, 0.6f), 40, 0.007f, 0.015f);
            luces = luces_.gameObject;
            return origen;
        }

        // ================================================================ el collar

        /// <summary>Collar de cuero rojizo con la chapita dorada de la huella. Anillo en el plano XZ, centrado en el origen.</summary>
        public static GameObject Collar(Obra o, string grupo, string nombre, float radio)
        {
            return Hacer(o, grupo, nombre, Vector3.zero, p =>
            {
                Malla m = p[Vivo, true];
                m.Col = L(0.58f, 0.20f, 0.15f);
                var pts = new List<Vector3>();
                var rad = new List<float>();
                for (int k = 0; k <= 24; k++)
                {
                    float a = k / 24f * Mathf.PI * 2f;
                    pts.Add(new Vector3(Mathf.Cos(a) * radio, 0f, Mathf.Sin(a) * radio));
                    rad.Add(0.011f);
                }
                m.Tubo(pts, rad, 6, false);
                m.Col = L(0.95f, 0.74f, 0.36f);
                m.Emision = 0.15f;
                Vector3 chapa = new Vector3(0f, -0.028f, radio + 0.012f);
                m.Tubo(new List<Vector3> { new Vector3(0f, -0.004f, radio + 0.008f), chapa + Vector3.up * 0.012f }, new List<float> { 0.003f, 0.003f }, 4, false);
                m.Bola(chapa, new Vector3(0.019f, 0.019f, 0.005f), 5, 12);
                m.Emision = 0f;
                m.Col = L(0.55f, 0.38f, 0.20f);
                m.Bola(chapa + new Vector3(0f, -0.004f, 0.005f), new Vector3(0.007f, 0.006f, 0.002f), 3, 8);
                foreach (float s in new[] { -1f, -0.35f, 0.35f, 1f })
                    m.Bola(chapa + new Vector3(s * 0.007f, 0.006f + (1f - Mathf.Abs(s)) * 0.002f, 0.005f), new Vector3(0.0025f, 0.003f, 0.0015f), 3, 6);
            }, true);
        }

        // ================================================================ luz en el aire

        static void HazDeLuz(Obra o, string grupo, string nombre, Vector3[] ventana, Vector3 dir, float largo, Color color, float fuerza)
        {
            var mat = new Material(Haz) { name = "M_Intro_" + nombre };
            mat.SetColor("_Color", color);
            mat.SetFloat("_Fuerza", fuerza);
            mat.SetFloat("_Modo", 0f);
            IntroBuilder.GuardarMaterial(mat);
            Hacer(o, grupo, nombre, ventana[0], p =>
            {
                Malla m = p[mat];
                for (int i = 0; i < 4; i++)
                {
                    Vector3 a = ventana[i], b = ventana[(i + 1) % 4];
                    m.Quad(a, b, b + dir * largo, a + dir * largo, Vector3.zero, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f));
                }
                // Dos láminas cruzadas por dentro: el haz se ve también de frente.
                Vector3 c0 = (ventana[0] + ventana[1]) * 0.5f, c1 = (ventana[2] + ventana[3]) * 0.5f;
                Vector3 l0 = (ventana[0] + ventana[3]) * 0.5f, l1 = (ventana[1] + ventana[2]) * 0.5f;
                m.Quad(c0, c1, c1 + dir * largo, c0 + dir * largo, Vector3.zero, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f));
                m.Quad(l0, l1, l1 + dir * largo, l0 + dir * largo, Vector3.zero, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f));
            }, false);
        }

        static void Motas(Transform padre, string nombre, Vector3 centro, Vector3 caja, Color color, int cantidad, float tamMin, float tamMax)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.position = centro;
            var ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.duration = 10f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.01f, 0.05f);
            main.startSize = new ParticleSystem.MinMaxCurve(tamMin, tamMax);
            main.startColor = color;
            main.maxParticles = cantidad;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = true;
            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = cantidad / 8f;
            ParticleSystem.ShapeModule sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = caja;
            ParticleSystem.NoiseModule nz = ps.noise;
            nz.enabled = true;
            nz.strength = 0.06f;
            nz.frequency = 0.25f;
            nz.scrollSpeed = 0.1f;
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Mota;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }
}
