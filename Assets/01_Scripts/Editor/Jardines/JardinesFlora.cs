using System.Collections.Generic;
using HuellasDeLuz.Jardines;
using UnityEditor;
using UnityEngine;
using static HuellasDeLuz.Jardines.MundoJardines;

namespace HuellasDeLuz.EditorTools.Jardines
{
    public enum TipoArbol { Gigante, Medio, Flor, Valle }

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
    /// Flora del Mundo 4: gigantes de tronco recto y raíces de contrafuerte, árboles medianos, árboles de flor (en el
    /// Corazón, perla y lavanda), helechos, hierba, flores con luz propia, arbustos, rocas con musgo, troncos caídos y
    /// barbas de musgo colgante. Se planta por zonas con reglas: nunca sobre los senderos, el agua ni los claros de los
    /// acertijos. Todo se agrupa en trozos de 40 m: árboles («Flora») y plantas bajas («Plantas», que se recogen a lo lejos).
    /// </summary>
    public static class Flora
    {
        public static readonly List<PlanArbol> Arboles = new List<PlanArbol>();
        static readonly List<(Vector2 p, float r)> Claros = new List<(Vector2, float)>();

        static Color C(float r, float g, float b) => Terreno.C(r, g, b);

        // ------------------------------------------------------------------ reglas del sitio

        static float Pendiente(float x, float z)
        {
            const float e = 1.2f;
            float hx = Altura(x + e, z) - Altura(x - e, z), hz = Altura(x, z + e) - Altura(x, z - e);
            return Mathf.Atan(Mathf.Sqrt(hx * hx + hz * hz) / (2f * e)) * Mathf.Rad2Deg;
        }

        /// <summary>¿Hay agua (o la habrá) en este punto?</summary>
        public static bool EnAgua(float x, float z, float margen = 0f)
        {
            if (z > 160f && z < 205f && x > -75f && x < 50f && Mathf.Abs(z - EjeArroyo(x)) < 3.6f + margen) return true;
            if (D(x, z, new Vector2(-31f, 58f)) < 8.5f + margen) return true;
            if (z > 240f && z < 374f && Mathf.Abs(x - EjeCauce(z)) < 4.5f + margen && Altura(x, z) < 13f) return true;
            if (D(x, z, Remanso) < 10f + margen) return true;
            if (z > 360f && z < 402f && Altura(x, z) < 9.5f) return true;
            if (D(x, z, CentroBalsa) < 9f + margen || D(x, z, Fuente) < 5.5f + margen) return true;
            if (D(x, z, Estanque) < 8f + margen) return true;
            return false;
        }

        static bool EnClaro(float x, float z, float margen)
        {
            foreach (var c in Claros)
                if (D(x, z, c.p) < c.r + margen) return true;
            return false;
        }

        static void PrepararClaros()
        {
            Claros.Clear();
            Claros.Add((Llegada, 9f));
            Claros.Add((Brote1, 8f));
            Claros.Add((Brote2, 9f));
            Claros.Add((Brote3, 8f));
            Claros.Add((MuroRaices, 9f));
            Claros.Add((new Vector2(40f, 163f), 10f));    // mirador
            Claros.Add((new Vector2(Arbol.x, Arbol.z), 19f));
            Claros.Add((Semilla1, 6f));
            Claros.Add((Semilla2, 6f));
            Claros.Add((Semilla3, 6f));
            Claros.Add((Contemplacion, 10f));
            Claros.Add((new Vector2(0f, 80f), 7f));
            Claros.Add((new Vector2(-3f, 130f), 7f));
            Claros.Add((new Vector2(0f, 455f), 8f));
        }

        static float Hash(float x, float z, int s)
        {
            uint h = (uint)(Mathf.RoundToInt(x * 13.7f) * 73856093) ^ (uint)(Mathf.RoundToInt(z * 11.3f) * 19349663) ^ (uint)(s * 83492791);
            h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
            return (h & 0xFFFFFF) / (float)0x1000000;
        }

        /// <summary>Recorre una rejilla con desplazamiento aleatorio: un candidato por celda.</summary>
        static IEnumerable<Vector2> Rejilla(float x0, float x1, float z0, float z1, float celda, int semilla)
        {
            for (float x = x0; x < x1; x += celda)
                for (float z = z0; z < z1; z += celda)
                {
                    float jx = Hash(x, z, semilla), jz = Hash(z, x, semilla + 1);
                    yield return new Vector2(x + jx * celda, z + jz * celda);
                }
        }

        // ------------------------------------------------------------------ plan de los árboles

