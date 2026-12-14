using System.Collections.Generic;
using HuellasDeLuz.Jardines;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static HuellasDeLuz.Jardines.MundoJardines;

namespace HuellasDeLuz.EditorTools.Jardines
{
    /// <summary>Materiales propios de los acertijos (plantillas: la lógica hace copias por objeto en tiempo de juego).</summary>
    public static class MatsAcertijo
    {
        public static Material Crece, CreceFlor, LuzDormida, Hilo, CortezaViva, RayoA2, Agua, Cascada, Nucleo, Semilla;
    }

    /// <summary>
    /// Objetos de los tres acertijos (sin lógica: la pone el código de juego, que los busca por nombre), el puente de
    /// tronco, el arco natural, las barreras invisibles, los puntos de control y las cámaras.
    ///  A0 · Brotes: Z2_Sendero/Acertijos/A0_BroteN/{Cuna, Capullo, Tallo, Flores, Hilo, PuntoInteraccion, Luz}
    ///       Muro: Z2_Sendero/Acertijos/A0_MuroRaices/{Raiz_i, Nudo_i, Bloqueo, Flores, FloresSendero}
    ///  A1 · Z3_Canon/Acertijos/A1_LirioN/{Base, Petalo_i, Nucleo, PuntoInteraccion, Luz}; agua en Z3_Canon/Agua/A1;
    ///       nenúfares en Z3_Canon/Acertijos/A1_Nenufares/Nenufar_i.
    ///  A2 · Z4_Corazon/Acertijos/A2_SemillaN/{Cuna, Semilla, Raiz, Flores, PuntoInteraccion, Luz};
    ///       A2_Arbol/{Tronco, Copa, Floracion, Luz}; A2_Jardin; A2_Rayos; A2_Particulas.
    /// </summary>
    public static class Acertijos
    {
        static Color C(float r, float g, float b) => Terreno.C(r, g, b);
        public static readonly Color Oro = new Color(1f, 0.84f, 0.52f);
        public static readonly Color Turquesa = new Color(0.55f, 0.95f, 0.88f);
        public static readonly Color Perla = new Color(1f, 0.96f, 0.88f);

        static Transform Hijo(Transform padre, string nombre, Vector3 pos)
        {
            var t = new GameObject(nombre).transform;
            t.SetParent(padre, false);
            t.position = pos;
            return t;
        }

        static GameObject Cerrar(Obra o, Pieza p, Transform padre)
        {
            p.Estatico = false;
            GameObject go = o.Cerrar(p, "Acertijos", false);
            go.transform.SetParent(padre, true);
            return go;
        }

        // ------------------------------------------------------------------ líneas de luz sobre el suelo

        static float CotaPuente(float x, float z)
        {
            Sendero s = SenderoPorId("Principal");
            if (Mathf.Abs(x) < 2.2f && z > 171f && z < 191f)
                return Mathf.Lerp(s.P[15].y, s.P[16].y, Mathf.InverseLerp(172f, 190f, z)) + 0.04f;
            return float.MinValue;
        }

