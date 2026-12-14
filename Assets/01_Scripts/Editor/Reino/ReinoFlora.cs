using System.Collections.Generic;
using HuellasDeLuz.Reino;
using UnityEditor;
using UnityEngine;
using static HuellasDeLuz.Reino.MundoReino;

namespace HuellasDeLuz.EditorTools.Reino
{
    public enum TipoArbol { Flor, Oro, Sauce, Perla }

    /// <summary>Un árbol planeado: su sitio, su tamaño y sus copas (se calculan antes que el relieve para la sombra).</summary>
    public class PlanArbol
    {
        public TipoArbol Tipo;
        public Vector3 Base;
        public float Escala;
        public int Semilla;
        public float Alto, Radio;
        public readonly List<(Vector3 c, Vector3 r)> Copas = new List<(Vector3, Vector3)>();
    }

    /// <summary>
    /// Flora del Reino: árboles elegantes de copa ancha (en flor, rosa y perla; dorados; sauces junto al agua), hierba de
    /// pradera que se aparta al paso y flores blancas, rosas, celestes, doradas y lavanda. Nunca sobre los senderos, el
    /// agua, las obras de piedra ni el claro del reencuentro. En el jardín todo lleva la marca uv1.z: duerme hasta A2.
    /// </summary>
    public static class Flora
    {
        public static readonly List<PlanArbol> Arboles = new List<PlanArbol>();
        static readonly List<(Vector2 p, float r)> Claros = new List<(Vector2, float)>();

        static Color C(float r, float g, float b) => Terreno.C(r, g, b);

        static float Pendiente(float x, float z)
        {
            float hx = Altura(x + 0.8f, z) - Altura(x - 0.8f, z), hz = Altura(x, z + 0.8f) - Altura(x, z - 0.8f);
            return Mathf.Atan(Mathf.Sqrt(hx * hx + hz * hz) / 1.6f) * Mathf.Rad2Deg;
        }

        public static bool EnAgua(float x, float z, float margen = 0f)
        {
            if (DistRio(x, z) < 4.6f + margen) return true;
            if (DistPolilinea(ArroyoOeste, x, z, out _) < 2.6f + margen) return true;
            if (DistPolilinea(ArroyoCentral, x, z, out _) < 2.6f + margen) return true;
            if (D(x, z, Lago) < 11f + margen) return true;
            if (D(x, z, PozaEste1) < 6.5f + margen || D(x, z, PozaEste2) < 6.5f + margen) return true;
            if (x < -28f && x > -46f && Mathf.Abs(z - 528.5f) < 3f + margen) return true;
            return false;
        }

        static bool EnClaro(float x, float z, float margen)
        {
            foreach (var c in Claros)
                if (D(x, z, c.p) < c.r + margen) return true;
            // El pasillo de la carrera de la perrita y el arco con sus muros.
            if (Mathf.Abs(x) < 9f + margen && z > 890f && z < 1050f) return true;
            if (Mathf.Abs(z - ArcoGlicinas.y) < 2.5f + margen) return true;
            return false;
        }

        static void PrepararClaros()
        {
            Claros.Clear();
            Claros.AddRange(new (Vector2, float)[]
            {
                (Llegada, 18f), (Portal, 11f), (PuenteArroyo, 9f), (ColinaOeste, 9f), (ColinaEste, 7f), (Templete, 7.5f),
                (MiradorOeste, 8f), (OrillaOeste, 4f), (new Vector2(0f, 634f), 10f), (new Vector2(Arbol.x, Arbol.z), 13f),
                (Flor1, 4.5f), (Flor2, 4.5f), (Flor3, 4.5f), (ArcoGlicinas, 7f), (Reencuentro, 14f),
                (new Vector2(CascadaA1.x, CascadaA1.z), 4f),
            });
        }

        static float Hash(float x, float z, int s)
        {
            float h = Mathf.Sin(x * 12.9898f + z * 78.233f + s * 37.719f) * 43758.5453f;
            return h - Mathf.Floor(h);
        }