        public static void Planear()
        {
            Arboles.Clear();
            PrepararClaros();
            int sem = 1;

            // Z1–Z2: el Bosque de los Gigantes y el Sendero de la Luz. Celdas de 15 m en el valle, 20 m en las colinas.
            foreach (Vector2 p in Rejilla(X0, X1, -95f, 216f, 15f, 101))
            {
                float x = p.x, z = p.y;
                if (Hash(x, z, 7) > 0.82f) continue;
                if (x > 48f && z > 126f && z < 214f) continue;           // valle bajo del mirador: aparte
                if (DistanciaSendero(x, z) < 6.5f || EnAgua(x, z, 3f) || EnClaro(x, z, 4f)) continue;
                if (Pendiente(x, z) > 38f) continue;
                Plantar(TipoArbol.Gigante, x, z, 0.85f + 0.4f * Hash(x, z, 3), sem++);
            }
            // Medianos bajo los gigantes.
            foreach (Vector2 p in Rejilla(-75f, 75f, -70f, 214f, 11f, 102))
            {
                float x = p.x, z = p.y;
                if (Hash(x, z, 8) > 0.55f) continue;
                if (x > 47f && z > 126f && z < 214f) continue;
                if (x > 30f && z > 148f && z < 180f) continue;   // el mirador queda despejado
                if (DistanciaSendero(x, z) < 3.5f || EnAgua(x, z, 1.5f) || EnClaro(x, z, 2f) || Pendiente(x, z) > 32f) continue;
                if (Cerca(x, z, 5f)) continue;
                Plantar(TipoArbol.Medio, x, z, 0.8f + 0.5f * Hash(x, z, 4), sem++);
            }
            // Valle bajo del mirador: una alfombra de copas que se ve desde arriba.
            foreach (Vector2 p in Rejilla(62f, X1, 118f, 222f, 10f, 103))
            {
                if (Hash(p.x, p.y, 9) > 0.8f || Natural(p.x, p.y) > -18f) continue;
                // Más bajos cerca del acantilado: desde el mirador son una alfombra de copas, no una pared.
                float cerca = 1f - S(62f, 100f, p.x);
                Plantar(TipoArbol.Valle, p.x, p.y, Mathf.Lerp(1.1f + 0.6f * Hash(p.x, p.y, 5), 0.75f + 0.25f * Hash(p.x, p.y, 5), cerca), sem++);
            }

            // Z3: gigantes en los bordes altos del cañón (sus copas asoman sobre el cañón) y algún árbol en el fondo.
            foreach (Vector2 p in Rejilla(X0, X1, 222f, 440f, 16f, 104))
            {
                float x = p.x, z = p.y;
                if (Hash(x, z, 10) > 0.75f) continue;
                float h = Altura(x, z);
                bool arriba = h > 55f && Pendiente(x, z) < 30f;
                if (!arriba) continue;
                if (z > 396f && z < 436f && x > -32f && x < 42f) continue;  // terrazas de la cabecera: aparte
                Plantar(TipoArbol.Gigante, x, z, 0.8f + 0.35f * Hash(x, z, 6), sem++);
            }
            foreach (Vector2 p in Rejilla(-30f, 30f, 236f, 362f, 13f, 105))
            {
                float x = p.x, z = p.y;
                if (Hash(x, z, 11) > 0.45f) continue;
                if (Altura(x, z) > 16f || DistanciaSendero(x, z) < 3f || EnAgua(x, z, 1.5f) || Pendiente(x, z) > 25f) continue;
                Plantar(TipoArbol.Medio, x, z, 0.75f + 0.4f * Hash(x, z, 12), sem++);
            }
            // Terrazas de la cabecera: árboles de flor junto a la fuente y la balsa.
            foreach (Vector2 p in Rejilla(-30f, 40f, 400f, 436f, 9f, 106))
            {
                float x = p.x, z = p.y;
                if (Hash(x, z, 13) > 0.5f) continue;
                float h = Altura(x, z);
                if (h < 39f || DistanciaSendero(x, z) < 3f || EnAgua(x, z, 2f) || Pendiente(x, z) > 25f || Cerca(x, z, 6f)) continue;
                Plantar(TipoArbol.Flor, x, z, 0.8f + 0.3f * Hash(x, z, 14), sem++);
            }

            // Z4: el Corazón. Gigantes sobre el muro, árboles de flor en corona, el valle del norte.
            foreach (Vector2 p in Rejilla(X0, X1, 436f, Z1, 15f, 107))
            {
                float x = p.x, z = p.y;
                if (Hash(x, z, 15) > 0.78f) continue;
                float r = D(x, z, new Vector2(Arbol.x, Arbol.z));
                float h = Altura(x, z);
                if (h > 40f && Pendiente(x, z) < 34f) Plantar(TipoArbol.Gigante, x, z, 0.85f + 0.3f * Hash(x, z, 16), sem++);
                else if (h < -40f) Plantar(TipoArbol.Valle, x, z, 1.2f + 0.6f * Hash(x, z, 17), sem++);
                else if (r > 30f && r < 50f && h < 22f && DistanciaSendero(x, z) > 4f && !EnAgua(x, z, 2f) && !EnClaro(x, z, 3f) && !Cerca(x, z, 9f))
                    Plantar(TipoArbol.Flor, x, z, 1f + 0.35f * Hash(x, z, 18), sem++);
            }
            foreach (PlanArbol a in Arboles)
                foreach (var c in a.Copas)
                    LuzSol.Copa(c.c, Mathf.Max(c.r.x, c.r.z), a.Tipo == TipoArbol.Gigante ? 0.85f : a.Tipo == TipoArbol.Valle ? 0.7f : 0.6f);
        }

