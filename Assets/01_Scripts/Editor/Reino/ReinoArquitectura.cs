using System.Collections.Generic;
using HuellasDeLuz.Reino;
using UnityEngine;
using static HuellasDeLuz.Reino.MundoReino;

namespace HuellasDeLuz.EditorTools.Reino
{
    /// <summary>
    /// La arquitectura blanca del Reino: el Gran Puente de la Luz (dos órdenes de arcos sobre el mar de nubes, cornisas,
    /// balaustradas torneadas, farolas clásicas y tres balcones), la plaza de llegada, los puentecillos de piedra, el
    /// templete del valle, el mirador, los bancos del jardín, el santuario lejano y las barreras de los bordes.
    /// Todo en piedra marfil y perla con remates de oro viejo.
    /// </summary>
    public static class Arquitectura
    {
        static Color C(float r, float g, float b) => Terreno.C(r, g, b);
        public static readonly Color Perla = C(0.97f, 0.95f, 0.91f);
        public static readonly Color Marfil = C(0.93f, 0.89f, 0.82f);
        public static readonly Color Crema = C(0.89f, 0.83f, 0.73f);
        public static readonly Color Hueso = C(0.83f, 0.78f, 0.71f);
        public static readonly Color OroViejo = C(0.90f, 0.72f, 0.40f);
        public static readonly Color LuzFarol = new Color(1f, 0.82f, 0.52f);

        const float Losa = CotaPuente - 1.2f;            // cara inferior del tablero
        public const float HX = MedioAnchoPuente + 0.4f;  // medio ancho de la obra
        public const float Baranda = MedioAnchoPuente - 0.22f;
        const float CotaImposta = 13f;                    // entre el orden bajo y el alto

        /// <summary>Material de los faroles que encienden las luces del camino (A0): Luz con _Encendido.</summary>
        public static Material MatFarolA0;

        public static readonly float[] Balcones = { Luz1.y, Luz2.y, Luz3.y };
        public static float LadoBalcon(int i) => i == 1 ? 1f : -1f;

        static Vector3 Plano(Vector3 v) => new Vector3(v.x, 0f, v.z);

        // ================================================================== piezas de vocabulario

        /// <summary>Balaustrada de a a b (a la cota de a.y): zócalo, balaustres torneados y pasamanos.</summary>
        public static void Balaustrada(Malla m, Vector3 a, Vector3 b, float alto = 1.05f, float paso = 0.44f)
        {
            Vector3 d = Plano(b - a);
            float largo = d.magnitude;
            if (largo < 0.2f) return;
            Vector3 dir = d / largo, lado = Vector3.Cross(Vector3.up, dir);
            Vector3 medio = (a + b) * 0.5f;
            float y0 = a.y;
            m.Col = Crema;
            m.Caja(new Vector3(medio.x, y0 + 0.11f, medio.z), dir * largo * 0.5f, Vector3.up * 0.11f, lado * 0.22f);
            m.Col = Perla;
            m.Caja(new Vector3(medio.x, y0 + alto - 0.07f, medio.z), dir * largo * 0.5f, Vector3.up * 0.07f, lado * 0.2f);
            m.Col = Marfil;
            m.Caja(new Vector3(medio.x, y0 + alto - 0.155f, medio.z), dir * largo * 0.5f, Vector3.up * 0.025f, lado * 0.15f, false);
            int n = Mathf.Max(1, Mathf.RoundToInt(largo / paso));
            float h = alto - 0.22f - 0.18f;
            var perfil = new List<Vector2>
            {
                new Vector2(0.075f, 0f), new Vector2(0.1f, 0.05f), new Vector2(0.07f, 0.1f), new Vector2(0.12f, h * 0.36f),
                new Vector2(0.115f, h * 0.55f), new Vector2(0.06f, h * 0.8f), new Vector2(0.085f, h * 0.9f), new Vector2(0.085f, h),
            };
            m.Col = Perla;
            for (int i = 0; i < n; i++)
            {
                Vector3 p = a + dir * (largo * (i + 0.5f) / n);
                m.Torno(perfil, 5, new Marco(new Vector3(p.x, y0 + 0.22f, p.z), i * 31f));
            }
        }

        /// <summary>Pilar de remate (dado, cornisa y bola) en la línea de la balaustrada.</summary>
        public static void Dado(Malla m, Vector3 p, float alto = 1.2f, float ancho = 0.62f, bool bola = true)
        {
            m.Col = Marfil;
            m.Caja(new Vector3(p.x, p.y + alto * 0.5f, p.z), new Vector3(ancho, alto, ancho));
            m.Col = Perla;
            m.Caja(new Vector3(p.x, p.y + alto + 0.06f, p.z), new Vector3(ancho + 0.14f, 0.12f, ancho + 0.14f));
            if (bola)
            {
                m.Col = Crema;
                m.Bola(new Vector3(p.x, p.y + alto + 0.3f, p.z), Vector3.one * 0.18f, 4, 6);
            }
        }

        /// <summary>Farola clásica: pedestal, fuste estriado, capitel y tres faroles (uno arriba, dos en volutas).</summary>
        public static List<Vector3> Farola(Malla piedra, Malla oro, Malla vidrio, Vector3 pie, float giroY, float alto = 4.4f)
        {
            var faroles = new List<Vector3>();
            var marco = new Marco(pie, giroY);
            piedra.Col = Marfil;
            piedra.Caja(marco.P(0, 0.35f, 0), marco.X * 0.34f, Vector3.up * 0.35f, marco.Z * 0.34f);
            piedra.Col = Perla;
            piedra.Torno(new List<Vector2>
            {
                new Vector2(0.3f, 0.7f), new Vector2(0.24f, 0.82f), new Vector2(0.16f, 0.95f), new Vector2(0.13f, 1.1f),
                new Vector2(0.11f, alto * 0.55f), new Vector2(0.095f, alto - 0.6f), new Vector2(0.15f, alto - 0.5f),
                new Vector2(0.2f, alto - 0.4f), new Vector2(0.12f, alto - 0.3f),
            }, 8, marco, (a, y) => y > 1.1f && y < alto - 0.6f ? 1f + 0.08f * Mathf.Cos(a * 8f) : 1f);
            // Volutas de oro con un farol en cada punta.
            oro.Col = OroViejo;
            oro.Emision = 0.25f;
            foreach (float s in new[] { -1f, 1f })
            {
                var pts = new List<Vector3>();
                var rad = new List<float>();
                for (int i = 0; i <= 6; i++)
                {
                    float t = i / 6f;
                    pts.Add(marco.P(s * (0.1f + 0.62f * t), alto - 0.75f + 0.35f * Mathf.Sin(t * Mathf.PI * 0.9f) + 0.1f * t, 0f));
                    rad.Add(0.035f);
                }
                oro.Tubo(pts, rad, 4, false);
                faroles.Add(marco.P(s * 0.72f, alto - 0.62f, 0f));
            }
            faroles.Add(marco.P(0f, alto + 0.05f, 0f));
            oro.Emision = 0f;
            foreach (Vector3 f in faroles)
            {
                var mf = new Marco(f - Vector3.up * 0.3f, giroY + 30f);
                vidrio.Col = Color.white;
                vidrio.Torno(new List<Vector2> { new Vector2(0.1f, 0f), new Vector2(0.2f, 0.12f), new Vector2(0.22f, 0.42f), new Vector2(0.16f, 0.5f) }, 6, mf);
                oro.Col = OroViejo;
                oro.Torno(new List<Vector2> { new Vector2(0.24f, 0.5f), new Vector2(0.18f, 0.6f), new Vector2(0.04f, 0.78f), new Vector2(0.0f, 0.86f) }, 6, mf);
                oro.Torno(new List<Vector2> { new Vector2(0.0f, -0.08f), new Vector2(0.11f, 0f) }, 6, mf);
            }
            return faroles;
        }

