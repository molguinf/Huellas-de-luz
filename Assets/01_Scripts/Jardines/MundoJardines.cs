using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.Jardines
{
    /// <summary>Un sendero del mundo: polilínea con su semiancho. Los puntos con y = NaN siguen el relieve natural.</summary>
    public sealed class Sendero
    {
        public readonly string Id;
        public Vector3[] P;
        public readonly float Ancho;
        /// <summary>Índices de los tramos (i → i+1) que no se tallan en el relieve: puentes de tronco o de piedra.</summary>
        public readonly HashSet<int> Puentes = new HashSet<int>();
        /// <summary>Falso: el sendero existe para la guía y las pruebas pero no se talla (nenúfares, puentes enteros).</summary>
        public bool Tallar = true;

        public Sendero(string id, float ancho, params Vector3[] puntos) { Id = id; Ancho = ancho; P = puntos; }
        public Sendero Puente(params int[] tramos) { foreach (int t in tramos) Puentes.Add(t); return this; }
    }

    /// <summary>
    /// Geografía de Los Jardines de las Almas (Mundo 4), compartida por el constructor del editor y por el juego:
    /// el relieve (función determinista), los senderos, las zonas y los puntos de los acertijos.
    /// Metros; +X este, +Y arriba, +Z norte. El sol está al norte: al avanzar, la luz entra de frente entre los árboles.
    ///
    ///  · Z1 El Bosque de los Gigantes (z −90…120): fondo de valle entre colinas altas, árboles colosales.
    ///  · Z2 El Sendero de la Luz (z 120…228): claros, arroyo, mirador al valle del este; el sendero acaba en un
    ///    desfiladero que cierra el muro de raíces (A0).
    ///  · Z3 El Cañón de las Aguas (z 228…440): paredes de 60 m, cauce seco, la Poza al pie de la Cascada Madre (seca),
    ///    cornisa este hasta el Manantial (lirio 1), arco de piedra, Balsa alta (lirio 2) y bajada por la pared oeste (A1).
    ///  · Z4 El Corazón del Jardín (z 440…575): cuenca escondida tras una grieta, el Árbol Antiguo y el promontorio de
    ///    contemplación sobre el gran valle del norte (A2).
    /// </summary>
    public static class MundoJardines
    {
        public const string Escena = "Mundo4_JardinesDeLasAlmas";

        // ------------------------------------------------------------ límites del relieve
        public const float X0 = -140f, X1 = 140f, Z0 = -100f, Z1 = 600f;

        // ------------------------------------------------------------ cotas fijas
        public const float CotaManantial = 50f;
        public const float CotaBalsa = 40f;
        public const float CotaPoza = 8.6f;       // nivel del agua de la Poza cuando vuelve el agua
        public const float FondoPoza = 1.2f;
        public const float CotaCorazon = 14f;

        // ------------------------------------------------------------ puntos clave (x, z; la altura sale del relieve)
        public static readonly Vector2 Llegada = new Vector2(0f, -40f);

        // A0 · El Sendero de la Luz
        public static readonly Vector2 Brote1 = new Vector2(-15f, 127f);
        public static readonly Vector2 Brote2 = new Vector2(40.5f, 165f);
        public static readonly Vector2 Brote3 = new Vector2(-34f, 193.5f);
        public static readonly Vector2 MuroRaices = new Vector2(0f, 214f);

        // A1 · El agua que vuelve a fluir
        public static readonly Vector3 Lirio1 = new Vector3(26f, CotaManantial, 423.9f);
        public static readonly Vector3 Lirio2 = new Vector3(-8f, CotaBalsa, 402.6f);
        public static readonly Vector3 LabioCascada = new Vector3(-6.2f, CotaBalsa, 399.6f);
        public static readonly Vector2 CentroPoza = new Vector2(-4f, 384f);
        public static readonly Vector2 CentroBalsa = new Vector2(-13f, 413f);
        public static readonly Vector2 Fuente = new Vector2(29f, 425f);
        // La acequia del manantial sale de la fuente por el norte del sendero y entra en el canal del arco (z = 426,9).
        public static readonly Vector2 AcequiaCodo = new Vector2(21f, 427.6f);
        public static readonly Vector2 AcequiaArco = new Vector2(13.2f, 426.9f);
        public static readonly Vector2 Remanso = new Vector2(-9f, 251f);

        // A2 · El Corazón del Jardín
        public static readonly Vector3 Arbol = new Vector3(0f, CotaCorazon, 505f);
        public static readonly Vector2 Semilla1 = new Vector2(-29f, 497f);
        public static readonly Vector2 Semilla2 = new Vector2(30f, 512f);
        public static readonly Vector2 Semilla3 = new Vector2(-7f, 538f);
        public static readonly Vector2 Contemplacion = new Vector2(0f, 561f);
        public static readonly Vector2 Estanque = new Vector2(-37f, 492f);
        public static readonly Vector2 Loma = new Vector2(30f, 512f);

        // Nenúfares de la Poza (centro, radio): aparecen al llenarse.
        public static readonly Vector3[] Nenufares =
        {
            // Siete hojas a 4,4 m: cada una se solapa ~1 m con la siguiente (paso de 3 m de ancho, sin saltar).
            new Vector3(-1.8f, 0f, 369.8f), new Vector3(-0.6f, 0f, 374.0f), new Vector3(0.6f, 0f, 378.3f),
            new Vector3(1.8f, 0f, 382.5f), new Vector3(3.0f, 0f, 386.7f), new Vector3(4.2f, 0f, 391.0f), new Vector3(5.4f, 0f, 395.2f),
        };
        public const float RadioNenufar = 2.9f;

        // ------------------------------------------------------------ utilidades
        public static float S(float a, float b, float t)
        {
            float k = Mathf.Clamp01((t - a) / (b - a));
            return k * k * (3f - 2f * k);
        }

        static float R(float x, float z, float f, float o = 0f) => Mathf.PerlinNoise(x * f + 317.3f + o, z * f + 911.7f + o) * 2f - 1f;
        static float R1(float t, float f, float o = 0f) => Mathf.PerlinNoise(t * f + 53.1f + o, 17.9f + o) * 2f - 1f;
        public static float D(float x, float z, Vector2 c) => Mathf.Sqrt((x - c.x) * (x - c.x) + (z - c.y) * (z - c.y));

        static float Caja(float x, float z, float x0, float x1, float z0, float z1, float borde)
        {
            float dx = Mathf.Max(x0 - x, x - x1, 0f), dz = Mathf.Max(z0 - z, z - z1, 0f);
            return 1f - S(0f, borde, Mathf.Sqrt(dx * dx + dz * dz));
        }

        public static float DistSegmento(Vector2 p, Vector2 a, Vector2 b, out float t)
        {
            Vector2 ab = b - a;
            t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
            return Vector2.Distance(p, a + ab * t);
        }

        // ------------------------------------------------------------ cañón (Z3): eje y anchura del fondo
        public static float EjeCanon(float z) => 4f * Mathf.Sin((z - 232f) * 0.03f) - 4f * S(330f, 365f, z);

        public static float AnchoCanon(float z)
        {
            float a = Mathf.Lerp(5f, 28f, S(232f, 262f, z));
            a = Mathf.Lerp(a, 16f, S(335f, 368f, z));
            return a + 2.5f * R1(z, 0.05f) * S(240f, 260f, z);
        }

        public static float FondoCanon(float z) => 12f - 3f * S(240f, 365f, z);

        /// <summary>Eje del cauce (seco hasta A1): por el lado oeste del cañón, de la Poza al Remanso.</summary>
        public static float EjeCauce(float z) => Mathf.Lerp(EjeCanon(z) - 7f, CentroPoza.x, S(345f, 372f, z));

        /// <summary>Eje del arroyo del Sendero de la Luz (corre hacia el este y cae por el mirador).</summary>
        public static float EjeArroyo(float x) => 181f + 5f * Mathf.Sin(x * 0.07f);

        /// <summary>Margen de la pared del cañón (x de la cara) en el lado indicado (+1 este, −1 oeste).</summary>
        public static float CaraCanon(float z, int lado) => EjeCanon(z) + lado * (AnchoCanon(z) + 1.6f);

        // ------------------------------------------------------------ relieve natural por regiones

        static float Bosque(float x, float z)
        {
            float suelo = 6f * S(-60f, 120f, z) + 8f * S(120f, 205f, z) - 2f * S(205f, 232f, z);
            suelo += 1.7f * R(x, z, 0.025f) + 0.55f * R(x, z, 0.09f, 40f);
            // Colinas laterales y del sur: más empinadas que la pendiente que se puede subir.
            float oeste = Mathf.Lerp(72f, 50f, S(110f, 140f, z));
            float este = Mathf.Lerp(72f, 56f, S(110f, 140f, z));
            float ruidoBorde = 6f * R1(z, 0.04f, 9f);
            float h = suelo;
            h += 40f * S(oeste + ruidoBorde, oeste + ruidoBorde + 22f, -x) + 10f * R(x, z, 0.05f, 3f) * S(oeste, oeste + 30f, -x);
            float colinaEste = 40f * S(este - ruidoBorde, este - ruidoBorde + 22f, x) + 10f * R(x, z, 0.05f, 5f) * S(este, este + 30f, x);
            // Mirador del este (Z2): el bosque se corta en un acantilado sobre un valle bajo, lleno de copas.
            float caida = S(122f, 136f, z) * (1f - S(200f, 212f, z));
            float valle = -34f * S(46.6f, 53f, x) + 4f * R(x, z, 0.03f, 7f) * S(55f, 70f, x) + 6f * S(100f, 150f, x);
            h += Mathf.Lerp(colinaEste, valle, caida);
            h += 40f * S(-56f, -78f, z);
            // Arroyo del Sendero de la Luz.
            float arroyo = Mathf.Abs(z - EjeArroyo(x));
            h -= 1.3f * (1f - S(2.2f, 3.8f, arroyo)) * S(-70f, -58f, x) * S(120f, 140f, z) * (1f - S(205f, 215f, z));
            // Estanque del bosque y cresta del desfiladero.
            h -= 1.6f * (1f - S(5f, 8f, D(x, z, new Vector2(-31f, 58f))));
            float cresta = 19f * S(197f, 206f, z) * S(4.2f, 7.5f, Mathf.Abs(x) - 0.3f * R1(z, 0.2f));
            h += cresta + 3f * R(x, z, 0.07f, 11f) * S(197f, 206f, z) * S(5f, 9f, Mathf.Abs(x));
            return h;
        }

        static float Canon(float x, float z)
        {
            float eje = EjeCanon(z), ancho = AnchoCanon(z);
            float suelo = FondoCanon(z) + 0.4f * R(x, z, 0.08f, 2f);
            // La Poza ocupa todo el fondo al pie de la cabecera: sus paredes son las del cañón, sin orilla para rodearla.
            float borde = z + 0.02f * (x - CentroPoza.x) * (x - CentroPoza.x);
            float d = Mathf.Abs(x - eje) - ancho;
            suelo = Mathf.Lerp(suelo, FondoPoza + 0.6f * R(x, z, 0.1f, 4f), S(367.5f, 371.5f, borde) * (1f - S(6f, 12f, d)));
            float h = suelo + 60f * S(0f, 7f, d) + 6f * R(x, z, 0.04f, 13f) * S(2f, 10f, d);
            // Cauce seco y Remanso.
            float cauce = Mathf.Abs(x - EjeCauce(z));
            h -= 1.4f * (1f - S(2.5f, 4.5f, cauce)) * S(246f, 252f, z) * (1f - S(366f, 372f, z)) * (1f - S(0f, 2f, d));
            h -= 1.8f * (1f - S(6f, 10f, D(x, z, Remanso)));
            return h;
        }

        static float Cabeza(float x, float z)
        {
            float h = 60f + 3f * R(x, z, 0.03f, 17f);
            float balsa = Caja(x, z, -28f, -1f, 400.5f, 428f, 2.2f);
            h = Mathf.Lerp(h, CotaBalsa, balsa);
            h -= 1.5f * (1f - S(5.5f, 7.5f, D(x, z, CentroBalsa))) * balsa;
            // Rellano firme al pie oeste del arco (sube de la balsa a 44,2 m) y tajo bajo el arco: el tablero de piedra cruza
            // sobre la grieta en vez de enterrarse en la meseta.
            float rellano = Caja(x, z, -12f, -0.6f, 421.6f, 429.2f, 1.2f);
            h = Mathf.Lerp(h, Mathf.Lerp(CotaBalsa, 44.5f, S(-11f, -3.5f, x)), rellano);
            float manantial = Caja(x, z, 11f, 38f, 402f, 433f, 2.2f);
            h = Mathf.Lerp(h, CotaManantial, manantial);
            // El tajo va después de la meseta del manantial para que su borde no forme un escalón sobre el extremo este del arco.
            float corte = (1f - S(2.8f, 4.2f, Mathf.Abs(z - 425.4f))) * S(-1.2f, 0.4f, x) * (1f - S(12.6f, 14f, x));
            float bajoArco = Mathf.Lerp(44.2f, CotaManantial, Mathf.InverseLerp(-2.5f, 14f, x)) - 4.5f;
            h = Mathf.Lerp(h, Mathf.Min(h, bajoArco), corte);
            h -= 1.2f * (1f - S(3.5f, 5f, D(x, z, Fuente))) * manantial;
            // Acequias: de la fuente al arco (manantial) y de la balsa al labio de la cascada.
            Vector2 p = new Vector2(x, z);
            float a1 = Mathf.Min(DistSegmento(p, Fuente + new Vector2(-3.6f, 1.4f), AcequiaCodo, out _), DistSegmento(p, AcequiaCodo, AcequiaArco, out _));
            h -= 0.8f * (1f - S(0.9f, 1.6f, a1)) * manantial;
            float a2 = DistSegmento(p, CentroBalsa, new Vector2(LabioCascada.x, 399f), out _);
            h -= 0.9f * (1f - S(1.0f, 1.8f, a2)) * balsa;
            return h;
        }

        static float Corazon(float x, float z)
        {
            float r = D(x, z, new Vector2(Arbol.x, Arbol.z));
            float ang = Mathf.Atan2(z - Arbol.z, x - Arbol.x);
            float suelo = CotaCorazon + 0.8f * R(x, z, 0.05f, 21f);
            suelo += 3.2f * (1f - S(3f, 10f, D(x, z, Loma)));
            suelo -= 1.6f * (1f - S(4.5f, 7f, D(x, z, Estanque)));
            // Alrededor del Árbol el suelo sube un poco: raíces.
            suelo += 1.2f * (1f - S(6f, 16f, r));
            float muro = S(56f, 63f, r + 3f * Mathf.Sin(ang * 5f) + 2f * R1(ang * 10f, 0.5f, 3f)) * (1f - S(528f, 548f, z));
            float h = suelo + 46f * muro + 4f * R(x, z, 0.05f, 23f) * muro;
            // Al norte, todo cae al gran valle salvo el promontorio de contemplación.
            float caida = Mathf.Max(S(546f, 554f, z) * S(18f, 24f, Mathf.Abs(x) + 2f * R1(z, 0.2f, 5f)), S(565f, 571f, z));
            float valle = -66f + 6f * R(x, z, 0.02f, 29f);
            return Mathf.Lerp(h, valle, caida);
        }

        /// <summary>Relieve sin senderos.</summary>
        public static float Natural(float x, float z)
        {
            float h;
            if (z < 222f) h = Bosque(x, z);
            else if (z < 232f) h = Mathf.Lerp(Bosque(x, z), Canon(x, z), S(222f, 232f, z));
            else if (z < 397f) h = Canon(x, z);
            else if (z < 401f) h = Mathf.Lerp(Canon(x, z), Cabeza(x, z), S(397f, 401f, z));
            else if (z < 436f) h = Cabeza(x, z);
            else if (z < 446f) h = Mathf.Lerp(Cabeza(x, z), Corazon(x, z), S(436f, 446f, z));
            else h = Corazon(x, z);
            return h;
        }

        /// <summary>Relieve final: el natural con los senderos tallados (el suelo que se pisa).</summary>
        public static float Altura(float x, float z)
        {
            Preparar();
            float n = Natural(x, z);
            // Mezcla ponderada de los senderos cercanos: en los cruces la cota pasa de uno a otro sin escalón.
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
            if (pesos <= 0f) return n;
            float cota = suma / pesos;
            return Mathf.Lerp(n, cota, mejor);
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
                // Z1 → Z2 → desfiladero (el muro de raíces está en z = 214).
                new Sendero("Principal", 1.9f,
                    V(0, -40), V(-3, -22), V(-4, -4), V(2, 16), V(5, 34), V(-2, 52), V(-4, 66), V(3, 84), V(6, 100), V(1, 114),
                    V(-6, 130), V(-3, 141), V(2, 152), V(1, 162), V(-1.5f, 167), V(0, 172), V(0, 190), V(3, 196), V(2, 203),
                    V(0, 208), V(0, 214), V(0, 222), V(0.6f, 232), V(1.5f, 242), V(4, 256), V(9, 274), V(12, 290)).Puente(15),
                new Sendero("Brote1", 1.5f, V(-6, 130), V(-11, 128.6f), V(Brote1.x + 1.6f, Brote1.y + 0.4f)),
                new Sendero("Mirador", 1.6f, V(2, 152), V(14, 155), V(26, 159), V(36, 163.5f), V(Brote2.x - 1.8f, Brote2.y - 0.3f), V(44.5f, Natural(41f, 162f), 162)),
                new Sendero("Orilla", 1.5f, V(3, 196), V(-6, 193f), V(-17, 191.6f), V(-27, 192.5f), V(Brote3.x + 1.8f, Brote3.y - 0.2f)),
                new Sendero("Estanque", 1.4f, V(-2, 52), V(-14, 55), V(-23, 59)),
                // Z3: fondo del cañón.
                new Sendero("Fondo", 1.9f, V(12, 290), V(7, 312), V(1, 330), V(-3, 348), V(-3, 360), V(-2.2f, CotaPoza + 0.4f, 366.6f)),
                new Sendero("Remanso", 1.5f, V(1.5f, 242), V(-2, 248), V(-4.5f, 250.5f)),
                new Sendero("PieOeste", 1.7f, V(1, 330), V(-10, 334), V(-20, 337)),
            };

            // Cornisa este: pegada a la cara de la pared, de 10 m a 50 m; los últimos metros se meten en una grieta.
            var cornisa = new List<Vector3> { V(12, 290) };
            float[] zs = { 300f, 315f, 330f, 345f, 360f, 372f, 382f };
            // Pendiente uniforme (~20°) de 12,5 m a la meseta: antes el último tramo subía a 25° y el primero a 17°.
            var planta = new List<Vector2>();
            for (int i = 0; i < zs.Length; i++) planta.Add(new Vector2(CaraCanon(zs[i], 1) - 0.4f, zs[i]));
            planta.Add(new Vector2(13.5f, 391f));
            planta.Add(new Vector2(18f, 400.5f));
            float largo = 0f;
            for (int i = 0; i + 1 < planta.Count; i++) largo += Vector2.Distance(planta[i], planta[i + 1]);
            float recorrido = 0f;
            for (int i = 0; i < planta.Count; i++)
            {
                if (i > 0) recorrido += Vector2.Distance(planta[i - 1], planta[i]);
                cornisa.Add(V(planta[i].x, Mathf.Lerp(12.5f, CotaManantial, recorrido / largo), planta[i].y));
            }
            cornisa.Add(V(21f, CotaManantial, 408f));
            cornisa.Add(V(22.5f, CotaManantial, 418f));
            senderos.Add(new Sendero("CornisaEste", 2.2f, cornisa.ToArray()));

            // Manantial → arco de piedra → Balsa alta → labio (lirio 2). El arco se construye aparte (no se talla).
            senderos.Add(new Sendero("Manantial", 1.7f, V(22.5f, CotaManantial, 418f), V(22f, CotaManantial, 425.6f), V(14f, CotaManantial, 425.4f)));
            senderos.Add(new Sendero("Arco", 1.5f, V(14f, CotaManantial, 425.4f), V(-3f, 44.5f, 425.4f)) { Tallar = false });
            senderos.Add(new Sendero("Balsa", 1.8f, V(-3f, 44.5f, 425.4f), V(-8f, 42f, 426f), V(-15f, CotaBalsa, 423f),
                V(-22f, CotaBalsa, 415f), V(-21.5f, CotaBalsa, 406f), V(-11f, CotaBalsa, 403.4f)));

            // Bajada por la pared oeste, por detrás de la cascada del Velo.
            var bajada = new List<Vector3> { V(-21.5f, CotaBalsa, 406f), V(-24.5f, 39.5f, 400.5f) };
            float[] zb = { 392f, 380f, 368f, 356f, 345f };
            float[] yb = { 36f, 30.5f, 25f, 19f, 13f };
            for (int i = 0; i < zb.Length; i++) bajada.Add(V(CaraCanon(zb[i], -1) + 0.4f, yb[i], zb[i]));
            bajada.Add(V(-20, 337));
            senderos.Add(new Sendero("BajadaOeste", 1.8f, bajada.ToArray()));

            // Nenúfares (solo existen al volver el agua) y grieta hacia el Corazón.
            var paso = new List<Vector3> { V(-2.2f, CotaPoza + 0.4f, 366.6f) };
            foreach (Vector3 n in Nenufares) paso.Add(new Vector3(n.x, CotaPoza + 0.3f, n.z));
            paso.Add(V(6.2f, 9.2f, 398.8f));
            senderos.Add(new Sendero("Nenufares", 1.2f, paso.ToArray()) { Tallar = false });
            senderos.Add(new Sendero("Grieta", 2.6f, V(6.2f, 9.2f, 398.8f), V(5.4f, 10.4f, 410f), V(3.4f, 11.8f, 424f), V(1.2f, 13f, 437f), V(0f, CotaCorazon, 450f)));

            // Z4: el claro, el anillo alrededor del Árbol y el promontorio.
            var anillo = new List<Vector3>();
            for (int i = 0; i <= 12; i++)
            {
                float a = -Mathf.PI * 0.5f + i * Mathf.PI * 2f / 12f;
                anillo.Add(V(Arbol.x + Mathf.Cos(a) * 25f, Arbol.z + Mathf.Sin(a) * 25f));
            }
            senderos.Add(new Sendero("Llegada", 2f, V(0, CotaCorazon, 450f), V(0, 466), anillo[0]));
            senderos.Add(new Sendero("Anillo", 1.7f, anillo.ToArray()));
            senderos.Add(new Sendero("Semilla1", 1.4f, anillo[10], V(Semilla1.x + 1.8f, Semilla1.y)));
            senderos.Add(new Sendero("Semilla2", 1.4f, anillo[4], V(Semilla2.x - 2f, Semilla2.y - 1.2f)));
            senderos.Add(new Sendero("Semilla3", 1.4f, anillo[6], V(Semilla3.x + 1.2f, Semilla3.y - 1.8f)));
            senderos.Add(new Sendero("Promontorio", 1.6f, anillo[6], V(0.5f, 545), V(0, Contemplacion.y - 1.4f)));

            ResolverAlturas();
            foreach (Sendero s in senderos)
            {
                if (!s.Tallar) continue;
                for (int i = 0; i + 1 < s.P.Length; i++)
                {
                    if (s.Puentes.Contains(i)) continue;
                    Vector3 a = s.P[i], b = s.P[i + 1];
                    // Se trocea a 4 m para que la cota siga el relieve suavizado.
                    int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z)) / 4f));
                    for (int k = 0; k < n; k++)
                    {
                        Vector3 p0 = Vector3.Lerp(a, b, k / (float)n), p1 = Vector3.Lerp(a, b, (k + 1) / (float)n);
                        float y0 = CotaTramo(s, i, k / (float)n), y1 = CotaTramo(s, i, (k + 1) / (float)n);
                        float ancho = s.Ancho, talud = s.Id == "Grieta" ? 1.4f : 2.6f;
                        var t = new Tramo
                        {
                            a = new Vector2(p0.x, p0.z), b = new Vector2(p1.x, p1.z), ya = y0, yb = y1, ancho = ancho, talud = talud,
                        };
                        float m = ancho + talud;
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

        static float CotaTramo(Sendero s, int i, float k)
        {
            Vector3 a = s.P[i], b = s.P[i + 1];
            float lineal = Mathf.Lerp(a.y, b.y, k);
            return lineal;
        }

        /// <summary>Distancia en planta al sendero más cercano (para no plantar árboles encima).</summary>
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

        /// <summary>Punto en el suelo (x, z con la cota del relieve final).</summary>
        public static Vector3 Suelo(Vector2 p) => new Vector3(p.x, Altura(p.x, p.y), p.y);
        public static Vector3 Suelo(float x, float z) => new Vector3(x, Altura(x, z), z);
    }
}