        static bool Cerca(float x, float z, float r)
        {
            foreach (PlanArbol a in Arboles)
                if (D(x, z, new Vector2(a.Base.x, a.Base.z)) < r + a.Radio) return true;
            return false;
        }

        static void Plantar(TipoArbol tipo, float x, float z, float escala, int semilla)
        {
            var a = new PlanArbol { Tipo = tipo, Base = new Vector3(x, Altura(x, z), z), Escala = escala, Semilla = semilla };
            var azar = new System.Random(semilla * 7 + 3);
            float R() => (float)azar.NextDouble();
            switch (tipo)
            {
                case TipoArbol.Gigante:
                {
                    a.Radio = (1.3f + 0.9f * R()) * escala;
                    a.Alto = (36f + 12f * R()) * escala;
                    int n = 5 + azar.Next(4);
                    for (int i = 0; i < n; i++)
                    {
                        float ang = i * Mathf.PI * 2f / n + R() * 0.8f;
                        float dist = (3f + 6f * R()) * escala;
                        float y = a.Alto * (0.72f + 0.3f * R());
                        a.Copas.Add((a.Base + new Vector3(Mathf.Cos(ang) * dist, y, Mathf.Sin(ang) * dist),
                            new Vector3(6.5f + 3.5f * R(), 3.5f + 1.8f * R(), 6.5f + 3.5f * R()) * escala));
                    }
                    a.Copas.Add((a.Base + Vector3.up * a.Alto * 1.02f, new Vector3(7f, 4.5f, 7f) * escala));
                    break;
                }
                case TipoArbol.Medio:
                case TipoArbol.Flor:
                {
                    a.Radio = (0.28f + 0.2f * R()) * escala;
                    a.Alto = (tipo == TipoArbol.Flor ? 7f : 9f + 5f * R()) * escala;
                    int n = 2 + azar.Next(3);
                    for (int i = 0; i < n; i++)
                    {
                        float ang = R() * Mathf.PI * 2f;
                        float dist = (0.8f + 1.6f * R()) * escala;
                        a.Copas.Add((a.Base + new Vector3(Mathf.Cos(ang) * dist, a.Alto * (0.75f + 0.3f * R()), Mathf.Sin(ang) * dist),
                            new Vector3(2.6f + 1.4f * R(), 1.8f + 0.8f * R(), 2.6f + 1.4f * R()) * escala));
                    }
                    break;
                }
                case TipoArbol.Valle:
                {
                    a.Radio = 0.6f * escala;
                    a.Alto = (12f + 6f * R()) * escala;
                    a.Copas.Add((a.Base + Vector3.up * a.Alto, new Vector3(6f + 2f * R(), 4f + R() * 1.5f, 6f + 2f * R()) * escala));
                    if (R() > 0.4f)
                        a.Copas.Add((a.Base + new Vector3(3f * R() - 1.5f, a.Alto * 0.8f, 3f * R() - 1.5f) * 1f, new Vector3(4.5f, 3f, 4.5f) * escala));
                    break;
                }
            }
            Arboles.Add(a);
        }

        // ------------------------------------------------------------------ construcción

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
                c.y = Natural(c.x, c.z);
                t = new Trozo
                {
                    Arboles = new Pieza($"Arboles_{k.x:00}_{k.y:00}", c),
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
                if (a.Tipo != TipoArbol.Valle && a.Base.z >= Z0 && a.Base.z <= Z1)
                {
                    Obra o = obraDe[new Vector2Int(Mathf.FloorToInt((a.Base.x - X0) / Terreno.Trozo), Mathf.FloorToInt((a.Base.z - Z0) / Terreno.Trozo))];
                    Tronco(o, a);
                }
            }
            Sotobosque(zonas, entorno);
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
            float alto = Mathf.Min(a.Alto, 14f);
            go.transform.position = a.Base + Vector3.up * (alto * 0.5f - 1f);
            var c = go.AddComponent<CapsuleCollider>();
            c.radius = a.Tipo == TipoArbol.Gigante ? a.Radio * 1.15f : Mathf.Max(0.3f, a.Radio);
            c.height = alto;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        // ------------------------------------------------------------------ un árbol