        /// <summary>Banco de piedra con respaldo bajo y patas de voluta.</summary>
        public static void Banco(Malla m, Vector3 pie, float giroY, float largo = 2.2f)
        {
            var mc = new Marco(pie, giroY);
            m.Col = Marfil;
            m.Caja(mc.P(0, 0.44f, 0), mc.X * largo * 0.5f, Vector3.up * 0.05f, mc.Z * 0.24f);
            m.Col = Perla;
            m.Caja(mc.P(0, 0.75f, -0.24f), mc.X * largo * 0.5f, Vector3.up * 0.22f, mc.Z * 0.04f);
            m.Col = Crema;
            foreach (float s in new[] { -1f, 1f })
                m.Caja(mc.P(s * (largo * 0.5f - 0.2f), 0.2f, 0), mc.X * 0.09f, Vector3.up * 0.2f, mc.Z * 0.2f);
        }

        /// <summary>Columna clásica con basa y capitel.</summary>
        public static void Columna(Malla m, Vector3 pie, float alto, float radio)
        {
            m.Col = Perla;
            m.Torno(new List<Vector2>
            {
                new Vector2(radio * 1.4f, 0f), new Vector2(radio * 1.4f, radio * 0.35f), new Vector2(radio * 1.15f, radio * 0.6f),
                new Vector2(radio, radio * 0.9f), new Vector2(radio * 0.88f, alto - radio * 1.0f), new Vector2(radio * 1.2f, alto - radio * 0.5f),
                new Vector2(radio * 1.45f, alto - radio * 0.3f), new Vector2(radio * 1.45f, alto),
            }, 10, new Marco(pie), (a, y) => y > radio && y < alto - radio ? 1f + 0.06f * Mathf.Cos(a * 10f) : 1f, true);
        }

        /// <summary>Cúpula (media esfera aplastada) con linterna.</summary>
        static void Cupula(Malla m, Vector3 base_, float radio, float alto, int lados = 16)
        {
            var perfil = new List<Vector2>();
            for (int i = 0; i <= 6; i++)
            {
                float a = i / 6f * Mathf.PI * 0.5f;
                perfil.Add(new Vector2(Mathf.Cos(a) * radio, Mathf.Sin(a) * alto));
            }
            m.Torno(perfil, lados, new Marco(base_), null, false);
        }

        // ================================================================== el Gran Puente

        public static void GranPuente(Obra o)
        {
            // Nueve vanos de 28 m (pila de 5 m): cada vano es una pieza que deja de dibujarse muy lejos.
            int vanos = Mathf.RoundToInt((PuenteZ1 - PuenteZ0) / Vano);
            for (int k = 0; k < vanos; k++)
            {
                float z0 = PuenteZ0 + k * Vano, z1 = z0 + Vano, zc = (z0 + z1) * 0.5f;
                var p = new Pieza($"Puente_Vano_{k + 1}", new Vector3(0f, CotaPuente, zc));
                Malla m = p[MatR.Piedra];
                // Orden bajo: arco que nace en las nubes.
                Arco(m, zc, Vano * 0.5f - 2.5f, -3f, CotaImposta, HX + 1.0f, 18, false);
                // Orden alto.
                Arco(m, zc, Vano * 0.5f - 2.5f, 25.5f, Losa, HX, 18, true);
                // Imposta entre órdenes y cornisa del tablero.
                m.Col = Perla;
                m.Caja(new Vector3(0, CotaImposta + 0.35f, zc), new Vector3((HX + 1.35f) * 2f, 0.7f, Vano + 0.02f));
                m.Col = Crema;
                m.Caja(new Vector3(0, Losa - 0.15f, zc), new Vector3((HX + 0.3f) * 2f, 0.3f, Vano + 0.02f));
                m.Col = Perla;
                m.Caja(new Vector3(0, Losa + 0.32f, zc), new Vector3((HX + 0.5f) * 2f, 0.42f, Vano + 0.02f));
                // Ménsulas bajo la cornisa.
                m.Col = Marfil;
                for (float zz = z0 + 1.75f; zz < z1; zz += 3.5f)
                    foreach (float s in new[] { -1f, 1f })
                        m.Caja(new Vector3(s * (HX + 0.12f), Losa - 0.55f, zz), new Vector3(0.24f, 0.5f, 0.34f));
                // Losa.
                m.Col = Marfil;
                m.Caja(new Vector3(0, Losa + 0.55f, zc), new Vector3(HX * 2f, 1.1f, Vano + 0.02f));
                Pavimento(m, z0, z1);
                p.Colision.Caja(new Vector3(0, CotaPuente - 0.6f, zc), new Vector3(HX * 2f, 1.2f, Vano + 0.05f));
                p.CulloPantalla = 0.004f;
                o.Cerrar(p, "Arquitectura");
            }
            // Pilas: estribos en los extremos, pilas con pilastras entre vanos.
            for (int k = 0; k <= vanos; k++)
            {
                float z = PuenteZ0 + k * Vano;
                bool estribo = k == 0 || k == vanos;
                var p = new Pieza($"Puente_Pila_{k}", new Vector3(0f, CotaPuente, z));
                Pila(p[MatR.Piedra], z, estribo);
                if (estribo)
                {
                    float zz = k == 0 ? z - 4f : z + 4f;
                    p.Colision.Caja(new Vector3(0, CotaPuente - 0.6f, zz), new Vector3(HX * 2f, 1.2f, 8f));
                }
                p.CulloPantalla = 0.004f;
                o.Cerrar(p, "Arquitectura");
            }
            Balaustradas(o);
            for (int i = 0; i < 3; i++) Balcon(o, i);
        }