        static IEnumerable<Vector2> Rejilla(float x0, float x1, float z0, float z1, float celda, int semilla)
        {
            for (float x = x0; x < x1; x += celda)
                for (float z = z0; z < z1; z += celda)
                    yield return new Vector2(x + (Hash(x, z, semilla) - 0.5f) * celda * 0.9f, z + (Hash(z, x, semilla + 1) - 0.5f) * celda * 0.9f);
        }

        /// <summary>¿Se puede plantar aquí? isla firme, lejos de senderos, agua, obras y bordes.</summary>
        static bool Libre(float x, float z, float margenSendero, float margenAgua, float pendMax = 28f)
        {
            if (Pisable(x, z) < 1.5f) return false;
            if (Mathf.Abs(x) < 12f && z > -8f && z < 262f) return false;
            if (DistanciaSendero(x, z) < margenSendero) return false;
            if (EnAgua(x, z, margenAgua)) return false;
            if (EnClaro(x, z, 0f)) return false;
            if (Pendiente(x, z) > pendMax) return false;
            return true;
        }

        public static void Planear()
        {
            Arboles.Clear();
            PrepararClaros();
            // Praderas: grupos de árboles en flor y dorados, con aire entre ellos (son praderas).
            foreach (Vector2 q in Rejilla(-110f, 110f, 262f, 470f, 17f, 3))
            {
                if (Hash(q.x, q.y, 9) > 0.42f) continue;
                if (!Libre(q.x, q.y, 3.5f, 2.5f)) continue;
                if (Cerca(q.x, q.y, 10f)) continue;
                TipoArbol t = Hash(q.x, q.y, 4) < 0.55f ? TipoArbol.Flor : Hash(q.x, q.y, 5) < 0.6f ? TipoArbol.Oro : TipoArbol.Perla;
                Plantar(t, q.x, q.y, 0.85f + 0.4f * Hash(q.x, q.y, 6), (int)(q.x * 7 + q.y * 13));
            }
            // Valle: sauces junto al río, árboles en flor en la terraza y al pie de las paredes.
            foreach (Vector2 q in Rejilla(-70f, 60f, 480f, 652f, 12f, 11))
            {
                bool orilla = DistRio(q.x, q.y) < 10f;
                if (Hash(q.x, q.y, 12) > (orilla ? 0.6f : 0.4f)) continue;
                if (!Libre(q.x, q.y, 3f, 1.5f, 24f)) continue;
                if (Cerca(q.x, q.y, 9f)) continue;
                TipoArbol t = orilla ? TipoArbol.Sauce : Hash(q.x, q.y, 14) < 0.6f ? TipoArbol.Flor : TipoArbol.Perla;
                Plantar(t, q.x, q.y, 0.8f + 0.35f * Hash(q.x, q.y, 15), (int)(q.x * 5 + q.y * 11));
            }
            // Jardín: un anillo de árboles en flor alrededor del gran árbol y sauces junto al lago.
            foreach (Vector2 q in Rejilla(-70f, 70f, 684f, 806f, 11f, 21))
            {
                float r = D(q.x, q.y, new Vector2(Arbol.x, Arbol.z));
                if (r < 32f) continue;
                if (Hash(q.x, q.y, 22) > 0.55f) continue;
                if (!Libre(q.x, q.y, 3f, 2f)) continue;
                if (Cerca(q.x, q.y, 8.5f)) continue;
                TipoArbol t = D(q.x, q.y, Lago) < 20f ? TipoArbol.Sauce : Hash(q.x, q.y, 23) < 0.65f ? TipoArbol.Flor : TipoArbol.Perla;
                Plantar(t, q.x, q.y, 0.8f + 0.35f * Hash(q.x, q.y, 24), (int)(q.x * 3 + q.y * 17));
            }
            // Prado: solo en los bordes (el centro queda abierto, limpio, para la carrera).
            foreach (Vector2 q in Rejilla(-140f, 140f, 836f, 1088f, 14f, 31))
            {
                float r = new Vector2(q.x, (q.y - 952f) / 0.97f).magnitude;
                if (r < 86f) continue;
                if (Hash(q.x, q.y, 32) > 0.6f) continue;
                if (!Libre(q.x, q.y, 3f, 2f)) continue;
                if (Cerca(q.x, q.y, 11f)) continue;
                TipoArbol t = Hash(q.x, q.y, 33) < 0.5f ? TipoArbol.Flor : Hash(q.x, q.y, 34) < 0.5f ? TipoArbol.Oro : TipoArbol.Perla;
                Plantar(t, q.x, q.y, 0.95f + 0.45f * Hash(q.x, q.y, 35), (int)(q.x * 9 + q.y * 19));
            }
            // La llegada: dos árboles en flor que enmarcan el puente.
            Plantar(TipoArbol.Flor, -17f, -30f, 1.05f, 501);
            Plantar(TipoArbol.Flor, 18f, -26f, 0.95f, 502);
            foreach (PlanArbol a in Arboles)
                foreach (var c in a.Copas)
                    LuzSol.Copa(c.c, Mathf.Max(c.r.x, c.r.z), 0.55f);
        }