        public static void ConstruirArbol(Pieza p, PlanArbol a)
        {
            var azar = new System.Random(a.Semilla * 31 + 17);
            float R() => (float)azar.NextDouble();
            Malla cor = p[MatJ.Corteza];
            Malla copa = p[MatJ.Copa];
            Malla planta = p[MatJ.Planta];
            bool corazon = a.Base.z > 440f && a.Base.y < 30f;
            float marca = corazon ? 1f : 0f;
            cor.Corazon = marca; copa.Corazon = marca; planta.Corazon = marca;
            Vector3 b = a.Base + Vector3.down * 1.2f;
            float r0 = a.Radio;
            float H = a.Alto;
            float fase = R() * 6.28f;

            // Tronco: corteza clara gris verdosa (gigantes) o parda (medianos).
            Color corteza = a.Tipo == TipoArbol.Gigante ? Color.Lerp(C(0.48f, 0.45f, 0.38f), C(0.40f, 0.40f, 0.34f), R())
                : a.Tipo == TipoArbol.Flor ? C(0.52f, 0.46f, 0.42f) : C(0.40f, 0.33f, 0.26f);
            cor.Col = corteza;
            cor.Luz = LuzSol.En(a.Base + Vector3.up * H * 0.5f);
            cor.Balanceo = 0f;
            if (a.Tipo == TipoArbol.Gigante)
            {
                var perfil = new List<Vector2>();
                float[] ys = { 0f, 0.8f, 1.8f, 3.2f, 6f, 11f, 18f, H * 0.6f, H * 0.82f, H * 1.0f };
                foreach (float y in ys)
                {
                    float t = y / H;
                    float rr = r0 * (1f + 0.9f * (1f - S(0f, 3.5f, y))) * Mathf.Lerp(1f, 0.5f, t);
                    perfil.Add(new Vector2(rr, y));
                }
                float lob = 4 + azar.Next(3);
                cor.Torno(perfil, 12, new Marco(b, R() * 360f),
                    (ang, y) => 1f + (1f - S(0f, 4.5f, y)) * 0.55f * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(ang * lob + fase)), 3f) + 0.04f * Mathf.Sin(ang * 3f + y * 0.3f),
                    true, true);
                // Raíces de contrafuerte que se hunden en el musgo.
                int nr = 4 + azar.Next(3);
                for (int i = 0; i < nr; i++)
                {
                    float ang = i * Mathf.PI * 2f / nr + R() * 0.5f;
                    Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                    float largo = r0 * (2.6f + 1.8f * R());
                    var pts = new List<Vector3>();
                    var rad = new List<float>();
                    for (int k = 0; k <= 4; k++)
                    {
                        float t = k / 4f;
                        Vector3 q = a.Base + dir * (r0 * 0.7f + largo * t);
                        q.y = Mathf.Lerp(a.Base.y + r0 * 1.4f, Altura(q.x, q.z) - 0.25f, Mathf.Pow(t, 0.6f));
                        pts.Add(q);
                        rad.Add(r0 * Mathf.Lerp(0.45f, 0.1f, t));
                    }
                    cor.Tubo(pts, rad, 5, false);
                }
            }
            else
            {
                // Tronco algo curvo, en tramos.
                var pts = new List<Vector3>();
                var rad = new List<float>();
                Vector3 inclina = new Vector3(R() - 0.5f, 0f, R() - 0.5f) * 0.18f;
                for (int k = 0; k <= 5; k++)
                {
                    float t = k / 5f;
                    pts.Add(b + Vector3.up * H * 0.85f * t + inclina * H * t * t + new Vector3(Mathf.Sin(t * 5f + fase), 0, Mathf.Cos(t * 4f + fase)) * 0.15f * a.Escala);
                    rad.Add(r0 * Mathf.Lerp(1.25f, 0.45f, t));
                }
                cor.Tubo(pts, rad, a.Tipo == TipoArbol.Valle ? 5 : 6, false);
            }

            // Ramas hacia cada copa.
            cor.Balanceo = 0.15f;
            foreach (var c in a.Copas)
            {
                Vector3 desde = b + Vector3.up * Mathf.Min(c.c.y - b.y - c.r.y * 0.6f, H * 0.9f) * 0.8f;
                desde = new Vector3(Mathf.Lerp(b.x, c.c.x, 0.1f), desde.y, Mathf.Lerp(b.z, c.c.z, 0.1f));
                Vector3 hasta = c.c - Vector3.up * c.r.y * 0.3f;
                Vector3 medio = Vector3.Lerp(desde, hasta, 0.5f) + Vector3.up * 1.5f * a.Escala;
                float rr = a.Tipo == TipoArbol.Gigante ? r0 * 0.28f : r0 * 0.45f;
                cor.Tubo(new[] { desde, medio, hasta }, new[] { rr, rr * 0.7f, rr * 0.3f }, 5, false);
            }
            cor.Balanceo = 0f;

            // Copas: masas de hojas en varios verdes; las de flor, perla y lavanda.
            foreach (var c in a.Copas)
            {
                Color verde;
                switch (a.Tipo)
                {
                    case TipoArbol.Flor:
                        verde = R() < 0.5f ? C(0.88f, 0.86f, 0.94f) : Color.Lerp(C(0.76f, 0.68f, 0.90f), C(0.94f, 0.92f, 0.86f), R());
                        break;
                    case TipoArbol.Valle:
                        verde = Color.Lerp(C(0.26f, 0.46f, 0.20f), C(0.40f, 0.58f, 0.24f), R());
                        break;
                    default:
                        verde = Color.Lerp(C(0.22f, 0.42f, 0.17f), C(0.36f, 0.55f, 0.20f), R());
                        if (R() < 0.15f) verde = C(0.48f, 0.62f, 0.24f);
                        break;
                }
                copa.Col = verde;
                copa.Luz = Mathf.Lerp(LuzSol.En(c.c), 1f, 0.5f);
                copa.Balanceo = a.Tipo == TipoArbol.Gigante ? 1.4f : 1f;
                copa.Emision = a.Tipo == TipoArbol.Flor ? 0.15f : 0f;
                int filas = a.Tipo == TipoArbol.Valle ? 4 : 5, lados = a.Tipo == TipoArbol.Valle ? 7 : 9;
                float sem = c.c.x * 0.37f + c.c.z * 0.11f;
                copa.Bola(c.c, c.r, filas, lados, d =>
                    0.82f + 0.32f * Mathf.PerlinNoise(d.x * 1.7f + sem, d.z * 1.7f + d.y * 1.3f) + (d.y < -0.3f ? -0.18f : 0f));
                copa.Emision = 0f;
                // Mechones sueltos bajo la copa (rompen la silueta de bola).
                if (a.Tipo == TipoArbol.Gigante || a.Tipo == TipoArbol.Medio)
                {
                    int n = a.Tipo == TipoArbol.Gigante ? 5 : 2;
                    for (int i = 0; i < n; i++)
                    {
                        float ang = R() * 6.28f;
                        Vector3 q = c.c + new Vector3(Mathf.Cos(ang) * c.r.x * 0.95f, -c.r.y * (0.2f + 0.4f * R()), Mathf.Sin(ang) * c.r.z * 0.95f);
                        copa.Bola(q, c.r * (0.3f + 0.15f * R()), 3, 6, null);
                    }
                }
            }
            copa.Emision = 0f;