        /// <summary>Arco de medio punto con su muro (enjuta) hasta <paramref name="yTope"/>, archivolta y clave.</summary>
        static void Arco(Malla m, float zc, float r, float yArranque, float yTope, float hx, int seg, bool clave)
        {
            var pts = new Vector3[seg + 1];
            for (int i = 0; i <= seg; i++)
            {
                float t = Mathf.PI * i / seg;
                pts[i] = new Vector3(0f, yArranque + r * Mathf.Sin(t), zc - r * Mathf.Cos(t));
            }
            Vector3 centro = new Vector3(0f, yArranque, zc);
            for (int i = 0; i < seg; i++)
            {
                Vector3 a = pts[i], b = pts[i + 1];
                Vector3 dentro = centro - (a + b) * 0.5f;
                dentro.x = 0f;
                m.Col = (i % 2 == 0) ? Crema : Hueso;
                // Intradós (la bóveda).
                m.Quad(a + Vector3.left * hx, a + Vector3.right * hx, b + Vector3.right * hx, b + Vector3.left * hx, dentro);
                // Enjutas a ambos lados.
                m.Col = Marfil;
                foreach (float s in new[] { -1f, 1f })
                {
                    Vector3 off = Vector3.right * s * hx;
                    Vector3 at = new Vector3(0f, yTope, a.z), bt = new Vector3(0f, yTope, b.z);
                    m.Quad(a + off, b + off, bt + off, at + off, Vector3.right * s);
                }
                // Archivolta: dovelas que sobresalen del muro.
                foreach (float s in new[] { -1f, 1f })
                {
                    float x0 = s * hx, x1 = s * (hx + 0.22f);
                    Vector3 ra = (a - centro).normalized, rb = (b - centro).normalized;
                    ra.x = 0f; rb.x = 0f;
                    Vector3 ai = a, bi = b, ae = centro + ra * (r + 1.15f), be = centro + rb * (r + 1.15f);
                    m.Col = (i % 2 == 0) ? Perla : Marfil;
                    m.Quad(new Vector3(x1, ai.y, ai.z), new Vector3(x1, bi.y, bi.z), new Vector3(x1, be.y, be.z), new Vector3(x1, ae.y, ae.z), Vector3.right * s);
                    m.Quad(new Vector3(x0, ai.y, ai.z), new Vector3(x1, ai.y, ai.z), new Vector3(x1, bi.y, bi.z), new Vector3(x0, bi.y, bi.z), dentro);
                    m.Quad(new Vector3(x0, ae.y, ae.z), new Vector3(x1, ae.y, ae.z), new Vector3(x1, be.y, be.z), new Vector3(x0, be.y, be.z), -dentro);
                }
            }
            if (clave)
            {
                m.Col = Perla;
                m.Caja(new Vector3(0f, yArranque + r + 0.55f, zc), new Vector3((hx + 0.32f) * 2f, 1.5f, 1.1f));
                // Medallón de oro en la enjuta (se ve con el sol a contraluz).
                foreach (float s in new[] { -1f, 1f })
                {
                    m.Col = OroViejo;
                    m.Emision = 0.35f;
                    m.Torno(new List<Vector2> { new Vector2(0f, 0.12f), new Vector2(0.5f, 0.08f), new Vector2(0.62f, 0f) }, 10,
                        new Marco(new Vector3(s * (hx + 0.02f), yArranque + r + 2.4f, zc), Quaternion.Euler(0f, 0f, -90f * s)));
                    m.Emision = 0f;
                }
            }
        }

        static void Pila(Malla m, float z, bool estribo)
        {
            float g = estribo ? 8f : 5f;
            float zc = estribo ? (z < 1f ? z - 1.5f : z + 1.5f) : z;
            // Fuste bajo (más ancho) y alto, con pilastras.
            m.Col = Marfil;
            m.Caja(new Vector3(0, -22f, zc), new Vector3((HX + 1f) * 2f, 70f, g));
            m.Caja(new Vector3(0, (CotaImposta + Losa) * 0.5f, zc), new Vector3(HX * 2f, Losa - CotaImposta, g));
            foreach (float s in new[] { -1f, 1f })
            {
                m.Col = Perla;
                m.Caja(new Vector3(s * (HX + 1.35f), -6f, zc), new Vector3(0.7f, 38f, g * 0.55f));
                m.Caja(new Vector3(s * (HX + 0.3f), (CotaImposta + Losa) * 0.5f - 0.4f, zc), new Vector3(0.6f, Losa - CotaImposta - 0.8f, g * 0.5f));
                // Impostas donde nacen los arcos.
                m.Col = Crema;
                m.Caja(new Vector3(s * (HX + 0.1f), 25.3f, zc), new Vector3(0.9f, 0.4f, g + 0.3f));
                m.Caja(new Vector3(s * (HX + 1.1f), -3.2f, zc), new Vector3(0.9f, 0.4f, g + 0.3f));
                // Hornacina con una luz quieta (de lejos, una línea de estrellas bajo el puente).
                m.Col = OroViejo;
                m.Emision = 1.2f;
                m.Caja(new Vector3(s * (HX + 0.62f), 19f, zc), new Vector3(0.06f, 1.6f, 0.7f));
                m.Emision = 0f;
            }
        }

        static void Pavimento(Malla m, float z0, float z1)
        {
            // Losas en hiladas, una línea de oro en el eje y bandas claras junto a la balaustrada.
            float y = CotaPuente + 0.003f;
            for (float z = z0; z < z1 - 0.01f; z += 2f)
            {
                for (int c = -2; c < 2; c++)
                {
                    float xa = c * 2.3f + (c >= 0 ? 0.15f : -0.15f), xb = xa + 2.3f - 0.0f;
                    if (c < 0) { xb = c * 2.3f + 2.3f - 0.15f; xa = c * 2.3f - 0.0f; }
                    float tono = Mathf.PerlinNoise(c * 3.1f + 7f, z * 0.37f);
                    m.Col = Color.Lerp(Perla, Crema, tono * 0.55f);
                    float xi = Mathf.Max(xa, -Baranda + 0.24f), xf = Mathf.Min(xb, Baranda - 0.24f);
                    m.Quad(new Vector3(xi, y, z), new Vector3(xi, y, z + 2f), new Vector3(xf, y, z + 2f), new Vector3(xf, y, z), Vector3.up);
                }
                m.Col = OroViejo;
                m.Emision = 0.12f;
                m.Quad(new Vector3(-0.15f, y + 0.002f, z), new Vector3(-0.15f, y + 0.002f, z + 2f), new Vector3(0.15f, y + 0.002f, z + 2f), new Vector3(0.15f, y + 0.002f, z), Vector3.up);
                m.Emision = 0f;
            }
        }