        static bool Cerca(float x, float z, float r)
        {
            foreach (PlanArbol a in Arboles)
                if (D(x, z, new Vector2(a.Base.x, a.Base.z)) < r * Mathf.Max(1f, a.Escala)) return true;
            return false;
        }

        static void Plantar(TipoArbol tipo, float x, float z, float escala, int semilla)
        {
            var a = new PlanArbol { Tipo = tipo, Base = new Vector3(x, Altura(x, z), z), Escala = escala, Semilla = semilla };
            var azar = new System.Random(semilla * 31 + 7);
            float R() => (float)azar.NextDouble();
            switch (tipo)
            {
                case TipoArbol.Flor: a.Alto = 8.5f * escala; a.Radio = 0.32f * escala; break;
                case TipoArbol.Oro: a.Alto = 11f * escala; a.Radio = 0.36f * escala; break;
                case TipoArbol.Sauce: a.Alto = 9f * escala; a.Radio = 0.4f * escala; break;
                default: a.Alto = 9.5f * escala; a.Radio = 0.3f * escala; break;
            }
            // Copas: una corona ancha de varias nubes de hojas, más ancha que alta.
            int n = tipo == TipoArbol.Sauce ? 4 : 5 + (int)(R() * 3);
            float ancho = a.Alto * (tipo == TipoArbol.Oro ? 0.42f : 0.55f);
            Vector3 cima = a.Base + Vector3.up * a.Alto * 0.78f;
            for (int i = 0; i < n; i++)
            {
                float ang = i * Mathf.PI * 2f / n + R() * 0.8f;
                float d = ancho * (0.45f + 0.35f * R());
                Vector3 c = cima + new Vector3(Mathf.Cos(ang) * d, (R() - 0.3f) * a.Alto * 0.12f, Mathf.Sin(ang) * d);
                float r = ancho * (0.5f + 0.2f * R());
                a.Copas.Add((c, new Vector3(r, r * 0.62f, r)));
            }
            a.Copas.Add((cima + Vector3.up * a.Alto * 0.1f, new Vector3(ancho * 0.7f, ancho * 0.5f, ancho * 0.7f)));
            Arboles.Add(a);
        }

        // ------------------------------------------------------------------ trozos

        class Trozo
        {
            public Pieza Arboles, Plantas;
        }

        static readonly Dictionary<Vector2Int, Trozo> trozos = new Dictionary<Vector2Int, Trozo>();
        static readonly Dictionary<Vector2Int, Obra> obraDe = new Dictionary<Vector2Int, Obra>();