            // Barbas de musgo colgando de las ramas de los gigantes.
            if (a.Tipo == TipoArbol.Gigante && false)
            {
                planta.Col = C(0.55f, 0.62f, 0.42f);
                planta.Luz = 0.7f;
                int n = 3 + azar.Next(4);
                for (int i = 0; i < n; i++)
                {
                    var c = a.Copas[azar.Next(a.Copas.Count)];
                    Vector3 top = Vector3.Lerp(b + Vector3.up * (c.c.y - b.y - c.r.y), c.c - Vector3.up * c.r.y * 0.8f, 0.5f + 0.4f * R());
                    float largo = 2.5f + 4f * R();
                    float w = 0.35f + 0.3f * R();
                    Vector3 lado = new Vector3(Mathf.Cos(fase + i), 0, Mathf.Sin(fase + i)) * w;
                    Color arriba = planta.Col, abajo = planta.Col * 1.15f;
                    planta.QuadVivo(top - lado, top + lado, top + lado * 0.3f + Vector3.down * largo, top - lado * 0.3f + Vector3.down * largo,
                        arriba, arriba, abajo, abajo, 0.2f, 0.2f, 1.6f, 1.6f);
                }
            }
        }

        // ------------------------------------------------------------------ sotobosque

        static void Sotobosque(Dictionary<string, Obra> zonas, Obra entorno)
        {
            // Helechos: muchos en el bosque y en el fondo del cañón, a ambos lados del sendero.
            foreach (Vector2 p in Rejilla(-80f, 80f, -80f, 560f, 3.4f, 201))
            {
                float x = p.x, z = p.y;
                if (x > 47f && z > 126f && z < 214f) continue;
                if (x > 30f && z > 148f && z < 180f) continue;   // el mirador queda despejado
                float h = Altura(x, z);
                float ds = DistanciaSendero(x, z);
                if (ds < 0.6f || EnAgua(x, z, 0.4f) || EnClaro(x, z, -2f)) continue;
                float pend = Pendiente(x, z);
                if (pend > 34f) continue;
                float dens = z < 228f ? 0.62f : z < 440f ? (h < 16f ? 0.5f : 0.3f) : 0.12f;
                dens *= 1f - S(30f, 60f, Mathf.Abs(x)) * 0.8f;
                dens *= Mathf.Lerp(0.6f, 1.25f, 1f - S(2f, 14f, ds));   // más junto al sendero: se ven y se apartan
                if (Hash(x, z, 21) > dens) continue;
                Trozo t = TrozoEn(x, z, zonas, entorno);
                Helecho(t.Plantas[MatJ.Planta], new Vector3(x, h, z), 0.8f + 0.7f * Hash(x, z, 22), Hash(x, z, 23), z > 440f);
            }
            // Hierba: claros con sol, praderas de la cabecera y del Corazón.
            foreach (Vector2 p in Rejilla(-80f, 80f, -80f, 560f, 2.2f, 202))
            {
                float x = p.x, z = p.y;
                if (x > 47f && z > 126f && z < 214f) continue;
                if (x > 30f && z > 148f && z < 180f) continue;   // el mirador queda despejado
                float h = Altura(x, z);
                if (DistanciaSendero(x, z) < 0.2f || EnAgua(x, z, 0.2f)) continue;
                if (Pendiente(x, z) > 30f) continue;
                float luz = LuzSol.En(x, z);
                float dens = z > 440f && h < 30f ? 0.75f : (z > 396f && z < 440f && h > 38f) ? 0.6f : 0.08f + 0.5f * S(0.45f, 0.9f, luz);
                if (Hash(x, z, 24) > dens) continue;
                Trozo t = TrozoEn(x, z, zonas, entorno);
                Hierba(t.Plantas[MatJ.Planta], new Vector3(x, h, z), 0.6f + 0.6f * Hash(x, z, 25), Hash(x, z, 26), z > 440f && h < 30f);
            }
            // Flores con luz propia: pocas en el bosque (junto al sendero), más en los claros, muchas en el Corazón.
            foreach (Vector2 p in Rejilla(-70f, 70f, -70f, 560f, 2.6f, 203))
            {
                float x = p.x, z = p.y;
                if (x > 47f && z > 126f && z < 214f) continue;
                if (x > 30f && z > 148f && z < 180f) continue;   // el mirador queda despejado
                float h = Altura(x, z);
                float ds = DistanciaSendero(x, z);
                if (ds < 0.3f || EnAgua(x, z, 0.3f) || Pendiente(x, z) > 30f) continue;
                bool corazon = z > 440f && h < 30f;
                float dens = corazon ? 0.5f : (z > 396f && z < 440f && h > 38f) ? 0.35f : 0.05f + 0.2f * (1f - S(1f, 6f, ds));
                if (Hash(x, z, 27) > dens) continue;
                Trozo t = TrozoEn(x, z, zonas, entorno);
                Flores(t.Plantas[MatJ.Flor], new Vector3(x, h, z), Hash(x, z, 28), corazon);
            }
            // Arbustos.
            foreach (Vector2 p in Rejilla(-75f, 75f, -80f, 560f, 6f, 204))
            {
                float x = p.x, z = p.y;
                if (x > 47f && z > 126f && z < 214f) continue;
                if (x > 30f && z > 148f && z < 180f) continue;   // el mirador queda despejado
                float h = Altura(x, z);
                if (DistanciaSendero(x, z) < 1.6f || EnAgua(x, z, 1f) || EnClaro(x, z, 0f) || Pendiente(x, z) > 32f) continue;
                if (Hash(x, z, 29) > (z > 440f ? 0.35f : 0.28f)) continue;
                Trozo t = TrozoEn(x, z, zonas, entorno);
                Arbusto(t.Plantas[MatJ.Planta], new Vector3(x, h, z), 0.7f + 0.8f * Hash(x, z, 30), Hash(x, z, 31), z > 440f && h < 30f);
            }
            // Rocas con musgo y troncos caídos (van con los árboles: no se recogen a lo lejos).
            foreach (Vector2 p in Rejilla(-80f, 80f, -80f, 560f, 9f, 205))
            {
                float x = p.x, z = p.y;
                if (x > 47f && z > 126f && z < 214f) continue;
                if (x > 30f && z > 148f && z < 180f) continue;   // el mirador queda despejado
                float h = Altura(x, z);
                if (DistanciaSendero(x, z) < 2.5f || EnAgua(x, z, 0f) || EnClaro(x, z, 1f)) continue;
                float hz = Hash(x, z, 32);
                Trozo t = TrozoEn(x, z, zonas, entorno);
                if (hz < 0.16f) Roca(t.Arboles, new Vector3(x, h, z), 0.8f + 2.2f * Hash(x, z, 33), Hash(x, z, 34));
                else if (hz < 0.21f && z < 360f && Pendiente(x, z) < 20f) TroncoCaido(t.Arboles, new Vector3(x, h, z), Hash(x, z, 35));
            }
            // Peñascos al pie de las paredes del cañón (rompen la línea del relieve).
            foreach (Vector2 p in Rejilla(-40f, 40f, 232f, 400f, 5f, 206))
            {
                float x = p.x, z = p.y;
                float d = Mathf.Abs(x - EjeCanon(z)) - AnchoCanon(z);
                if (d < -0.5f || d > 3f || Hash(x, z, 36) > 0.5f) continue;
                if (DistanciaSendero(x, z) < 2f) continue;
                Trozo t = TrozoEn(x, z, zonas, entorno);
                Roca(t.Arboles, new Vector3(x, Altura(x, z), z), 1.5f + 2.5f * Hash(x, z, 37), Hash(x, z, 38));
            }
            // Helechos colgantes y hiedra en las paredes del cañón.
            foreach (Vector2 p in Rejilla(-45f, 45f, 236f, 436f, 3.5f, 207))
            {
                float x = p.x, z = p.y;
                float pend = Pendiente(x, z);
                if (pend < 45f || Hash(x, z, 39) > 0.35f) continue;
                float h = Altura(x, z);
                if (h < 13f || h > 68f) continue;
                Trozo t = TrozoEn(x, z, zonas, entorno);
                Colgante(t.Plantas[MatJ.Planta], new Vector3(x, h, z), Hash(x, z, 40));
            }
        }

        public static void Helecho(Malla m, Vector3 pie, float tam, float h, bool corazon)
        {
            m.Corazon = corazon ? 1f : 0f;
            m.Pivote = pie;
            m.Retraso = 0f;
            m.Luz = LuzSol.En(pie.x, pie.z);
            int n = 6 + (int)(h * 3f);
            Color baseC = Color.Lerp(C(0.18f, 0.34f, 0.12f), C(0.24f, 0.40f, 0.14f), h);
            Color punta = Color.Lerp(C(0.42f, 0.62f, 0.22f), C(0.55f, 0.70f, 0.26f), h);
            for (int i = 0; i < n; i++)
            {
                float ang = i * Mathf.PI * 2f / n + h * 6f + Mathf.Sin(i * 2.3f) * 0.3f;
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                Vector3 lado = Vector3.Cross(Vector3.up, dir);
                float L = tam * (0.9f + 0.4f * Mathf.Abs(Mathf.Sin(i * 1.7f + h * 9f)));
                float alza = 0.55f + 0.35f * Mathf.Sin(i * 3.1f + h * 4f);
                Vector3 prev = pie + Vector3.up * 0.05f;
                float wPrev = 0.02f;
                const int seg = 4;
                for (int k = 1; k <= seg; k++)
                {
                    float t = k / (float)seg;
                    Vector3 q = pie + dir * L * t + Vector3.up * L * (alza * t - 0.75f * t * t * t * alza + 0.08f);
                    float w = L * 0.2f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, t * 1.05f)) + 0.01f;
                    Color c0 = Color.Lerp(baseC, punta, t - 0.25f), c1 = Color.Lerp(baseC, punta, t);
                    float s0 = (t - 0.25f) * 1.2f, s1 = t * 1.2f;
                    // Dos medias hojas algo levantadas en el nervio: la fronda tiene volumen.
                    Vector3 nervio = Vector3.up * w * 0.25f;
                    m.QuadVivo(prev, q, q + lado * w - nervio, prev + lado * wPrev - nervio, c0, c1, c1, c0, s0, s1, s1, s0);
                    m.QuadVivo(prev, prev - lado * wPrev - nervio, q - lado * w - nervio, q, c0, c0, c1, c1, s0, s0, s1, s1);
                    prev = q;
                    wPrev = w;
                }
            }
            m.Pivote = null;
            m.Corazon = 0f;
        }

        public static void Hierba(Malla m, Vector3 pie, float tam, float h, bool corazon)
        {
            m.Corazon = corazon ? 1f : 0f;
            m.Pivote = pie;
            m.Luz = LuzSol.En(pie.x, pie.z);
            Color baseC = C(0.24f, 0.40f, 0.14f), punta = Color.Lerp(C(0.52f, 0.68f, 0.26f), C(0.66f, 0.74f, 0.36f), h);
            int n = 6;
            for (int i = 0; i < n; i++)
            {
                float ang = i * 2.4f + h * 7f;
                Vector3 off = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * 0.18f * ((i % 3) + 0.5f) * tam;
                Vector3 b = pie + off;
                Vector3 lado = new Vector3(-Mathf.Sin(ang), 0, Mathf.Cos(ang)) * 0.045f * tam;
                float alto = tam * (0.45f + 0.35f * Mathf.Abs(Mathf.Sin(i * 1.9f + h * 5f)));
                Vector3 punto = b + Vector3.up * alto + off.normalized * alto * 0.35f;
                m.TriVivo(b - lado, b + lado, punto, baseC, baseC, punta, 0f, 0f, 1.2f);
            }
            m.Pivote = null;
            m.Corazon = 0f;
        }

        static readonly Color[] Petalos =
        {
            new Color(0.95f, 0.93f, 0.86f), // perla
            new Color(0.78f, 0.70f, 0.93f), // lavanda
            new Color(0.99f, 0.86f, 0.52f), // oro
            new Color(0.66f, 0.90f, 0.86f), // turquesa claro
            new Color(0.96f, 0.80f, 0.84f), // rosa pálido (escaso)
        };

        public static void Flores(Malla m, Vector3 pie, float h, bool corazon)
        {
            m.Corazon = corazon ? 1f : 0f;
            m.Pivote = pie;
            m.Luz = LuzSol.En(pie.x, pie.z);
            int tipo = h < 0.36f ? 0 : h < 0.62f ? 1 : h < 0.8f ? 2 : h < 0.95f ? 3 : 4;
            Color petalo = Petalos[tipo].linear;
            Color tallo = C(0.26f, 0.44f, 0.16f);
            int n = 2 + (int)(h * 10f) % 3;
            for (int i = 0; i < n; i++)
            {
                float ang = i * 2.1f + h * 11f;
                Vector3 b = pie + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * 0.22f * i;
                float alto = 0.28f + 0.3f * Mathf.Abs(Mathf.Sin(i * 2.7f + h * 13f));
                Vector3 cab = b + Vector3.up * alto;
                Vector3 lado = new Vector3(0.015f, 0, 0.015f);
                m.Emision = 0f;
                m.TriVivo(b - lado, b + lado, cab, tallo, tallo, tallo, 0f, 0f, 0.8f);
                // Corola de cinco pétalos inclinada hacia la luz.
                m.Emision = 0.55f + 0.3f * h;
                float r = 0.09f + 0.05f * h;
                Vector3 centro = cab + Vector3.up * 0.02f;
                for (int k = 0; k < 5; k++)
                {
                    float a0 = k * Mathf.PI * 2f / 5f + ang, a1 = a0 + 0.55f, a2 = a0 - 0.55f;
                    Vector3 punta = centro + new Vector3(Mathf.Cos(a0), 0.35f, Mathf.Sin(a0)) * r;
                    Vector3 l1 = centro + new Vector3(Mathf.Cos(a1), 0.2f, Mathf.Sin(a1)) * r * 0.55f;
                    Vector3 l2 = centro + new Vector3(Mathf.Cos(a2), 0.2f, Mathf.Sin(a2)) * r * 0.55f;
                    Color pc = petalo * 1.05f;
                    m.TriVivo(centro, l1, punta, petalo * 0.9f, pc, pc, 0.8f, 0.8f, 0.9f);
                    m.TriVivo(centro, punta, l2, petalo * 0.9f, pc, pc, 0.8f, 0.9f, 0.8f);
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
            m.Col = Color.Lerp(C(0.20f, 0.38f, 0.16f), C(0.32f, 0.50f, 0.20f), h);
            m.Balanceo = 0.5f;
            m.Bola(pie + Vector3.up * tam * 0.45f, new Vector3(tam, tam * 0.7f, tam * 0.9f), 4, 7,
                d => 0.8f + 0.35f * Mathf.PerlinNoise(d.x * 2.1f + h * 10f, d.z * 2.1f + d.y));
            if (h > 0.6f)
            {
                // Bayas o flores pequeñas.
                Color f = (h > 0.8f ? Petalos[1] : Petalos[0]).linear;
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 1.3f + h * 9f;
                    Vector3 q = pie + new Vector3(Mathf.Cos(a) * tam * 0.85f, tam * (0.5f + 0.3f * Mathf.Sin(a * 2f)), Mathf.Sin(a) * tam * 0.75f);
                    m.TriVivo(q, q + new Vector3(0.12f, 0.05f, 0), q + new Vector3(0.05f, 0.14f, 0.06f), f, f, f, 0.5f, 0.5f, 0.5f);
                }
            }
            m.Balanceo = 0f;
            m.Pivote = null;
            m.Corazon = 0f;
        }

        public static void Colgante(Malla m, Vector3 pie, float h)
        {
            m.Pivote = pie;
            m.Luz = LuzSol.En(pie.x, pie.z);
            Color c = Color.Lerp(C(0.24f, 0.44f, 0.18f), C(0.40f, 0.56f, 0.22f), h);
            // Cortina de hojas que cae por la pared.
            float largo = 1.5f + 2.5f * h;
            Vector3 fuera = Vector3.Cross(Vector3.Cross(Vector3.up, new Vector3(h - 0.5f, 0, 1)), Vector3.up).normalized;
            for (int i = 0; i < 3; i++)
            {
                Vector3 top = pie + new Vector3(Mathf.Cos(i * 2f + h * 5f), 0.3f, Mathf.Sin(i * 2f + h * 5f)) * 0.5f;
                Vector3 l = new Vector3(0.4f, 0, 0.4f) * (0.6f + 0.3f * i);
                m.QuadVivo(top - l, top + l, top + l * 0.5f + Vector3.down * largo, top - l * 0.5f + Vector3.down * largo, c, c, c * 1.2f, c * 1.2f, 0.1f, 0.1f, 0.9f, 0.9f);
            }
            m.Pivote = null;
        }

        public static void Roca(Pieza p, Vector3 pie, float tam, float h)
        {
            Malla m = p[MatJ.Roca];
            m.Col = Color.Lerp(C(0.45f, 0.46f, 0.40f), C(0.38f, 0.42f, 0.36f), h);
            m.Luz = LuzSol.En(pie.x, pie.z);
            Quaternion giro = Quaternion.Euler(h * 20f - 10f, h * 360f, h * 14f - 7f);
            m.Bola(pie + Vector3.up * tam * 0.25f, new Vector3(tam, tam * (0.55f + 0.3f * h), tam * (0.8f + 0.3f * h)), 5, 8,
                d => 0.82f + 0.3f * Mathf.PerlinNoise(d.x * 2.3f + h * 20f, d.z * 2.3f + d.y * 1.7f) - (d.y < -0.2f ? 0.1f : 0f), giro);
            if (tam > 1.4f)
                p.Colision.Bola(pie + Vector3.up * tam * 0.2f, new Vector3(tam, tam * 0.65f, tam * 0.9f) * 0.92f, 3, 6, null, giro);
        }

        public static void TroncoCaido(Pieza p, Vector3 pie, float h)
        {
            Malla m = p[MatJ.Corteza];
            m.Col = C(0.40f, 0.36f, 0.28f);
            m.Luz = LuzSol.En(pie.x, pie.z);
            float ang = h * 360f;
            Vector3 dir = Quaternion.Euler(0, ang, 0) * Vector3.forward;
            float largo = 7f + 7f * h, r = 0.55f + 0.45f * h;
            var pts = new List<Vector3>();
            var rad = new List<float>();
            for (int k = 0; k <= 4; k++)
            {
                Vector3 q = pie + dir * (largo * (k / 4f - 0.5f));
                q.y = Altura(q.x, q.z) + r * 0.6f;
                pts.Add(q);
                rad.Add(r * (1f - 0.15f * k / 4f));
            }
            m.Tubo(pts, rad, 7, true);
            p.Colision.Tubo(pts, rad, 5, true);
            // Musgo y helechos pequeños encima.
            Malla v = p[MatJ.Planta];
            for (int k = 1; k < 4; k++)
                Helecho(v, pts[k] + Vector3.up * rad[k] * 0.8f, 0.45f, h + k * 0.2f, false);
        }
    }
}