        /// <summary>Balaustradas del tablero con dados en cada pila y farolas cada 14 m; las colisiones van aparte.</summary>
        static void Balaustradas(Obra o)
        {
            const float zIni = -2f, zFin = PuenteZ1 + 2f;
            const float hueco = 4.8f;
            var tramos = new List<(float s, float a, float b)>();
            foreach (float s in new[] { -1f, 1f })
            {
                var cortes = new List<float>();
                for (int i = 0; i < 3; i++)
                    if (Mathf.Approximately(LadoBalcon(i), s)) cortes.Add(Balcones[i]);
                float desde = zIni;
                foreach (float c in cortes) { tramos.Add((s, desde, c - hueco)); desde = c + hueco; }
                tramos.Add((s, desde, zFin));
            }
            // Visual en piezas; dados en cada múltiplo de 7 m (las farolas se alzan sobre los de 14 m).
            int n = 0;
            var pieza = new Pieza("Puente_Balaustradas_0", new Vector3(0f, CotaPuente, 0f));
            foreach (var t in tramos)
            {
                var cortes = new List<float> { t.a };
                for (float z = Mathf.Ceil((t.a + 0.5f) / 7f) * 7f; z < t.b - 0.5f; z += 7f) cortes.Add(z);
                cortes.Add(t.b);
                for (int i = 0; i + 1 < cortes.Count; i++)
                {
                    Vector3 pa = new Vector3(t.s * Baranda, CotaPuente, cortes[i]), pb = new Vector3(t.s * Baranda, CotaPuente, cortes[i + 1]);
                    Balaustrada(pieza[MatR.Piedra], pa + Vector3.forward * 0.31f, pb - Vector3.forward * 0.31f);
                    bool farola = Mathf.Abs(Mathf.Repeat(cortes[i] + 0.01f, 14f) - 0.01f) < 0.05f;
                    Dado(pieza[MatR.Piedra], pa, 1.2f, 0.6f, !farola);
                    if (pieza.Triangulos > 30000)
                    {
                        pieza.CulloPantalla = 0.006f;
                        o.Cerrar(pieza, "Arquitectura");
                        pieza = new Pieza($"Puente_Balaustradas_{++n}", new Vector3(0f, CotaPuente, cortes[i]));
                    }
                }
                Dado(pieza[MatR.Piedra], new Vector3(t.s * Baranda, CotaPuente, t.b), 1.2f, 0.6f, Mathf.Abs(Mathf.Repeat(t.b + 0.01f, 14f) - 0.01f) >= 0.05f);
                Barrera(o, $"Barrera_Puente_{(t.s < 0 ? "O" : "E")}_{t.a:0}", new Vector3(t.s * (Baranda + 0.05f), CotaPuente, t.a - 0.3f),
                    new Vector3(t.s * (Baranda + 0.05f), CotaPuente, t.b + 0.3f), 1.9f);
            }
            pieza.CulloPantalla = 0.006f;
            o.Cerrar(pieza, "Arquitectura");
            // Al principio: el puente nace de la plaza (ningún hueco hacia el vacío entre ambos).
            foreach (float s in new[] { -1f, 1f })
                Barrera(o, $"Barrera_Cabeza_{s:0}", new Vector3(s * Baranda, CotaPuente, zIni), new Vector3(s * (HX + 1.2f), CotaPuente, -6.5f), 1.9f);
        }

        /// <summary>Farolas del puente (cada 14 m, en los dados de la balaustrada), repartidas en los tres tramos de A0.</summary>
        public static void FarolasPuente(Obra o)
        {
            var grupos = new[] { new List<(float s, float z)>(), new List<(float s, float z)>(), new List<(float s, float z)>() };
            for (float z = 0f; z <= PuenteZ1 + 0.1f; z += 14f)
                foreach (float s in new[] { -1f, 1f })
                {
                    bool enBalcon = false;
                    for (int i = 0; i < 3; i++) if (Mathf.Approximately(LadoBalcon(i), s) && Mathf.Abs(z - Balcones[i]) < 5f) enBalcon = true;
                    if (enBalcon) continue;
                    int g = z < 98f ? 0 : z < 154f ? 1 : 2;
                    grupos[g].Add((s, z));
                }
            for (int g = 0; g < 3; g++)
            {
                var p = new Pieza($"A0_Farolas{g + 1}", new Vector3(0f, CotaPuente, grupos[g][0].z)) { Estatico = false };
                Malla piedra = p[MatR.Piedra], vidrio = p[MatFarolA0];
                var faroles = new List<Vector3>();
                foreach (var (s, z) in grupos[g])
                {
                    Vector3 pie = new Vector3(s * Baranda, CotaPuente + 1.32f, z);
                    faroles.AddRange(Farola(piedra, piedra, vidrio, pie, 0f));
                }
                GameObject go = o.Cerrar(p, "Acertijos", false);
                var halos = new GameObject("Halos").transform;
                halos.SetParent(go.transform, false);
                foreach (Vector3 f in faroles) o.Halo("Halo", f, 1.5f, LuzFarol, padre: halos);
                // Pocas luces reales: una cada ~28 m, en el eje.
                var zs = new List<float>();
                foreach (var (s, z) in grupos[g]) if (!zs.Contains(z)) zs.Add(z);
                for (int i = 0; i < zs.Count; i += 2)
                    o.LuzPuntual("Luz", new Vector3(0f, CotaPuente + 4.6f, zs[i] + 7f), LuzFarol, 18f, 0f, padre: go.transform);
            }
        }

