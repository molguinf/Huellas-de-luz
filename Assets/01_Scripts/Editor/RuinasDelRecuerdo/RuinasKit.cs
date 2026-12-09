using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.EditorTools.Ruinas
{
    public enum TipoArco { MedioPunto, Apuntado, Lobulado }

    /// <summary>
    /// Vocabulario arquitectónico y natural de Las Ruinas del Recuerdo. Todo en coordenadas del mundo.
    /// Reglas físicas que cumple todo el kit:
    ///  - Las escaleras tienen huella y contrahuella reales (≈0,19 m) y una rampa de colisión que pasa por el centro de
    ///    cada huella: la protagonista (CharacterController 1,8 × 0,35, pendiente 50°, escalón 0,4) las sube sin tropezar.
    ///  - Nada queda suspendido: los cimientos bajan hasta el suelo o hasta el mar de niebla (-70 m).
    ///  - La colisión es simple (cajas y rampas) y coincide con lo que se ve.
    /// </summary>
    public static class Kit
    {
        // ------------------------------------------------------------------ paleta (albedo percibido)
        public static readonly Color PiedraAzul = new Color(0.20f, 0.29f, 0.40f);
        public static readonly Color PiedraClara = new Color(0.36f, 0.43f, 0.56f);
        public static readonly Color PiedraLavanda = new Color(0.42f, 0.46f, 0.60f);
        public static readonly Color PiedraOscura = new Color(0.12f, 0.17f, 0.25f);
        public static readonly Color ColorLosa = new Color(0.27f, 0.34f, 0.45f);
        public static readonly Color RocaColor = new Color(0.15f, 0.20f, 0.28f);
        public static readonly Color Metal = new Color(0.07f, 0.15f, 0.17f);
        public static readonly Color MetalClaro = new Color(0.18f, 0.32f, 0.34f);
        public static readonly Color Madera = new Color(0.19f, 0.19f, 0.25f);
        public static readonly Color Tela = new Color(0.30f, 0.30f, 0.42f);
        public static readonly Color Ceramica = new Color(0.62f, 0.66f, 0.74f);
        public static readonly Color Papel = new Color(0.78f, 0.78f, 0.74f);
        public static readonly Color HierbaBase = new Color(0.16f, 0.24f, 0.42f);
        public static readonly Color HierbaPunta = new Color(0.50f, 0.58f, 0.86f);
        public static readonly Color Violeta = new Color(0.53f, 0.40f, 0.56f);   // #88658E
        public static readonly Color Malva = new Color(0.71f, 0.56f, 0.74f);     // #B58EBD
        public static readonly Color HojaMalva = new Color(0.52f, 0.28f, 0.50f);
        public static readonly Color HojaAzul = new Color(0.22f, 0.34f, 0.56f);
        public static readonly Color Petrificado = new Color(0.58f, 0.62f, 0.70f);
        public static readonly Color Cian = new Color(0.643f, 0.878f, 0.929f);   // #A4E0ED
        public static readonly Color LuzFarol = new Color(0.55f, 0.93f, 1.0f);
        public static readonly Color Blanco = new Color(0.902f, 0.898f, 0.855f); // #E6E5DA

        public const float Contrahuella = 0.19f;
        public const float FondoNiebla = -70f;

        // ------------------------------------------------------------------ registro de faroles (para halos y luces)
        public struct FarolInfo
        {
            public Vector3 Cristal;
            public float Tam;
        }

        public static readonly List<FarolInfo> Faroles = new List<FarolInfo>();

        // ------------------------------------------------------------------ suelos, losas y rampas

        /// <summary>Losa rectangular (en un marco) de espesor e, con la cara superior a la altura del marco.</summary>
        public static void Losa(Pieza p, Marco m, float ancho, float largo, float espesor = 0.5f, bool colision = true, Mat mat = Mat.Piedra)
        {
            Malla v = p[mat];
            Color guarda = v.Col;
            v.Col = ColorLosa;
            v.Caja(m, new Vector3(0f, -espesor * 0.5f, 0f), new Vector3(ancho, espesor, largo));
            v.Col = guarda;
            if (colision)
                p.Colision.Caja(m, new Vector3(0f, -espesor * 0.5f, 0f), new Vector3(ancho, espesor, largo));
        }


        /// <summary>Plataforma poligonal (suelo pavimentado) con cimiento hasta <paramref name="fondo"/>.</summary>
        public static void Plataforma(Pieza p, IList<Vector2> poligono, float y, float fondo, bool colision = true, Mat lados = Mat.Piedra)
        {
            Malla top = p.Piedra;
            Color g = top.Col;
            top.Col = ColorLosa;
            top.Prisma(poligono, y - 0.4f, y, true, false);
            top.Col = g;
            Malla s = p[lados];
            Color g2 = s.Col;
            s.Col = lados == Mat.Roca ? RocaColor : PiedraOscura;
            float sm = s.Suelo;
            s.Suelo = float.NaN;
            s.Prisma(poligono, fondo, y - 0.4f, false, false);
            s.Suelo = sm;
            s.Col = g2;
            if (colision)
                p.Colision.Prisma(poligono, y - 2f, y, true, false);
        }

        // ------------------------------------------------------------------ escaleras y caminos

        /// <summary>
        /// Tramo de escalera recto de <paramref name="a"/> (centro abajo/inicio) a <paramref name="b"/> (centro final).
        /// Funciona subiendo o bajando. Huellas con la cara superior centrada en la rampa de colisión.
        /// </summary>
        public static void Escalera(Pieza p, Vector3 a, Vector3 b, float ancho, bool zancas = true, float fondo = float.NaN,
            Mat mat = Mat.Piedra, bool colision = true, float altoZanca = 0.75f)
        {
            Vector3 d = b - a;
            Vector3 h = new Vector3(d.x, 0f, d.z);
            float largo = h.magnitude;
            if (largo < 0.01f)
                return;
            Vector3 dir = h / largo;
            Vector3 lado = Vector3.Cross(Vector3.up, dir);
            int n = Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(d.y) / Contrahuella));
            float paso = largo / n, sube = d.y / n;
            float bajo = float.IsNaN(fondo) ? Mathf.Min(a.y, b.y) - 1.2f : fondo;
            Malla v = p[mat];
            Color g = v.Col;
            v.Col = ColorLosa;
            float sm = v.Suelo;
            v.Suelo = float.NaN;
            for (int k = 0; k < n; k++)
            {
                float y = a.y + (k + 0.5f) * sube;
                Vector3 c = a + dir * (k + 0.5f) * paso;
                // Peldaño con un pequeño vuelo (bocel) para leer bien cada huella.
                v.Caja(new Vector3(c.x, y - 0.11f, c.z), dir * (paso * 0.5f + 0.03f), Vector3.up * 0.11f, lado * ancho * 0.5f);
            }
            v.Col = PiedraOscura;
            // Cuerpo macizo bajo la escalera, hasta el suelo o el cimiento.
            var cuerpo = new List<Vector2>();
            Vector3 izq = lado * (-ancho * 0.5f), der = lado * (ancho * 0.5f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 off = lado * (s * ancho * 0.5f);
                Vector3 a0 = a + off + Vector3.up * (sube > 0 ? -0.22f : sube - 0.22f);
                Vector3 b0 = b + off + Vector3.up * (sube > 0 ? -sube - 0.22f : -0.22f);
                v.Quad(a0, b0, new Vector3(b0.x, bajo, b0.z), new Vector3(a0.x, bajo, a0.z), off);
            }
            v.Quad(a + izq + Vector3.up * -0.22f, a + der + Vector3.up * -0.22f, new Vector3(a.x, bajo, a.z) + der, new Vector3(a.x, bajo, a.z) + izq, -dir);
            v.Suelo = sm;
            if (zancas)
            {
                v.Col = PiedraAzul;
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 off = lado * (s * (ancho * 0.5f + 0.28f));
                    Vector3 pa = a + off, pb = b + off;
                    // Zanca: muro inclinado con albardilla, de altoZanca sobre las huellas.
                    Vector3 c = (pa + pb) * 0.5f;
                    float yMed = (pa.y + pb.y) * 0.5f;
                    Vector3 ejeL = (pb - pa) * 0.5f;
                    float altoTotal = yMed + altoZanca - bajo;
                    Vector3 centro = new Vector3(c.x, bajo + altoTotal * 0.5f, c.z);
                    // Prisma con la cara superior inclinada: se arma con cuatro puntos arriba y cuatro abajo.
                    Vector3 l2 = lado * 0.28f;
                    Vector3 ta = pa + Vector3.up * altoZanca, tb = pb + Vector3.up * altoZanca;
                    Vector3 ba = new Vector3(pa.x, bajo, pa.z), bb = new Vector3(pb.x, bajo, pb.z);
                    v.Quad(ta - l2, tb - l2, tb + l2, ta + l2, Vector3.up);
                    v.Quad(ta - l2, ba - l2, bb - l2, tb - l2, -lado);
                    v.Quad(ta + l2, tb + l2, bb + l2, ba + l2, lado);
                    v.Quad(ta - l2, ta + l2, ba + l2, ba - l2, -dir);
                    v.Quad(tb - l2, bb - l2, bb + l2, tb + l2, dir);
                    // Albardilla clara.
                    v.Col = PiedraClara;
                    Vector3 cAlb = (ta + tb) * 0.5f + Vector3.up * 0.07f;
                    v.Caja(cAlb, ejeL + dir * 0.05f, Vector3.up * 0.07f, lado * 0.36f);
                    v.Col = PiedraAzul;
                    if (colision)
                        {
                            // Colisión de la zanca: de medio metro bajo la línea de la escalera hasta lo alto de la albardilla.
                            float arribaZ = altoZanca + 0.14f, abajoZ = -0.5f;
                            Vector3 cz = (pa + pb) * 0.5f + Vector3.up * (arribaZ + abajoZ) * 0.5f;
                            p.Colision.Caja(cz, ejeL, Vector3.up * (arribaZ - abajoZ) * 0.5f, lado * 0.3f);
                        }
                }
            }
            v.Col = g;
            if (colision)
            {
                // Rampa de colisión: una losa fina inclinada que pasa por el centro de las huellas.
                Vector3 centroR = (a + b) * 0.5f;
                Vector3 ejeLargo = d * 0.5f;
                Vector3 normal = Vector3.Cross(ejeLargo.normalized, lado).normalized;
                if (normal.y < 0)
                    normal = -normal;
                p.Colision.Caja(centroR - normal * 0.15f, ejeLargo, normal * 0.15f, lado * ancho * 0.5f);
            }
        }

        /// <summary>Rampa o tramo llano pavimentado entre dos puntos.</summary>
        public static void Rampa(Pieza p, Vector3 a, Vector3 b, float ancho, float fondo = float.NaN, bool colision = true, Mat mat = Mat.Piedra)
        {
            Vector3 d = b - a;
            Vector3 h = new Vector3(d.x, 0f, d.z);
            if (h.sqrMagnitude < 1e-4f)
                return;
            Vector3 dir = h.normalized;
            Vector3 lado = Vector3.Cross(Vector3.up, dir) * ancho * 0.5f;
            float bajo = float.IsNaN(fondo) ? Mathf.Min(a.y, b.y) - 1.2f : fondo;
            Malla v = p[mat];
            Color g = v.Col;
            float sm = v.Suelo;
            v.Suelo = float.NaN;
            v.Col = ColorLosa;
            v.Quad(a - lado, b - lado, b + lado, a + lado, Vector3.up);
            v.Col = PiedraOscura;
            v.Quad(a - lado, new Vector3(a.x, bajo, a.z) - lado, new Vector3(b.x, bajo, b.z) - lado, b - lado, -lado);
            v.Quad(a + lado, b + lado, new Vector3(b.x, bajo, b.z) + lado, new Vector3(a.x, bajo, a.z) + lado, lado);
            v.Col = g;
            v.Suelo = sm;
            if (colision)
            {
                Vector3 normal = Vector3.Cross(d.normalized, lado.normalized);
                if (normal.y < 0)
                    normal = -normal;
                p.Colision.Caja((a + b) * 0.5f - normal * 0.2f, d * 0.5f + dir * 0.15f, normal * 0.2f, lado);
            }
        }

        /// <summary>
        /// Camino por puntos: los tramos empinados se hacen escalera, los suaves rampa, con rellanos en cada vértice.
        /// Pretiles opcionales a cada lado y cimiento hasta <paramref name="fondo"/>.
        /// </summary>
        public static void Camino(Pieza p, IList<Vector3> pts, float ancho, bool pretilIzq, bool pretilDer, float fondo = FondoNiebla,
            float pendienteRampa = 0.14f, bool balaustrada = false)
        {
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                Vector3 a = pts[i], b = pts[i + 1];
                Vector3 h = new Vector3(b.x - a.x, 0f, b.z - a.z);
                float largo = h.magnitude;
                if (largo < 0.01f)
                    continue;
                Vector3 dir = h / largo;
                // Se recorta cada tramo medio ancho en sus extremos para dejar sitio al rellano.
                float r = Mathf.Min(ancho * 0.5f, largo * 0.3f);
                // El rellano de llegada está orientado con el tramo siguiente: si gira, su borde queda más lejos en
                // esta dirección (hasta la esquina). El tramo termina justo en ese borde para que la esquina del
                // rellano no corte los últimos peldaños (un escalón de casi 1 m).
                float rFin = r;
                if (i + 2 < pts.Count)
                {
                    Vector3 sal = pts[i + 2] - b;
                    sal.y = 0f;
                    if (sal.sqrMagnitude > 1e-4f)
                    {
                        sal.Normalize();
                        float cos = Mathf.Abs(Vector3.Dot(dir, sal));
                        float sin = Mathf.Abs(Vector3.Cross(dir, sal).y);
                        rFin = Mathf.Min(ancho * 0.5f / Mathf.Max(cos, sin, 0.01f), largo * 0.45f);
                    }
                }
                Vector3 a2 = a + dir * r, b2 = b - dir * rFin;
                float pend = Mathf.Abs(b.y - a.y) / Mathf.Max(largo - r - rFin, 0.01f);
                if (pend > pendienteRampa)
                    Escalera(p, a2, b2, ancho, false, fondo);
                else
                    Rampa(p, a2, b2, ancho, fondo);
                Vector3 lado = Vector3.Cross(Vector3.up, dir) * (ancho * 0.5f + 0.25f);
                if (pretilIzq)
                    Pretil(p, new[] { a2 - lado, b2 - lado }, balaustrada, fondo);
                if (pretilDer)
                    Pretil(p, new[] { a2 + lado, b2 + lado }, balaustrada, fondo);
            }
            for (int i = 0; i < pts.Count; i++)
            {
                // Rellano cuadrado orientado con el tramo siguiente (o el anterior al final).
                Vector3 c = pts[i];
                Vector3 dir = i + 1 < pts.Count ? pts[i + 1] - c : c - pts[i - 1];
                dir.y = 0;
                var m = new Marco(c, Quaternion.LookRotation(dir.sqrMagnitude > 1e-4f ? dir : Vector3.forward));
                Malla v = p.Piedra;
                Color g = v.Col;
                v.Col = ColorLosa;
                float sm = v.Suelo;
                v.Suelo = float.NaN;
                v.Caja(m, new Vector3(0f, -0.25f, 0f), new Vector3(ancho, 0.5f, ancho));
                v.Col = PiedraOscura;
                v.Caja(m, new Vector3(0f, (fondo - c.y) * 0.5f - 0.25f, 0f), new Vector3(ancho - 0.02f, c.y - fondo - 0.5f, ancho - 0.02f), false);
                v.Suelo = sm;
                v.Col = g;
                p.Colision.Caja(m, new Vector3(0f, -0.25f, 0f), new Vector3(ancho, 0.5f, ancho));
                // Rellanos intermedios: pretil en los lados por los que no entra ni sale el camino (nada de bordes al vacío).
                if (i > 0 && i + 1 < pts.Count && (pretilIzq || pretilDer))
                {
                    Vector3 din = c - pts[i - 1];
                    din.y = 0f;
                    din.Normalize();
                    Vector3[] lados = { m.Z, -m.Z, -m.X, m.X };
                    float h = ancho * 0.5f + 0.25f;
                    for (int k = 1; k < 4; k++)
                    {
                        // Un tramo que llega en diagonal entra por dos lados: se dejan abiertos todos los lados por los que pasa.
                        if (Vector3.Dot(lados[k], -din) > 0.35f)
                            continue;
                        Vector3 t = Vector3.Cross(Vector3.up, lados[k]);
                        Pretil(p, new[] { c + lados[k] * h - t * h, c + lados[k] * h + t * h }, balaustrada, fondo);
                    }
                }
            }
        }

        // ------------------------------------------------------------------ pretiles y balaustradas

        /// <summary>Pretil a lo largo de una línea (su base a la altura de los puntos). Alto 1,05 m; colisión de 1,6 m (no se puede saltar: el salto llega a 1,4 m).</summary>
        public static void Pretil(Pieza p, IList<Vector3> pts, bool balaustrada = false, float fondo = float.NaN, float alto = 1.05f, bool colision = true)
        {
            Malla v = p.Piedra;
            Color g = v.Col;
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                Vector3 a = pts[i], b = pts[i + 1];
                Vector3 d = b - a;
                float largo = new Vector3(d.x, 0, d.z).magnitude;
                if (largo < 0.05f)
                    continue;
                Vector3 dir = new Vector3(d.x, 0, d.z) / largo;
                Vector3 lado = Vector3.Cross(Vector3.up, dir);
                Vector3 c = (a + b) * 0.5f;
                Vector3 ejeL = d * 0.5f;
                if (!float.IsNaN(fondo))
                {
                    v.Col = PiedraOscura;
                    float sm = v.Suelo;
                    v.Suelo = float.NaN;
                    v.Quad(a + lado * 0.24f, b + lado * 0.24f, new Vector3(b.x, fondo, b.z) + lado * 0.24f, new Vector3(a.x, fondo, a.z) + lado * 0.24f, lado);
                    v.Quad(a - lado * 0.24f, new Vector3(a.x, fondo, a.z) - lado * 0.24f, new Vector3(b.x, fondo, b.z) - lado * 0.24f, b - lado * 0.24f, -lado);
                    v.Suelo = sm;
                }
                if (balaustrada)
                {
                    v.Col = PiedraAzul;
                    v.Caja(c + Vector3.up * 0.12f, ejeL, Vector3.up * 0.12f, lado * 0.24f);
                    v.Col = PiedraClara;
                    int nb = Mathf.Max(1, Mathf.FloorToInt(largo / 0.42f));
                    for (int k = 0; k < nb; k++)
                    {
                        Vector3 q = Vector3.Lerp(a, b, (k + 0.5f) / nb);
                        v.Caja(q + Vector3.up * 0.33f, dir * 0.07f, Vector3.up * 0.09f, lado * 0.07f);
                        v.Caja(q + Vector3.up * 0.58f, dir * 0.12f, Vector3.up * 0.16f, lado * 0.12f);
                        v.Caja(q + Vector3.up * 0.82f, dir * 0.06f, Vector3.up * 0.08f, lado * 0.06f);
                    }
                    v.Col = PiedraClara;
                    v.Caja(c + Vector3.up * (alto - 0.08f), ejeL + dir * 0.02f, Vector3.up * 0.09f, lado * 0.28f);
                }
                else
                {
                    v.Col = PiedraAzul;
                    v.Caja(c + Vector3.up * (alto - 0.15f) * 0.5f, ejeL, Vector3.up * (alto - 0.15f) * 0.5f, lado * 0.22f);
                    v.Col = PiedraClara;
                    v.Caja(c + Vector3.up * (alto - 0.08f), ejeL + dir * 0.02f, Vector3.up * 0.08f, lado * 0.3f);
                }
                // Postes cada 3,2 m.
                int np = Mathf.Max(1, Mathf.RoundToInt(largo / 3.2f));
                v.Col = PiedraAzul;
                for (int k = 0; k <= np; k++)
                {
                    Vector3 q = Vector3.Lerp(a, b, k / (float)np);
                    v.Caja(q + Vector3.up * (alto * 0.5f + 0.06f), dir * 0.26f, Vector3.up * (alto * 0.5f + 0.06f), lado * 0.3f);
                    v.Caja(q + Vector3.up * (alto + 0.17f), dir * 0.2f, Vector3.up * 0.06f, lado * 0.2f);
                }
                if (colision)
                    p.Colision.Caja(c + Vector3.up * 0.8f, ejeL + dir * 0.2f, Vector3.up * 0.8f, lado * 0.3f);
            }
            v.Col = g;
        }

        // ------------------------------------------------------------------ columnas

        /// <summary>
        /// Columna ornamentada: plinto, basa, fuste estriado con anillos de metal verdoso, capitel de hojas y ábaco.
        /// <paramref name="rotura"/> (0..1) la corta a esa fracción del fuste, con borde roto y tambores caídos.
        /// </summary>
        public static void Columna(Pieza p, Vector3 b, float alto, float r, float rotura = -1f, bool anillos = true, Mat mat = Mat.Piedra, float giro = 0f)
        {
            Malla v = p[mat];
            Color g = v.Col;
            float sm = v.Suelo;
            v.Suelo = b.y;
            v.Col = PiedraAzul;
            v.Caja(b + Vector3.up * 0.25f * r, new Vector3(2.7f * r, 0.5f * r, 2.7f * r), giro);
            v.Col = PiedraClara;
            v.Torno(b + Vector3.up * 0.5f * r, new[]
            {
                new Vector2(1.28f * r, 0f), new Vector2(1.34f * r, 0.12f * r), new Vector2(1.22f * r, 0.25f * r),
                new Vector2(1.08f * r, 0.3f * r), new Vector2(1.12f * r, 0.38f * r), new Vector2(1.0f * r, 0.45f * r),
            }, 16, giro);
            float hBase = 0.95f * r, hCap = 2.3f * r;
            float hs = Mathf.Max(alto - hBase - hCap, r);
            float y0 = b.y + hBase;
            bool rota = rotura > 0f && rotura < 1f;
            float hFuste = rota ? hs * rotura : hs;
            v.Col = PiedraAzul;
            var perfil = new List<Vector2>();
            int filas = Mathf.Max(3, Mathf.CeilToInt(hFuste / 2.5f));
            for (int k = 0; k <= filas; k++)
            {
                float t = k / (float)filas;
                float tt = t * hFuste / hs;
                float ent = 1f + 0.035f * Mathf.Sin(Mathf.Clamp01(tt) * Mathf.PI * 0.9f) - 0.08f * tt;
                perfil.Add(new Vector2(r * ent, t * hFuste));
            }
            v.Torno(new Vector3(b.x, y0, b.z), perfil, 24, giro, (a, y) => 1f - 0.055f * Mathf.Pow(0.5f + 0.5f * Mathf.Cos(a * 12f), 3f), !rota);
            if (rota)
            {
                // Borde roto: un anillo dentado y una tapa irregular.
                float yt = y0 + hFuste;
                int lados = 12;
                var rng = new System.Random((int)(b.x * 13 + b.z * 7));
                var anillo = new Vector3[lados];
                for (int i = 0; i < lados; i++)
                {
                    float ang = i * Mathf.PI * 2f / lados;
                    float rr = r * 0.95f * (1f - 0.08f * hFuste / hs);
                    anillo[i] = new Vector3(b.x + Mathf.Cos(ang) * rr, yt + (float)rng.NextDouble() * r * 0.9f, b.z + Mathf.Sin(ang) * rr);
                }
                Vector3 centro = new Vector3(b.x, yt + r * 0.3f, b.z);
                v.Col = PiedraClara;
                for (int i = 0; i < lados; i++)
                {
                    Vector3 a1 = anillo[i], a2 = anillo[(i + 1) % lados];
                    v.Tri(centro, a1, a2, Vector3.up);
                    v.Quad(new Vector3(a1.x, yt, a1.z), new Vector3(a2.x, yt, a2.z), a2, a1, (a1 + a2) * 0.5f - new Vector3(b.x, (a1.y + a2.y) * 0.5f, b.z));
                }
                // Tambores caídos junto a la base, apoyados en el suelo.
                for (int k = 0; k < 2; k++)
                {
                    float ang = (float)rng.NextDouble() * 360f;
                    Vector3 dirC = Quaternion.Euler(0, ang, 0) * Vector3.forward;
                    Vector3 c = b + dirC * (r * 3.2f + k * r * 2.4f) + Vector3.up * r * 0.92f;
                    var marco = new Marco(c, Quaternion.LookRotation(dirC) * Quaternion.Euler(90f, 0f, 0f));
                    v.Col = PiedraAzul;
                    v.Torno(Vector3.zero, new[] { new Vector2(r * 0.95f, -r * 0.9f), new Vector2(r * 0.95f, r * 0.9f) }, 12, 0f,
                        (a, y) => 1f - 0.05f * Mathf.Pow(0.5f + 0.5f * Mathf.Cos(a * 6f), 3f), true, marco);
                    v.Torno(Vector3.zero, new[] { new Vector2(r * 0.95f, -r * 0.9f), new Vector2(0.01f, -r * 0.9f) }, 12, 0f, null, false, marco);
                }
                v.Col = g;
                v.Suelo = sm;
                if (p.Colision != null)
                    p.Colision.Caja(b + Vector3.up * (hBase + hFuste) * 0.5f, new Vector3(r * 2.1f, hBase + hFuste, r * 2.1f), giro);
                return;
            }
            float yc = y0 + hs;
            if (anillos)
            {
                v.Col = MetalClaro;
                foreach (float f in new[] { 0.16f, 0.82f })
                {
                    float yy = y0 + hs * f;
                    float rr = r * (1f + 0.035f * Mathf.Sin(f * Mathf.PI * 0.9f) - 0.08f * f) * 1.04f;
                    v.Torno(new Vector3(b.x, yy, b.z), new[] { new Vector2(rr, 0f), new Vector2(rr * 1.05f, 0.08f * r), new Vector2(rr * 1.05f, 0.22f * r), new Vector2(rr, 0.3f * r) }, 20, giro);
                }
            }
            // Capitel: campana, collar, hojas que se abren y volutas, ábaco.
            v.Col = PiedraClara;
            v.Torno(new Vector3(b.x, yc, b.z), new[]
            {
                new Vector2(r * 0.92f, 0f), new Vector2(r * 1.0f, 0.12f * r), new Vector2(r * 0.9f, 0.22f * r),
                new Vector2(r * 1.05f, 1.0f * r), new Vector2(r * 1.45f, 1.7f * r), new Vector2(r * 1.55f, 1.85f * r),
            }, 16, giro);
            for (int i = 0; i < 8; i++)
            {
                float ang = giro * Mathf.Deg2Rad + i * Mathf.PI / 4f;
                Vector3 radial = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                Vector3 tang = new Vector3(-radial.z, 0f, radial.x);
                Vector3 c0 = new Vector3(b.x, yc + 0.2f * r, b.z) + radial * r * 0.95f;
                Vector3 c1 = c0 + Vector3.up * 0.9f * r + radial * 0.25f * r;
                Vector3 c2 = c1 + Vector3.up * 0.6f * r + radial * 0.45f * r;
                Vector3 c3 = c2 + Vector3.up * 0.05f * r + radial * 0.25f * r - Vector3.up * 0.25f * r;
                float w0 = 0.42f * r, w1 = 0.36f * r, w2 = 0.22f * r;
                v.Col = (i % 2 == 0) ? PiedraLavanda : PiedraClara;
                v.Quad(c0 - tang * w0, c1 - tang * w1, c1 + tang * w1, c0 + tang * w0, radial + Vector3.up * 0.1f);
                v.Quad(c1 - tang * w1, c2 - tang * w2, c2 + tang * w2, c1 + tang * w1, radial + Vector3.up * 0.3f);
                v.Tri(c2 - tang * w2, c3, c2 + tang * w2, radial + Vector3.up);
            }
            v.Col = PiedraLavanda;
            for (int i = 0; i < 4; i++)
            {
                float ang = giro * Mathf.Deg2Rad + Mathf.PI / 4f + i * Mathf.PI / 2f;
                Vector3 radial = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                Vector3 c = new Vector3(b.x, yc + 1.75f * r, b.z) + radial * r * 1.55f;
                var marco = new Marco(c, Quaternion.LookRotation(radial) * Quaternion.Euler(90f, 0f, 0f));
                v.Torno(Vector3.zero, new[] { new Vector2(0.01f, -0.18f * r), new Vector2(0.28f * r, -0.12f * r), new Vector2(0.3f * r, 0.12f * r), new Vector2(0.01f, 0.18f * r) }, 8, 0f, null, false, marco);
            }
            v.Col = PiedraAzul;
            v.Caja(new Vector3(b.x, yc + hCap - 0.22f * r, b.z), new Vector3(3.3f * r, 0.44f * r, 3.3f * r), giro);
            v.Col = g;
            v.Suelo = sm;
            p.Colision.Caja(b + Vector3.up * alto * 0.5f, new Vector3(r * 2.2f, alto, r * 2.2f), giro);
        }

        // ------------------------------------------------------------------ arcos y muros

        /// <summary>Contorno de un vano: de (-w/2, 0) sube a la línea de arranque, recorre el arco y baja a (w/2, 0).</summary>
        public static List<Vector2> Vano(TipoArco tipo, float w, float hs, int segs = 16, float y0 = 0f)
        {
            var arco = CurvaArco(tipo, w, hs, segs);
            var l = new List<Vector2> { new Vector2(-w * 0.5f, y0) };
            l.AddRange(arco);
            l.Add(new Vector2(w * 0.5f, y0));
            return l;
        }

        /// <summary>Solo la curva del arco, de la línea de arranque izquierda a la derecha.</summary>
        public static List<Vector2> CurvaArco(TipoArco tipo, float w, float hs, int segs = 16)
        {
            var l = new List<Vector2>();
            float half = w * 0.5f;
            if (tipo == TipoArco.MedioPunto)
            {
                for (int i = 0; i <= segs; i++)
                {
                    float a = Mathf.PI * (1f - i / (float)segs);
                    l.Add(new Vector2(Mathf.Cos(a) * half, hs + Mathf.Sin(a) * half));
                }
                return l;
            }
            float R = w * 0.72f;
            float cosT = (half - R) / R;
            float theta = Mathf.Acos(Mathf.Clamp(cosT, -1f, 1f));
            int mitad = segs / 2;
            var base_ = new List<Vector2>();
            for (int i = 0; i <= mitad; i++)
            {
                float a = Mathf.Lerp(Mathf.PI, theta, i / (float)mitad);
                base_.Add(new Vector2(-half + R + Mathf.Cos(a) * R, hs + Mathf.Sin(a) * R));
            }
            for (int i = mitad - 1; i >= 0; i--)
                base_.Add(new Vector2(-base_[i].x, base_[i].y));
            if (tipo == TipoArco.Apuntado)
                return base_;
            // Lobulado: cinco lóbulos con cúspides hacia dentro (como los arcos de la referencia).
            int lobulos = 5;
            Vector2 centro = new Vector2(0f, hs);
            var res = new List<Vector2>();
            float total = 0f;
            var acum = new List<float> { 0f };
            for (int i = 1; i < base_.Count; i++)
            {
                total += Vector2.Distance(base_[i], base_[i - 1]);
                acum.Add(total);
            }
            Vector2 EnLongitud(float s)
            {
                for (int i = 1; i < base_.Count; i++)
                    if (acum[i] >= s)
                    {
                        float t = (s - acum[i - 1]) / Mathf.Max(acum[i] - acum[i - 1], 1e-5f);
                        return Vector2.Lerp(base_[i - 1], base_[i], t);
                    }
                return base_[base_.Count - 1];
            }
            int porLobulo = Mathf.Max(4, segs / lobulos + 2);
            for (int k = 0; k < lobulos; k++)
            {
                Vector2 p0 = EnLongitud(total * k / lobulos), p1 = EnLongitud(total * (k + 1) / lobulos);
                Vector2 pm = EnLongitud(total * (k + 0.5f) / lobulos);
                Vector2 fuera = (pm - centro).normalized;
                Vector2 ctrl = pm + fuera * w * 0.09f;
                for (int i = (k == 0 ? 0 : 1); i <= porLobulo; i++)
                {
                    float t = i / (float)porLobulo;
                    Vector2 q = (1 - t) * (1 - t) * p0 + 2 * (1 - t) * t * ctrl + t * t * p1;
                    res.Add(q);
                }
            }
            return res;
        }

        /// <summary>Altura máxima del vano de un arco.</summary>
        public static float Clave(TipoArco tipo, float w, float hs)
        {
            float m = hs;
            foreach (Vector2 q in CurvaArco(tipo, w, hs, 24))
                m = Mathf.Max(m, q.y);
            return m;
        }

        /// <summary>
        /// Extruye un polígono del plano XY local a lo largo de Z local, de z0 a z1 (caras, cantos y vano incluidos).
        /// </summary>
        public static void ExtruirXY(Malla v, Marco m, IList<Vector2> poli, float z0, float z1)
        {
            List<int> tri = Malla.Triangular(poli);
            for (int k = 0; k < tri.Count; k += 3)
            {
                Vector2 a = poli[tri[k]], b = poli[tri[k + 1]], c = poli[tri[k + 2]];
                v.Tri(m.P(a.x, a.y, z0), m.P(b.x, b.y, z0), m.P(c.x, c.y, z0), -m.Z);
                v.Tri(m.P(a.x, a.y, z1), m.P(b.x, b.y, z1), m.P(c.x, c.y, z1), m.Z);
            }
            float area = Malla.Area(poli);
            for (int i = 0; i < poli.Count; i++)
            {
                Vector2 a = poli[i], b = poli[(i + 1) % poli.Count];
                Vector2 nrm = area > 0 ? new Vector2(b.y - a.y, a.x - b.x) : new Vector2(a.y - b.y, b.x - a.x);
                v.Quad(m.P(a.x, a.y, z0), m.P(b.x, b.y, z0), m.P(b.x, b.y, z1), m.P(a.x, a.y, z1), m.D(new Vector3(nrm.x, nrm.y, 0f)));
            }
        }

        /// <summary>
        /// Muro de ancho W y alto H con un vano en arco (ancho w, arranque hs), grosor t. El marco está en el centro de la
        /// base del muro; X a lo largo, Y arriba, Z atraviesa el muro. Con molduras en el arco y clave.
        /// </summary>
        public static void ArcoMuro(Pieza p, Marco m, float W, float H, float t, float w, float hs, TipoArco tipo,
            bool moldura = true, Mat mat = Mat.Piedra, bool colision = true, Color? color = null)
        {
            Malla v = p[mat];
            Color g = v.Col;
            v.Col = color ?? PiedraAzul;
            var poli = new List<Vector2> { new Vector2(-W * 0.5f, 0f) };
            poli.AddRange(Vano(tipo, w, hs, tipo == TipoArco.Lobulado ? 30 : 18));
            poli.Add(new Vector2(W * 0.5f, 0f));
            poli.Add(new Vector2(W * 0.5f, H));
            poli.Add(new Vector2(-W * 0.5f, H));
            ExtruirXY(v, m, poli, -t * 0.5f, t * 0.5f);
            if (moldura)
            {
                List<Vector2> curva = CurvaArco(tipo, w, hs, tipo == TipoArco.Lobulado ? 30 : 18);
                Vector2 centro = new Vector2(0f, hs);
                v.Col = PiedraClara;
                foreach (float z in new[] { -t * 0.5f, t * 0.5f })
                {
                    float sale = z < 0 ? -1f : 1f;
                    var camino = new List<Vector3>();
                    var arriba = new List<Vector3>();
                    camino.Add(m.P(-w * 0.5f - 0.18f, 0.6f, z));
                    arriba.Add(m.D(new Vector3(0f, 0f, sale)));
                    foreach (Vector2 q in curva)
                    {
                        Vector2 fuera = (q - centro).normalized;
                        if (q.y <= hs + 0.01f)
                            fuera = new Vector2(Mathf.Sign(q.x), 0f);
                        Vector2 qq = q + fuera * 0.18f;
                        camino.Add(m.P(qq.x, qq.y, z));
                        arriba.Add(m.D(new Vector3(0f, 0f, sale)));
                    }
                    camino.Add(m.P(w * 0.5f + 0.18f, 0.6f, z));
                    arriba.Add(m.D(new Vector3(0f, 0f, sale)));
                    v.Barrido(new[] { new Vector2(-0.2f, 0f), new Vector2(0.2f, 0f), new Vector2(0.18f, 0.12f), new Vector2(0.05f, 0.2f), new Vector2(-0.12f, 0.16f) },
                        camino, arriba, true, true);
                }
                float clave = Clave(tipo, w, hs);
                v.Col = PiedraLavanda;
                v.Caja(m, new Vector3(0f, clave + 0.35f, 0f), new Vector3(0.7f, 0.9f, t + 0.4f));
                // Impostas en el arranque.
                v.Col = PiedraClara;
                v.Caja(m, new Vector3(-w * 0.5f - 0.25f, hs - 0.15f, 0f), new Vector3(0.7f, 0.3f, t + 0.3f));
                v.Caja(m, new Vector3(w * 0.5f + 0.25f, hs - 0.15f, 0f), new Vector3(0.7f, 0.3f, t + 0.3f));
                // Cornisa.
                v.Col = PiedraClara;
                v.Caja(m, new Vector3(0f, H + 0.15f, 0f), new Vector3(W + 0.3f, 0.3f, t + 0.5f));
            }
            v.Col = g;
            if (colision)
            {
                float lado = (W - w) * 0.5f;
                p.Colision.Caja(m, new Vector3(-(w * 0.5f + lado * 0.5f), H * 0.5f, 0f), new Vector3(lado, H, t));
                p.Colision.Caja(m, new Vector3(w * 0.5f + lado * 0.5f, H * 0.5f, 0f), new Vector3(lado, H, t));
                float clave = Clave(tipo, w, hs);
                if (H > clave)
                    p.Colision.Caja(m, new Vector3(0f, (clave + H) * 0.5f, 0f), new Vector3(w, H - clave, t));
            }
        }

        /// <summary>Muro con ventanas en arco (vanos que no tocan el suelo). Marco en el centro de la base.</summary>
        public static void MuroVentanas(Pieza p, Marco m, float largo, float alto, float t, int ventanas, float wV, float alfeizar, float hsV,
            TipoArco tipo, Mat mat = Mat.Piedra, bool colision = true, Color? color = null)
        {
            Malla v = p[mat];
            Color g = v.Col;
            float bahia = largo / Mathf.Max(ventanas, 1);
            for (int i = 0; i < ventanas; i++)
            {
                float x = -largo * 0.5f + bahia * (i + 0.5f);
                v.Col = color ?? PiedraAzul;
                v.Caja(m, new Vector3(x, alfeizar * 0.5f, 0f), new Vector3(bahia, alfeizar, t));
                v.Col = PiedraClara;
                v.Caja(m, new Vector3(x, alfeizar + 0.08f, 0f), new Vector3(wV + 0.4f, 0.16f, t + 0.25f));
                ArcoMuro(p, m.Mover(x, alfeizar, 0f), bahia, alto - alfeizar, t, wV, hsV, tipo, true, mat, false, color);
            }
            v.Col = g;
            if (colision)
                p.Colision.Caja(m, new Vector3(0f, alto * 0.5f, 0f), new Vector3(largo, alto, t));
        }

        /// <summary>Muro macizo con zócalo y cornisa. Marco en el centro de la base.</summary>
        public static void Muro(Pieza p, Marco m, float largo, float alto, float t, bool colision = true, Mat mat = Mat.Piedra, Color? color = null, bool cornisa = true)
        {
            Malla v = p[mat];
            Color g = v.Col;
            v.Col = color ?? PiedraAzul;
            v.Caja(m, new Vector3(0f, alto * 0.5f, 0f), new Vector3(largo, alto, t));
            v.Col = PiedraOscura;
            v.Caja(m, new Vector3(0f, 0.3f, 0f), new Vector3(largo + 0.1f, 0.6f, t + 0.2f));
            if (cornisa)
            {
                v.Col = PiedraClara;
                v.Caja(m, new Vector3(0f, alto + 0.12f, 0f), new Vector3(largo + 0.2f, 0.24f, t + 0.35f));
            }
            v.Col = g;
            if (colision)
                p.Colision.Caja(m, new Vector3(0f, alto * 0.5f, 0f), new Vector3(largo, alto, t));
        }

        /// <summary>Muro roto: macizo con el borde superior quebrado (ruina). Marco en el centro de la base.</summary>
        public static void MuroRoto(Pieza p, Marco m, float largo, float altoMax, float altoMin, float t, int semilla, bool colision = true)
        {
            Malla v = p.Piedra;
            Color g = v.Col;
            v.Col = PiedraAzul;
            var rng = new System.Random(semilla);
            int n = Mathf.Max(3, Mathf.RoundToInt(largo / 1.1f));
            var poli = new List<Vector2> { new Vector2(-largo * 0.5f, 0f), new Vector2(largo * 0.5f, 0f) };
            for (int i = n; i >= 0; i--)
            {
                float x = -largo * 0.5f + largo * i / n;
                float k = Mathf.Sin(i / (float)n * Mathf.PI);
                float h = Mathf.Lerp(altoMax, altoMin, k * (0.6f + 0.4f * (float)rng.NextDouble()));
                if (i % 2 == 1)
                    h -= (float)rng.NextDouble() * 0.7f;
                poli.Add(new Vector2(x, Mathf.Max(0.6f, h)));
            }
            ExtruirXY(v, m, poli, -t * 0.5f, t * 0.5f);
            v.Col = g;
            if (colision)
                p.Colision.Caja(m, new Vector3(0f, altoMin * 0.5f, 0f), new Vector3(largo, Mathf.Max(altoMin, 1.4f), t));
        }

        // ------------------------------------------------------------------ cubiertas, cúpulas y torres

        public static void Cupula(Pieza p, Vector3 c, float r, float alto, int lados = 20, Color? color = null)
        {
            Malla v = p.Piedra;
            Color g = v.Col;
            v.Col = color ?? PiedraClara;
            var perfil = new List<Vector2>();
            for (int i = 0; i <= 8; i++)
            {
                float a = i / 8f * Mathf.PI * 0.5f;
                perfil.Add(new Vector2(Mathf.Cos(a) * r + 0.01f, Mathf.Sin(a) * alto));
            }
            v.Torno(c, perfil, lados, 0f, (a, y) => 1f + 0.03f * Mathf.Cos(a * 8f));
            v.Col = PiedraLavanda;
            v.Torno(c + Vector3.up * alto * 0.97f, new[] { new Vector2(r * 0.12f, 0f), new Vector2(r * 0.1f, r * 0.25f), new Vector2(r * 0.18f, r * 0.3f), new Vector2(0.02f, r * 0.6f) }, 8);
            v.Col = g;
        }

        /// <summary>Pináculo con remate (para torres, puertas y estribos).</summary>
        public static void Pinaculo(Pieza p, Vector3 b, float alto, float ancho)
        {
            Malla v = p.Piedra;
            Color g = v.Col;
            v.Col = PiedraAzul;
            v.Caja(b + Vector3.up * alto * 0.3f, new Vector3(ancho, alto * 0.6f, ancho));
            v.Col = PiedraClara;
            v.Caja(b + Vector3.up * alto * 0.62f, new Vector3(ancho * 1.2f, alto * 0.05f, ancho * 1.2f));
            v.Torno(b + Vector3.up * alto * 0.64f, new[] { new Vector2(ancho * 0.55f, 0f), new Vector2(ancho * 0.45f, alto * 0.1f), new Vector2(0.02f, alto * 0.36f) }, 8, 45f);
            v.Col = g;
        }

        // ------------------------------------------------------------------ faroles cian

        public enum TipoFarol { Poste, Pared, Pie }

        /// <summary>Farol de luz cian. Devuelve la posición del cristal (para halo y luz). Registra el farol en Faroles.</summary>
        public static Vector3 Farol(Pieza p, Vector3 b, TipoFarol tipo, Vector3 hacia, float escala = 1f)
        {
            Malla v = p.Liso;
            Malla l = p.Luz;
            Color g = v.Col;
            v.Col = Metal;
            hacia.y = 0;
            hacia = hacia.sqrMagnitude > 1e-4f ? hacia.normalized : Vector3.forward;
            Vector3 colgar;
            float s = escala;
            if (tipo == TipoFarol.Poste)
            {
                p.Piedra.Col = PiedraAzul;
                p.Piedra.Caja(b + Vector3.up * 0.2f * s, new Vector3(0.55f * s, 0.4f * s, 0.55f * s));
                v.Torno(b + Vector3.up * 0.4f * s, new[] { new Vector2(0.14f * s, 0f), new Vector2(0.09f * s, 0.35f * s), new Vector2(0.07f * s, 3.4f * s), new Vector2(0.1f * s, 3.5f * s), new Vector2(0.05f * s, 3.7f * s) }, 8);
                Vector3 top = b + Vector3.up * 3.7f * s;
                var brazo = new List<Vector3>();
                for (int i = 0; i <= 6; i++)
                {
                    float t = i / 6f;
                    brazo.Add(top + hacia * (0.75f * s * t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.3f * s));
                }
                v.Tubo(brazo, 0.035f * s, 5);
                colgar = top + hacia * 0.75f * s;
                p.Colision.Caja(b + Vector3.up * 1.9f * s, new Vector3(0.3f * s, 3.8f * s, 0.3f * s));
            }
            else if (tipo == TipoFarol.Pared)
            {
                // b: punto del muro; el brazo sale hacia "hacia".
                var brazo = new List<Vector3>();
                for (int i = 0; i <= 6; i++)
                {
                    float t = i / 6f;
                    brazo.Add(b + hacia * (0.7f * s * t) + Vector3.up * (Mathf.Sin(t * Mathf.PI * 0.5f) * 0.25f * s));
                }
                v.Tubo(brazo, 0.035f * s, 5);
                v.Caja(b, new Vector3(0.2f, 0.4f, 0.2f) * s);
                colgar = b + hacia * 0.7f * s + Vector3.up * 0.25f * s;
            }
            else
            {
                p.Piedra.Col = PiedraAzul;
                p.Piedra.Caja(b + Vector3.up * 0.3f * s, new Vector3(0.45f * s, 0.6f * s, 0.45f * s));
                colgar = b + Vector3.up * 1.25f * s;
            }
            // Jaula del farol: tejadillo, cuatro varillas, base; cristal cian en el centro.
            Vector3 cristal = colgar - Vector3.up * 0.48f * s;
            if (tipo != TipoFarol.Pie)
                v.Tubo(new[] { colgar, colgar - Vector3.up * 0.14f * s }, 0.015f * s, 4);
            Vector3 techo = colgar - Vector3.up * 0.16f * s;
            v.Torno(techo - Vector3.up * 0.1f * s, new[] { new Vector2(0.24f * s, 0f), new Vector2(0.2f * s, 0.05f * s), new Vector2(0.03f * s, 0.12f * s) }, 6, 30f, null, true);
            for (int i = 0; i < 6; i++)
            {
                float a = (30f + i * 60f) * Mathf.Deg2Rad;
                Vector3 off = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.17f * s;
                v.Tubo(new[] { techo - Vector3.up * 0.1f * s + off, cristal - Vector3.up * 0.22f * s + off * 0.8f }, 0.012f * s, 3, false);
            }
            v.Torno(cristal - Vector3.up * 0.3f * s, new[] { new Vector2(0.02f * s, -0.08f * s), new Vector2(0.16f * s, 0f), new Vector2(0.18f * s, 0.06f * s) }, 6, 30f, null, true);
            l.Col = LuzFarol;
            l.Emision = 1f;
            l.Torno(cristal - Vector3.up * 0.2f * s, new[] { new Vector2(0.09f * s, 0f), new Vector2(0.14f * s, 0.12f * s), new Vector2(0.14f * s, 0.26f * s), new Vector2(0.09f * s, 0.38f * s) }, 6, 30f, null, true);
            l.Emision = 0f;
            v.Col = g;
            Faroles.Add(new FarolInfo { Cristal = cristal, Tam = 1.6f * s });
            return cristal;
        }

        // ------------------------------------------------------------------ vegetación

        /// <summary>Mata de hierba azul: briznas curvas con la punta lavanda.</summary>
        public static void Hierba(Malla f, Vector3 c, float radio, int briznas, float alto, System.Random rng, Color? baseC = null, Color? punta = null)
        {
            Color cb = baseC ?? HierbaBase, cp = punta ?? HierbaPunta;
            for (int i = 0; i < briznas; i++)
            {
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                float rr = Mathf.Sqrt((float)rng.NextDouble()) * radio;
                Vector3 b = c + new Vector3(Mathf.Cos(ang) * rr, 0f, Mathf.Sin(ang) * rr);
                float h = alto * (0.6f + 0.6f * (float)rng.NextDouble());
                float giro = (float)rng.NextDouble() * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(giro), 0f, Mathf.Sin(giro));
                Vector3 lado = new Vector3(-dir.z, 0f, dir.x) * (0.035f + 0.03f * (float)rng.NextDouble());
                Vector3 m = b + Vector3.up * h * 0.55f + dir * h * 0.12f;
                Vector3 t = b + Vector3.up * h + dir * h * 0.35f;
                float var = 0.85f + 0.3f * (float)rng.NextDouble();
                Color c0 = cb * var, c1 = Color.Lerp(cb, cp, 0.5f) * var, c2 = cp * var;
                f.QuadVivo(b - lado, m - lado * 0.7f, m + lado * 0.7f, b + lado, c0, c1, c1, c0, 0f, 0.4f, 0.4f, 0f, dir);
                f.TriVivo(m - lado * 0.7f, t, m + lado * 0.7f, c1, c2, c1, 0.4f, 1f, 0.4f, dir);
            }
        }

        /// <summary>Flores violetas y malva: tallo y corola de cinco pétalos con un leve brillo propio.</summary>
        public static void Flores(Malla f, Vector3 c, float radio, int n, float alto, System.Random rng, Color? color = null, float brillo = 0.12f)
        {
            for (int i = 0; i < n; i++)
            {
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                float rr = Mathf.Sqrt((float)rng.NextDouble()) * radio;
                Vector3 b = c + new Vector3(Mathf.Cos(ang) * rr, 0f, Mathf.Sin(ang) * rr);
                float h = alto * (0.7f + 0.5f * (float)rng.NextDouble());
                Vector3 t = b + Vector3.up * h + new Vector3((float)rng.NextDouble() - 0.5f, 0, (float)rng.NextDouble() - 0.5f) * 0.12f;
                Vector3 lado = new Vector3(0.015f, 0, 0.015f);
                f.QuadVivo(b - lado, t - lado, t + lado, b + lado, HierbaBase, HierbaBase, HierbaBase, HierbaBase, 0f, 1f, 1f, 0f, Vector3.forward);
                Color pc = color ?? (rng.NextDouble() < 0.5 ? Violeta : Malva);
                pc *= 0.85f + 0.3f * (float)rng.NextDouble();
                float rp = 0.07f + 0.05f * (float)rng.NextDouble();
                float e = f.Emision;
                f.Emision = brillo;
                for (int k = 0; k < 5; k++)
                {
                    float a = k * Mathf.PI * 2f / 5f + ang;
                    Vector3 d = new Vector3(Mathf.Cos(a), 0.35f, Mathf.Sin(a)) * rp;
                    Vector3 d2 = new Vector3(Mathf.Cos(a + 0.6f), 0.2f, Mathf.Sin(a + 0.6f)) * rp * 0.6f;
                    Vector3 d3 = new Vector3(Mathf.Cos(a - 0.6f), 0.2f, Mathf.Sin(a - 0.6f)) * rp * 0.6f;
                    f.TriVivo(t, t + d2, t + d, pc * 0.8f, pc, pc * 1.15f, 1f, 1f, 1f, Vector3.up);
                    f.TriVivo(t, t + d, t + d3, pc * 0.8f, pc * 1.15f, pc, 1f, 1f, 1f, Vector3.up);
                }
                f.Emision = e;
            }
        }

        /// <summary>Enredadera malva que cuelga de <paramref name="arriba"/> hacia <paramref name="abajo"/>, separada del muro hacia <paramref name="fuera"/>.</summary>
        public static void Enredadera(Malla f, Vector3 arriba, Vector3 abajo, Vector3 fuera, float densidad, System.Random rng, Color? hoja = null, bool flores = true)
        {
            Color ch = hoja ?? HojaMalva;
            float largo = Vector3.Distance(arriba, abajo);
            int n = Mathf.Max(3, Mathf.RoundToInt(largo * densidad));
            fuera = fuera.normalized;
            Vector3 lateral = Vector3.Cross(fuera, (abajo - arriba).normalized);
            for (int hebra = 0; hebra < 3; hebra++)
            {
                float desv = ((float)rng.NextDouble() - 0.5f) * 0.6f;
                for (int i = 0; i < n; i++)
                {
                    float t = (i + (float)rng.NextDouble() * 0.5f) / n;
                    Vector3 q = Vector3.Lerp(arriba, abajo, t) + lateral * (desv + Mathf.Sin(t * 9f + hebra) * 0.18f) + fuera * (0.08f + 0.05f * (float)rng.NextDouble());
                    float s = 0.13f + 0.1f * (float)rng.NextDouble();
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                    Vector3 u = (lateral * Mathf.Cos(a) + (abajo - arriba).normalized * Mathf.Sin(a)) * s;
                    Vector3 w = Vector3.Cross(fuera, u).normalized * s * 0.55f;
                    float sway = 0.3f + t * 0.9f;
                    Color c = ch * (0.75f + 0.5f * (float)rng.NextDouble());
                    Color c2 = Color.Lerp(c, Malva, 0.4f);
                    f.QuadVivo(q - u, q - w + fuera * 0.03f, q + u, q + w + fuera * 0.03f, c, c2, c, c2, sway, sway, sway, sway, fuera);
                    f.QuadVivo(q - u, q + w + fuera * 0.03f, q + u, q - w + fuera * 0.03f, c, c2, c, c2, sway, sway, sway, sway, -fuera);
                    if (flores && rng.NextDouble() < 0.12)
                    {
                        float e = f.Emision;
                        f.Emision = 0.2f;
                        Vector3 fc = q + fuera * 0.1f;
                        for (int k = 0; k < 4; k++)
                        {
                            float aa = k * Mathf.PI * 0.5f;
                            Vector3 dd = (lateral * Mathf.Cos(aa) + Vector3.up * Mathf.Sin(aa)) * 0.07f;
                            f.TriVivo(fc, fc + dd + fuera * 0.03f, fc + Quaternion.AngleAxis(50f, fuera) * dd, Malva * 1.2f, Malva, Malva, sway, sway, sway, fuera);
                        }
                        f.Emision = e;
                    }
                }
            }
        }

        /// <summary>Arbusto azul: un manojo de hojas en grupos.</summary>
        public static void Arbusto(Malla f, Vector3 c, float radio, System.Random rng, Color? color = null)
        {
            Color ch = color ?? HojaAzul;
            int n = Mathf.RoundToInt(28 * radio);
            for (int i = 0; i < n; i++)
            {
                Vector3 d = Random3(rng);
                d.y = Mathf.Abs(d.y) * 0.9f + 0.1f;
                Vector3 q = c + Vector3.Scale(d, new Vector3(radio, radio * 0.8f, radio));
                float s = 0.18f + 0.12f * (float)rng.NextDouble();
                Vector3 u = Random3(rng).normalized * s, w = Vector3.Cross(u, d).normalized * s * 0.6f;
                Color cc = ch * (0.7f + 0.6f * (float)(q.y - c.y) / Mathf.Max(radio, 0.1f));
                f.QuadVivo(q - u, q - w, q + u, q + w, cc * 0.8f, cc, cc * 1.1f, cc, 0.4f, 0.6f, 0.6f, 0.6f, d);
                f.QuadVivo(q - u, q + w, q + u, q - w, cc * 0.8f, cc, cc * 1.1f, cc, 0.4f, 0.6f, 0.6f, 0.6f, -d);
            }
        }

        static Vector3 Random3(System.Random rng)
        {
            return new Vector3((float)rng.NextDouble() * 2f - 1f, (float)rng.NextDouble() * 2f - 1f, (float)rng.NextDouble() * 2f - 1f);
        }

        /// <summary>
        /// Árbol: tronco retorcido con ramas (tubos). <paramref name="copa"/>: 0 = sin copa (petrificado), 1 = copa azul,
        /// 2 = copa en flor (malva). El tronco va en <paramref name="tronco"/> (Liso o Restaurado), la copa en Follaje.
        /// </summary>
        public static void Arbol(Pieza p, Vector3 b, float alto, int copa, int semilla, Mat tronco = Mat.Liso, Color? colorTronco = null,
            float escalaCopa = 1f, bool colision = true)
        {
            var rng = new System.Random(semilla);
            Malla v = p[tronco];
            Color g = v.Col;
            v.Col = colorTronco ?? Petrificado;
            float sm = v.Suelo;
            v.Suelo = b.y;
            var copas = new List<Vector3>();
            // Raíces que se agarran al suelo.
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f + (float)rng.NextDouble();
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                v.Tubo(new[] { b + Vector3.up * alto * 0.08f, b + d * alto * 0.08f + Vector3.up * alto * 0.02f, b + d * alto * 0.16f - Vector3.up * 0.1f },
                    new[] { alto * 0.035f, alto * 0.025f, alto * 0.008f }, 6, false);
            }
            Rama(v, b - Vector3.up * 0.2f, Vector3.up, alto * 0.55f, alto * 0.045f, 0, rng, copas, alto);
            v.Col = g;
            v.Suelo = sm;
            if (copa > 0)
            {
                Malla f = p.Follaje;
                foreach (Vector3 c in copas)
                {
                    float r = alto * 0.13f * escalaCopa * (0.8f + 0.5f * (float)rng.NextDouble());
                    Color col = copa == 1 ? HojaAzul : Color.Lerp(Malva, Violeta, (float)rng.NextDouble() * 0.6f);
                    Copa(f, c, r, rng, col, copa == 2 ? 0.15f : 0.03f);
                }
            }
            if (colision)
                p.Colision.Caja(b + Vector3.up * alto * 0.25f, new Vector3(alto * 0.09f, alto * 0.5f, alto * 0.09f));
        }

        static void Rama(Malla v, Vector3 a, Vector3 dir, float largo, float radio, int nivel, System.Random rng, List<Vector3> copas, float alto)
        {
            var pts = new List<Vector3> { a };
            var rad = new List<float> { radio };
            Vector3 q = a;
            Vector3 d = dir.normalized;
            int seg = 4;
            for (int i = 1; i <= seg; i++)
            {
                d = (d + Random3(rng) * 0.28f + Vector3.up * 0.08f).normalized;
                q += d * largo / seg;
                pts.Add(q);
                rad.Add(radio * Mathf.Lerp(1f, 0.55f, i / (float)seg));
            }
            v.Tubo(pts, rad, nivel == 0 ? 8 : 5, false);
            if (nivel >= 3 || radio < alto * 0.006f)
            {
                copas.Add(q);
                return;
            }
            int hijos = nivel == 0 ? 3 : 2;
            for (int k = 0; k < hijos; k++)
            {
                Vector3 nd = (d + Random3(rng) * 0.9f).normalized;
                nd.y = Mathf.Abs(nd.y) * 0.6f + 0.25f;
                Vector3 inicio = pts[seg - (k % 2)];
                Rama(v, inicio, nd, largo * 0.62f, radio * 0.58f, nivel + 1, rng, copas, alto);
            }
        }

        /// <summary>Copa estilizada: un volumen facetado con bultos (follaje), un poco irregular.</summary>
        public static void Copa(Malla f, Vector3 c, float r, System.Random rng, Color color, float brillo = 0f)
        {
            float e = f.Emision;
            f.Emision = brillo;
            int lados = 9, filas = 6;
            var pts = new Vector3[filas + 1, lados + 1];
            float fase = (float)rng.NextDouble() * 10f;
            for (int i = 0; i <= filas; i++)
            {
                float v = i / (float)filas;
                float phi = Mathf.Lerp(-0.45f * Mathf.PI, 0.5f * Mathf.PI, v);
                for (int j = 0; j <= lados; j++)
                {
                    float th = j / (float)lados * Mathf.PI * 2f;
                    float bulto = 1f + 0.22f * Mathf.Sin(th * 3f + fase) * Mathf.Cos(phi * 2f + fase) + 0.1f * Mathf.Sin(th * 7f + phi * 5f);
                    pts[i, j] = c + new Vector3(Mathf.Cos(th) * Mathf.Cos(phi), Mathf.Sin(phi) * 0.8f, Mathf.Sin(th) * Mathf.Cos(phi)) * r * bulto;
                }
            }
            for (int i = 0; i < filas; i++)
                for (int j = 0; j < lados; j++)
                {
                    Vector3 a = pts[i, j], b = pts[i + 1, j], cc = pts[i + 1, j + 1], d = pts[i, j + 1];
                    float k = (a.y - c.y) / r * 0.5f + 0.5f;
                    Color c0 = color * Mathf.Lerp(0.55f, 1.15f, k);
                    f.QuadVivo(a, b, cc, d, c0, c0 * 1.05f, c0 * 1.05f, c0, 0.5f, 0.6f, 0.6f, 0.5f, (a + cc) * 0.5f - c);
                }
            f.Emision = e;
        }

        // ------------------------------------------------------------------ roca, acantilados y montañas

        /// <summary>
        /// Meseta de roca: polígono superior a <paramref name="yTop"/> con acantilados que se ensanchan hacia el abismo.
        /// La cara superior es suelo (losas o roca); los lados, roca natural (malla suave). Colisión: tapa y laterales.
        /// </summary>
        public static void Mesa(Pieza p, IList<Vector2> poli, float yTop, float yFondo, float ensanche, float ruido, int semilla,
            bool pavimento = true, bool colision = true, bool tapa = true)
        {
            Malla roca = p.Roca;
            Color g = roca.Col;
            roca.Col = RocaColor;
            float sm = roca.Suelo;
            roca.Suelo = float.NaN;
            bool ccw = Malla.Area(poli) > 0;
            var borde = new List<Vector2>();
            var normales = new List<Vector2>();
            for (int i = 0; i < poli.Count; i++)
            {
                Vector2 a = poli[i], b = poli[(i + 1) % poli.Count];
                float largo = Vector2.Distance(a, b);
                int n = Mathf.Max(1, Mathf.CeilToInt(largo / 5f));
                Vector2 nrm = ccw ? new Vector2(b.y - a.y, a.x - b.x).normalized : new Vector2(a.y - b.y, b.x - a.x).normalized;
                for (int k = 0; k < n; k++)
                {
                    borde.Add(Vector2.Lerp(a, b, k / (float)n));
                    normales.Add(nrm);
                }
            }
            // Normales suavizadas en las esquinas.
            var nSuave = new List<Vector2>();
            for (int i = 0; i < borde.Count; i++)
                nSuave.Add((normales[i] + normales[(i + borde.Count - 1) % borde.Count]).normalized);
            float alto = yTop - yFondo;
            int filas = Mathf.Max(3, Mathf.CeilToInt(alto / 7f));
            int m = borde.Count;
            var pts = new Vector3[m + 1, filas + 1];
            var cols = new Color[m + 1, filas + 1];
            float perim = 0f;
            for (int i = 0; i <= m; i++)
            {
                int ii = i % m;
                if (i > 0)
                    perim += Vector2.Distance(borde[ii], borde[(i - 1) % m]);
                for (int j = 0; j <= filas; j++)
                {
                    float t = j / (float)filas;
                    float y = Mathf.Lerp(yTop, yFondo, Mathf.Pow(t, 1.15f));
                    float prof = yTop - y;
                    float desp = j == 0 ? 0f : ensanche * prof + ruido * (Mathf.PerlinNoise(perim * 0.06f + semilla, y * 0.05f) - 0.35f) * 2f
                        + ruido * 0.6f * (Mathf.PerlinNoise(perim * 0.2f, y * 0.2f + semilla) - 0.5f);
                    if (j == 1)
                        desp = Mathf.Min(desp, 0.6f) + 0.25f;
                    Vector2 q = borde[ii] + nSuave[ii] * desp;
                    if (j == 1)
                        y = yTop - 0.7f;
                    pts[i, j] = new Vector3(q.x, y, q.y);
                    float luz = Mathf.Lerp(1.1f, 0.6f, t) * (0.85f + 0.3f * Mathf.PerlinNoise(perim * 0.1f, y * 0.1f));
                    cols[i, j] = RocaColor * luz;
                }
            }
            for (int i = 0; i < m; i++)
                for (int j = 0; j < filas; j++)
                {
                    int ii = i % m;
                    roca.Col = cols[i, j];
                    Vector3 fuera = new Vector3(nSuave[ii].x, 0f, nSuave[ii].y);
                    roca.Quad(pts[i, j], pts[i, j + 1], pts[i + 1, j + 1], pts[i + 1, j], fuera);
                }
            roca.Col = g;
            roca.Suelo = sm;
            if (tapa)
            {
                Malla top = pavimento ? p.Piedra : p.Roca;
                Color gt = top.Col;
                top.Col = pavimento ? ColorLosa : RocaColor * 1.15f;
                List<int> tri = Malla.Triangular(poli);
                for (int k = 0; k < tri.Count; k += 3)
                {
                    Vector2 a = poli[tri[k]], b = poli[tri[k + 1]], c = poli[tri[k + 2]];
                    top.Tri(new Vector3(a.x, yTop, a.y), new Vector3(b.x, yTop, b.y), new Vector3(c.x, yTop, c.y), Vector3.up);
                }
                top.Col = gt;
            }
            if (colision)
            {
                if (tapa)
                    p.Colision.Prisma(poli, yTop - 1.5f, yTop, true, false);
                p.Colision.Prisma(poli, yTop - 25f, yTop - 1.5f, false, false);
            }
        }

        /// <summary>Montaña lejana: cono con crestas y ruido (malla suave, material Montaña).</summary>
        public static void Montana(Malla m, Vector3 c, float radio, float alto, int semilla, float baseY = -120f)
        {
            int lados = 28, filas = 14;
            var pts = new Vector3[lados + 1, filas + 1];
            for (int i = 0; i <= lados; i++)
            {
                float a = i / (float)lados * Mathf.PI * 2f;
                for (int j = 0; j <= filas; j++)
                {
                    float t = j / (float)filas;
                    float cresta = 1f + 0.35f * (Mathf.PerlinNoise(Mathf.Cos(a) * 2f + semilla, Mathf.Sin(a) * 2f + t * 3f) - 0.5f) * 2f;
                    float r = radio * Mathf.Pow(1f - t, 1.25f) * cresta;
                    float y = Mathf.Lerp(baseY, c.y + alto, Mathf.Pow(t, 0.85f));
                    y += (Mathf.PerlinNoise(a * 3f + semilla, t * 4f) - 0.5f) * alto * 0.12f * (1f - t);
                    pts[i, j] = new Vector3(c.x + Mathf.Cos(a) * r, y, c.z + Mathf.Sin(a) * r);
                }
            }
            Color g = m.Col;
            for (int i = 0; i < lados; i++)
                for (int j = 0; j < filas; j++)
                {
                    float t = j / (float)filas;
                    m.Col = Color.Lerp(RocaColor * 0.8f, new Color(0.36f, 0.42f, 0.55f), Mathf.Pow(t, 2f));
                    Vector3 a = pts[i, j], b = pts[i + 1, j], cc = pts[i + 1, j + 1], d = pts[i, j + 1];
                    Vector3 fuera = (a + cc) * 0.5f - new Vector3(c.x, (a.y + cc.y) * 0.5f, c.z);
                    m.Quad(a, b, cc, d, fuera + Vector3.up * 0.3f);
                }
            m.Col = g;
        }

        /// <summary>Bloques caídos apoyados (medio enterrados) en el suelo.</summary>
        public static void Escombros(Pieza p, Vector3 c, float radio, int n, int semilla, float tam = 0.6f, bool colision = false)
        {
            var rng = new System.Random(semilla);
            Malla v = p.Piedra;
            Color g = v.Col;
            for (int i = 0; i < n; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float r = Mathf.Sqrt((float)rng.NextDouble()) * radio;
                Vector3 s = new Vector3(tam * (0.6f + (float)rng.NextDouble()), tam * (0.35f + 0.5f * (float)rng.NextDouble()), tam * (0.5f + (float)rng.NextDouble() * 0.8f));
                Vector3 q = c + new Vector3(Mathf.Cos(a) * r, s.y * 0.3f, Mathf.Sin(a) * r);
                Quaternion rot = Quaternion.Euler(((float)rng.NextDouble() - 0.5f) * 22f, (float)rng.NextDouble() * 360f, ((float)rng.NextDouble() - 0.5f) * 22f);
                v.Col = rng.NextDouble() < 0.3 ? PiedraClara : PiedraAzul;
                v.Caja(q, rot * Vector3.right * s.x * 0.5f, rot * Vector3.up * s.y * 0.5f, rot * Vector3.forward * s.z * 0.5f, false);
                if (colision && s.x > 0.9f)
                    p.Colision.Caja(q, rot * Vector3.right * s.x * 0.5f, rot * Vector3.up * s.y * 0.5f, rot * Vector3.forward * s.z * 0.5f);
            }
            v.Col = g;
        }

        // ------------------------------------------------------------------ anclas de eco

        /// <summary>
        /// Ancla tallada: estrado circular, estela con el símbolo en su cara frontal (mirando a <paramref name="hacia"/>)
        /// y un cristal cian en lo alto. Devuelve el punto de interacción (suelo, 1,6 m delante de la estela).
        /// El símbolo y el cristal van en piezas aparte para que Codex los encienda.
        /// </summary>
        public static Vector3 Ancla(Pieza estela, Pieza simbolo, Pieza nucleo, Vector3 b, Vector3 hacia, string idSimbolo, float escala = 1f)
        {
            hacia.y = 0f;
            hacia = hacia.normalized;
            Marco m = new Marco(b, Quaternion.LookRotation(-hacia));
            float s = escala;
            Malla v = estela.Piedra;
            Color g = v.Col;
            v.Col = PiedraClara;
            v.Torno(b, new[] { new Vector2(1.25f * s, 0f), new Vector2(1.25f * s, 0.1f * s), new Vector2(1.1f * s, 0.16f * s), new Vector2(0.01f, 0.16f * s) }, 24);
            v.Col = PiedraAzul;
            // Estela: cuerpo que se estrecha, con un remate en arco apuntado.
            var poliFinal = new List<Vector2> { new Vector2(-0.42f * s, 0f), new Vector2(0.42f * s, 0f) };
            List<Vector2> curva = CurvaArco(TipoArco.Apuntado, 0.72f * s, 1.7f * s, 10);
            for (int i = curva.Count - 1; i >= 0; i--)
                poliFinal.Add(curva[i]);
            ExtruirXY(v, m.Mover(0f, 0.16f * s, 0f), poliFinal, -0.22f * s, 0.22f * s);
            v.Col = PiedraLavanda;
            v.Caja(m, new Vector3(0f, 0.16f * s + 0.12f * s, 0f), new Vector3(1.0f * s, 0.24f * s, 0.6f * s));
            // Marco tallado alrededor del símbolo.
            v.Col = PiedraClara;
            var anillo = new List<Vector2>();
            for (int i = 0; i <= 24; i++)
            {
                float a = i / 24f * Mathf.PI * 2f;
                anillo.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1.05f);
            }
            RuinasSimbolos.Trazo(v, new Marco(m.P(0f, 1.15f * s, -0.22f * s), m.Rot), anillo, 0.3f * s, 0.05f * s, 0.05f * s);
            v.Col = g;
            estela.Colision.Caja(m, new Vector3(0f, 1.0f * s, 0f), new Vector3(0.9f * s, 2.0f * s, 0.5f * s));
            estela.Colision.Caja(m, new Vector3(0f, 0.08f * s, 0f), new Vector3(2.4f * s, 0.16f * s, 2.4f * s));
            // Símbolo encendido (cian tenue en el presente; Codex lo aviva).
            Malla ls = simbolo.Luz;
            ls.Col = Cian;
            ls.Emision = 0.55f;
            ls.Eco = 1f;
            RuinasSimbolos.Tallar(ls, new Marco(m.P(0f, 1.15f * s, -0.25f * s), m.Rot), idSimbolo, 0.27f * s, 0.045f * s, 0.04f * s);
            ls.Emision = 0f;
            ls.Eco = 0f;
            // Cristal engastado en lo alto de la estela.
            Malla ln = nucleo.Luz;
            ln.Col = Cian;
            ln.Emision = 1f;
            ln.Eco = 1f;
            Vector3 cristal = m.P(0f, 2.05f * s, -0.12f * s);
            ln.Torno(cristal - Vector3.up * 0.16f * s, new[] { new Vector2(0.01f, 0f), new Vector2(0.11f * s, 0.16f * s), new Vector2(0.01f, 0.34f * s) }, 6, 0f, null, false);
            ln.Emision = 0f;
            ln.Eco = 0f;
            return b + hacia * 1.6f * s;
        }

        /// <summary>Panel en relieve con un símbolo (para los relieves ordenados del Palacio, puertas y desviadores).</summary>
        public static void Relieve(Pieza p, Marco m, string idSimbolo, float tam, bool encendido = false, string numeral = null)
        {
            Malla v = p.Piedra;
            Color g = v.Col;
            v.Col = PiedraClara;
            v.Caja(m, new Vector3(0f, 0f, 0.1f), new Vector3(tam * 2.4f, tam * 2.4f, 0.2f));
            v.Col = PiedraAzul;
            v.Caja(m, new Vector3(0f, 0f, 0.02f), new Vector3(tam * 2.1f, tam * 2.1f, 0.1f));
            Malla s = encendido ? p.Luz : p.Piedra;
            s.Col = encendido ? Cian : PiedraLavanda;
            if (encendido)
            {
                s.Emision = 0.6f;
                s.Eco = 1f;
            }
            RuinasSimbolos.Tallar(s, m.Mover(0f, numeral != null ? tam * 0.15f : 0f, -0.03f), idSimbolo, tam * (numeral != null ? 0.75f : 0.9f), tam * 0.12f, 0.08f);
            if (numeral != null)
                RuinasSimbolos.Numero(s, m.Mover(0f, -tam * 0.85f, -0.03f), numeral, tam * 0.4f, tam * 0.08f, 0.06f);
            s.Emision = 0f;
            s.Eco = 0f;
            v.Col = g;
        }
    }
}