        static Trozo TrozoEn(float x, float z, Dictionary<string, Obra> zonas, Obra entorno)
        {
            var k = new Vector2Int(Mathf.FloorToInt((x - X0) / Terreno.Trozo), Mathf.FloorToInt((z - Z0) / Terreno.Trozo));
            if (!trozos.TryGetValue(k, out Trozo t))
            {
                Vector3 c = new Vector3(X0 + (k.x + 0.5f) * Terreno.Trozo, 0f, Z0 + (k.y + 0.5f) * Terreno.Trozo);
                c.y = Mathf.Max(Natural(c.x, c.z), CotaNubes);
                t = new Trozo
                {
                    Arboles = new Pieza($"Arboles_{k.x:00}_{k.y:00}", c) { CulloPantalla = 0.012f },
                    Plantas = new Pieza($"Plantas_{k.x:00}_{k.y:00}", c) { CulloPantalla = 0.2f, Sombras = false },
                };
                trozos[k] = t;
                bool dentro = z >= Z0 && z <= Z1 && x >= X0 && x <= X1;
                obraDe[k] = dentro && zonas.TryGetValue(Terreno.ZonaDe(z), out Obra o) ? o : entorno;
            }
            return t;
        }

        public static void Construir(Dictionary<string, Obra> zonas, Obra entorno)
        {
            trozos.Clear();
            obraDe.Clear();
            foreach (PlanArbol a in Arboles)
            {
                Trozo t = TrozoEn(a.Base.x, a.Base.z, zonas, entorno);
                ConstruirArbol(t.Arboles, a);
                Obra o = obraDe[new Vector2Int(Mathf.FloorToInt((a.Base.x - X0) / Terreno.Trozo), Mathf.FloorToInt((a.Base.z - Z0) / Terreno.Trozo))];
                Tronco(o, a);
            }
            Pradera(zonas, entorno);
            foreach (var kv in trozos)
            {
                Obra o = obraDe[kv.Key];
                if (!kv.Value.Arboles.Vacia) o.Cerrar(kv.Value.Arboles, "Flora");
                if (!kv.Value.Plantas.Vacia) o.Cerrar(kv.Value.Plantas, "Plantas");
            }
        }