        static void Balcon(Obra o, int i)
        {
            float s = LadoBalcon(i), z = Balcones[i];
            const float r = 4.7f;
            Vector3 c = new Vector3(s * HX, CotaPuente, z);
            var p = new Pieza($"Puente_Balcon_{i + 1}", c);
            Malla m = p[MatR.Piedra];
            // Suelo en abanico (losas en anillos) y cornisa.
            int lados = 14;
            for (int k = 0; k < lados; k++)
            {
                float a0 = -90f + 180f * k / lados, a1 = -90f + 180f * (k + 1) / lados;
                Vector3 d0 = new Vector3(s * Mathf.Cos(a0 * Mathf.Deg2Rad), 0, Mathf.Sin(a0 * Mathf.Deg2Rad));
                Vector3 d1 = new Vector3(s * Mathf.Cos(a1 * Mathf.Deg2Rad), 0, Mathf.Sin(a1 * Mathf.Deg2Rad));
                for (int anillo = 0; anillo < 3; anillo++)
                {
                    float ri = r * anillo / 3f, re = r * (anillo + 1) / 3f + (anillo == 2 ? 0.3f : 0f);
                    m.Col = (anillo + k) % 2 == 0 ? Perla : Crema;
                    m.Quad(c + d0 * ri + Vector3.up * 0.003f, c + d1 * ri + Vector3.up * 0.003f, c + d1 * re + Vector3.up * 0.003f, c + d0 * re + Vector3.up * 0.003f, Vector3.up);
                }
                m.Col = Perla;
                Vector3 e0 = c + d0 * (r + 0.3f), e1 = c + d1 * (r + 0.3f);
                m.Quad(e0, e1, e1 + Vector3.down * 1.1f, e0 + Vector3.down * 1.1f, (d0 + d1));
                // Ménsula: cono invertido bajo el balcón.
                m.Col = Marfil;
                Vector3 b0 = c + d0 * 0.6f + Vector3.down * 9f, b1 = c + d1 * 0.6f + Vector3.down * 9f;
                m.Quad(e0 + Vector3.down * 1.1f, e1 + Vector3.down * 1.1f, b1, b0, (d0 + d1) - Vector3.up);
            }
            // Balaustrada en arco: segmentos entre dados.
            int tramos = 6;
            for (int k = 0; k < tramos; k++)
            {
                float a0 = (-90f + 180f * k / tramos) * Mathf.Deg2Rad, a1 = (-90f + 180f * (k + 1) / tramos) * Mathf.Deg2Rad;
                Vector3 pa = c + new Vector3(s * Mathf.Cos(a0), 0, Mathf.Sin(a0)) * r, pb = c + new Vector3(s * Mathf.Cos(a1), 0, Mathf.Sin(a1)) * r;
                Balaustrada(m, pa, pb);
                Dado(m, pa, 1.2f, 0.56f, k % 2 == 0);
                Barrera(o, $"Barrera_Balcon{i + 1}_{k}", pa, pb, 1.9f);
            }
            Dado(m, c + new Vector3(0, 0, r), 1.2f, 0.56f);
            p.Colision.Caja(c + new Vector3(s * r * 0.5f, -0.6f, 0f), new Vector3(r, 1.2f, r * 2f));
            o.Cerrar(p, "Arquitectura");
        }

        // ================================================================== plaza de llegada