        /// <summary>Hilo de luz que sigue una línea por el suelo, desplazado a un lado; uv.y = recorrido 0..1.</summary>
        public static void Hilo(Malla m, IList<Vector2> pts, float lado, float ancho, float inicioY = float.NaN)
        {
            var linea = new List<Vector3>();
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                Vector2 a = pts[i], b = pts[i + 1];
                Vector2 dir = (b - a).normalized;
                Vector2 perp = new Vector2(dir.y, -dir.x) * lado;
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / 0.8f));
                for (int k = 0; k < n; k++)
                {
                    Vector2 p = Vector2.Lerp(a, b, k / (float)n) + perp;
                    p += new Vector2(Mathf.Sin(p.y * 0.9f), Mathf.Cos(p.x * 0.8f)) * 0.12f;
                    float y = Mathf.Max(Altura(p.x, p.y) + 0.06f, CotaPuente(p.x, p.y));
                    linea.Add(new Vector3(p.x, y, p.y));
                }
            }
            Vector2 f = pts[pts.Count - 1];
            linea.Add(new Vector3(f.x, Altura(f.x, f.y) + 0.06f, f.y));
            if (!float.IsNaN(inicioY)) linea[0] = new Vector3(linea[0].x, inicioY, linea[0].z);
            float total = 0f;
            var acum = new float[linea.Count];
            for (int i = 1; i < linea.Count; i++) { total += Vector3.Distance(linea[i], linea[i - 1]); acum[i] = total; }
            for (int i = 0; i + 1 < linea.Count; i++)
            {
                Vector3 a = linea[i], b = linea[i + 1];
                Vector3 l = Vector3.Cross(Vector3.up, b - a).normalized * ancho * 0.5f;
                float va = acum[i] / total, vb = acum[i + 1] / total;
                m.Quad(a - l, b - l, b + l, a + l, Vector3.up, new Vector2(0, va), new Vector2(0, vb), new Vector2(1, vb), new Vector2(1, va));
                // Pequeñas raicillas que salen del hilo.
                if (i % 5 == 2)
                {
                    Vector3 r = a + l * (i % 10 == 2 ? 3f : -3f);
                    r.y = Altura(r.x, r.z) + 0.05f;
                    m.Tri(a, r, a + (b - a) * 0.6f, Vector3.up, new Vector2(0.5f, va), new Vector2(0.5f, va), new Vector2(0.5f, va));
                }
            }
        }

        // ------------------------------------------------------------------ A0 · el Sendero de la Luz

        static readonly Vector2[][] RutasHilo =
        {
            new[] { Brote1, new Vector2(-11, 128.6f), new Vector2(-6, 130), new Vector2(-3, 141), new Vector2(2, 152), new Vector2(1, 162), new Vector2(-1.5f, 167), new Vector2(0, 172), new Vector2(0, 190), new Vector2(3, 196), new Vector2(2, 203), new Vector2(0, 208), new Vector2(0, 212f) },
            new[] { Brote2, new Vector2(36, 163.5f), new Vector2(26, 159), new Vector2(14, 155), new Vector2(2, 152), new Vector2(1, 162), new Vector2(-1.5f, 167), new Vector2(0, 172), new Vector2(0, 190), new Vector2(3, 196), new Vector2(2, 203), new Vector2(0, 208), new Vector2(0, 212f) },
            new[] { Brote3, new Vector2(-27, 192.5f), new Vector2(-17, 191.6f), new Vector2(-6, 193), new Vector2(3, 196), new Vector2(2, 203), new Vector2(0, 208), new Vector2(0, 212f) },
        };
        static readonly float[] LadoHilo = { 2.6f, 3.2f, -2.7f };

        public static void A0(Obra o)
        {
            Vector2[] brotes = { Brote1, Brote2, Brote3 };
            for (int i = 0; i < 3; i++)
            {
                Vector3 pie = Suelo(brotes[i]);
                Transform raiz = Hijo(o.Grupo("Acertijos"), $"A0_Brote{i + 1}", pie);
                // Cuna: raíces en anillo y piedras con musgo.
                var cuna = new Pieza("Cuna", pie);
                Malla cor = cuna[MatJ.Corteza];
                cor.Col = C(0.46f, 0.42f, 0.34f);
                cor.Luz = LuzSol.En(pie.x, pie.z);
                for (int k = 0; k < 6; k++)
                {
                    float a = k * Mathf.PI / 3f + i;
                    Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    Vector3 p0 = pie + d * 0.3f + Vector3.up * 0.15f, p1 = pie + d * 1.0f + Vector3.up * 0.45f, p2 = pie + d * 1.8f;
                    p2.y = Altura(p2.x, p2.z) - 0.1f;
                    cor.Tubo(new[] { p0, p1, p2 }, new[] { 0.12f, 0.14f, 0.08f }, 5, false);
                }
                Malla roca = cuna[MatJ.Roca];
                roca.Col = C(0.46f, 0.47f, 0.42f);
                roca.Luz = cor.Luz;
                for (int k = 0; k < 4; k++)
                {
                    float a = k * 1.6f + i * 0.7f;
                    roca.Bola(pie + new Vector3(Mathf.Cos(a) * 2.1f, 0.1f, Mathf.Sin(a) * 2.1f), new Vector3(0.5f, 0.35f, 0.45f) * (1f + 0.3f * (k % 2)), 4, 6, null);
                }
                Malla musgo = cuna[MatJ.Planta];
                for (int k = 0; k < 5; k++)
                {
                    float a = k * 1.25f + i;
                    Flora.Helecho(musgo, pie + new Vector3(Mathf.Cos(a) * 2.6f, 0, Mathf.Sin(a) * 2.6f) + Vector3.up * 0.02f, 0.7f, k * 0.2f, false);
                }
                Cerrar(o, cuna, raiz);

                // Capullo dormido: una gota de luz cerrada que late despacio.
                var cap = new Pieza("Capullo", pie + Vector3.up * 0.55f);
                Malla luz = cap[MatsAcertijo.LuzDormida];
                luz.Col = Color.white;
                luz.Bola(pie + Vector3.up * 0.55f, new Vector3(0.22f, 0.38f, 0.22f), 6, 8, d => 1f - 0.25f * Mathf.Max(0f, d.y) * Mathf.Max(0f, d.y) + 0.05f * Mathf.Sin(Mathf.Atan2(d.z, d.x) * 5f));
                Malla tallito = cap[MatJ.Planta];
                tallito.Col = C(0.30f, 0.50f, 0.20f);
                tallito.Tubo(new[] { pie, pie + Vector3.up * 0.25f }, new[] { 0.05f, 0.04f }, 5, false);
                for (int k = 0; k < 3; k++)
                {
                    float a = k * 2.1f;
                    Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    tallito.Tri(pie + Vector3.up * 0.2f, pie + Vector3.up * 0.5f + d * 0.12f, pie + d * 0.5f + Vector3.up * 0.25f, d + Vector3.up);
                }
                Cerrar(o, cap, raiz);

                // Lo que crece: el tallo con hojas grandes y la flor de luz.
                var tallo = new Pieza("Tallo", pie);
                Malla t = tallo[MatsAcertijo.Crece];
                t.Pivote = pie;
                t.Luz = 0.9f;
                t.Col = C(0.34f, 0.56f, 0.22f);
                Vector3 top = pie + Vector3.up * 2.6f + new Vector3(0.15f, 0, 0.1f);
                t.Retraso = 0f;
                t.Balanceo = 0.3f;
                t.Tubo(new[] { pie, pie + Vector3.up * 1.2f + new Vector3(-0.1f, 0, 0.05f), top }, new[] { 0.09f, 0.07f, 0.05f }, 6, false);
                for (int k = 0; k < 6; k++)
                {
                    float a = k * 1.1f + i;
                    float y = 0.4f + k * 0.32f;
                    Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    Vector3 b0 = pie + Vector3.up * y;
                    Vector3 lado = Vector3.Cross(Vector3.up, d) * 0.28f;
                    float L = 1.2f - k * 0.1f;
                    Color hc = C(0.36f, 0.60f, 0.24f), hp = C(0.55f, 0.74f, 0.30f);
                    t.Retraso = 0.1f + k * 0.08f;
                    t.QuadVivo(b0, b0 + d * L * 0.5f + lado + Vector3.up * 0.2f, b0 + d * L + Vector3.down * 0.1f, b0 + d * L * 0.5f - lado + Vector3.up * 0.2f, hc, hp, hp, hp, 0.1f, 0.6f, 1f, 0.6f);
                }
                Malla f = tallo[MatsAcertijo.CreceFlor];
                f.Pivote = top;
                f.Retraso = 0.6f;
                f.Luz = 1f;
                f.Emision = 2.2f;
                for (int k = 0; k < 7; k++)
                {
                    float a = k * Mathf.PI * 2f / 7f;
                    Vector3 d = new Vector3(Mathf.Cos(a), 0.5f, Mathf.Sin(a));
                    Vector3 l = Vector3.Cross(Vector3.up, d).normalized * 0.22f;
                    Color pc = Oro.linear, pp = Perla.linear;
                    f.QuadVivo(top, top + d * 0.35f + l, top + d * 0.7f + Vector3.up * 0.1f, top + d * 0.35f - l, pc, pp, pp, pp, 0.2f, 0.4f, 0.5f, 0.4f);
                }
                f.Col = Oro.linear;
                f.Bola(top + Vector3.up * 0.08f, Vector3.one * 0.14f, 4, 6, null);
                f.Emision = 0f;
                GameObject gt = Cerrar(o, tallo, raiz);

                // Flores que se abren alrededor (con retraso según la distancia).
                var flores = new Pieza("Flores", pie);
                Malla fl = flores[MatsAcertijo.CreceFlor];
                for (int k = 0; k < 34; k++)
                {
                    float a = k * 2.399f, r = 1.6f + 3.2f * Mathf.Sqrt((k + 0.5f) / 34f);
                    Vector3 q = pie + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                    q.y = Altura(q.x, q.z);
                    if (DistanciaSendero(q.x, q.z) < -0.5f) continue;
                    Flora.Flores(fl, q, (k * 0.37f) % 1f, false);
                }
                // Flora.Flores pone su propio pivote; el retraso depende de la distancia.
                for (int v = 0; v < fl.U2.Count; v++)
                {
                    Vector4 u = fl.U2[v];
                    u.w = Mathf.Clamp01((new Vector2(u.x - pie.x, u.z - pie.z).magnitude - 1.5f) / 3.5f) * 0.8f + 0.1f;
                    fl.U2[v] = u;
                }
                Cerrar(o, flores, raiz);

                // Hilo de luz hasta el muro de raíces.
                var hilo = new Pieza("Hilo", pie);
                Malla h = hilo[MatsAcertijo.Hilo];
                h.Col = Color.white;
                Hilo(h, RutasHilo[i], LadoHilo[i], 0.16f);
                Cerrar(o, hilo, raiz);

                Hijo(raiz, "PuntoInteraccion", pie + Vector3.up * 0.6f);
                Light l2 = o.LuzPuntual("Luz", pie + Vector3.up * 1.6f, Oro, 9f, 0f, "Luces", raiz);
                l2.enabled = true;
                o.Halo("Halo", pie + Vector3.up * 0.6f, 1.4f, new Color(1f, 0.85f, 0.55f), "Luces", raiz);
                o.Punto("Camaras", $"A0_CAM_Brote{i + 1}", pie + new Vector3(4.5f, 2.6f, -5.5f), pie + Vector3.up * 1.4f);
            }
            Muro(o);
        }

        static void Muro(Obra o)
        {
            Vector3 c = Suelo(MuroRaices);
            Transform raiz = Hijo(o.Grupo("Acertijos"), "A0_MuroRaices", c);
            // Maraña de raíces que cruzan el paso de una pared a otra del desfiladero, de 0,2 m a 4,5 m de alto, en diagonal
            // (se cruzan y forman una red). Cada una tiene su pivote en el ancla y se recoge hacia su pared.
            const int nRaices = 18;
            for (int i = 0; i < nRaices; i++)
            {
                float lado = i % 2 == 0 ? -1f : 1f;
                float k0 = (i * 0.618f) % 1f;
                // Cada raíz baja (o sube) en diagonal de una pared a la otra: se cruzan en X y forman una red, no tablones.
                float y0 = 0.4f + 4.4f * k0;
                float y1 = Mathf.Clamp(4.6f - y0 + 1.2f * (((i * 0.37f) % 1f) - 0.5f), 0.2f, 4.8f);
                float z0 = -1.2f + 2.4f * ((i * 0.27f) % 1f), z1 = -1.2f + 2.4f * ((i * 0.73f + 0.5f) % 1f);
                float r = Mathf.Lerp(0.62f, 0.2f, (i % 5) / 4f);
                Vector3 ancla = c + new Vector3(lado * 4.4f, y0, z0);
                Vector3 fin = c + new Vector3(-lado * 4.3f, y1, z1);
                var p = new Pieza($"Raiz_{i}", ancla, Quaternion.LookRotation(new Vector3(-lado, 0, 0)));
                Malla m = p[MatJ.Madera];
                m.Col = Color.Lerp(C(0.40f, 0.31f, 0.22f), C(0.46f, 0.37f, 0.26f), (i % 3) / 2f);
                m.Luz = 0.5f;
                var pts = new List<Vector3> { ancla + new Vector3(lado * 2.6f, 0.6f, z0 * 0.3f) };
                var rad = new List<float> { r * 1.4f };
                const int tramos = 9;
                for (int k = 0; k <= tramos; k++)
                {
                    float t = k / (float)tramos;
                    // Comba hacia abajo, ondas irregulares en altura y en profundidad, y un leve giro.
                    Vector3 q = Vector3.Lerp(ancla, fin, t)
                        + Vector3.down * Mathf.Sin(t * Mathf.PI) * (0.5f + 0.4f * k0)
                        + new Vector3(0f, Mathf.Sin(t * 6.3f + i * 1.7f) * 0.32f, Mathf.Sin(t * 4.1f + i) * 0.55f);
                    q.y = Mathf.Max(q.y, c.y + r * 0.6f);
                    pts.Add(q);
                    float grosor = Mathf.Lerp(1.2f, 0.35f, Mathf.Pow(t, 0.8f)) * (1f + 0.18f * Mathf.Sin(t * 13f + i));
                    rad.Add(r * grosor);
                }
                pts.Add(fin + new Vector3(-lado * 1.4f, -0.2f, 0.2f));
                rad.Add(r * 0.2f);
                m.Tubo(pts, rad, 7, false);
                // Raicillas que salen de la raíz y se agarran a las otras.
                for (int k = 2; k < pts.Count - 3; k += 3)
                {
                    Vector3 a0 = pts[k];
                    Vector3 dir = new Vector3(0.25f * lado, (k % 2 == 0 ? -1f : 0.8f), ((k + i) % 3 - 1) * 0.7f).normalized;
                    Vector3 a1 = a0 + dir * 0.7f + Vector3.down * 0.1f, a2 = a0 + dir * 1.4f + new Vector3(0, -0.3f, 0.2f);
                    a2.y = Mathf.Max(a2.y, c.y + 0.05f);
                    m.Tubo(new[] { a0, a1, a2 }, new[] { rad[k] * 0.4f, rad[k] * 0.22f, 0.02f }, 5, false);
                }
                // Musgo y helechos colgando de las raíces más gruesas.
                Malla v = p[MatJ.Planta];
                v.Col = C(0.42f, 0.58f, 0.26f);
                for (int k = 2; k < pts.Count - 2; k += 3)
                {
                    float L = 0.4f + 0.5f * ((k * 0.37f + i * 0.11f) % 1f);
                    v.QuadVivo(pts[k] + Vector3.forward * 0.16f, pts[k] - Vector3.forward * 0.16f, pts[k] + Vector3.down * L, pts[k] + Vector3.down * L + Vector3.forward * 0.05f,
                        v.Col, v.Col, v.Col * 1.25f, v.Col * 1.25f, 0.1f, 0.1f, 0.8f, 0.8f);
                }
                Cerrar(o, p, raiz);
            }
            // Tres nudos que se encienden, uno por brote (el progreso se ve en el propio muro), medio hundidos en la maraña.
            var nudos = new[] { new Vector3(-1.5f, 1.5f, -1.0f), new Vector3(0.1f, 2.6f, -1.1f), new Vector3(1.6f, 1.8f, -1.0f) };
            for (int i = 0; i < 3; i++)
            {
                Vector3 q = c + nudos[i];
                var n = new Pieza($"Nudo_{i + 1}", q);
                Malla m = n[MatsAcertijo.LuzDormida];
                m.Col = Color.white;
                m.Bola(q, new Vector3(0.24f, 0.2f, 0.16f), 5, 7, d => 1f + 0.15f * Mathf.Sin(Mathf.Atan2(d.z, d.x) * 4f));
                Cerrar(o, n, raiz);
            }
            var bloqueo = new GameObject("Bloqueo");
            bloqueo.transform.SetParent(raiz, false);
            bloqueo.transform.position = c + new Vector3(0, 2.5f, 0);
            bloqueo.AddComponent<BoxCollider>().size = new Vector3(11f, 6f, 2.4f);

            // Flores que aparecen en las paredes del desfiladero y luces a lo largo del sendero que se abre.
            var fl = new Pieza("Flores", c);
            Malla f = fl[MatsAcertijo.CreceFlor];
            for (int k = 0; k < 40; k++)
            {
                float lado = k % 2 == 0 ? 1f : -1f;
                float z = c.z - 6f + (k / 40f) * 14f;
                float x = lado * (3.2f + 1.6f * Mathf.PerlinNoise(k * 0.7f, 2f));
                Vector3 q = new Vector3(x, Altura(x, z), z);
                Flora.Flores(f, q, (k * 0.41f) % 1f, false);
            }
            Cerrar(o, fl, raiz);
            var fs = new Pieza("FloresSendero", c);
            Malla s = fs[MatsAcertijo.CreceFlor];
            int idx = 0;
            for (float z = c.z + 2f; z < 248f; z += 1.7f)
            {
                float eje = z < 222f ? 0f : z < 232f ? Mathf.Lerp(0f, 0.6f, (z - 222f) / 10f) : z < 242f ? Mathf.Lerp(0.6f, 1.5f, (z - 232f) / 10f) : Mathf.Lerp(1.5f, 4f, (z - 242f) / 14f);
                float lado = idx++ % 2 == 0 ? 1f : -1f;
                Vector3 q = new Vector3(eje + lado * 2.3f, 0f, z);
                q.y = Altura(q.x, q.z);
                Flora.Flores(s, q, 0.66f + 0.1f * (idx % 3), false);
            }
            for (int v = 0; v < s.U2.Count; v++)
            {
                Vector4 u = s.U2[v];
                u.w = Mathf.Clamp01((u.z - c.z) / 36f);
                s.U2[v] = u;
            }
            Cerrar(o, fs, raiz);
            Hijo(raiz, "PuntoInteraccion", c + new Vector3(0, 1.2f, -2.2f));
            o.Punto("Camaras", "A0_CAM_Muro", c + new Vector3(3.5f, 3.2f, -11f), c + Vector3.up * 2.2f);
            o.Punto("Camaras", "A0_CAM_Sendero", c + new Vector3(-2.5f, 4.5f, -9f), c + new Vector3(0, 1f, 14f));
            o.LuzPuntual("Luz_Muro", c + new Vector3(0, 3f, -2.5f), Oro, 10f, 0f, "Luces", raiz);
        }

        // ------------------------------------------------------------------ A1 · el agua que vuelve a fluir

        public static void A1(Obra o)
        {
            Lirio(o, "A1_Lirio1", Lirio1, new Vector2(22.6f, 422.6f));
            Lirio(o, "A1_Lirio2", Lirio2, new Vector2(-10.6f, 403.8f));
            ConstruirNenufares(o);
            o.Punto("Camaras", "A1_CAM_Lirio1", Lirio1 + new Vector3(-6f, 3.5f, -5.5f), Lirio1 + new Vector3(-6f, -1f, 2f));
            o.Punto("Camaras", "A1_CAM_Arco", new Vector3(6f, 49f, 410f), new Vector3(2f, 46f, 426f));
            o.Punto("Camaras", "A1_CAM_Lirio2", Lirio2 + new Vector3(-7f, 4.5f, 6f), new Vector3(LabioCascada.x, 30f, 392f));
            o.Punto("Camaras", "A1_CAM_Cascada", new Vector3(8f, 16f, 360f), new Vector3(-5f, 22f, 398f));
            o.Punto("Camaras", "A1_CAM_Cauce", new Vector3(-6f, 20f, 336f), new Vector3(-3f, 9f, 380f));
            o.Punto("Camaras", "A1_CAM_Nenufares", new Vector3(-8f, 13f, 362f), new Vector3(2f, 8.6f, 388f));
        }

        static void Lirio(Obra o, string id, Vector3 pos, Vector2 punto)
        {
            Vector3 pie = new Vector3(pos.x, Altura(pos.x, pos.z) - 0.2f, pos.z);
            Transform raiz = Hijo(o.Grupo("Acertijos"), id, pie);
            var b = new Pieza("Base", pie);
            Malla m = b[MatJ.Roca];
            m.Col = C(0.62f, 0.64f, 0.60f);
            m.Luz = 1f;
            m.Torno(new[] { new Vector2(1.25f, 0f), new Vector2(1.1f, 0.25f), new Vector2(0.42f, 0.45f), new Vector2(0.34f, 0.9f), new Vector2(0.55f, 1.05f), new Vector2(0.95f, 1.2f), new Vector2(0.85f, 1.32f), new Vector2(0.01f, 1.18f) },
                12, new Marco(pie), (a, y) => 1f + 0.04f * Mathf.Sin(a * 6f), false);
            b.Colision.Torno(new[] { new Vector2(1.2f, 0f), new Vector2(1.0f, 1.3f), new Vector2(0.01f, 1.3f) }, 8, new Marco(pie), null, false);
            // Musgo en la base.
            Malla v = b[MatJ.Planta];
            for (int k = 0; k < 6; k++)
            {
                float a = k * 1.05f;
                Flora.Hierba(v, pie + new Vector3(Mathf.Cos(a) * 1.3f, 0.15f, Mathf.Sin(a) * 1.3f), 0.6f, k * 0.15f, false);
            }
            Cerrar(o, b, raiz);
            // Seis pétalos de piedra cerrados (la lógica los abre girándolos sobre su bisagra).
            Vector3 copa = pie + Vector3.up * 1.15f;
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Vector3 bisagra = copa + d * 0.72f;
                var p = new Pieza($"Petalo_{i}", bisagra, Quaternion.LookRotation(d));
                Malla pm = p[MatJ.Roca];
                pm.Col = C(0.70f, 0.72f, 0.68f);
                pm.Luz = 1f;
                var mar = new Marco(bisagra, Quaternion.LookRotation(d));
                // Pétalo cerrado: sube desde la bisagra y se inclina hacia el centro.
                Vector3 P(float x, float y, float z) => mar.P(x, y, z);
                var perfil = new[] { (0f, 0f, 0.3f), (0.25f, -0.12f, 0.5f), (0.6f, -0.38f, 0.42f), (0.95f, -0.62f, 0.12f) };
                for (int k = 0; k + 1 < perfil.Length; k++)
                {
                    var q0 = perfil[k]; var q1 = perfil[k + 1];
                    Vector3 a0 = P(-q0.Item3, q0.Item1, q0.Item2), a1 = P(q0.Item3, q0.Item1, q0.Item2), b0 = P(-q1.Item3, q1.Item1, q1.Item2), b1 = P(q1.Item3, q1.Item1, q1.Item2);
                    Vector3 grueso = mar.Z * 0.09f;
                    pm.Quad(a0, a1, b1, b0, mar.Z);
                    pm.Quad(a0 - grueso, b0 - grueso, b1 - grueso, a1 - grueso, -mar.Z);
                    pm.Quad(a0, b0, b0 - grueso, a0 - grueso, -mar.X);
                    pm.Quad(a1, a1 - grueso, b1 - grueso, b1, mar.X);
                }
                Cerrar(o, p, raiz);
            }
            var nucleo = new Pieza("Nucleo", copa);
            Malla nl = nucleo[MatsAcertijo.Nucleo];
            nl.Col = Color.white;
            nl.Bola(copa + Vector3.up * 0.25f, new Vector3(0.26f, 0.34f, 0.26f), 5, 6, d => 1f + 0.12f * Mathf.Abs(Mathf.Sin(Mathf.Atan2(d.z, d.x) * 3f)));
            Cerrar(o, nucleo, raiz);
            Hijo(raiz, "PuntoInteraccion", new Vector3(punto.x, Altura(punto.x, punto.y) + 1f, punto.y));
            o.LuzPuntual("Luz", copa + Vector3.up * 0.8f, Turquesa, 8f, 0f, "Luces", raiz);
            o.Halo("Halo", copa + Vector3.up * 0.3f, 1.6f, new Color(0.6f, 0.95f, 0.9f), "Luces", raiz);
        }

        static void ConstruirNenufares(Obra o)
        {
            Transform raiz = Hijo(o.Grupo("Acertijos"), "A1_Nenufares", new Vector3(0, CotaPoza, 382f));
            for (int i = 0; i < Nenufares.Length; i++)
            {
                // Alturas alternas de 4 cm: donde dos hojas se solapan no parpadean.
                Vector3 c = new Vector3(Nenufares[i].x, CotaPoza + 0.3f + 0.04f * (i % 2), Nenufares[i].z);
                var p = new Pieza($"Nenufar_{i}", c, i * 47f);
                Malla m = p[MatJ.Planta];
                m.Col = C(0.30f, 0.52f, 0.24f);
                m.Luz = 0.9f;
                float r = RadioNenufar * (0.92f + 0.06f * (i % 3));
                // Hoja grande y redonda con su muesca, un poco abombada.
                const int lados = 18;
                for (int k = 0; k < lados; k++)
                {
                    float a0 = k * Mathf.PI * 2f / lados + 0.25f, a1 = (k + 1) * Mathf.PI * 2f / lados + 0.25f;
                    if (k == 0) continue;
                    Vector3 p0 = c + new Vector3(Mathf.Cos(a0) * r, 0.05f, Mathf.Sin(a0) * r);
                    Vector3 p1 = c + new Vector3(Mathf.Cos(a1) * r, 0.05f, Mathf.Sin(a1) * r);
                    Color borde = C(0.40f, 0.62f, 0.28f), centro = C(0.26f, 0.48f, 0.20f);
                    m.QuadVivo(c + Vector3.up * 0.14f, p0, p1, c + Vector3.up * 0.14f, centro, borde, borde, centro, 0f, 0.05f, 0.05f, 0f);
                    // Borde algo levantado.
                    m.QuadVivo(p0, p0 + new Vector3(Mathf.Cos(a0), 1.2f, Mathf.Sin(a0)) * 0.12f, p1 + new Vector3(Mathf.Cos(a1), 1.2f, Mathf.Sin(a1)) * 0.12f, p1, borde, borde * 1.1f, borde * 1.1f, borde, 0f, 0f, 0f, 0f);
                }
                // Una flor de loto perla en algunos.
                if (i % 2 == 0)
                {
                    Malla f = p[MatJ.Flor];
                    f.Emision = 1.2f;
                    Vector3 q = c + new Vector3(r * 0.45f, 0.15f, r * 0.2f);
                    for (int k = 0; k < 8; k++)
                    {
                        float a = k * Mathf.PI / 4f;
                        Vector3 d = new Vector3(Mathf.Cos(a), 0.9f, Mathf.Sin(a));
                        Vector3 l = Vector3.Cross(Vector3.up, d).normalized * 0.13f;
                        Color pc = Perla.linear;
                        f.QuadVivo(q, q + d * 0.2f + l, q + d * 0.42f, q + d * 0.2f - l, pc, pc, pc, pc, 0, 0, 0, 0);
                    }
                    f.Emision = 0f;
                }
                p.Colision.Torno(new[] { new Vector2(r * 0.97f, -0.4f), new Vector2(r * 0.97f, 0.12f), new Vector2(0.01f, 0.16f) }, 12, new Marco(c), null, false);
                p.Estatico = false;
                GameObject go = o.Cerrar(p, "Acertijos", false);
                go.transform.SetParent(raiz, true);
            }
        }

        // ------------------------------------------------------------------ A2 · el Corazón del Jardín

        public static void A2(Obra o)
        {
            Vector2[] semillas = { Semilla1, Semilla2, Semilla3 };
            Vector3 arbol = new Vector3(Arbol.x, Altura(Arbol.x, Arbol.z), Arbol.z);
            for (int i = 0; i < 3; i++)
            {
                Vector3 pie = Suelo(semillas[i]);
                Transform raiz = Hijo(o.Grupo("Acertijos"), $"A2_Semilla{i + 1}", pie);
                var cuna = new Pieza("Cuna", pie);
                Malla cor = cuna[MatJ.Corteza];
                cor.Col = C(0.50f, 0.46f, 0.38f);
                cor.Corazon = 1f;
                cor.Luz = 1f;
                // Raíces antiguas que forman un cuenco.
                for (int k = 0; k < 7; k++)
                {
                    float a = k * Mathf.PI * 2f / 7f + i;
                    Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    Vector3 p0 = pie + d * 0.25f + Vector3.up * 0.2f, p1 = pie + d * 0.8f + Vector3.up * 0.75f, p2 = pie + d * 1.7f + Vector3.up * 0.2f, p3 = pie + d * 2.6f;
                    p3.y = Altura(p3.x, p3.z) - 0.2f;
                    cor.Tubo(new[] { p0, p1, p2, p3 }, new[] { 0.1f, 0.2f, 0.18f, 0.1f }, 6, false);
                }
                Malla roca = cuna[MatJ.Roca];
                roca.Col = C(0.58f, 0.58f, 0.52f);
                roca.Corazon = 1f;
                roca.Bola(pie + Vector3.up * 0.05f, new Vector3(0.9f, 0.3f, 0.9f), 4, 8, null);
                cuna.Colision.Torno(new[] { new Vector2(1.1f, 0f), new Vector2(0.9f, 0.6f), new Vector2(0.01f, 0.6f) }, 8, new Marco(pie), null, false);
                Cerrar(o, cuna, raiz);

                var sem = new Pieza("Semilla", pie + Vector3.up * 0.75f);
                Malla s = sem[MatsAcertijo.Semilla];
                s.Col = Color.white;
                s.Bola(pie + Vector3.up * 0.75f, new Vector3(0.28f, 0.4f, 0.28f), 6, 8, d => 1f + 0.06f * Mathf.Sin(d.y * 9f));
                Cerrar(o, sem, raiz);

                // Raíz de luz de la semilla al tronco.
                var hilo = new Pieza("Raiz", pie);
                Malla h = hilo[MatsAcertijo.Hilo];
                h.Col = Color.white;
                Vector2 dir = (new Vector2(arbol.x, arbol.z) - semillas[i]).normalized;
                var ruta = new List<Vector2>();
                float largo = Vector2.Distance(semillas[i], new Vector2(arbol.x, arbol.z)) - 5.5f;
                for (int k = 0; k <= 8; k++)
                {
                    float t = k / 8f;
                    Vector2 q = semillas[i] + dir * largo * t + new Vector2(-dir.y, dir.x) * Mathf.Sin(t * Mathf.PI * 2f + i) * 1.2f * (1f - t);
                    ruta.Add(q);
                }
                Hilo(h, ruta, 0f, 0.26f);
                Cerrar(o, hilo, raiz);

                var flores = new Pieza("Flores", pie);
                Malla fl = flores[MatsAcertijo.CreceFlor];
                for (int k = 0; k < 30; k++)
                {
                    float a = k * 2.399f, r = 1.8f + 3.6f * Mathf.Sqrt((k + 0.5f) / 30f);
                    Vector3 q = pie + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                    q.y = Altura(q.x, q.z);
                    Flora.Flores(fl, q, (k * 0.29f + i * 0.3f) % 1f, false);
                }
                for (int v = 0; v < fl.U2.Count; v++)
                {
                    Vector4 u = fl.U2[v];
                    u.w = Mathf.Clamp01((new Vector2(u.x - pie.x, u.z - pie.z).magnitude - 1.5f) / 4f) * 0.8f;
                    fl.U2[v] = u;
                }
                Cerrar(o, flores, raiz);
                Hijo(raiz, "PuntoInteraccion", pie + Vector3.up * 0.8f);
                o.LuzPuntual("Luz", pie + Vector3.up * 1.5f, Oro, 9f, 0f, "Luces", raiz);
                o.Halo("Halo", pie + Vector3.up * 0.75f, 1.5f, new Color(1f, 0.85f, 0.55f), "Luces", raiz);
                Vector3 haciaArbol = (arbol - pie).normalized;
                o.Punto("Camaras", $"A2_CAM_Semilla{i + 1}", pie - haciaArbol * 6f + Vector3.up * 3f + Vector3.Cross(Vector3.up, haciaArbol) * 2.5f, Vector3.Lerp(pie, arbol, 0.45f) + Vector3.up * 3f);
            }
            ArbolAntiguo(o, arbol);
            Jardin(o, arbol);
            o.Punto("Camaras", "A2_CAM_Final1", arbol + new Vector3(-14f, 3f, -38f), arbol + Vector3.up * 16f);
            o.Punto("Camaras", "A2_CAM_Final2", arbol + new Vector3(26f, 22f, -30f), arbol + new Vector3(0, 30f, 0));
            o.Punto("Camaras", "A2_CAM_Final3", arbol + new Vector3(0f, 4f, -16f), arbol + new Vector3(0, 40f, 6f));
            o.Punto("Camaras", "A2_CAM_Contemplacion", Suelo(Contemplacion) + new Vector3(-4f, 3f, -7f), Suelo(Contemplacion) + new Vector3(0, -20f, 160f));
        }

        static void ArbolAntiguo(Obra o, Vector3 b)
        {
            Transform raiz = Hijo(o.Grupo("Acertijos"), "A2_Arbol", b);
            var tronco = new Pieza("Tronco", b);
            Malla m = tronco[MatsAcertijo.CortezaViva, false, false];
            m.Col = C(0.56f, 0.52f, 0.44f);
            m.Corazon = 1f;
            m.Luz = 0.9f;
            var perfil = new List<Vector2>();
            float[] ys = { -1.5f, 0f, 1f, 2.5f, 4.5f, 8f, 13f, 19f, 25f, 30f };
            foreach (float y in ys)
                perfil.Add(new Vector2(4.6f * (1f + 1.0f * (1f - S(-1f, 6f, y))) * Mathf.Lerp(1f, 0.62f, S(0f, 30f, y)), y));
            m.Torno(perfil, 18, new Marco(b + Vector3.down * 0.5f, 12f),
                (a, y) => 1f + (1f - S(0f, 7f, y)) * 0.5f * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(a * 7f)), 3f) + 0.06f * Mathf.Sin(a * 5f + y * 0.25f) + 0.05f * Mathf.Sin(a * 13f - y * 0.4f),
                false, true);
            // Cinco grandes ramas que se abren.
            var copas = new List<(Vector3 c, Vector3 r)>();
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI * 2f / 6f + 0.3f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Vector3 p0 = b + Vector3.up * 24f + d * 1.5f;
                Vector3 p1 = b + Vector3.up * 33f + d * 7f;
                Vector3 p2 = b + Vector3.up * (40f + 4f * Mathf.Sin(i * 2f)) + d * 15f;
                Vector3 p3 = b + Vector3.up * (44f + 3f * Mathf.Cos(i * 3f)) + d * 21f;
                m.Tubo(new[] { p0, p1, p2, p3 }, new[] { 2.2f, 1.5f, 0.9f, 0.45f }, 9, false);
                // Ramas secundarias.
                Vector3 lado = Vector3.Cross(Vector3.up, d);
                m.Tubo(new[] { p1, p1 + lado * 5f + Vector3.up * 6f + d * 3f, p1 + lado * 9f + Vector3.up * 10f + d * 6f }, new[] { 0.8f, 0.5f, 0.25f }, 6, false);
                copas.Add((p3 + Vector3.up * 2f, new Vector3(12f, 7f, 12f)));
                copas.Add((p1 + lado * 9f + Vector3.up * 13f + d * 6f, new Vector3(9f, 6f, 9f)));
            }
            m.Tubo(new[] { b + Vector3.up * 26f, b + Vector3.up * 40f, b + Vector3.up * 52f }, new[] { 2.4f, 1.4f, 0.6f }, 9, false);
            copas.Add((b + Vector3.up * 56f, new Vector3(14f, 8f, 14f)));
            // Raíces que corren por el suelo (por debajo de la cota del anillo).
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI * 2f / 10f + 0.15f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var pts = new List<Vector3>();
                var rad = new List<float>();
                float largo = 15f + 5f * Mathf.Abs(Mathf.Sin(i * 1.9f));
                for (int k = 0; k <= 7; k++)
                {
                    float t = k / 7f;
                    Vector3 q = b + d * (5f + largo * t) + Vector3.Cross(Vector3.up, d) * Mathf.Sin(t * 5f + i) * 1.2f;
                    float r = Mathf.Lerp(1.6f, 0.15f, t);
                    q.y = Mathf.Lerp(b.y + 2.4f, Altura(q.x, q.z) - r * 0.45f, Mathf.Pow(t, 0.45f));
                    pts.Add(q);
                    rad.Add(r);
                }
                m.Tubo(pts, rad, 7, false);
            }
            tronco.Colision.Torno(new[] { new Vector2(6.5f, -1f), new Vector2(5.2f, 4f), new Vector2(3.8f, 14f), new Vector2(0.01f, 14f) }, 12, new Marco(b), null, false);
            Cerrar(o, tronco, raiz);

            var copa = new Pieza("Copa", b + Vector3.up * 45f) { Sombras = false };
            Malla cm = copa[MatJ.Copa];
            cm.Corazon = 1f;
            cm.Luz = 1f;
            cm.Balanceo = 0.8f;
            int s = 0;
            foreach (var c in copas)
            {
                cm.Col = Color.Lerp(C(0.30f, 0.52f, 0.20f), C(0.44f, 0.62f, 0.24f), (s++ % 3) / 2f);
                cm.Bola(c.c, c.r, 6, 11, d => 0.82f + 0.3f * Mathf.PerlinNoise(d.x * 1.6f + s, d.z * 1.6f + d.y));
                for (int k = 0; k < 6; k++)
                {
                    float a = k * 1.05f + s;
                    cm.Bola(c.c + new Vector3(Mathf.Cos(a) * c.r.x * 0.9f, -c.r.y * 0.45f, Mathf.Sin(a) * c.r.z * 0.9f), c.r * 0.33f, 3, 6, null);
                }
            }
            // Barbas de musgo dorado que cuelgan.
            Malla pl = copa[MatJ.Planta];
            pl.Corazon = 1f;
            for (int k = 0; k < 0; k++)   // las barbas de musgo parecían carámbanos: fuera
            {
                var c = copas[k % copas.Count];
                float a = k * 2.3f;
                Vector3 top = c.c + new Vector3(Mathf.Cos(a) * c.r.x * 0.7f, -c.r.y * 0.7f, Mathf.Sin(a) * c.r.z * 0.7f);
                float L = 3f + 4f * ((k * 0.37f) % 1f);
                Vector3 l = new Vector3(Mathf.Cos(a + 1.5f), 0, Mathf.Sin(a + 1.5f)) * 0.5f;
                Color col = C(0.62f, 0.66f, 0.40f);
                pl.QuadVivo(top - l, top + l, top + l * 0.3f + Vector3.down * L, top - l * 0.3f + Vector3.down * L, col, col, col * 1.1f, col * 1.1f, 0.2f, 0.2f, 1.5f, 1.5f);
            }
            Cerrar(o, copa, raiz);

            // La floración: miles de pétalos perla y oro sobre la copa, que crecen en el final.
            var flor = new Pieza("Floracion", b + Vector3.up * 45f) { Sombras = false };
            Malla f = flor[MatsAcertijo.CreceFlor];
            f.Corazon = 0f;
            int n = 0;
            foreach (var c in copas)
                for (int k = 0; k < 46; k++)
                {
                    float u = (k * 0.618f) % 1f, v = (k * 0.381f + n * 0.13f) % 1f;
                    float th = u * Mathf.PI * 2f, ph = Mathf.Acos(1f - 1.4f * v);
                    Vector3 d = new Vector3(Mathf.Sin(ph) * Mathf.Cos(th), Mathf.Cos(ph), Mathf.Sin(ph) * Mathf.Sin(th));
                    Vector3 q = c.c + Vector3.Scale(d, c.r) * 1.02f;
                    f.Pivote = q;
                    f.Retraso = Mathf.Clamp01((q.y - b.y - 30f) / 30f);
                    f.Emision = 1.6f;
                    Color pc = (k % 3 == 0 ? Oro : Perla).linear;
                    Vector3 l1 = Vector3.Cross(d, Vector3.up).normalized * 0.35f, l2 = Vector3.Cross(d, l1).normalized * 0.35f;
                    f.QuadVivo(q - l1, q - l2, q + l1, q + l2, pc, pc, pc, pc, 0.6f, 0.6f, 0.6f, 0.6f);
                    n++;
                }
            f.Pivote = null;
            Cerrar(o, flor, raiz);
            o.LuzPuntual("Luz_Arbol", b + Vector3.up * 10f, Oro, 40f, 0f, "Luces", raiz);
            Hijo(raiz, "PuntoMirada", b + Vector3.up * 14f);
        }

        static void Jardin(Obra o, Vector3 arbol)
        {
            // El jardín que crece en ola desde el Árbol en el final (flores, hierba alta, helechos).
            var j = new Pieza("A2_Jardin", arbol) { CulloPantalla = 0f, Sombras = false };
            Malla f = j[MatsAcertijo.CreceFlor];
            Malla p = j[MatsAcertijo.Crece];
            int k = 0;
            for (float r = 7f; r < 50f; r += 1.6f)
            {
                int n = Mathf.RoundToInt(r * 0.9f);
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2f / n + r * 0.37f;
                    float rr = r + Mathf.Sin(i * 3.7f + r) * 0.7f;
                    Vector2 q = new Vector2(arbol.x + Mathf.Cos(a) * rr, arbol.z + Mathf.Sin(a) * rr);
                    if (Flora.EnAgua(q.x, q.y, 0.3f)) continue;
                    if (DistanciaSendero(q.x, q.y) < -0.2f && (i % 3) != 0) continue;
                    Vector3 pie = Suelo(q);
                    if (pie.y > 24f) continue;
                    float h = ((k++) * 0.6180339f) % 1f;
                    float retraso = Mathf.Clamp01((rr - 6f) / 46f);
                    int antes = f.U2.Count, antesP = p.U2.Count;
                    if (i % 2 == 0) Flora.Flores(f, pie, h, false);
                    else if (i % 4 == 1) Flora.Hierba(p, pie, 0.9f, h, false);
                    else Flora.Helecho(p, pie, 0.7f, h, false);
                    for (int v = antes; v < f.U2.Count; v++) { Vector4 u = f.U2[v]; u.w = retraso; f.U2[v] = u; }
                    for (int v = antesP; v < p.U2.Count; v++) { Vector4 u = p.U2[v]; u.w = retraso; p.U2[v] = u; }
                }
            }
            GameObject go = o.Cerrar(j, "Acertijos", false);
            // Rayos del final, a través de la copa del Árbol.
            Transform rayos = Hijo(o.Grupo("Acertijos"), "A2_Rayos", arbol);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 2.39f, r = 6f + 22f * ((i * 0.37f) % 1f);
                Vector3 q = Suelo(new Vector2(arbol.x + Mathf.Cos(a) * r, arbol.z + Mathf.Sin(a) * r));
                GameObject ray = Ambiente.Rayo(o, "Acertijos/A2_Rayos", $"Rayo_{i}", q, 3f + 3f * ((i * 0.53f) % 1f), 70f, 1.2f, MatsAcertijo.RayoA2);
            }
            // Partículas del final: pétalos y motas doradas (empiezan apagadas).
            Transform part = Hijo(o.Grupo("Acertijos"), "A2_Particulas", arbol);
            Ambiente.Particulas(part, "Motas", arbol + Vector3.up * 12f, new Vector3(70f, 24f, 70f), new Color(1f, 0.86f, 0.55f), new Color(1f, 0.97f, 0.88f),
                40f, new Vector2(0.07f, 0.16f), new Vector2(8f, 13f), -0.006f, 420, Ambiente.MatParticula, false);
            ParticleSystem petalos = Ambiente.Particulas(part, "Petalos", arbol + Vector3.up * 40f, new Vector3(40f, 8f, 40f), C(0.98f, 0.95f, 0.88f), C(0.98f, 0.85f, 0.6f),
                18f, new Vector2(0.12f, 0.2f), new Vector2(14f, 20f), 0.015f, 260, Ambiente.MatHojaCae, false, Ambiente.MallaHoja);
            var vel = petalos.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.2f, 0.7f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.9f, -0.5f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
        }

        // ------------------------------------------------------------------ estructuras: puente, arco, barreras

        public static void Puente(Obra o)
        {
            Sendero s = SenderoPorId("Principal");
            Vector3 a = s.P[15], b = s.P[16];
            var p = new Pieza("Puente_Tronco", Vector3.Lerp(a, b, 0.5f));
            Malla m = p[MatJ.Corteza];
            m.Col = C(0.44f, 0.40f, 0.32f);
            m.Luz = 0.7f;
            const float r = 1.25f;
            Vector3 dir = (b - a).normalized;
            var pts = new List<Vector3>();
            var rad = new List<float>();
            for (int k = -1; k <= 7; k++)
            {
                float t = k / 6f;
                pts.Add(Vector3.Lerp(a, b, t) + Vector3.down * (r * 0.78f));
                rad.Add(r * (1f - 0.12f * t));
            }
            m.Tubo(pts, rad, 10, true);
            // La cara de arriba, gastada y plana: madera más clara.
            Malla tabla = p[MatJ.Madera];
            tabla.Col = C(0.58f, 0.50f, 0.38f);
            tabla.Luz = 0.8f;
            Vector3 l = Vector3.Cross(Vector3.up, dir).normalized;
            Vector3 a0 = a - dir * 2.5f + Vector3.up * 0.02f, b0 = b + dir * 2.5f + Vector3.up * 0.02f;
            a0.y = Mathf.Lerp(a.y, b.y, -2.5f / 18f) + 0.02f;
            b0.y = Mathf.Lerp(a.y, b.y, 1f + 2.5f / 18f) + 0.02f;
            tabla.Quad(a0 - l * 0.85f, b0 - l * 0.85f, b0 + l * 0.85f, a0 + l * 0.85f, Vector3.up);
            // Musgo y helechos en el tronco, y las raíces del gigante caído en un extremo.
            Malla v = p[MatJ.Planta];
            for (int k = 0; k < 8; k++)
            {
                Vector3 q = Vector3.Lerp(a, b, k / 7f) + l * ((k % 2 == 0 ? 1f : -1f) * 1.05f) + Vector3.down * 0.25f;
                Flora.Helecho(v, q, 0.55f, k * 0.13f, false);
            }
            for (int k = 0; k < 6; k++)
            {
                float ang = k * 1.05f;
                Vector3 d = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0) ;
                Vector3 c0 = a - dir * 2.2f + Vector3.down * r * 0.78f;
                m.Tubo(new[] { c0, c0 + (d * 1.8f - dir * 1.2f), c0 + (d * 2.6f - dir * 2.8f) + Vector3.down * 0.8f }, new[] { 0.35f, 0.25f, 0.1f }, 5, false);
            }
            // Colisión: tabla plana con barandas invisibles bajas.
            p.Colision.Caja(Vector3.Lerp(a0, b0, 0.5f) + Vector3.down * 0.35f, l * 1.0f, Vector3.up * 0.35f, (b0 - a0) * 0.5f);
            p.Colision.Caja(Vector3.Lerp(a0, b0, 0.5f) + l * 1.25f + Vector3.up * 0.45f, l * 0.1f, Vector3.up * 0.9f, (b0 - a0) * 0.42f);
            p.Colision.Caja(Vector3.Lerp(a0, b0, 0.5f) - l * 1.25f + Vector3.up * 0.45f, l * 0.1f, Vector3.up * 0.9f, (b0 - a0) * 0.42f);
            o.Cerrar(p, "Rocas");
        }

        public static void Arco(Obra o)
        {
            // Arco natural de piedra sobre la grieta, de la terraza del manantial (50 m) a la de la balsa (44 m).
            Vector3 e = new Vector3(14f, CotaManantial, 425.4f), w = new Vector3(-2.5f, 44.2f, 425.4f);
            var p = new Pieza("Arco_Natural", Vector3.Lerp(e, w, 0.5f));
            Malla m = p[MatJ.Roca];
            m.Col = C(0.50f, 0.52f, 0.46f);
            m.Luz = 0.9f;
            const int n = 20;
            // Sección (z relativo, y relativo) de arriba abajo, alrededor de la línea del paso.
            var seccion = new[]
            {
                new Vector2(-2.7f, -0.2f), new Vector2(-2.55f, 0.35f), new Vector2(-2.15f, 0.05f), new Vector2(0.95f, 0f), new Vector2(1.25f, -0.36f),
                new Vector2(1.95f, -0.36f), new Vector2(2.2f, 0.05f), new Vector2(2.75f, 0.4f), new Vector2(2.9f, -0.3f), new Vector2(2.2f, -2.2f),
                new Vector2(0f, -3.0f), new Vector2(-2.1f, -2.2f),
            };
            var anillos = new Vector3[n + 3, seccion.Length];
            for (int i = -1; i <= n + 1; i++)
            {
                float t = i / (float)n;
                Vector3 c = Vector3.LerpUnclamped(e, w, t) + Vector3.down * 0.25f;   // los extremos quedan bajo el suelo: sin escalón
                float grosor = 1f + 1.6f * (1f - Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI));
                for (int k = 0; k < seccion.Length; k++)
                {
                    Vector2 s = seccion[k];
                    float y = s.y < -0.5f ? s.y * grosor : s.y;
                    float rz = s.x * (1f + 0.04f * Mathf.Sin(t * 13f + k));
                    anillos[i + 1, k] = c + new Vector3(0f, y, rz) + new Vector3(0, 0.15f * Mathf.Sin(t * 9f + k * 2f) * (s.y < -0.5f ? 1f : 0f), 0);
                }
            }
            for (int i = 0; i < n + 2; i++)
                for (int k = 0; k < seccion.Length; k++)
                {
                    int k2 = (k + 1) % seccion.Length;
                    Vector3 a = anillos[i, k], b = anillos[i, k2], c = anillos[i + 1, k2], d = anillos[i + 1, k];
                    Vector3 medio = (a + b + c + d) * 0.25f;
                    Vector3 eje = Vector3.Lerp(e, w, (i - 1 + 0.5f) / n) + Vector3.down * 1f;
                    m.Quad(a, b, c, d, medio - eje);
                    p.Colision.Quad(a, b, c, d, medio - eje);
                }
            // Musgo y helechos colgando del arco.
            Malla v = p[MatJ.Planta];
            v.Col = C(0.36f, 0.54f, 0.22f);
            for (int i = 2; i < n; i += 2)
            {
                Vector3 c = Vector3.Lerp(e, w, i / (float)n);
                foreach (float lado in new[] { -2.8f, 2.9f })
                {
                    Vector3 top = c + new Vector3(0, -0.2f, lado);
                    float L = 1.5f + 2f * Mathf.PerlinNoise(i, lado);
                    v.QuadVivo(top + Vector3.left * 0.6f, top + Vector3.right * 0.6f, top + Vector3.right * 0.3f + Vector3.down * L, top + Vector3.left * 0.3f + Vector3.down * L,
                        v.Col, v.Col, v.Col * 1.2f, v.Col * 1.2f, 0.1f, 0.1f, 0.9f, 0.9f);
                }
            }
            o.Cerrar(p, "Rocas");
            Barrera(o, "Barrera_Arco_S", e + new Vector3(1f, 0, -2.6f), w + new Vector3(-1f, 0, -2.6f), 1.4f);
            // La barrera norte va al borde del paso: el canal del agua queda a la vista pero fuera del camino.
            Barrera(o, "Barrera_Arco_N", e + new Vector3(1f, 0, 1.0f), w + new Vector3(-1f, 0, 1.0f), 1.4f);
        }

        /// <summary>Barrera invisible entre dos puntos (los extremos siguen el suelo).</summary>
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
            go.transform.position = (a + b) * 0.5f + Vector3.up * (alto * 0.5f - 0.3f);
            go.transform.rotation = Quaternion.LookRotation(new Vector3(d.x, 0, d.z).normalized == Vector3.zero ? Vector3.forward : new Vector3(d.x, 0, d.z).normalized);
            var c = go.AddComponent<BoxCollider>();
            c.size = new Vector3(0.4f, alto + Mathf.Abs(d.y), new Vector2(d.x, d.z).magnitude + 0.4f);
        }

        /// <summary>Campanillas de luz junto a la pared, cada ~8 m: marcan la subida desde abajo y de noche. Sin luces reales
        /// (solo emisión y halo) para no cargar la UHD 620.</summary>
        public static void GuiaCornisa(Obra o, string id, int haciaEje)
        {
            Sendero s = SenderoPorId(id);
            Transform raiz = o.Grupo("Guias/" + id);
            int n = 0;
            for (int i = 0; i + 1 < s.P.Length; i++)
            {
                Vector3 a = s.P[i], b = s.P[i + 1];
                float largo = Vector3.Distance(a, b);
                int pasos = Mathf.Max(1, Mathf.RoundToInt(largo / 8f));
                Vector3 l = Vector3.Cross(Vector3.up, b - a).normalized;
                float eje = EjeCanon((a.z + b.z) * 0.5f);
                if (Mathf.Sign(Vector3.Dot(l, Vector3.right)) != Mathf.Sign(eje - (a.x + b.x) * 0.5f)) l = -l;
                for (int k = 0; k < pasos; k++)
                {
                    // Del lado de la pared (contrario al vacío), al pie de la roca.
                    Vector3 c = Vector3.Lerp(a, b, (k + 0.5f) / pasos) - l * (s.Ancho + 0.25f);
                    c.y = Altura(c.x, c.z);
                    var p = new Pieza($"Campanilla_{id}_{n}", c, n * 61f);
                    p.Sombras = false;
                    p.Estatico = true;
                    Malla tallo = p[MatJ.Planta];
                    tallo.Col = C(0.26f, 0.46f, 0.24f);
                    Malla flor = p[MatJ.Flor];
                    flor.Emision = 1.4f;
                    for (int t = 0; t < 3; t++)
                    {
                        float g = t * 2.1f + n;
                        Vector3 pie = c + new Vector3(Mathf.Cos(g), 0f, Mathf.Sin(g)) * 0.22f;
                        Vector3 cima = pie + new Vector3(Mathf.Cos(g) * 0.18f, 0.55f + 0.18f * t, Mathf.Sin(g) * 0.18f);
                        Vector3 an = new Vector3(0.03f, 0f, 0.03f);
                        tallo.QuadVivo(pie - an, cima - an * 0.5f, cima + an * 0.5f, pie + an, tallo.Col, tallo.Col, tallo.Col, tallo.Col, 0f, 0.4f, 0.4f, 0f);
                        // Campanilla colgante de seis pétalos.
                        Vector3 q = cima + Vector3.down * 0.04f;
                        for (int e = 0; e < 6; e++)
                        {
                            float ang = e * Mathf.PI / 3f;
                            Vector3 d = new Vector3(Mathf.Cos(ang), -1.1f, Mathf.Sin(ang));
                            Vector3 lat = Vector3.Cross(Vector3.up, d).normalized * 0.06f;
                            Color pc = Perla.linear, bc = Turquesa.linear;
                            flor.QuadVivo(q, q + d * 0.08f + lat, q + d * 0.16f, q + d * 0.08f - lat, pc, pc, bc, pc, 0.4f, 0.4f, 0.4f, 0.4f);
                        }
                    }
                    flor.Emision = 0f;
                    GameObject go = o.Cerrar(p, "Guias/" + id, false);
                    o.Halo($"Halo_{id}_{n}", c + Vector3.up * 0.75f, 1.1f, new Color(0.62f, 0.95f, 0.88f), "Guias/" + id, go.transform);
                    n++;
                }
            }
        }

        /// <summary>Barreras a lo largo de una cornisa, del lado del vacío.</summary>
        public static void BarreraCornisa(Obra o, string id, int desde, int hasta, int haciaEje)
        {
            Sendero s = SenderoPorId(id);
            for (int i = desde; i < hasta && i + 1 < s.P.Length; i++)
            {
                Vector3 a = s.P[i], b = s.P[i + 1];
                Vector3 l = Vector3.Cross(Vector3.up, b - a).normalized;
                float eje = EjeCanon((a.z + b.z) * 0.5f);
                if (Mathf.Sign(Vector3.Dot(l, Vector3.right)) != Mathf.Sign(eje - (a.x + b.x) * 0.5f)) l = -l;
                Barrera(o, $"Barrera_{id}_{i}", a + l * (s.Ancho + 0.5f), b + l * (s.Ancho + 0.5f), 1.6f);
            }
        }
    }
}