        /// <summary>Colisión del tronco: una cápsula (barata) en el grupo de colisiones.</summary>
        static void Tronco(Obra o, PlanArbol a)
        {
            var go = new GameObject("COL_Tronco");
            go.transform.SetParent(o.Grupo("Colisiones"), false);
            float alto = Mathf.Min(a.Alto * 0.6f, 6f);
            go.transform.position = a.Base + Vector3.up * (alto * 0.5f);
            var c = go.AddComponent<CapsuleCollider>();
            c.radius = Mathf.Max(0.32f, a.Radio * 1.1f);
            c.height = alto;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        // ------------------------------------------------------------------ un árbol

        static readonly Color CortezaClara = new Color(0.62f, 0.52f, 0.46f);
        static readonly Color CortezaPerla = new Color(0.86f, 0.82f, 0.78f);

        public static void ConstruirArbol(Pieza p, PlanArbol a)
        {
            var azar = new System.Random(a.Semilla * 31 + 17);
            float R() => (float)azar.NextDouble();
            Malla cor = p[MatR.Corteza];
            Malla copa = p[MatR.Copa];
            bool jardin = Terreno.EsJardin(a.Base.x, a.Base.z);
            float marca = jardin ? 1f : 0f;
            cor.Corazon = marca; copa.Corazon = marca;
            cor.Col = (a.Tipo == TipoArbol.Perla ? CortezaPerla : CortezaClara).linear;
            cor.Luz = 1f;
            // Tronco que se inclina con gracia y se abre en ramas hacia cada copa.
            Vector3 b = a.Base + Vector3.down * 0.6f;
            Vector3 incl = new Vector3(R() - 0.5f, 0f, R() - 0.5f) * 0.25f;
            float alto = a.Alto;
            var tronco = new List<Vector3>();
            var radios = new List<float>();
            for (int k = 0; k <= 5; k++)
            {
                float t = k / 5f;
                tronco.Add(b + Vector3.up * alto * 0.62f * t + incl * alto * t * t + new Vector3(Mathf.Sin(t * 4f + a.Semilla) * 0.15f, 0, Mathf.Cos(t * 3f + a.Semilla) * 0.15f));
                radios.Add(a.Radio * (1.5f - 0.75f * t) * (k == 0 ? 1.35f : 1f));
            }
            cor.Tubo(tronco, radios, 7, false);
            Vector3 horca = tronco[tronco.Count - 1];
            foreach (var c in a.Copas)
            {
                Vector3 hacia = c.c - Vector3.up * c.r.y * 0.4f;
                var rama = new List<Vector3> { horca, Vector3.Lerp(horca, hacia, 0.5f) + Vector3.up * 0.4f, hacia };
                cor.Tubo(rama, new List<float> { a.Radio * 0.7f, a.Radio * 0.45f, a.Radio * 0.2f }, 5, false);
            }
            // Las copas.
            copa.Balanceo = 0.6f;
            foreach (var c in a.Copas)
            {
                float h = R();
                Color col;
                float brillo = 0f;
                switch (a.Tipo)
                {
                    case TipoArbol.Flor: col = Color.Lerp(C(0.98f, 0.80f, 0.86f), C(1f, 0.92f, 0.94f), h); brillo = 0.12f; break;
                    case TipoArbol.Oro: col = Color.Lerp(C(0.96f, 0.80f, 0.44f), C(1f, 0.90f, 0.60f), h); brillo = 0.1f; break;
                    case TipoArbol.Sauce: col = Color.Lerp(C(0.62f, 0.78f, 0.52f), C(0.78f, 0.86f, 0.62f), h); break;
                    default: col = Color.Lerp(C(0.96f, 0.95f, 0.90f), C(0.90f, 0.92f, 1f), h); brillo = 0.15f; break;
                }
                copa.Col = col;
                copa.Emision = brillo;
                copa.Luz = Mathf.Lerp(0.75f, 1f, h);
                copa.Pivote = c.c;
                copa.Bola(c.c, c.r, 5, 9, d => 0.86f + 0.26f * Mathf.PerlinNoise(d.x * 2.4f + a.Semilla, d.z * 2.4f + d.y * 1.3f));
                if (a.Tipo == TipoArbol.Sauce)
                {
                    // Cortinas que cuelgan hasta casi el suelo.
                    for (int i = 0; i < 9; i++)
                    {
                        float ang = i * Mathf.PI * 2f / 9f + h;
                        Vector3 top = c.c + new Vector3(Mathf.Cos(ang) * c.r.x * 0.85f, -c.r.y * 0.2f, Mathf.Sin(ang) * c.r.z * 0.85f);
                        Vector3 l = new Vector3(-Mathf.Sin(ang), 0, Mathf.Cos(ang)) * 0.7f;
                        float largo = (c.c.y - a.Base.y) * (0.55f + 0.25f * R());
                        Color cc = col * 1.1f;
                        copa.QuadVivo(top - l, top + l, top + l * 0.6f + Vector3.down * largo, top - l * 0.6f + Vector3.down * largo, col, col, cc, cc, 0.3f, 0.3f, 1.4f, 1.4f);
                    }
                }
                else if (a.Tipo == TipoArbol.Flor || a.Tipo == TipoArbol.Perla)
                {
                    // Racimos de flor que sobresalen un poco de la copa.
                    for (int i = 0; i < 5; i++)
                    {
                        float u = R() * Mathf.PI * 2f, v = R() * 0.8f + 0.1f;
                        Vector3 d = new Vector3(Mathf.Cos(u) * Mathf.Cos(v), Mathf.Sin(v), Mathf.Sin(u) * Mathf.Cos(v));
                        Vector3 q = c.c + Vector3.Scale(d, c.r) * 1.02f;
                        copa.Col = Color.Lerp(col, Color.white, 0.4f);
                        copa.Emision = brillo + 0.15f;
                        copa.Bola(q, c.r * 0.28f, 3, 5);
                    }
                }
                copa.Pivote = null;
            }
            copa.Emision = 0f;
            copa.Balanceo = 0f;
            cor.Corazon = 0f; copa.Corazon = 0f;
        }

        // ------------------------------------------------------------------ pradera: hierba y flores

        static void Pradera(Dictionary<string, Obra> zonas, Obra entorno)
        {
            int hierbas = 0, flores = 0, arbustos = 0;
            foreach (Vector2 q in Rejilla(X0, X1, Z0, Z1, 1.8f, 41))
            {
                float x = q.x, z = q.y;
                if (Pisable(x, z) < 0.5f) continue;
                if (Mathf.Abs(x) < 12f && z > -8f && z < 262f) continue;
                if (D(x, z, Llegada) < 16.5f) continue;
                float ds = DistanciaSendero(x, z);
                if (ds < 0.3f) continue;
                if (EnAgua(x, z, -0.8f)) continue;
                if (Pendiente(x, z) > 32f) continue;
                bool jardin = Terreno.EsJardin(x, z);
                bool claro = EnClaro(x, z, -2f);
                float h = Hash(x, z, 42);
                Vector3 pie = new Vector3(x, Altura(x, z), z);
                Trozo t = TrozoEn(x, z, zonas, entorno);
                // Densidad: las praderas y el jardín, llenos; el prado, abierto y bajo; el valle, más hierba que flor.
                float manchas = Mathf.PerlinNoise(x * 0.06f + 13f, z * 0.06f + 7f);
                bool prado = z > 808f;
                if (h < (prado ? 0.45f : 0.55f) && !claro)
                {
                    Hierba(t.Plantas[MatR.Planta], pie, prado ? 0.8f : 1f, Hash(z, x, 43), jardin);
                    hierbas++;
                }
                float pFlor = jardin ? 0.42f : prado ? 0.18f + 0.22f * manchas : 0.14f + 0.24f * manchas;
                if (claro) pFlor *= 0.4f;
                if (Hash(x, z, 44) < pFlor && ds > 0.8f)
                {
                    Flores(t.Plantas[MatR.Flor], pie, Hash(x, z, 45), jardin, z);
                    flores++;
                }
                if (!claro && !prado && ds > 2.5f && Hash(x, z, 46) < 0.018f)
                {
                    Arbusto(t.Plantas[MatR.Planta], pie, 0.7f + 0.6f * Hash(x, z, 47), Hash(x, z, 48), jardin);
                    arbustos++;
                }
            }
            Debug.Log($"REINO pradera: {hierbas} matas de hierba, {flores} grupos de flores, {arbustos} arbustos");
        }

        public static void Hierba(Malla m, Vector3 pie, float tam, float h, bool corazon)
        {
            m.Corazon = corazon ? 1f : 0f;
            m.Pivote = pie;
            m.Luz = LuzSol.En(pie.x, pie.z);
            Color baseC = C(0.40f, 0.56f, 0.28f), punta = Color.Lerp(C(0.70f, 0.82f, 0.46f), C(0.90f, 0.84f, 0.52f), h * h);
            int n = 5;
            for (int i = 0; i < n; i++)
            {
                float ang = i * 2.4f + h * 7f;
                Vector3 off = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * 0.18f * ((i % 3) + 0.5f) * tam;
                Vector3 b = pie + off;
                Vector3 lado = new Vector3(-Mathf.Sin(ang), 0, Mathf.Cos(ang)) * 0.05f * tam;
                float alto = tam * (0.35f + 0.3f * Mathf.Abs(Mathf.Sin(i * 1.9f + h * 5f)));
                Vector3 punto = b + Vector3.up * alto + off.normalized * alto * 0.35f;
                m.TriVivo(b - lado, b + lado, punto, baseC, baseC, punta, 0f, 0f, 1.2f);
            }
            m.Pivote = null;
            m.Corazon = 0f;
        }

        static readonly Color[] Petalos =
        {
            new Color(0.98f, 0.97f, 0.94f), // blanco perla
            new Color(0.98f, 0.82f, 0.86f), // rosa pálido
            new Color(0.74f, 0.86f, 0.98f), // celeste
            new Color(1.00f, 0.86f, 0.52f), // oro
            new Color(0.84f, 0.78f, 0.96f), // lavanda
            new Color(1.00f, 0.84f, 0.72f), // melocotón
        };

        public static void Flores(Malla m, Vector3 pie, float h, bool corazon, float z = 0f)
        {
            m.Corazon = corazon ? 1f : 0f;
            m.Pivote = pie;
            m.Luz = LuzSol.En(pie.x, pie.z);
            // Cada zona su mezcla: praderas blanco/rosa/celeste; valle celeste y lavanda; prado blanco, oro y rosa.
            int tipo;
            if (z > 808f) tipo = h < 0.4f ? 0 : h < 0.7f ? 3 : 1;
            else if (z > 470f && z < 660f) tipo = h < 0.35f ? 2 : h < 0.6f ? 4 : h < 0.85f ? 0 : 5;
            else tipo = h < 0.38f ? 0 : h < 0.62f ? 1 : h < 0.84f ? 2 : h < 0.94f ? 3 : 5;
            Color petalo = Petalos[tipo].linear;
            Color tallo = C(0.36f, 0.54f, 0.24f);
            int n = 1 + (int)(h * 10f) % 2;
            for (int i = 0; i < n; i++)
            {
                float ang = i * 2.1f + h * 11f;
                Vector3 b = pie + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * 0.22f * i;
                float alto = 0.24f + 0.26f * Mathf.Abs(Mathf.Sin(i * 2.7f + h * 13f));
                Vector3 cab = b + Vector3.up * alto;
                Vector3 lado = new Vector3(0.015f, 0, 0.015f);
                m.Emision = 0f;
                m.TriVivo(b - lado, b + lado, cab, tallo, tallo, tallo, 0f, 0f, 0.8f);
                m.Emision = 0.35f + 0.25f * h;
                float r = 0.08f + 0.05f * h;
                Vector3 centro = cab + Vector3.up * 0.02f;
                for (int k = 0; k < 5; k++)
                {
                    float a0 = k * Mathf.PI * 2f / 5f + ang, a1 = a0 + 0.62f, a2 = a0 - 0.62f;
                    Vector3 punta = centro + new Vector3(Mathf.Cos(a0), 0.3f, Mathf.Sin(a0)) * r;
                    Vector3 l1 = centro + new Vector3(Mathf.Cos(a1), 0.18f, Mathf.Sin(a1)) * r * 0.55f;
                    Vector3 l2 = centro + new Vector3(Mathf.Cos(a2), 0.18f, Mathf.Sin(a2)) * r * 0.55f;
                    Color pc = petalo * 1.04f;
                    m.TriVivo(centro, l1, punta, petalo * 0.92f, pc, pc, 0.8f, 0.8f, 0.9f);
                    m.TriVivo(centro, punta, l2, petalo * 0.92f, pc, pc, 0.8f, 0.9f, 0.8f);
                }
            }
            m.Emision = 0f;
            m.Pivote = null;
            m.Corazon = 0f;
        }

        public static void Arbusto(Malla m, Vector3 pie, float tam, float h, bool corazon)
        {
            m.Corazon = corazon ? 1f : 0f;
            m.Pivote = pie;
            m.Luz = LuzSol.En(pie.x, pie.z);
            m.Col = Color.Lerp(C(0.44f, 0.62f, 0.34f), C(0.56f, 0.70f, 0.40f), h);
            m.Balanceo = 0.5f;
            m.Bola(pie + Vector3.up * tam * 0.45f, new Vector3(tam, tam * 0.7f, tam * 0.9f), 4, 7,
                d => 0.8f + 0.35f * Mathf.PerlinNoise(d.x * 2.1f + h * 10f, d.z * 2.1f + d.y));
            Color f = Petalos[h > 0.5f ? 1 : 0].linear;
            m.Emision = 0.3f;
            for (int i = 0; i < 7; i++)
            {
                float a = i * 1.3f + h * 9f;
                Vector3 q = pie + new Vector3(Mathf.Cos(a) * tam * 0.85f, tam * (0.5f + 0.3f * Mathf.Sin(a * 2f)), Mathf.Sin(a) * tam * 0.75f);
                m.TriVivo(q, q + new Vector3(0.14f, 0.05f, 0), q + new Vector3(0.05f, 0.16f, 0.06f), f, f, f, 0.5f, 0.5f, 0.5f);
            }
            m.Emision = 0f;
            m.Balanceo = 0f;
            m.Pivote = null;
            m.Corazon = 0f;
        }
    }
}
