using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.Reino
{
    /// <summary>Un sendero del mundo: polilínea con su semiancho. Los puntos con y = NaN siguen el relieve natural.</summary>
    public sealed class Sendero
    {
        public readonly string Id;
        public Vector3[] P;
        public readonly float Ancho;
        /// <summary>Índices de los tramos (i → i+1) que no se tallan en el relieve: puentes.</summary>
        public readonly HashSet<int> Puentes = new HashSet<int>();
        /// <summary>Falso: el sendero existe para la guía y las pruebas pero no se talla (el Gran Puente, el puente de A1).</summary>
        public bool Tallar = true;

        public Sendero(string id, float ancho, params Vector3[] puntos) { Id = id; Ancho = ancho; P = puntos; }
        public Sendero Puente(params int[] tramos) { foreach (int t in tramos) Puentes.Add(t); return this; }
    }

    /// <summary>
    /// Geografía de El Reino de los Perritos (Mundo 6), compartida por el constructor del editor y por el juego:
    /// islas sobre un océano de nubes, el Gran Puente, los senderos y los puntos de los acertijos.
    /// Metros; +X este, +Y arriba, +Z norte. El amanecer está al norte, detrás del santuario: todo el viaje camina hacia él.
    ///
    ///  · Z1 El Gran Puente de la Luz (z −50…256): balcón de llegada y puente de 250 m sobre las nubes; tres luces (A0).
    ///  · Z2 Las Praderas Eternas (z 256…470): colinas suaves, arroyos que caen a las nubes, perritos jugando.
    ///  · Z3 El Valle de los Encuentros (z 470…660): valle con cascadas, río de luz, templete y miradores; el puente
    ///    incompleto del norte (A1).
    ///  · Z4 El Jardín del Recuerdo (z 660…808): isla del árbol monumental, lago y tres flores antiguas (A2).
    ///  · Z5 El Prado del Reencuentro (z 808…1090): prado abierto hacia el horizonte de nubes.
    /// </summary>
    public static class MundoReino
    {
        public const string Escena = "Mundo5_ReinoDeLosPerritos";

        // ------------------------------------------------------------ límites del relieve
        public const float X0 = -160f, X1 = 160f, Z0 = -70f, Z1 = 1090f;
        /// <summary>Cota del vacío bajo las islas (oculta por el mar de nubes).</summary>
        public const float Vacio = -90f;
        /// <summary>Techo del mar de nubes.</summary>
        public const float CotaNubes = 6f;

        // ------------------------------------------------------------ el Gran Puente
        public const float CotaPuente = 42f;
        public const float PuenteZ0 = 0f, PuenteZ1 = 252f;
        public const float MedioAnchoPuente = 5f;
        /// <summary>Separación entre pilas (un gran arco entre cada dos).</summary>
        public const float Vano = 28f;

        // ------------------------------------------------------------ cotas fijas
        public const float CotaValle = 34f;
        public const float CotaTerraza = 46f;
        public const float CotaJardin = 36.5f;
        public const float CotaPrado = 38.5f;

        // ------------------------------------------------------------ puntos clave (x, z)
        public static readonly Vector2 Llegada = new Vector2(0f, -18f);

        // A0 · Las Luces del Camino: tres balcones del puente.
        public static readonly Vector2 Luz1 = new Vector2(-8.2f, 70f);
        public static readonly Vector2 Luz2 = new Vector2(8.2f, 126f);
        public static readonly Vector2 Luz3 = new Vector2(-8.2f, 182f);
        public static readonly Vector2 Portal = new Vector2(0f, 256f);

        // Praderas
        public static readonly Vector2 ColinaOeste = new Vector2(-58f, 336f);
        public static readonly Vector2 ColinaEste = new Vector2(62f, 392f);
        public static readonly Vector2 PuenteArroyo = new Vector2(2f, 420f);

        // A1 · El Puente de las Estrellas
        public static readonly Vector2 Templete = new Vector2(27f, 560f);
        public static readonly Vector2 MiradorOeste = new Vector2(-60f, 590f);
        public static readonly Vector2 OrillaOeste = new Vector2(-22f, 608f);
        public static readonly Vector2 PozaEste1 = new Vector2(37f, 540f);
        public static readonly Vector2 PozaEste2 = new Vector2(39f, 614f);
        public static readonly Vector3 Fragmento1 = new Vector3(27f, 0f, 560f);
        public static readonly Vector3 Fragmento2 = new Vector3(-61.5f, 0f, 592f);
        public static readonly Vector3 Fragmento3 = new Vector3(-23.2f, 0f, 609f);
        public const float PuenteA1Z0 = 641f, PuenteA1Z1 = 677f;
        public const float CotaA1Sur = 34.4f, CotaA1Norte = 36.4f;
        public static readonly Vector2[] SoportesA1 = { new Vector2(-4.2f, 634.5f), new Vector2(0f, 632f), new Vector2(4.2f, 634.5f) };
        public static readonly Vector3 CascadaA1 = new Vector3(14f, 36.6f, 680f);

        // A2 · El Jardín del Amor
        public static readonly Vector3 Arbol = new Vector3(0f, CotaJardin, 738f);
        public static readonly Vector2 Flor1 = new Vector2(-16f, 730f);
        public static readonly Vector2 Flor2 = new Vector2(16f, 730f);
        public static readonly Vector2 Flor3 = new Vector2(0f, 756f);
        public static readonly Vector2 Lago = new Vector2(-35f, 722f);
        public static readonly Vector2 ArcoGlicinas = new Vector2(0f, 800f);

        // Z5 · El Prado del Reencuentro
        public static readonly Vector2 Reencuentro = new Vector2(0f, 902f);
        public static readonly Vector2 AparicionPerrita = new Vector2(0f, 1040f);
        public static readonly Vector3 Santuario = new Vector3(0f, 70f, 1650f);

        // ------------------------------------------------------------ utilidades
        public static float S(float a, float b, float t)
        {
            float k = Mathf.Clamp01((t - a) / (b - a));
            return k * k * (3f - 2f * k);
        }

        static float R(float x, float z, float f, float o = 0f) => Mathf.PerlinNoise(x * f + 317.3f + o, z * f + 911.7f + o) * 2f - 1f;
        public static float D(float x, float z, Vector2 c) => Mathf.Sqrt((x - c.x) * (x - c.x) + (z - c.y) * (z - c.y));
        static float Bulto(float x, float z, Vector2 c, float r) { float d = D(x, z, c) / r; return d >= 1f ? 0f : (1f - d * d) * (1f - d * d); }

        public static float DistSegmento(Vector2 p, Vector2 a, Vector2 b, out float t)
        {
            Vector2 ab = b - a;
            t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
            return Vector2.Distance(p, a + ab * t);
        }

        /// <summary>Distancia (con signo, positiva dentro) a una elipse: aproximación suficiente para bordes orgánicos.</summary>
        static float Elipse(float x, float z, float cx, float cz, float rx, float rz)
        {
            float dx = (x - cx) / rx, dz = (z - cz) / rz;
            return (1f - Mathf.Sqrt(dx * dx + dz * dz)) * Mathf.Min(rx, rz);
        }

        static float Caja(float x, float z, float x0, float x1, float z0, float z1)
        {
            float dx = Mathf.Max(x0 - x, x - x1), dz = Mathf.Max(z0 - z, z - z1);
            return -Mathf.Max(dx, dz);
        }

        // ------------------------------------------------------------ islas
        public enum Isla { Ninguna, Llegada, Praderas, Jardin, Prado }

        /// <summary>Cuánto se está dentro de cada isla (m, positivo dentro). El borde tiene ruido: costas orgánicas.</summary>
        public static float Dentro(Isla isla, float x, float z)
        {
            float ruido = 3.2f * R(x, z, 0.045f, 7f) + 1.4f * R(x, z, 0.13f, 3f);
            switch (isla)
            {
                case Isla.Llegada: return Elipse(x, z, 0f, -22f, 27f, 24f) + ruido * 0.5f;
                case Isla.Praderas:
                    return Mathf.Max(Elipse(x, z, 0f, 362f, 108f, 112f), Mathf.Max(Elipse(x, z, -4f, 566f, 72f, 88f),
                        Caja(x, z, -22f, 22f, 250f, 280f))) + ruido;
                case Isla.Jardin: return Mathf.Max(Elipse(x, z, 0f, 738f, 74f, 66f), Caja(x, z, -10f, 10f, 672f, 690f)) + ruido * 0.8f;
                case Isla.Prado:
                    return Mathf.Max(Elipse(x, z, 0f, 952f, 140f, 136f), Caja(x, z, -10f, 10f, 792f, 830f) + 2f) + ruido;
            }
            return -999f;
        }

        public static Isla IslaEn(float x, float z, out float dentro)
        {
            Isla mejor = Isla.Ninguna;
            dentro = -999f;
            foreach (Isla i in new[] { Isla.Llegada, Isla.Praderas, Isla.Jardin, Isla.Prado })
            {
                float d = Dentro(i, x, z);
                if (d > dentro) { dentro = d; mejor = i; }
            }
            return mejor;
        }

        // ------------------------------------------------------------ valle (Z3)
        /// <summary>Suelo del valle: baja de la pradera (44 m) al fondo (34 m).</summary>
        public static float FondoValle(float z) => Mathf.Lerp(44f, CotaValle, S(472f, 528f, z)) + 0.2f * S(600f, 640f, z);

        public static float EjeRio(float z) => -14f + 5f * Mathf.Sin((z - 520f) * 0.035f);

        /// <summary>Río del valle: nace al pie de la cascada de la terraza oeste (z 528) y cae al abismo del norte.</summary>
        public static float DistRio(float x, float z) => z < 528f || z > 650f ? 99f : Mathf.Abs(x - EjeRio(z));

        // ------------------------------------------------------------ arroyos de las praderas
        public static readonly Vector2[] ArroyoOeste = { new Vector2(-56f, 334f), new Vector2(-70f, 322f), new Vector2(-84f, 312f), new Vector2(-98f, 306f), new Vector2(-112f, 302f) };
        public static readonly Vector2[] ArroyoCentral = { new Vector2(-44f, 432f), new Vector2(-26f, 424f), new Vector2(-8f, 420f), new Vector2(PuenteArroyo.x, PuenteArroyo.y), new Vector2(20f, 424f), new Vector2(46f, 432f), new Vector2(72f, 438f), new Vector2(98f, 440f), new Vector2(116f, 441f) };

        public static float DistPolilinea(Vector2[] l, float x, float z, out float recorrido)
        {
            float d = float.MaxValue, acum = 0f;
            recorrido = 0f;
            Vector2 p = new Vector2(x, z);
            for (int i = 0; i + 1 < l.Length; i++)
            {
                float e = DistSegmento(p, l[i], l[i + 1], out float t);
                float largo = Vector2.Distance(l[i], l[i + 1]);
                if (e < d) { d = e; recorrido = acum + t * largo; }
                acum += largo;
            }
            return d;
        }

        // ------------------------------------------------------------ relieve
        static float Llegada_(float x, float z) => CotaPuente - 0.15f + 0.35f * R(x, z, 0.08f, 2f) * S(10f, 18f, Mathf.Abs(x) + Mathf.Max(0f, -z - 34f));

        static float Praderas(float x, float z)
        {
            float h = 44f + 1.6f * R(x, z, 0.018f, 11f) + 0.5f * R(x, z, 0.07f, 4f);
            h += 7f * Bulto(x, z, ColinaOeste, 38f) + 6f * Bulto(x, z, ColinaEste, 42f) + 4f * Bulto(x, z, new Vector2(-48f, 438f), 30f)
                 + 3.5f * Bulto(x, z, new Vector2(46f, 300f), 28f) + 2.5f * Bulto(x, z, new Vector2(-26f, 286f), 20f);
            // El pie del puente: explanada a la cota del puente.
            h = Mathf.Lerp(CotaPuente, h, S(262f, 292f, z) + S(18f, 34f, Mathf.Abs(x)) * (1f - S(262f, 292f, z)));
            // Arroyos con su lecho.
            float a1 = DistPolilinea(ArroyoOeste, x, z, out _), a2 = DistPolilinea(ArroyoCentral, x, z, out _);
            h -= 1.1f * (1f - S(1.2f, 3.4f, a1)) + 1.1f * (1f - S(1.2f, 3.4f, a2));
            return h;
        }

        static float Valle(float x, float z)
        {
            float h = ValleBase(x, z);
            // Las pozas al pie de las cascadas del este: un rellano llano con su cubeta (el agua no flota en la ladera).
            foreach (Vector2 poza in new[] { PozaEste1, PozaEste2 })
            {
                float d = D(x, z, poza);
                if (d > 11f) continue;
                float nivel = ValleBase(poza.x, poza.y);
                h = Mathf.Lerp(h, nivel - 1.4f * (1f - S(3.5f, 5.5f, d)), 1f - S(6.5f, 11f, d));
            }
            return h;
        }

        static float ValleBase(float x, float z)
        {
            float fondo = FondoValle(z) + 0.4f * R(x, z, 0.06f, 17f);
            float dx = x + 1f;
            // Este: paredes de roca hasta la meseta de las cascadas (64 m). Oeste: terraza de los miradores (46 m).
            float este = S(32f, 50f, dx + 3f * R(x, z, 0.05f, 9f));
            float oeste = S(31f, 41f, -dx + 2f * R(x, z, 0.05f, 13f));
            float h = fondo + este * (64f - fondo + 3f * R(x, z, 0.04f, 19f)) + oeste * (CotaTerraza - fondo);
            h += 0.4f * R(x, z, 0.09f, 3f) * oeste;
            // Río (lecho de 1,2 m) y la pequeña poza al pie de cada cascada.
            float rio = DistRio(x, z);
            h -= 1.2f * (1f - S(2.4f, 4.6f, rio)) * (1f - este);
            return h;
        }

        static float Jardin(float x, float z)
        {
            float h = CotaJardin + 0.5f * R(x, z, 0.04f, 23f);
            float r = D(x, z, new Vector2(Arbol.x, Arbol.z));
            h += 1.4f * (1f - S(6f, 20f, r));
            h -= 2.2f * (1f - S(7f, 11f, D(x, z, Lago)));
            // El sur sube suave al puente de las estrellas; el norte baja al istmo.
            h = Mathf.Lerp(CotaA1Norte, h, S(676f, 694f, z));
            return h;
        }

        static float Prado(float x, float z)
        {
            float h = CotaPrado + 1.0f * R(x, z, 0.009f, 31f) + 0.35f * R(x, z, 0.04f, 37f);
            h += 3.5f * S(70f, 125f, Mathf.Abs(x)) + 1.5f * R(x, z, 0.03f, 41f) * S(60f, 110f, Mathf.Abs(x));
            // El claro del reencuentro: llano y limpio.
            h = Mathf.Lerp(h, CotaPrado + 0.2f, (1f - S(20f, 60f, D(x, z, Reencuentro))) * 0.7f);
            // El istmo: del jardín (37) al prado.
            h = Mathf.Lerp(Mathf.Lerp(CotaJardin + 0.3f, CotaPrado, S(796f, 834f, z)), h, S(818f, 840f, z));
            return h;
        }

        /// <summary>Relieve sin senderos: islas sobre el vacío.</summary>
        public static float Natural(float x, float z)
        {
            Isla isla = IslaEn(x, z, out float dentro);
            if (dentro < -6f) return Vacio;
            float arriba;
            switch (isla)
            {
                case Isla.Llegada: arriba = Llegada_(x, z); break;
                case Isla.Praderas: arriba = z < 470f ? Praderas(x, z) : z < 500f ? Mathf.Lerp(Praderas(x, z), Valle(x, z), S(470f, 500f, z)) : Valle(x, z); break;
                case Isla.Jardin: arriba = Jardin(x, z); break;
                default: arriba = z < 800f ? Jardin(x, z) : Prado(x, z); break;
            }
            // Hombro redondeado y acantilado que se hunde en las nubes.
            arriba -= 1.6f * (1f - S(0f, 7f, dentro));
            return Mathf.Lerp(Vacio, arriba, S(-5f, 1.5f, dentro));
        }

        /// <summary>Relieve final: el natural con los senderos tallados (el suelo que se pisa).</summary>
        public static float Altura(float x, float z)
        {
            Preparar();
            float n = Natural(x, z);
            float mejor = 0f, suma = 0f, pesos = 0f;
            Vector2 p = new Vector2(x, z);
            foreach (Tramo t in tramos)
            {
                if (x < t.min.x || x > t.max.x || z < t.min.y || z > t.max.y) continue;
                float d = DistSegmento(p, t.a, t.b, out float k);
                float w = 1f - S(t.ancho, t.ancho + t.talud, d);
                if (w <= 0f) continue;
                float peso = w * w * w * w / Mathf.Max(0.05f, d);
                suma += Mathf.Lerp(t.ya, t.yb, k) * peso;
                pesos += peso;
                mejor = Mathf.Max(mejor, w);
            }
            if (pesos <= 0f || n < Vacio + 10f) return n;
            return Mathf.Lerp(n, suma / pesos, mejor);
        }

        /// <summary>¿Se puede pisar aquí (isla con margen al borde, Gran Puente o puente de A1)? Para barreras, perritos y guía.</summary>
        public static float Pisable(float x, float z)
        {
            IslaEn(x, z, out float dentro);
            float d = dentro - 3f;
            d = Mathf.Max(d, Caja(x, z, -MedioAnchoPuente + 0.4f, MedioAnchoPuente - 0.4f, -4f, 262f));
            d = Mathf.Max(d, Caja(x, z, -2f, 2f, PuenteA1Z0 - 6f, PuenteA1Z1 + 6f));
            return d;
        }

        // ------------------------------------------------------------ senderos

        struct Tramo { public Vector2 a, b, min, max; public float ya, yb, ancho, talud; }
        static readonly List<Tramo> tramos = new List<Tramo>();
        static List<Sendero> senderos;

        public static IReadOnlyList<Sendero> Senderos { get { Preparar(); return senderos; } }

        static Vector3 V(float x, float z) => new Vector3(x, float.NaN, z);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static void Preparar()
        {
            if (senderos != null) return;
            senderos = new List<Sendero>
            {
                // Z1: el balcón de llegada y el Gran Puente (obra de piedra: no se talla).
                new Sendero("Puente", 2.2f, V(0, CotaPuente, -30), V(0, CotaPuente, -6), V(0, CotaPuente, Luz1.y), V(0, CotaPuente, Luz2.y),
                    V(0, CotaPuente, Luz3.y), V(0, CotaPuente, 240), V(0, CotaPuente, 262)) { Tallar = false },
                new Sendero("BalconLuz1", 1.2f, V(0, CotaPuente, Luz1.y), V(Luz1.x + 1.6f, CotaPuente, Luz1.y)) { Tallar = false },
                new Sendero("BalconLuz2", 1.2f, V(0, CotaPuente, Luz2.y), V(Luz2.x - 1.6f, CotaPuente, Luz2.y)) { Tallar = false },
                new Sendero("BalconLuz3", 1.2f, V(0, CotaPuente, Luz3.y), V(Luz3.x + 1.6f, CotaPuente, Luz3.y)) { Tallar = false },
                // Z2: las praderas, de la explanada del puente al valle; el arroyo se cruza por un puentecillo.
                new Sendero("Praderas", 2.0f, V(0, CotaPuente, 262), V(0, 276), V(-8, 296), V(-13, 320), V(-6, 348), V(5, 374), V(9, 398),
                    V(PuenteArroyo.x, 44.2f, PuenteArroyo.y - 7f), V(PuenteArroyo.x, 44.2f, PuenteArroyo.y + 7f), V(-3, 442), V(-1, 462), V(1, 482)).Puente(7),
                new Sendero("ColinaOeste", 1.5f, V(-13, 320), V(-30, 326), V(-44, 332), V(ColinaOeste.x + 4f, ColinaOeste.y + 2f)),
                new Sendero("ColinaEste", 1.5f, V(9, 398), V(26, 396), V(42, 394), V(ColinaEste.x - 4f, ColinaEste.y)),
                // Z3: el fondo del valle hasta el puente incompleto.
                new Sendero("Valle", 2.0f, V(1, 482), V(2, 504), V(0, 528), V(-2, 552), V(1, 576), V(4, 596), V(2, 616), V(0, 630), V(0, CotaA1Sur, PuenteA1Z0)),
                new Sendero("Templete", 1.6f, V(1, 576), V(12, 570), V(Templete.x - 6f, Templete.y + 2f)),
                new Sendero("Terraza", 1.6f, V(-2, 552), V(-3.5f, 34.6f, 552), V(-16, 34.6f, 554), V(-25, 560), V(-31, 38.5f, 566),
                    V(-38, 42f, 576), V(-44, CotaTerraza, 584), V(-53, CotaTerraza, 589), V(MiradorOeste.x + 1.5f, CotaTerraza, MiradorOeste.y)).Puente(1),
                new Sendero("Orilla", 1.3f, V(4, 596), V(-4, 601), V(-7.5f, 34.6f, 603), V(-18.5f, 34.6f, 606), V(OrillaOeste.x, OrillaOeste.y)).Puente(2),
                // A1: el puente de las estrellas (se reconstruye).
                new Sendero("PuenteEstrellas", 1.4f, V(0, CotaA1Sur, PuenteA1Z0), V(0, CotaA1Norte, PuenteA1Z1)) { Tallar = false },
            };

            // Z4: el jardín: llegada, anillo alrededor del árbol, flores, lago y el arco de glicinas.
            var anillo = new List<Vector3>();
            for (int i = 0; i <= 14; i++)
            {
                float a = -Mathf.PI * 0.5f + i * Mathf.PI * 2f / 14f;
                anillo.Add(V(Arbol.x + Mathf.Cos(a) * 23f, Arbol.z + Mathf.Sin(a) * 23f));
            }
            senderos.Add(new Sendero("Jardin", 2.0f, V(0, CotaA1Norte, PuenteA1Z1), V(0, 690), V(0, 703), anillo[0]));
            senderos.Add(new Sendero("Anillo", 1.7f, anillo.ToArray()));
            senderos.Add(new Sendero("Flor1", 1.3f, anillo[11], V(Flor1.x - 1.2f, Flor1.y - 1.6f)));
            senderos.Add(new Sendero("Flor2", 1.3f, anillo[3], V(Flor2.x + 1.2f, Flor2.y - 1.6f)));
            senderos.Add(new Sendero("Flor3", 1.3f, anillo[7], V(Flor3.x, Flor3.y + 2.2f)));
            senderos.Add(new Sendero("Lago", 1.4f, anillo[10], V(Lago.x + 6f, Lago.y + 7f)));
            // Z5: el istmo y el prado.
            senderos.Add(new Sendero("Istmo", 2.0f, anillo[7], V(0, 778), V(0, ArcoGlicinas.y), V(0, 818), V(0, 842), V(0, 870), V(Reencuentro.x, Reencuentro.y)));

            ResolverAlturas();
            foreach (Sendero s in senderos)
            {
                if (!s.Tallar) continue;
                for (int i = 0; i + 1 < s.P.Length; i++)
                {
                    if (s.Puentes.Contains(i)) continue;
                    Vector3 a = s.P[i], b = s.P[i + 1];
                    int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z)) / 4f));
                    for (int k = 0; k < n; k++)
                    {
                        Vector3 p0 = Vector3.Lerp(a, b, k / (float)n), p1 = Vector3.Lerp(a, b, (k + 1) / (float)n);
                        float y0 = Mathf.Lerp(a.y, b.y, k / (float)n), y1 = Mathf.Lerp(a.y, b.y, (k + 1) / (float)n);
                        var t = new Tramo { a = new Vector2(p0.x, p0.z), b = new Vector2(p1.x, p1.z), ya = y0, yb = y1, ancho = s.Ancho, talud = 2.6f };
                        float m = t.ancho + t.talud;
                        t.min = Vector2.Min(t.a, t.b) - Vector2.one * m;
                        t.max = Vector2.Max(t.a, t.b) + Vector2.one * m;
                        tramos.Add(t);
                    }
                }
            }
        }

        /// <summary>Puntos con cota NaN: el relieve natural suavizado a lo largo del sendero.</summary>
        static void ResolverAlturas()
        {
            foreach (Sendero s in senderos)
                for (int i = 0; i < s.P.Length; i++)
                {
                    Vector3 p = s.P[i];
                    if (!float.IsNaN(p.y)) continue;
                    float suma = 0f;
                    int n = 0;
                    for (int dx = -2; dx <= 2; dx++)
                        for (int dz = -2; dz <= 2; dz++) { suma += Natural(p.x + dx * 2.5f, p.z + dz * 2.5f); n++; }
                    s.P[i].y = suma / n;
                }
        }

        /// <summary>Distancia en planta al sendero más cercano (para no plantar encima).</summary>
        public static float DistanciaSendero(float x, float z)
        {
            Preparar();
            float d = float.MaxValue;
            Vector2 p = new Vector2(x, z);
            foreach (Sendero s in senderos)
                for (int i = 0; i + 1 < s.P.Length; i++)
                    d = Mathf.Min(d, DistSegmento(p, new Vector2(s.P[i].x, s.P[i].z), new Vector2(s.P[i + 1].x, s.P[i + 1].z), out _) - s.Ancho);
            return d;
        }

        public static Sendero SenderoPorId(string id)
        {
            foreach (Sendero s in Senderos) if (s.Id == id) return s;
            return null;
        }

        /// <summary>Punto en el suelo (x, z con la cota del relieve final; sobre el Gran Puente, su tablero).</summary>
        public static Vector3 Suelo(Vector2 p) => Suelo(p.x, p.y);

        public static Vector3 Suelo(float x, float z)
        {
            if (z > -6f && z < 258f && Mathf.Abs(x) < 10f) return new Vector3(x, CotaPuente, z);
            if (z > PuenteA1Z0 - 0.5f && z < PuenteA1Z1 + 0.5f && Mathf.Abs(x) < 2.2f)
                return new Vector3(x, Mathf.Lerp(CotaA1Sur, CotaA1Norte, Mathf.InverseLerp(PuenteA1Z0, PuenteA1Z1, z)), z);
            return new Vector3(x, Altura(x, z), z);
        }
    }
}