        public static void PlazaLlegada(Obra o)
        {
            Vector2 c2 = Llegada;
            const float r = 15.6f;
            Vector3 c = new Vector3(c2.x, CotaPuente, c2.y);
            var p = new Pieza("Plaza_Llegada", c);
            Malla m = p[MatR.Piedra];
            int lados = 40;
            for (int k = 0; k < lados; k++)
            {
                float a0 = k * Mathf.PI * 2f / lados, a1 = (k + 1) * Mathf.PI * 2f / lados;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                for (int anillo = 0; anillo < 6; anillo++)
                {
                    float ri = r * anillo / 6f, re = r * (anillo + 1) / 6f + (anillo == 5 ? 0.4f : 0f);
                    bool rosa = anillo == 1 && k % 5 == 0;
                    m.Col = rosa ? OroViejo : ((anillo + k / 2) % 2 == 0 ? Perla : Crema);
                    m.Emision = rosa ? 0.3f : 0f;
                    m.Quad(c + d0 * ri, c + d1 * ri, c + d1 * re, c + d0 * re, Vector3.up);
                    m.Emision = 0f;
                }
                m.Col = Marfil;
                Vector3 e0 = c + d0 * (r + 0.4f), e1 = c + d1 * (r + 0.4f);
                m.Quad(e0, e1, e1 + Vector3.down * 1.4f, e0 + Vector3.down * 1.4f, d0 + d1);
            }
            // Rosa de los vientos en el centro.
            m.Col = OroViejo;
            m.Emision = 0.4f;
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4f, l = k % 2 == 0 ? 2.2f : 1.3f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), t = Vector3.Cross(Vector3.up, d);
                m.Tri(c + Vector3.up * 0.01f + t * 0.3f, c + Vector3.up * 0.01f + d * l, c + Vector3.up * 0.01f - t * 0.3f, Vector3.up);
            }
            m.Emision = 0f;
            // Balaustrada en arco, abierta al norte (hacia el puente).
            float apertura = Mathf.Asin((HX + 0.6f) / r) * Mathf.Rad2Deg;
            int tramos = 16;
            float desde = 90f + apertura, hasta = 360f + 90f - apertura;
            for (int k = 0; k < tramos; k++)
            {
                float a0 = Mathf.Lerp(desde, hasta, k / (float)tramos) * Mathf.Deg2Rad, a1 = Mathf.Lerp(desde, hasta, (k + 1) / (float)tramos) * Mathf.Deg2Rad;
                Vector3 pa = c + new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * (r - 0.3f), pb = c + new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * (r - 0.3f);
                Balaustrada(m, pa, pb);
                Dado(m, pa, 1.2f, 0.6f, true);
                Barrera(o, $"Barrera_Plaza_{k}", pa, pb, 1.9f);
            }
            Dado(m, c + new Vector3(Mathf.Cos(hasta * Mathf.Deg2Rad), 0, Mathf.Sin(hasta * Mathf.Deg2Rad)) * (r - 0.3f), 1.2f, 0.6f);
            // Puerta del puente: dos pilares altos con remate de oro y farol.
            Malla vidrio = p[MatR.Luz];
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 b = new Vector3(s * (HX + 0.3f), CotaPuente, -3.2f);
                m.Col = Marfil;
                m.Caja(b + Vector3.up * 3.2f, new Vector3(1.5f, 6.4f, 1.5f));
                m.Col = Perla;
                m.Caja(b + Vector3.up * 0.25f, new Vector3(1.9f, 0.5f, 1.9f));
                m.Caja(b + Vector3.up * 6.5f, new Vector3(1.9f, 0.3f, 1.9f));
                m.Col = OroViejo;
                m.Emision = 0.4f;
                m.Torno(new List<Vector2> { new Vector2(0.5f, 0f), new Vector2(0.35f, 0.4f), new Vector2(0.12f, 0.7f), new Vector2(0.18f, 1.0f), new Vector2(0f, 1.6f) }, 8, new Marco(b + Vector3.up * 6.65f));
                m.Emision = 0f;
                vidrio.Col = Color.white;
                vidrio.Bola(b + Vector3.up * 7.9f, Vector3.one * 0.36f, 5, 8);
                o.Halo("Halo_Puerta", b + Vector3.up * 7.9f, 3f, LuzFarol);
                p.Colision.Caja(b + Vector3.up * 3.2f, new Vector3(1.5f, 6.4f, 1.5f));
            }
            o.LuzPuntual("Luz_Puerta", new Vector3(0f, CotaPuente + 6f, -4f), LuzFarol, 16f, 1.2f);
            // Bancos mirando al reino.
            Banco(m, c + new Vector3(-8.5f, 0, -6f), 45f);
            Banco(m, c + new Vector3(8.5f, 0, -6f), -45f);
            p.Colision.Caja(c + new Vector3(-8.5f, 0.4f, -6f), new Vector3(2.2f, 0.8f, 0.6f), 45f);
            p.Colision.Caja(c + new Vector3(8.5f, 0.4f, -6f), new Vector3(2.2f, 0.8f, 0.6f), -45f);
            o.Cerrar(p, "Arquitectura");
            // Suelo de la plaza: disco exacto como colisión.
            var col = new Pieza("Plaza_Llegada_Suelo", c);
            for (int k = 0; k < 24; k++)
            {
                float a0 = k * Mathf.PI * 2f / 24, a1 = (k + 1) * Mathf.PI * 2f / 24;
                col.Colision.Tri(c, c + new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * (r + 0.4f), c + new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * (r + 0.4f), Vector3.up);
            }
            o.Cerrar(col, "Arquitectura");
        }

        // ================================================================== puentecillos de piedra

        public static void Puentecillo(Obra o, string nombre, Vector3 a, Vector3 b, float ancho = 2.4f)
        {
            Vector3 d = Plano(b - a);
            float largo = d.magnitude;
            Vector3 dir = d / largo, lado = Vector3.Cross(Vector3.up, dir);
            Vector3 c = (a + b) * 0.5f;
            var p = new Pieza(nombre, c);
            Malla m = p[MatR.Piedra];
            float y = Mathf.Max(a.y, b.y);
            // Tablero, arco y pretiles.
            m.Col = Marfil;
            m.Caja(c + Vector3.up * (y - c.y - 0.25f), dir * (largo * 0.5f + 0.5f), Vector3.up * 0.25f, lado * ancho * 0.5f);
            m.Col = Perla;
            for (int i = 0; i < 10; i++)
            {
                float t0 = i / 10f, t1 = (i + 1) / 10f;
                float y0 = y - 0.5f - 1.6f * (1f - Mathf.Sin(t0 * Mathf.PI)), y1 = y - 0.5f - 1.6f * (1f - Mathf.Sin(t1 * Mathf.PI));
                Vector3 p0 = a + dir * (largo * t0), p1 = a + dir * (largo * t1);
                p0.y = y0; p1.y = y1;
                m.Quad(p0 - lado * ancho * 0.5f, p0 + lado * ancho * 0.5f, p1 + lado * ancho * 0.5f, p1 - lado * ancho * 0.5f, Vector3.down);
                foreach (float s in new[] { -1f, 1f })
                {
                    Vector3 off = lado * s * ancho * 0.5f;
                    Vector3 q0 = new Vector3(p0.x, y - 0.5f, p0.z), q1 = new Vector3(p1.x, y - 0.5f, p1.z);
                    m.Quad(p0 + off, p1 + off, q1 + off, q0 + off, lado * s);
                }
            }
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 pa = a + lado * s * (ancho * 0.5f - 0.2f), pb = b + lado * s * (ancho * 0.5f - 0.2f);
                pa.y = pb.y = y;
                Balaustrada(m, pa, pb, 0.95f);
                Dado(m, pa, 1.05f, 0.5f);
                Dado(m, pb, 1.05f, 0.5f);
                Barrera(o, $"Barrera_{nombre}_{s:0}", pa, pb, 1.8f);
            }
            p.Colision.Caja(c + Vector3.up * (y - c.y - 0.25f), dir * (largo * 0.5f + 0.6f), Vector3.up * 0.25f, lado * ancho * 0.5f);
            o.Cerrar(p, "Arquitectura");
        }

        // ================================================================== templetes, mirador, bancos

        /// <summary>Templete redondo: gradas, columnas, cornisa y cúpula. Devuelve la cota del suelo interior.</summary>
        public static float Templete(Obra o, string nombre, Vector2 c2, float radio = 3.4f, int columnas = 8, float alto = 4.6f, Vector2? entrada = null)
        {
            float y0 = Altura(c2.x, c2.y);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                y0 = Mathf.Min(y0, Altura(c2.x + Mathf.Cos(a) * (radio + 1.4f), c2.y + Mathf.Sin(a) * (radio + 1.4f)));
            }
            Vector3 c = new Vector3(c2.x, y0, c2.y);
            var p = new Pieza(nombre, c);
            Malla m = p[MatR.Piedra];
            float suelo = y0 + 0.54f;
            for (int g = 0; g < 3; g++)
            {
                float r = radio + 1.4f - g * 0.45f;
                m.Col = g % 2 == 0 ? Marfil : Perla;
                m.Torno(new List<Vector2> { new Vector2(r, -2f), new Vector2(r, 0.18f * (g + 1)), new Vector2(0f, 0.18f * (g + 1)) }, 24, new Marco(c));
                p.Colision.Torno(new List<Vector2> { new Vector2(r, -1f), new Vector2(r, 0.18f * (g + 1)), new Vector2(0f, 0.18f * (g + 1)) }, 12, new Marco(c));
            }
            for (int k = 0; k < columnas; k++)
            {
                float a = k * Mathf.PI * 2f / columnas + Mathf.PI / columnas;
                Vector3 pc = c + new Vector3(Mathf.Cos(a) * radio, 0.54f, Mathf.Sin(a) * radio);
                Columna(m, pc, alto, 0.2f);
                p.Colision.Caja(pc + Vector3.up * alto * 0.5f, new Vector3(0.5f, alto, 0.5f));
            }
            m.Col = Perla;
            m.Torno(new List<Vector2> { new Vector2(radio + 0.5f, 0f), new Vector2(radio + 0.5f, 0.55f), new Vector2(radio - 0.4f, 0.55f), new Vector2(radio - 0.4f, 0f) }, 24, new Marco(c + Vector3.up * (0.54f + alto)), null, false);
            m.Col = Marfil;
            Cupula(m, c + Vector3.up * (0.54f + alto + 0.55f), radio + 0.2f, radio * 0.8f, 20);
            m.Col = OroViejo;
            m.Emision = 0.35f;
            m.Torno(new List<Vector2> { new Vector2(0.3f, 0f), new Vector2(0.18f, 0.4f), new Vector2(0.24f, 0.6f), new Vector2(0f, 1.2f) }, 8, new Marco(c + Vector3.up * (0.54f + alto + 0.5f + radio * 0.8f)));
            m.Emision = 0f;
            o.Cerrar(p, "Arquitectura");
            return suelo;
        }

        public static void Mirador(Obra o, string nombre, Vector2 c2, float radio, float haciaGrados, float abertura = 200f)
        {
            float y = Altura(c2.x, c2.y);
            Vector3 c = new Vector3(c2.x, y, c2.y);
            var p = new Pieza(nombre, c);
            Malla m = p[MatR.Piedra];
            int lados = 28;
            for (int k = 0; k < lados; k++)
            {
                float a0 = k * Mathf.PI * 2f / lados, a1 = (k + 1) * Mathf.PI * 2f / lados;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                for (int anillo = 0; anillo < 3; anillo++)
                {
                    float ri = radio * anillo / 3f, re = radio * (anillo + 1) / 3f;
                    m.Col = (anillo + k / 2) % 2 == 0 ? Perla : Crema;
                    m.Quad(c + d0 * ri + Vector3.up * 0.06f, c + d1 * ri + Vector3.up * 0.06f, c + d1 * re + Vector3.up * 0.06f, c + d0 * re + Vector3.up * 0.06f, Vector3.up);
                }
                m.Col = Marfil;
                m.Quad(c + d0 * radio + Vector3.up * 0.06f, c + d1 * radio + Vector3.up * 0.06f, c + d1 * radio + Vector3.down * 1f, c + d0 * radio + Vector3.down * 1f, d0 + d1);
            }
            int tramos = 7;
            for (int k = 0; k < tramos; k++)
            {
                float a0 = (haciaGrados - abertura * 0.5f + abertura * k / tramos) * Mathf.Deg2Rad, a1 = (haciaGrados - abertura * 0.5f + abertura * (k + 1) / tramos) * Mathf.Deg2Rad;
                Vector3 pa = c + new Vector3(Mathf.Cos(a0), 0.06f, Mathf.Sin(a0)) * 1f, pb;
                pa = c + new Vector3(Mathf.Cos(a0) * (radio - 0.25f), 0.06f, Mathf.Sin(a0) * (radio - 0.25f));
                pb = c + new Vector3(Mathf.Cos(a1) * (radio - 0.25f), 0.06f, Mathf.Sin(a1) * (radio - 0.25f));
                Balaustrada(m, pa, pb);
                Dado(m, pa, 1.2f, 0.56f, true);
                Barrera(o, $"Barrera_{nombre}_{k}", pa, pb, 1.9f);
                if (k == tramos - 1) Dado(m, pb, 1.2f, 0.56f, true);
            }
            o.Cerrar(p, "Arquitectura");
        }

        public static void Bancos(Obra o, string nombre, params (Vector2 p, float giro)[] bancos)
        {
            var pz = new Pieza(nombre, new Vector3(bancos[0].p.x, Altura(bancos[0].p.x, bancos[0].p.y), bancos[0].p.y));
            foreach (var b in bancos)
            {
                Vector3 pie = new Vector3(b.p.x, Altura(b.p.x, b.p.y) - 0.04f, b.p.y);
                Banco(pz[MatR.Piedra], pie, b.giro);
                pz.Colision.Caja(pie + Vector3.up * 0.4f, new Vector3(2.2f, 0.8f, 0.6f), b.giro);
            }
            o.Cerrar(pz, "Arquitectura");
        }

        /// <summary>Farolas sueltas a lo largo de un sendero (siempre encendidas).</summary>
        public static void FarolasSendero(Obra o, string id, string sendero, float cada, float desde = 0f, float hasta = 1e9f)
        {
            Sendero s = SenderoPorId(sendero);
            var p = new Pieza($"Farolas_{id}", s.P[0]);
            Malla piedra = p[MatR.Piedra], vidrio = p[MatR.Luz];
            float acum = 0f, siguiente = desde;
            int lado = 1;
            var faroles = new List<Vector3>();
            for (int i = 0; i + 1 < s.P.Length; i++)
            {
                Vector3 a = s.P[i], b = s.P[i + 1];
                float l = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
                while (siguiente <= acum + l && siguiente <= hasta)
                {
                    float t = (siguiente - acum) / l;
                    Vector3 q = Vector3.Lerp(a, b, t);
                    Vector3 dir = Plano(b - a).normalized, n = Vector3.Cross(Vector3.up, dir) * lado;
                    Vector3 pie = q + n * (s.Ancho + 1.1f);
                    pie.y = Altura(pie.x, pie.z) - 0.05f;
                    if (!s.Puentes.Contains(i))
                    {
                        faroles.AddRange(Farola(piedra, piedra, vidrio, pie, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg + 90f, 3.6f));
                        p.Colision.Caja(pie + Vector3.up * 1.6f, new Vector3(0.6f, 3.2f, 0.6f));
                    }
                    lado = -lado;
                    siguiente += cada;
                }
                acum += l;
            }
            if (p.Vacia) return;
            GameObject go = o.Cerrar(p, "Arquitectura");
            foreach (Vector3 f in faroles) o.Halo("Halo", f, 1.3f, LuzFarol, padre: go.transform);
        }

        // ================================================================== santuario lejano

        public static void Santuario(Obra o)
        {
            Vector3 c = MundoReino.Santuario;
            var p = new Pieza("Santuario", c) { Sombras = false };
            Malla m = p[MatR.Piedra];
            // La isla: un peñón invertido que flota en las nubes.
            var roca = p[MatR.Roca];
            roca.Col = C(0.86f, 0.78f, 0.72f);
            roca.Bola(c + Vector3.down * 30f, new Vector3(150f, 70f, 120f), 8, 18,
                d => d.y > 0.2f ? 0.55f : 1f + 0.25f * Mathf.PerlinNoise(d.x * 3f + 5f, d.z * 3f) - (d.y < -0.4f ? 0.25f * d.y : 0f));
            // Terrazas.
            for (int g = 0; g < 4; g++)
            {
                m.Col = g % 2 == 0 ? Marfil : Perla;
                float r = 95f - g * 16f;
                m.Torno(new List<Vector2> { new Vector2(r, -4f), new Vector2(r, g * 5f + 5f), new Vector2(0, g * 5f + 5f) }, 32, new Marco(c + Vector3.up * 0f));
            }
            float base_ = c.y + 20f;
            // Columnata circular.
            for (int k = 0; k < 20; k++)
            {
                float a = k * Mathf.PI * 2f / 20f;
                Columna(m, new Vector3(c.x + Mathf.Cos(a) * 40f, base_, c.z + Mathf.Sin(a) * 40f), 26f, 1.3f);
            }
            m.Col = Perla;
            m.Torno(new List<Vector2> { new Vector2(44f, 0f), new Vector2(44f, 3.5f), new Vector2(36f, 3.5f), new Vector2(36f, 0f) }, 32, new Marco(new Vector3(c.x, base_ + 26f, c.z)));
            // Tambor con ventanas de oro y cúpula.
            m.Col = Marfil;
            m.Torno(new List<Vector2> { new Vector2(30f, 0f), new Vector2(30f, 44f), new Vector2(28f, 46f) }, 32, new Marco(new Vector3(c.x, base_, c.z)));
            for (int k = 0; k < 16; k++)
            {
                float a = k * Mathf.PI * 2f / 16f;
                m.Col = OroViejo;
                m.Emision = 1.6f;
                Vector3 v = new Vector3(c.x + Mathf.Cos(a) * 30.2f, base_ + 34f, c.z + Mathf.Sin(a) * 30.2f);
                m.Caja(v, new Vector3(Mathf.Abs(Mathf.Sin(a)) * 3f + 0.3f, 7f, Mathf.Abs(Mathf.Cos(a)) * 3f + 0.3f));
                m.Emision = 0f;
            }
            m.Col = Perla;
            Cupula(m, new Vector3(c.x, base_ + 46f, c.z), 31f, 38f, 32);
            m.Col = OroViejo;
            m.Emision = 0.8f;
            m.Torno(new List<Vector2> { new Vector2(5f, 0f), new Vector2(4f, 9f), new Vector2(5.5f, 11f), new Vector2(1.2f, 20f), new Vector2(0.2f, 34f), new Vector2(0f, 36f) }, 12,
                new Marco(new Vector3(c.x, base_ + 82f, c.z)));
            m.Emision = 0f;
            // Torres laterales.
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 t = new Vector3(c.x + s * 72f, base_ - 6f, c.z - 10f);
                m.Col = Marfil;
                m.Torno(new List<Vector2> { new Vector2(9f, 0f), new Vector2(8f, 60f), new Vector2(9.5f, 62f), new Vector2(9.5f, 64f), new Vector2(7f, 64f), new Vector2(7f, 78f) }, 16, new Marco(t));
                m.Col = Perla;
                Cupula(m, t + Vector3.up * 78f, 7.5f, 12f, 16);
                m.Col = OroViejo;
                m.Emision = 0.8f;
                m.Torno(new List<Vector2> { new Vector2(1.2f, 0f), new Vector2(0.2f, 14f), new Vector2(0f, 15f) }, 8, new Marco(t + Vector3.up * 89f));
                m.Emision = 0f;
            }
            o.Cerrar(p, "Lejos");
            // Un halo grande: el santuario brilla contra el amanecer.
            o.Halo("Halo_Santuario", new Vector3(c.x, base_ + 70f, c.z), 260f, new Color(1f, 0.86f, 0.64f), "Lejos");
        }

        // ================================================================== barreras invisibles en los bordes

        /// <summary>Barrera invisible entre dos puntos.</summary>
        public static void Barrera(Obra o, string nombre, Vector3 a, Vector3 b, float alto = 2.6f, bool aSuelo = false)
        {
            if (aSuelo)
            {
                a.y = Altura(a.x, a.z);
                b.y = Altura(b.x, b.z);
            }
            var go = new GameObject(nombre);
            go.transform.SetParent(o.Grupo("Colisiones/Barreras"), false);
            Vector3 d = b - a;
            Vector3 h = new Vector3(d.x, 0, d.z);
            go.transform.position = (a + b) * 0.5f + Vector3.up * (alto * 0.5f - 0.3f);
            go.transform.rotation = Quaternion.LookRotation(h.sqrMagnitude < 1e-6f ? Vector3.forward : h.normalized);
            var c = go.AddComponent<BoxCollider>();
            c.size = new Vector3(0.4f, alto + Mathf.Abs(d.y), h.magnitude + 0.4f);
        }

        static float Borde(float x, float z)
        {
            IslaEn(x, z, out float dentro);
            float d = dentro - 3f;
            d = Mathf.Max(d, Mathf.Min(Mathf.Min(x + 4.6f, 4.6f - x), Mathf.Min(z + 4f, 262f - z)));
            d = Mathf.Max(d, Mathf.Min(Mathf.Min(x + 2f, 2f - x), Mathf.Min(z - (PuenteA1Z0 - 6f), PuenteA1Z1 + 6f - z)));
            return d;
        }

        /// <summary>Contorno de lo pisable (marching squares, 3 m) convertido en barreras; los puentes tienen las suyas.</summary>
        public static void BarrerasBorde(Dictionary<string, Obra> zonas)
        {
            const float paso = 3f;
            int nx = Mathf.CeilToInt((X1 - X0) / paso), nz = Mathf.CeilToInt((Z1 - Z0) / paso);
            var f = new float[nx + 1, nz + 1];
            for (int i = 0; i <= nx; i++)
                for (int k = 0; k <= nz; k++)
                    f[i, k] = Borde(X0 + i * paso, Z0 + k * paso);
            int n = 0;
            Vector3 Corte(int i0, int k0, int i1, int k1)
            {
                float a = f[i0, k0], b = f[i1, k1];
                float t = Mathf.Clamp01(a / (a - b));
                float x = X0 + Mathf.Lerp(i0, i1, t) * paso, z = Z0 + Mathf.Lerp(k0, k1, t) * paso;
                return new Vector3(x, 0f, z);
            }
            for (int i = 0; i < nx; i++)
                for (int k = 0; k < nz; k++)
                {
                    var cortes = new List<Vector3>(4);
                    if ((f[i, k] > 0) != (f[i + 1, k] > 0)) cortes.Add(Corte(i, k, i + 1, k));
                    if ((f[i + 1, k] > 0) != (f[i + 1, k + 1] > 0)) cortes.Add(Corte(i + 1, k, i + 1, k + 1));
                    if ((f[i + 1, k + 1] > 0) != (f[i, k + 1] > 0)) cortes.Add(Corte(i + 1, k + 1, i, k + 1));
                    if ((f[i, k + 1] > 0) != (f[i, k] > 0)) cortes.Add(Corte(i, k + 1, i, k));
                    for (int c = 0; c + 1 < cortes.Count; c += 2)
                    {
                        Vector3 a = cortes[c], b = cortes[c + 1];
                        Vector3 mid = (a + b) * 0.5f;
                        // Los lados del Gran Puente y del puente de A1 tienen balaustrada propia.
                        if (Mathf.Abs(mid.x) < 5.3f && mid.z > -5f && mid.z < 257f) continue;
                        if (Mathf.Abs(mid.x) < 2.6f && mid.z > PuenteA1Z0 - 5f && mid.z < PuenteA1Z1 + 5f) continue;
                        // La plaza de llegada tiene su balaustrada.
                        if (D(mid.x, mid.z, Llegada) < 30f && mid.z < -1f) continue;
                        Obra o = zonas[Terreno.ZonaDe(mid.z)];
                        Barrera(o, $"Borde_{n++}", a, b, 3.2f, true);
                    }
                }
            Debug.Log($"REINO barreras de borde: {n}");
        }
    }
}
