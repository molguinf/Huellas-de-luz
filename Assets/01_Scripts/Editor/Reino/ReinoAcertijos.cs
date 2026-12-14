using System.Collections.Generic;
using HuellasDeLuz.Reino;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static HuellasDeLuz.Reino.MundoReino;

namespace HuellasDeLuz.EditorTools.Reino
{
    /// <summary>Materiales propios de los acertijos (plantillas: la lógica hace copias por objeto en tiempo de juego).</summary>
    public static class MatsAcertijo
    {
        public static Material Orbe, Estrella, VeloPortal, Crece, CreceFlor, CortezaViva, RayoA2;
    }

    /// <summary>
    /// Objetos de los tres acertijos y del claro del reencuentro (sin lógica: la pone el código de juego, que los busca
    /// por nombre), y las cámaras de cada momento.
    ///  A0 · Z1_Puente/Acertijos/A0_LuzN/{Lucerna, Orbe, Halo, Luz, PuntoInteraccion}; A0_FarolasN/{Halos, Luz};
    ///       A0_EstrellasN (partículas); A0_Portal/{Arco, Runas, Velo, Bloqueo, Luz, PuntoInteraccion}.
    ///  A1 · Z3_Valle/Acertijos/A1_FragmentoN/{Pedestal, Fragmento, Halo, Luz, PuntoInteraccion};
    ///       A1_SoporteN/{Pedestal, Cuenco, Estrella, Luz, PuntoInteraccion};
    ///       A1_Puente/{Estribos, Runas, Piezas/Pieza_i, Bloqueo_Sur, Bloqueo_Norte}; A1_EstrellasCielo;
    ///       Z3_Valle/Agua/A1_Cascada y A1_Bruma (en ReinoAgua).
    ///  A2 · Z4_Jardin/Acertijos/A2_FlorN/{Base, Capullo, Petalos, Halo, Luz, PuntoInteraccion};
    ///       A2_Arbol/{Tronco, Copa, Floracion, Rayos, Halos, Luces, Petalos}; A2_Arco/{Estructura, Cortina, Glicinas, Bloqueo, Luz, PuntoInteraccion}.
    ///  Final · Z5_Prado/Acertijos/R_Claro.
    /// </summary>
    public static class Acertijos
    {
        static Color C(float r, float g, float b) => Terreno.C(r, g, b);
        public static readonly Color Oro = new Color(1f, 0.84f, 0.56f);
        public static readonly Color Perla = new Color(1f, 0.96f, 0.9f);
        public static readonly Color RosaOro = new Color(1f, 0.82f, 0.78f);
        public static readonly Color Lila = new Color(0.86f, 0.80f, 1f);
        public static readonly Color Astral = new Color(0.92f, 0.94f, 1f);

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

        /// <summary>Estrella de seis puntas en volumen (cristal de luz).</summary>
        public static void Estrella(Malla m, Vector3 c, float r, float nucleo = 0.32f)
        {
            Vector3[] ejes = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (Vector3 e in ejes)
            {
                Vector3 u = Mathf.Abs(e.y) > 0.5f ? Vector3.right : Vector3.up;
                Vector3 v = Vector3.Cross(e, u);
                Vector3 punta = c + e * r * (Mathf.Abs(e.y) > 0.5f ? 1.25f : 1f);
                Vector3[] b = { c + (u + v) * r * nucleo * 0.7f, c + (u - v) * r * nucleo * 0.7f, c + (-u - v) * r * nucleo * 0.7f, c + (-u + v) * r * nucleo * 0.7f };
                for (int i = 0; i < 4; i++)
                {
                    Vector3 a = b[i], d = b[(i + 1) % 4];
                    m.Tri(a, d, punta, (a + d) * 0.5f + punta - c * 2f);
                }
            }
            m.Bola(c, Vector3.one * r * nucleo, 4, 6);
        }

        /// <summary>Suelo de losas en círculo (con colisión), asentado sobre el relieve.</summary>
        static float Disco(Obra o, string nombre, Vector2 c2, float r, string grupo = "Arquitectura")
        {
            float y = Altura(c2.x, c2.y);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                y = Mathf.Max(y, Altura(c2.x + Mathf.Cos(a) * r * 0.6f, c2.y + Mathf.Sin(a) * r * 0.6f));
            }
            y += 0.06f;
            Vector3 c = new Vector3(c2.x, y, c2.y);
            var p = new Pieza(nombre, c);
            Malla m = p[MatR.Piedra];
            int lados = 28;
            for (int k = 0; k < lados; k++)
            {
                float a0 = k * Mathf.PI * 2f / lados, a1 = (k + 1) * Mathf.PI * 2f / lados;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                for (int anillo = 0; anillo < 4; anillo++)
                {
                    float ri = r * anillo / 4f, re = r * (anillo + 1) / 4f;
                    m.Col = (anillo + k / 2) % 2 == 0 ? Arquitectura.Perla : Arquitectura.Crema;
                    if (anillo == 1 && k % 4 == 0) { m.Col = Arquitectura.OroViejo; m.Emision = 0.3f; }
                    m.Quad(c + d0 * ri, c + d1 * ri, c + d1 * re, c + d0 * re, Vector3.up);
                    m.Emision = 0f;
                }
                m.Col = Arquitectura.Marfil;
                m.Quad(c + d0 * r, c + d1 * r, c + d1 * r + Vector3.down * 1.2f, c + d0 * r + Vector3.down * 1.2f, d0 + d1);
                p.Colision.Tri(c, c + d1 * r, c + d0 * r, Vector3.up);
            }
            o.Cerrar(p, grupo);
            return y;
        }

        // ================================================================== A0 · las luces del camino

        public static void A0(Obra o)
        {
            Transform acert = o.Grupo("Acertijos");
            Vector2[] luces = { Luz1, Luz2, Luz3 };
            float[] tramoZ0 = { -2f, 98f, 154f }, tramoZ1 = { 98f, 154f, 254f };
            for (int i = 0; i < 3; i++)
            {
                int n = i + 1;
                float s = Mathf.Sign(luces[i].x);
                Vector3 pie = new Vector3(luces[i].x, CotaPuente, luces[i].y);
                Transform raiz = Hijo(acert, $"A0_Luz{n}", pie);
                // La lucerna: basa escalonada, fuste estriado y una cuna de oro que sostiene el orbe.
                var p = new Pieza("Lucerna", pie);
                Malla m = p[MatR.Piedra];
                m.Col = Arquitectura.Marfil;
                m.Torno(new List<Vector2> { new Vector2(0.75f, 0f), new Vector2(0.75f, 0.18f), new Vector2(0.58f, 0.2f), new Vector2(0.58f, 0.36f), new Vector2(0.4f, 0.4f) }, 12, new Marco(pie));
                Arquitectura.Columna(m, pie + Vector3.up * 0.4f, 1.0f, 0.17f);
                m.Col = Arquitectura.OroViejo;
                m.Emision = 0.5f;
                Vector3 orbe = pie + Vector3.up * 1.95f;
                for (int k = 0; k < 4; k++)
                {
                    float a = k * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                    Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    m.Tubo(new List<Vector3> { pie + Vector3.up * 1.42f + d * 0.12f, pie + Vector3.up * 1.6f + d * 0.38f, orbe + d * 0.36f + Vector3.up * 0.12f },
                        new List<float> { 0.04f, 0.035f, 0.02f }, 5, false);
                }
                m.Torno(new List<Vector2> { new Vector2(0.24f, 0f), new Vector2(0.3f, 0.06f), new Vector2(0.18f, 0.12f) }, 10, new Marco(pie + Vector3.up * 1.4f));
                m.Emision = 0f;
                p.Colision.Caja(pie + Vector3.up * 0.9f, new Vector3(0.9f, 1.8f, 0.9f));
                Cerrar(o, p, raiz);
                var po = new Pieza("Orbe", orbe);
                po[MatsAcertijo.Orbe].Col = Color.white;
                po[MatsAcertijo.Orbe].Bola(orbe, Vector3.one * 0.32f, 8, 12);
                Cerrar(o, po, raiz);
                o.Halo("Halo", orbe, 2.6f, Oro, padre: raiz);
                o.LuzPuntual("Luz", orbe + Vector3.up * 0.2f, Oro, 12f, 0f, padre: raiz);
                Hijo(raiz, "PuntoInteraccion", new Vector3(luces[i].x - s * 1.75f, CotaPuente, luces[i].y));
                // Las estrellas que aparecen sobre su tramo del puente.
                Ambiente.Particulas(acert, $"A0_Estrellas{n}", new Vector3(0f, CotaPuente + 7f, (tramoZ0[i] + tramoZ1[i]) * 0.5f),
                    new Vector3(30f, 11f, tramoZ1[i] - tramoZ0[i]), Oro, Astral, 9f, new Vector2(0.1f, 0.24f), new Vector2(10f, 16f), -0.003f, 170, Ambiente.MatParticula, false);
            }
            Arquitectura.FarolasPuente(o);
            Portal(o);
        }

        static void Portal(Obra o)
        {
            Transform acert = o.Grupo("Acertijos");
            Vector3 b = new Vector3(0f, CotaPuente, MundoReino.Portal.y);
            Transform raiz = Hijo(acert, "A0_Portal", b);
            const float px = 6.2f, ri = 5.5f, re = 7.0f, fondo = 0.7f;
            float yA = b.y + 8.7f;
            var p = new Pieza("Arco", b);
            Malla m = p[MatR.Piedra];
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 c = b + new Vector3(s * px, 0f, 0f);
                m.Col = Arquitectura.Marfil;
                m.Caja(c + Vector3.up * 0.3f, new Vector3(2.1f, 0.6f, 2.1f));
                m.Col = Arquitectura.Perla;
                m.Caja(c + Vector3.up * 4.4f, new Vector3(1.4f, 7.6f, 1.4f));
                m.Col = Arquitectura.Crema;
                m.Caja(c + new Vector3(s * 0.72f, 4.4f, 0f), new Vector3(0.12f, 6.4f, 0.8f));
                m.Col = Arquitectura.Perla;
                m.Caja(c + Vector3.up * 8.45f, new Vector3(1.9f, 0.5f, 1.9f));
                p.Colision.Caja(c + Vector3.up * 4.4f, new Vector3(1.5f, 8.8f, 1.5f));
                // Un pebetero de oro sobre cada pilar exterior.
                m.Col = Arquitectura.OroViejo;
                m.Emision = 0.6f;
                m.Torno(new List<Vector2> { new Vector2(0.3f, 0f), new Vector2(0.2f, 0.3f), new Vector2(0.45f, 0.6f), new Vector2(0.38f, 0.72f) }, 10, new Marco(c + new Vector3(s * 1.4f, 0f, 0f) + Vector3.up * 0f));
                m.Emision = 0f;
            }
            const int seg = 22;
            for (int k = 0; k < seg; k++)
            {
                float a0 = Mathf.PI * k / seg, a1 = Mathf.PI * (k + 1) / seg;
                Vector3 i0 = new Vector3(Mathf.Cos(a0) * ri, yA + Mathf.Sin(a0) * ri, b.z), i1 = new Vector3(Mathf.Cos(a1) * ri, yA + Mathf.Sin(a1) * ri, b.z);
                Vector3 e0 = new Vector3(Mathf.Cos(a0) * re, yA + Mathf.Sin(a0) * re, b.z), e1 = new Vector3(Mathf.Cos(a1) * re, yA + Mathf.Sin(a1) * re, b.z);
                Vector3 f = Vector3.forward * fondo;
                m.Col = k % 2 == 0 ? Arquitectura.Perla : Arquitectura.Marfil;
                m.Quad(i0 - f, i1 - f, e1 - f, e0 - f, Vector3.back);
                m.Quad(i0 + f, e0 + f, e1 + f, i1 + f, Vector3.forward);
                m.Col = Arquitectura.Crema;
                m.Quad(i0 - f, i0 + f, i1 + f, i1 - f, new Vector3(0, yA, b.z) - (i0 + i1) * 0.5f);
                m.Quad(e0 - f, e1 - f, e1 + f, e0 + f, (e0 + e1) * 0.5f - new Vector3(0, yA, b.z));
            }
            // Clave con una estrella de oro.
            m.Col = Arquitectura.Perla;
            m.Caja(new Vector3(0f, yA + re - 0.4f, b.z), new Vector3(1.2f, 1.8f, fondo * 2.4f));
            m.Col = Arquitectura.OroViejo;
            m.Emision = 0.9f;
            Estrella(m, new Vector3(0f, yA + re + 1.3f, b.z), 0.9f);
            m.Emision = 0f;
            Cerrar(o, p, raiz);

            // Runas: un hilo de signos en el intradós y en las caras interiores de los pilares (se encienden con las luces).
            var pr = new Pieza("Runas", b);
            Malla mr = pr[MatR.Piedra];
            mr.Col = Arquitectura.OroViejo;
            mr.Emision = 1.4f;
            for (int k = 0; k < 30; k++)
            {
                if (k % 3 == 2) continue;
                float a0 = Mathf.PI * k / 30f, a1 = Mathf.PI * (k + 0.7f) / 30f;
                float r = ri - 0.03f;
                Vector3 i0 = new Vector3(Mathf.Cos(a0) * r, yA + Mathf.Sin(a0) * r, b.z), i1 = new Vector3(Mathf.Cos(a1) * r, yA + Mathf.Sin(a1) * r, b.z);
                mr.Quad(i0 - Vector3.forward * 0.16f, i0 + Vector3.forward * 0.16f, i1 + Vector3.forward * 0.16f, i1 - Vector3.forward * 0.16f, new Vector3(0, yA, b.z) - (i0 + i1) * 0.5f);
            }
            foreach (float s in new[] { -1f, 1f })
                for (float y = 0.9f; y < 8.2f; y += 0.6f)
                {
                    float x = s * (px - 0.71f);
                    mr.Quad(new Vector3(x, b.y + y, b.z - 0.16f), new Vector3(x, b.y + y + 0.36f, b.z - 0.16f), new Vector3(x, b.y + y + 0.36f, b.z + 0.16f), new Vector3(x, b.y + y, b.z + 0.16f), Vector3.left * s);
                }
            mr.Emision = 0f;
            Cerrar(o, pr, raiz);

            // Velo de luz que llena el arco (uv.x a lo ancho, uv.y hacia arriba).
            const int nu = 14, nv = 10;
            float w = ri - 0.1f;
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var col = new List<Color>();
            var t = new List<int>();
            for (int i = 0; i <= nu; i++)
                for (int k = 0; k <= nv; k++)
                {
                    float u = i / (float)nu, vv = k / (float)nv;
                    float x = -w + 2f * w * u;
                    float tope = yA + Mathf.Sqrt(Mathf.Max(0f, w * w - x * x));
                    v.Add(new Vector3(x, Mathf.Lerp(b.y, tope, vv), b.z) - b);
                    uv.Add(new Vector2(u, vv * 0.85f + 0.1f));
                    col.Add(Color.white);
                }
            for (int i = 0; i < nu; i++)
                for (int k = 0; k < nv; k++)
                {
                    int a = i * (nv + 1) + k, c = a + 1, d = a + nv + 1, e = d + 1;
                    t.Add(a); t.Add(c); t.Add(e);
                    t.Add(a); t.Add(e); t.Add(d);
                }
            var mesh = new Mesh { name = "A0_Portal_Velo" };
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetColors(col);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            o.Guardar(mesh);
            var velo = new GameObject("Velo");
            velo.transform.SetParent(raiz, false);
            velo.transform.position = b;
            velo.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r0 = velo.AddComponent<MeshRenderer>();
            r0.sharedMaterial = MatsAcertijo.VeloPortal;
            r0.shadowCastingMode = ShadowCastingMode.Off;
            r0.receiveShadows = false;

            var bloq = Hijo(raiz, "Bloqueo", b + Vector3.up * 4.5f);
            bloq.gameObject.AddComponent<BoxCollider>().size = new Vector3(2f * ri, 9f, 0.8f);
            o.LuzPuntual("Luz", b + new Vector3(0f, 5f, -1.5f), Oro, 16f, 0f, padre: raiz);
            Hijo(raiz, "PuntoInteraccion", b + new Vector3(0f, 0f, -2.6f));
            foreach (float s in new[] { -1f, 1f })
                Arquitectura.Barrera(o, $"Barrera_Portal_{s:0}", new Vector3(s * Arquitectura.Baranda, CotaPuente, PuenteZ1 + 1.6f), new Vector3(s * (px - 0.6f), CotaPuente, b.z - 0.6f), 1.9f);
        }

        // ================================================================== A1 · el puente de las estrellas

        public static void A1(Obra o)
        {
            Transform acert = o.Grupo("Acertijos");
            // Primer fragmento: en el templete del valle.
            float sueloT = Arquitectura.Templete(o, "Templete_Valle", Templete, 3.4f, 8, 4.6f);
            Fragmento(o, 1, new Vector3(Fragmento1.x, sueloT, Fragmento1.z), new Vector3(-1f, 0f, 0.3f));
            // Segundo: en el mirador de la terraza, frente al mar de nubes.
            Arquitectura.Mirador(o, "Mirador_Terraza", MiradorOeste, 6f, 180f, 210f);
            Fragmento(o, 2, new Vector3(Fragmento2.x, Altura(MiradorOeste.x, MiradorOeste.y) + 0.06f, Fragmento2.z), new Vector3(1f, 0f, -0.2f));
            // Tercero: en la orilla, sobre una estela.
            Fragmento(o, 3, Suelo(Fragmento3.x, Fragmento3.z), new Vector3(1f, 0f, -0.7f));

            // La plazuela de los tres soportes, ante el puente.
            float y = Disco(o, "Plaza_A1", new Vector2(0f, 634f), 8f);
            for (int i = 0; i < 3; i++)
            {
                int n = i + 1;
                Vector3 pie = new Vector3(SoportesA1[i].x, y, SoportesA1[i].y);
                Transform raiz = Hijo(acert, $"A1_Soporte{n}", pie);
                var p = new Pieza("Pedestal", pie);
                Malla m = p[MatR.Piedra];
                m.Col = Arquitectura.Marfil;
                m.Torno(new List<Vector2> { new Vector2(0.5f, 0f), new Vector2(0.5f, 0.16f), new Vector2(0.36f, 0.2f) }, 10, new Marco(pie));
                Arquitectura.Columna(m, pie + Vector3.up * 0.2f, 0.85f, 0.16f);
                p.Colision.Caja(pie + Vector3.up * 0.6f, new Vector3(0.7f, 1.2f, 0.7f));
                Cerrar(o, p, raiz);
                Vector3 copa = pie + Vector3.up * 1.05f;
                var pc = new Pieza("Cuenco", copa);
                Malla mc = pc[MatR.Piedra];
                mc.Col = Arquitectura.OroViejo;
                mc.Emision = 0.15f;
                mc.Torno(new List<Vector2> { new Vector2(0.12f, 0f), new Vector2(0.34f, 0.1f), new Vector2(0.42f, 0.22f), new Vector2(0.4f, 0.26f) }, 14, new Marco(copa));
                mc.Col = Astral.linear;
                mc.Emision = 1.6f;
                mc.Torno(new List<Vector2> { new Vector2(0.36f, 0.22f), new Vector2(0.2f, 0.16f), new Vector2(0f, 0.14f) }, 14, new Marco(copa));
                mc.Emision = 0f;
                Cerrar(o, pc, raiz);
                var pe = new Pieza("Estrella", copa + Vector3.up * 0.62f);
                Estrella(pe[MatsAcertijo.Estrella], copa + Vector3.up * 0.62f, 0.3f);
                Cerrar(o, pe, raiz).SetActive(false);
                o.LuzPuntual("Luz", copa + Vector3.up * 0.7f, Astral, 9f, 0f, padre: raiz);
                Vector3 dir = (new Vector3(0f, 0f, 626f) - new Vector3(pie.x, 0f, pie.z)).normalized;
                Hijo(raiz, "PuntoInteraccion", pie + dir * 1.25f);
            }
            PuenteEstrellas(o);
        }

        static void Fragmento(Obra o, int n, Vector3 suelo, Vector3 haciaJugador)
        {
            Transform acert = o.Grupo("Acertijos");
            Transform raiz = Hijo(acert, $"A1_Fragmento{n}", suelo);
            var p = new Pieza("Pedestal", suelo);
            Malla m = p[MatR.Piedra];
            m.Col = Arquitectura.Perla;
            m.Torno(new List<Vector2>
            {
                new Vector2(0.42f, 0f), new Vector2(0.42f, 0.14f), new Vector2(0.26f, 0.2f), new Vector2(0.17f, 0.4f), new Vector2(0.15f, 0.8f),
                new Vector2(0.3f, 0.92f), new Vector2(0.36f, 1.0f), new Vector2(0.0f, 1.02f),
            }, 10, new Marco(suelo), (a, h) => h > 0.2f && h < 0.85f ? 1f + 0.08f * Mathf.Cos(a * 6f) : 1f);
            p.Colision.Caja(suelo + Vector3.up * 0.5f, new Vector3(0.6f, 1f, 0.6f));
            Cerrar(o, p, raiz);
            Vector3 c = suelo + Vector3.up * 1.42f;
            var pf = new Pieza("Fragmento", c);
            Estrella(pf[MatsAcertijo.Estrella], c, 0.26f);
            Cerrar(o, pf, raiz);
            o.Halo("Halo", c, 1.9f, Astral, padre: raiz);
            o.LuzPuntual("Luz", c, Astral, 7f, 1.3f, padre: raiz);
            Vector3 d = new Vector3(haciaJugador.x, 0f, haciaJugador.z).normalized;
            Hijo(raiz, "PuntoInteraccion", suelo + d * 1.3f);
        }

        static float CotaA1(float z) => Mathf.Lerp(CotaA1Sur, CotaA1Norte, Mathf.InverseLerp(PuenteA1Z0, PuenteA1Z1, z));

        static void PuenteEstrellas(Obra o)
        {
            Transform acert = o.Grupo("Acertijos");
            float zc = (PuenteA1Z0 + PuenteA1Z1) * 0.5f;
            Transform raiz = Hijo(acert, "A1_Puente", new Vector3(0f, CotaA1(zc), zc));
            const float hx = 1.7f;
            // Estribos fijos, con faroles siempre encendidos.
            var pe = new Pieza("Estribos", raiz.position);
            Malla me = pe[MatR.Piedra];
            Malla vidrio = pe[MatR.Luz];
            foreach (var (z0, z1, y) in new[] { (PuenteA1Z0 - 4.5f, PuenteA1Z0, CotaA1Sur), (PuenteA1Z1, PuenteA1Z1 + 4.5f, CotaA1Norte) })
            {
                me.Col = Arquitectura.Marfil;
                me.Caja(new Vector3(0f, y - 3f, (z0 + z1) * 0.5f), new Vector3(hx * 2f + 0.6f, 6f, z1 - z0));
                foreach (float s in new[] { -1f, 1f })
                {
                    float zz = z0 < PuenteA1Z0 ? z1 - 0.3f : z0 + 0.3f;
                    Arquitectura.Dado(me, new Vector3(s * (hx - 0.1f), y, zz), 1.3f, 0.5f, false);
                    var faroles = Arquitectura.Farola(me, me, vidrio, new Vector3(s * (hx - 0.1f), y + 1.42f, zz), 0f, 2.4f);
                    foreach (Vector3 f in faroles) o.Halo("Halo_Estribo", f, 1.1f, Arquitectura.LuzFarol, padre: raiz);
                }
            }
            Cerrar(o, pe, raiz);
            // Runas en los estribos (se encienden al reconstruirse).
            var pr = new Pieza("Runas", raiz.position);
            Malla mr = pr[MatR.Piedra];
            mr.Col = Astral.linear;
            mr.Emision = 1.5f;
            foreach (var (zz, y) in new[] { (PuenteA1Z0 - 0.02f, CotaA1Sur), (PuenteA1Z1 + 0.02f, CotaA1Norte) })
                for (float x = -hx + 0.2f; x < hx - 0.2f; x += 0.45f)
                    mr.Quad(new Vector3(x, y - 0.5f, zz), new Vector3(x + 0.25f, y - 0.5f, zz), new Vector3(x + 0.25f, y - 0.2f, zz), new Vector3(x, y - 0.2f, zz),
                        zz < zc ? Vector3.forward : Vector3.back);
            for (float zz = PuenteA1Z0 - 4f; zz < PuenteA1Z0 - 0.4f; zz += 0.9f)
                mr.Quad(new Vector3(-0.12f, CotaA1Sur + 0.004f, zz), new Vector3(-0.12f, CotaA1Sur + 0.004f, zz + 0.5f), new Vector3(0.12f, CotaA1Sur + 0.004f, zz + 0.5f), new Vector3(0.12f, CotaA1Sur + 0.004f, zz), Vector3.up);
            mr.Emision = 0f;
            Cerrar(o, pr, raiz);

            // Las piezas: nueve tramos de 4 m que forman un arco rebajado; cada una con su colisión.
            Transform piezas = Hijo(raiz, "Piezas", raiz.position);
            int n = 9;
            float largo = (PuenteA1Z1 - PuenteA1Z0) / n;
            float Bajo(float z) => CotaA1(z) - 0.55f - 3.2f * (1f - Mathf.Sin(Mathf.PI * Mathf.InverseLerp(PuenteA1Z0, PuenteA1Z1, z)));
            for (int k = 0; k < n; k++)
            {
                float z0 = PuenteA1Z0 + k * largo, z1 = z0 + largo;
                float y0 = CotaA1(z0), y1 = CotaA1(z1);
                var pp = new Pieza($"Pieza_{k + 1}", new Vector3(0f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f));
                Malla m = pp[MatR.Piedra];
                m.Col = Arquitectura.Perla;
                m.Quad(new Vector3(-hx, y0, z0), new Vector3(-hx, y1, z1), new Vector3(hx, y1, z1), new Vector3(hx, y0, z0), Vector3.up);
                for (int j = 0; j < 2; j++)
                {
                    float za = Mathf.Lerp(z0, z1, j / 2f), zb = Mathf.Lerp(z0, z1, (j + 1) / 2f);
                    float ya = CotaA1(za), yb = CotaA1(zb), ba = Bajo(za), bb = Bajo(zb);
                    m.Col = Arquitectura.Marfil;
                    foreach (float s in new[] { -1f, 1f })
                        m.Quad(new Vector3(s * hx, ya, za), new Vector3(s * hx, ba, za), new Vector3(s * hx, bb, zb), new Vector3(s * hx, yb, zb), Vector3.right * s);
                    m.Col = Arquitectura.Crema;
                    m.Quad(new Vector3(-hx, ba, za), new Vector3(hx, ba, za), new Vector3(hx, bb, zb), new Vector3(-hx, bb, zb), Vector3.down);
                    // Cornisa fina.
                    m.Col = Arquitectura.Perla;
                    foreach (float s in new[] { -1f, 1f })
                        m.Caja(new Vector3(s * (hx + 0.06f), (ya + yb) * 0.5f - 0.2f, (za + zb) * 0.5f), new Vector3(0.14f, 0.22f, zb - za + 0.01f));
                }
                foreach (float s in new[] { -1f, 1f })
                {
                    Arquitectura.Balaustrada(m, new Vector3(s * (hx - 0.24f), (y0 + y1) * 0.5f, z0 + 0.3f), new Vector3(s * (hx - 0.24f), (y0 + y1) * 0.5f, z1 - 0.3f), 0.95f, 0.5f);
                    Arquitectura.Dado(m, new Vector3(s * (hx - 0.24f), y0, z0), 1.05f, 0.42f, k % 2 == 0);
                }
                // Una estrella engastada en el suelo de cada pieza.
                m.Col = Astral.linear;
                m.Emision = 1.2f;
                Vector3 cz = new Vector3(0f, (y0 + y1) * 0.5f + 0.006f, (z0 + z1) * 0.5f);
                for (int r = 0; r < 4; r++)
                {
                    float a = r * Mathf.PI * 0.5f;
                    Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), q = new Vector3(-d.z, 0, d.x);
                    m.Tri(cz + q * 0.1f, cz + d * 0.42f, cz - q * 0.1f, Vector3.up);
                }
                m.Emision = 0f;
                pp.Colision.Caja(new Vector3(0f, (y0 + y1) * 0.5f - 0.3f, (z0 + z1) * 0.5f), new Vector3(hx * 2f, 0.6f, largo + 0.06f));
                Cerrar(o, pp, piezas);
            }
            var bs = Hijo(raiz, "Bloqueo_Sur", new Vector3(0f, CotaA1Sur + 1.5f, PuenteA1Z0 + 0.3f));
            bs.gameObject.AddComponent<BoxCollider>().size = new Vector3(hx * 2f + 0.4f, 3f, 0.4f);
            var bn = Hijo(raiz, "Bloqueo_Norte", new Vector3(0f, CotaA1Norte + 1.5f, PuenteA1Z1 - 0.3f));
            bn.gameObject.AddComponent<BoxCollider>().size = new Vector3(hx * 2f + 0.4f, 3f, 0.4f);
            foreach (float s in new[] { -1f, 1f })
                Arquitectura.Barrera(o, $"Barrera_A1_{s:0}", new Vector3(s * (hx - 0.15f), CotaA1Sur, PuenteA1Z0 - 4f), new Vector3(s * (hx - 0.15f), CotaA1Norte, PuenteA1Z1 + 4f), 1.9f);
            Ambiente.Particulas(acert, "A1_EstrellasCielo", new Vector3(0f, CotaA1Norte + 9f, zc), new Vector3(26f, 12f, 48f), Astral, Oro, 9f,
                new Vector2(0.12f, 0.3f), new Vector2(9f, 15f), -0.002f, 150, Ambiente.MatParticula, false);
        }

        // ================================================================== A2 · el jardín del amor

        public static void A2(Obra o)
        {
            Flor(o, 1, Flor1, new Vector2(Flor1.x - 1.2f, Flor1.y - 1.6f));
            Flor(o, 2, Flor2, new Vector2(Flor2.x + 1.2f, Flor2.y - 1.6f));
            Flor(o, 3, Flor3, new Vector2(Flor3.x, Flor3.y + 2.2f));
            ArbolAntiguo(o);
            Arco(o);
            var bancos = new List<(Vector2, float)>();
            foreach (float g in new[] { 30f, 150f, 210f, 330f })
            {
                float a = g * Mathf.Deg2Rad;
                Vector2 p = new Vector2(Arbol.x + Mathf.Cos(a) * 26f, Arbol.z + Mathf.Sin(a) * 26f);
                bancos.Add((p, Mathf.Atan2(Arbol.x - p.x, Arbol.z - p.y) * Mathf.Rad2Deg));
            }
            Arquitectura.Bancos(o, "Bancos_Jardin", bancos.ToArray());
        }

        static void Flor(Obra o, int n, Vector2 p2, Vector2 punto)
        {
            Transform acert = o.Grupo("Acertijos");
            Vector3 b = Suelo(p2);
            Transform raiz = Hijo(acert, $"A2_Flor{n}", b);
            // Base: pila de piedra y grandes hojas tendidas.
            var pb = new Pieza("Base", b);
            Malla m = pb[MatR.Piedra];
            m.Col = Arquitectura.Marfil;
            m.Torno(new List<Vector2> { new Vector2(1.25f, -0.3f), new Vector2(1.3f, 0.2f), new Vector2(1.18f, 0.34f), new Vector2(1.0f, 0.3f), new Vector2(0.9f, 0.1f), new Vector2(0f, 0.1f) }, 18, new Marco(b));
            Malla h = pb[MatR.Planta];
            for (int k = 0; k < 7; k++)
            {
                float a = k * Mathf.PI * 2f / 7f + n;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), l = Vector3.Cross(Vector3.up, d);
                Vector3 r0 = b + Vector3.up * 0.25f + d * 0.4f, r1 = b + Vector3.up * 0.42f + d * 1.25f, r2 = b + Vector3.up * 0.2f + d * 2.0f;
                Color c0 = C(0.38f, 0.56f, 0.30f), c1 = C(0.56f, 0.72f, 0.40f);
                h.QuadVivo(r0 - l * 0.1f, r0 + l * 0.1f, r1 + l * 0.38f, r1 - l * 0.38f, c0, c0, c1, c1, 0.1f, 0.1f, 0.4f, 0.4f);
                h.QuadVivo(r1 - l * 0.38f, r1 + l * 0.38f, r2 + l * 0.04f, r2 - l * 0.04f, c1, c1, c1, c1, 0.4f, 0.4f, 0.7f, 0.7f);
            }
            pb.Colision.Caja(b + Vector3.up * 0.7f, new Vector3(1.6f, 1.4f, 1.6f));
            Cerrar(o, pb, raiz);
            // El capullo dormido: cinco pétalos cerrados de piedra rosada con vetas de luz.
            Vector3 cb = b + Vector3.up * 0.3f;
            var pc = new Pieza("Capullo", cb);
            Malla mc = pc[MatR.Piedra];
            for (int k = 0; k < 5; k++)
            {
                float a = k * Mathf.PI * 2f / 5f + n * 0.4f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                mc.Col = Color.Lerp(C(0.96f, 0.80f, 0.86f), C(0.86f, 0.78f, 0.96f), k / 4f);
                mc.Emision = 0.55f;
                mc.Bola(cb + Vector3.up * 0.78f + d * 0.16f, new Vector3(0.24f, 0.8f, 0.12f), 6, 8, dd => dd.y > 0.4f ? 1f - (dd.y - 0.4f) * 0.9f : 1f,
                    Quaternion.LookRotation(d) * Quaternion.Euler(-9f, 0f, 0f) * Quaternion.Euler(0f, 90f, 0f));
            }
            mc.Emision = 0f;
            Cerrar(o, pc, raiz);
            // La flor abierta (crece desde el centro: pétalos exteriores con retraso).
            Vector3 cf = b + Vector3.up * 0.45f;
            var pp = new Pieza("Petalos", cf);
            Malla mp = pp[MatsAcertijo.CreceFlor];
            for (int anillo = 0; anillo < 2; anillo++)
            {
                int np = anillo == 0 ? 6 : 9;
                float largo = anillo == 0 ? 0.9f : 1.55f, alza = anillo == 0 ? 0.9f : 0.55f;
                for (int k = 0; k < np; k++)
                {
                    float a = k * Mathf.PI * 2f / np + anillo * 0.3f + n;
                    Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), l = Vector3.Cross(Vector3.up, d);
                    mp.Pivote = cf;
                    mp.Retraso = anillo * 0.45f + k * 0.03f;
                    mp.Emision = 0.6f;
                    Vector3 q0 = cf + d * 0.12f, q1 = cf + d * largo * 0.5f + Vector3.up * alza * 0.35f, q2 = cf + d * largo + Vector3.up * alza;
                    Color c0 = C(0.98f, 0.70f, 0.80f), c1 = C(1f, 0.86f, 0.90f), c2 = C(1f, 0.97f, 0.96f);
                    float w1 = anillo == 0 ? 0.24f : 0.4f;
                    mp.QuadVivo(q0 - l * 0.06f, q0 + l * 0.06f, q1 + l * w1, q1 - l * w1, c0, c0, c1, c1, 0.1f, 0.1f, 0.3f, 0.3f);
                    mp.TriVivo(q1 - l * w1, q1 + l * w1, q2, c1, c1, c2, 0.3f, 0.3f, 0.5f);
                }
            }
            mp.Pivote = cf;
            mp.Retraso = 0.2f;
            mp.Col = C(1f, 0.86f, 0.5f);
            mp.Emision = 1.4f;
            mp.Bola(cf + Vector3.up * 0.18f, new Vector3(0.22f, 0.12f, 0.22f), 4, 8);
            mp.Emision = 0f;
            mp.Pivote = null;
            Cerrar(o, pp, raiz);
            o.Halo("Halo", b + Vector3.up * 1.3f, 3f, RosaOro, padre: raiz);
            o.LuzPuntual("Luz", b + Vector3.up * 1.6f, RosaOro, 9f, 0f, padre: raiz);
            Hijo(raiz, "PuntoInteraccion", Suelo(punto));
        }

        static void ArbolAntiguo(Obra o)
        {
            Transform acert = o.Grupo("Acertijos");
            Vector3 b = new Vector3(Arbol.x, Altura(Arbol.x, Arbol.z), Arbol.z);
            Transform raiz = Hijo(acert, "A2_Arbol", b);
            var azar = new System.Random(738);
            float R() => (float)azar.NextDouble();

            // Tronco: base con contrafuertes, siete ramas maestras que se abren en paraguas.
            var pt = new Pieza("Tronco", b);
            Malla mt = pt[MatsAcertijo.CortezaViva];
            mt.Col = C(0.70f, 0.62f, 0.56f);
            mt.Corazon = 1f;
            mt.Torno(new List<Vector2>
            {
                new Vector2(3.4f, -1f), new Vector2(2.7f, 0f), new Vector2(2.0f, 0.7f), new Vector2(1.6f, 1.8f), new Vector2(1.42f, 4f),
                new Vector2(1.36f, 7f), new Vector2(1.5f, 9f), new Vector2(1.75f, 10.2f), new Vector2(1.2f, 11.2f),
            }, 14, new Marco(b), (a, y) => 1f + 0.38f * Mathf.Max(0f, Mathf.Cos(a * 5f)) * (1f - S(0f, 2.6f, y)) + 0.07f * Mathf.Sin(a * 3f + y * 0.8f), false, true);
            var puntas = new List<Vector3>();
            int ramas = 7;
            for (int k = 0; k < ramas; k++)
            {
                float a = k * Mathf.PI * 2f / ramas + R() * 0.4f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                float L = 13f + 5f * R();
                var pts = new List<Vector3>
                {
                    b + Vector3.up * 9.6f + d * 0.6f, b + Vector3.up * 12.6f + d * L * 0.3f, b + Vector3.up * 15.2f + d * L * 0.62f, b + Vector3.up * 15.4f + d * L * 0.88f, b + Vector3.up * 14.4f + d * L,
                };
                mt.Tubo(pts, new List<float> { 0.95f, 0.65f, 0.42f, 0.26f, 0.12f }, 7, false);
                puntas.Add(pts[4]);
                puntas.Add(pts[2] + Vector3.up * 1.2f);
                // Dos ramas secundarias.
                for (int j = 0; j < 2; j++)
                {
                    Vector3 l = Vector3.Cross(Vector3.up, d) * (j == 0 ? 1f : -1f);
                    Vector3 o0 = pts[2], o1 = pts[2] + l * 4f + d * 2.5f + Vector3.up * 1.6f;
                    mt.Tubo(new List<Vector3> { o0, Vector3.Lerp(o0, o1, 0.5f) + Vector3.up * 0.6f, o1 }, new List<float> { 0.3f, 0.18f, 0.08f }, 5, false);
                    puntas.Add(o1);
                }
            }
            // Raíces que salen por el césped.
            for (int k = 0; k < 7; k++)
            {
                float a = k * Mathf.PI * 2f / 7f + 0.2f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var pts = new List<Vector3>();
                for (int j = 0; j <= 4; j++)
                {
                    Vector3 q = b + d * (2.6f + j * 1.6f) + Vector3.Cross(Vector3.up, d) * Mathf.Sin(j * 1.3f + k) * 0.5f;
                    q.y = Altura(q.x, q.z) + 0.1f;
                    pts.Add(q);
                }
                mt.Tubo(pts, new List<float> { 0.5f, 0.36f, 0.24f, 0.14f, 0.05f }, 6, false);
            }
            mt.Corazon = 0f;
            Cerrar(o, pt, raiz);
            var col = new GameObject("COL_ArbolAntiguo");
            col.transform.SetParent(o.Grupo("Colisiones"), false);
            col.transform.position = b + Vector3.up * 5f;
            var cap = col.AddComponent<CapsuleCollider>();
            cap.radius = 2.1f;
            cap.height = 11f;

            // Copa: nubes de hoja y flor pálida (duerme desaturada hasta que el jardín despierta).
            var pc = new Pieza("Copa", b + Vector3.up * 15f);
            Malla mc = pc[MatR.Copa];
            mc.Corazon = 1f;
            mc.Balanceo = 0.35f;
            foreach (Vector3 q in puntas)
            {
                float r = 3.6f + 2.2f * R();
                mc.Col = Color.Lerp(C(0.97f, 0.84f, 0.88f), C(1f, 0.95f, 0.92f), R());
                mc.Emision = 0.1f;
                mc.Pivote = q;
                mc.Bola(q + Vector3.up * 0.6f, new Vector3(r, r * 0.6f, r), 5, 9, d => 0.85f + 0.3f * Mathf.PerlinNoise(d.x * 2.2f + q.x, d.z * 2.2f + d.y));
            }
            mc.Pivote = null;
            mc.Corazon = 0f;
            mc.Emision = 0f;
            Cerrar(o, pc, raiz);

            // Floración que despierta: racimos que brotan en el borde de la copa (los de dentro primero).
            var pf = new Pieza("Floracion", b + Vector3.up * 15f);
            Malla mf = pf[MatsAcertijo.CreceFlor];
            foreach (Vector3 q in puntas)
                for (int j = 0; j < 3; j++)
                {
                    float u = R() * Mathf.PI * 2f, v = R() * 0.9f;
                    Vector3 d = new Vector3(Mathf.Cos(u) * Mathf.Cos(v), Mathf.Sin(v) * 0.7f, Mathf.Sin(u) * Mathf.Cos(v));
                    Vector3 c = q + Vector3.up * 0.6f + d * 4.4f;
                    float dist = new Vector2(c.x - b.x, c.z - b.z).magnitude;
                    mf.Pivote = c;
                    mf.Retraso = Mathf.Clamp01(dist / 22f);
                    float h = R();
                    mf.Col = h < 0.45f ? C(1f, 0.80f, 0.86f) : h < 0.8f ? C(1f, 0.96f, 0.92f) : C(1f, 0.86f, 0.58f);
                    mf.Emision = 0.7f;
                    mf.Bola(c, new Vector3(1.3f, 0.9f, 1.3f) * (0.8f + 0.5f * R()), 4, 7);
                }
            mf.Pivote = null;
            mf.Emision = 0f;
            Cerrar(o, pf, raiz);

            // Rayos de luz dorada que atraviesan la copa.
            Transform rayos = Hijo(raiz, "Rayos", b);
            for (int k = 0; k < 4; k++)
            {
                float a = k * Mathf.PI * 0.5f + 0.5f;
                Vector3 suelo = b + new Vector3(Mathf.Cos(a) * 9f, 0.2f, Mathf.Sin(a) * 9f);
                suelo.y = Altura(suelo.x, suelo.z);
                GameObject r = Ambiente.Rayo(o, "Acertijos", $"Rayo_{k}", suelo, 4f + k, 34f, 1.2f, MatsAcertijo.RayoA2);
                r.transform.SetParent(rayos, true);
            }
            Transform halos = Hijo(raiz, "Halos", b);
            for (int k = 0; k < 12; k++)
            {
                Vector3 q = puntas[(k * 5) % puntas.Count] + Vector3.down * 1.5f;
                o.Halo("Halo", q, 3.5f + 2f * R(), k % 3 == 0 ? Oro : RosaOro, padre: halos);
            }
            Transform luces = Hijo(raiz, "Luces", b);
            o.LuzPuntual("Luz_Copa", b + Vector3.up * 9f, new Color(1f, 0.82f, 0.62f), 32f, 0f, padre: luces);
            o.LuzPuntual("Luz_Alta", b + Vector3.up * 17f, new Color(1f, 0.88f, 0.76f), 36f, 0f, padre: luces);
            ParticleSystem ps = Ambiente.Particulas(raiz, "Petalos", b + Vector3.up * 14f, new Vector3(34f, 4f, 34f), C(1f, 0.84f, 0.9f), C(1f, 0.96f, 0.86f),
                12f, new Vector2(0.08f, 0.15f), new Vector2(12f, 18f), 0.012f, 240, Ambiente.MatHojaCae, false, Ambiente.MallaHoja);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.5f, -0.25f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.1f);
        }

        static void Arco(Obra o)
        {
            Transform acert = o.Grupo("Acertijos");
            Vector3 b = Suelo(ArcoGlicinas);
            Transform raiz = Hijo(acert, "A2_Arco", b);
            const float px = 3.0f, ri = 2.6f, re = 3.4f, fondo = 0.45f, yA = 4.4f;
            var p = new Pieza("Estructura", b);
            Malla m = p[MatR.Piedra];
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 c = b + new Vector3(s * px, 0f, 0f);
                m.Col = Arquitectura.Perla;
                m.Caja(c + Vector3.up * yA * 0.5f, new Vector3(0.8f, yA, 0.9f));
                m.Col = Arquitectura.Marfil;
                m.Caja(c + Vector3.up * 0.2f, new Vector3(1.1f, 0.4f, 1.2f));
                m.Caja(c + Vector3.up * (yA - 0.1f), new Vector3(1.0f, 0.2f, 1.1f));
                p.Colision.Caja(c + Vector3.up * yA * 0.5f, new Vector3(0.9f, yA, 1f));
            }
            for (int k = 0; k < 16; k++)
            {
                float a0 = Mathf.PI * k / 16f, a1 = Mathf.PI * (k + 1) / 16f;
                Vector3 o0 = b + new Vector3(Mathf.Cos(a0) * ri, yA + Mathf.Sin(a0) * ri, 0), o1 = b + new Vector3(Mathf.Cos(a1) * ri, yA + Mathf.Sin(a1) * ri, 0);
                Vector3 e0 = b + new Vector3(Mathf.Cos(a0) * re, yA + Mathf.Sin(a0) * re, 0), e1 = b + new Vector3(Mathf.Cos(a1) * re, yA + Mathf.Sin(a1) * re, 0);
                Vector3 f = Vector3.forward * fondo, cen = b + Vector3.up * yA;
                m.Col = k % 2 == 0 ? Arquitectura.Perla : Arquitectura.Marfil;
                m.Quad(o0 - f, o1 - f, e1 - f, e0 - f, Vector3.back);
                m.Quad(o0 + f, e0 + f, e1 + f, o1 + f, Vector3.forward);
                m.Quad(o0 - f, o0 + f, o1 + f, o1 - f, cen - (o0 + o1) * 0.5f);
                m.Quad(e0 - f, e1 - f, e1 + f, e0 + f, (e0 + e1) * 0.5f - cen);
            }
            Cerrar(o, p, raiz);
            // Cortina de ramas dormidas que cierra el paso (pivote arriba: se recoge hacia la clave).
            Vector3 top = b + Vector3.up * (yA + ri);
            var pc = new Pieza("Cortina", top);
            Malla mc = pc[MatR.Planta];
            mc.Corazon = 1f;
            for (float x = -ri + 0.15f; x < ri - 0.1f; x += 0.24f)
            {
                float y = yA + Mathf.Sqrt(Mathf.Max(0f, ri * ri - x * x)) - 0.1f;
                Vector3 a = b + new Vector3(x, y, 0.05f * Mathf.Sin(x * 7f)), z = b + new Vector3(x + 0.1f * Mathf.Sin(x * 3f), 0.25f, 0.1f * Mathf.Sin(x * 5f));
                Vector3 l = Vector3.right * 0.11f;
                Color c0 = C(0.42f, 0.56f, 0.34f), c1 = C(0.56f, 0.66f, 0.42f);
                mc.Pivote = top;
                mc.QuadVivo(a - l, a + l, z + l * 0.6f, z - l * 0.6f, c0, c0, c1, c1, 0.05f, 0.05f, 0.8f, 0.8f);
            }
            mc.Pivote = null;
            mc.Corazon = 0f;
            Cerrar(o, pc, raiz);
            // Glicinas: racimos lila y blancos que cuelgan del arco y de la pérgola.
            var pg = new Pieza("Glicinas", top);
            Malla mg = pg[MatsAcertijo.CreceFlor];
            var azar = new System.Random(800);
            for (int k = 0; k < 26; k++)
            {
                float a = Mathf.PI * (k + 0.5f) / 26f;
                float r = re + 0.05f;
                Vector3 q = b + new Vector3(Mathf.Cos(a) * r, yA + Mathf.Sin(a) * r, ((k % 3) - 1) * 0.35f);
                float largo = 0.7f + 0.8f * (float)azar.NextDouble();
                mg.Pivote = q;
                mg.Retraso = Mathf.Abs(Mathf.Cos(a));
                mg.Col = k % 4 == 0 ? C(1f, 0.97f, 0.95f) : Color.Lerp(C(0.80f, 0.70f, 0.96f), C(0.90f, 0.82f, 1f), (float)azar.NextDouble());
                mg.Emision = 0.55f;
                mg.Torno(new List<Vector2> { new Vector2(0.02f, 0f), new Vector2(0.2f, -0.12f), new Vector2(0.16f, -largo * 0.5f), new Vector2(0.0f, -largo) }, 6, new Marco(q));
            }
            mg.Pivote = null;
            mg.Emision = 0f;
            Cerrar(o, pg, raiz);
            var bloq = Hijo(raiz, "Bloqueo", b + Vector3.up * 2f);
            bloq.gameObject.AddComponent<BoxCollider>().size = new Vector3(2f * ri, 4f, 0.6f);
            o.LuzPuntual("Luz", b + new Vector3(0f, 5.5f, 0.5f), Lila, 12f, 0f, padre: raiz);
            Hijo(raiz, "PuntoInteraccion", Suelo(ArcoGlicinas.x, ArcoGlicinas.y - 2.8f));

            // Muros bajos con seto en flor a cada lado: el arco es el único paso al prado.
            foreach (float s in new[] { -1f, 1f })
            {
                float xFin = px + 0.6f;
                while (xFin < 70f && Pisable(s * (xFin + 1f), ArcoGlicinas.y) > -2f) xFin += 1f;
                var pm = new Pieza($"Muro_Arco_{(s < 0 ? "O" : "E")}", b + new Vector3(s * px, 0f, 0f));
                Malla mm = pm[MatR.Piedra];
                Malla seto = pm[MatR.Planta];
                for (float x = px + 0.5f; x < xFin; x += 2.5f)
                {
                    float x1 = Mathf.Min(xFin, x + 2.5f);
                    Vector3 a = Suelo(s * x, ArcoGlicinas.y), c = Suelo(s * x1, ArcoGlicinas.y);
                    float y = Mathf.Min(a.y, c.y);
                    a.y = c.y = y;
                    mm.Col = Arquitectura.Marfil;
                    mm.Caja((a + c) * 0.5f + Vector3.up * 0.2f, new Vector3(Mathf.Abs(c.x - a.x) + 0.05f, 1.0f, 0.6f));
                    Arquitectura.Balaustrada(mm, a + Vector3.up * 0.7f, c + Vector3.up * 0.7f, 0.8f, 0.48f);
                    Flora.Arbusto(seto, (a + c) * 0.5f + Vector3.forward * 1.1f, 0.9f, Mathf.Repeat(x * 0.37f, 1f), true);
                }
                o.Cerrar(pm, "Arquitectura");
                Arquitectura.Barrera(o, $"Barrera_Muro_Arco_{s:0}", new Vector3(s * (px + 0.4f), b.y, ArcoGlicinas.y), new Vector3(s * (xFin + 1.5f), b.y, ArcoGlicinas.y), 3f, true);
            }
        }

        // ================================================================== el claro del reencuentro

        public static void Claro(Obra o)
        {
            Transform acert = o.Grupo("Acertijos");
            Vector3 b = Suelo(Reencuentro);
            Transform raiz = Hijo(acert, "R_Claro", b);
            o.Halo("Halo", b + Vector3.up * 0.7f, 4f, new Color(1f, 0.9f, 0.7f), padre: raiz);
            Ambiente.Particulas(raiz, "Motas", b + Vector3.up * 1.2f, new Vector3(5f, 2f, 5f), Oro, Perla, 6f, new Vector2(0.05f, 0.12f), new Vector2(5f, 8f), -0.02f, 60, Ambiente.MatParticula);
        }

        // ================================================================== cámaras

        public static void Camaras(Dictionary<string, Obra> z)
        {
            Obra z1 = z["Z1_Puente"], z3 = z["Z3_Valle"], z4 = z["Z4_Jardin"], z5 = z["Z5_Prado"];
            Vector2[] luces = { Luz1, Luz2, Luz3 };
            for (int i = 0; i < 3; i++)
            {
                float s = Mathf.Sign(luces[i].x);
                z1.Punto("Camaras", $"A0_CAM_Luz{i + 1}", new Vector3(-s * 3.2f, CotaPuente + 2.6f, luces[i].y - 9f), new Vector3(luces[i].x * 0.8f, CotaPuente + 2.2f, luces[i].y + 3f));
            }
            z1.Punto("Camaras", "A0_CAM_Portal", new Vector3(-3.5f, CotaPuente + 3f, PuenteZ1 - 20f), new Vector3(0f, CotaPuente + 6f, MundoReino.Portal.y));
            z1.Punto("Camaras", "Z1_CAM_Panorama", new Vector3(-24f, CotaPuente + 6f, -40f), new Vector3(0f, CotaPuente + 4f, 160f));
            z3.Punto("Camaras", "A1_CAM_Puente", new Vector3(-9f, CotaA1Sur + 4.2f, 627f), new Vector3(0f, CotaA1Sur + 1f, 660f));
            z3.Punto("Camaras", "A1_CAM_Soportes", new Vector3(7f, CotaA1Sur + 3.2f, 624f), new Vector3(0f, CotaA1Sur + 1f, 634f));
            z3.Punto("Camaras", "A1_CAM_Cascada", new Vector3(-6f, CotaA1Sur + 5f, 650f), new Vector3(CascadaA1.x, 24f, 672f));
            Vector2[] flores = { Flor1, Flor2, Flor3 };
            for (int i = 0; i < 3; i++)
            {
                Vector2 f = flores[i];
                Vector2 fuera = (f - new Vector2(Arbol.x, Arbol.z)).normalized;
                Vector3 cam = Suelo(f + fuera * 5.5f + new Vector2(-fuera.y, fuera.x) * 2f) + Vector3.up * 2.2f;
                z4.Punto("Camaras", $"A2_CAM_Flor{i + 1}", cam, Suelo(f) + Vector3.up * 1f);
            }
            z4.Punto("Camaras", "A2_CAM_Arbol", Suelo(Arbol.x + 20f, Arbol.z - 26f) + Vector3.up * 3f, new Vector3(Arbol.x, Arbol.y + 11f, Arbol.z));
            z4.Punto("Camaras", "A2_CAM_Arco", Suelo(ArcoGlicinas.x + 3f, ArcoGlicinas.y - 11f) + Vector3.up * 2.4f, Suelo(ArcoGlicinas) + Vector3.up * 3f);
            z5.Punto("Camaras", "R_CAM_Horizonte", Suelo(Reencuentro.x - 3f, Reencuentro.y - 6f) + Vector3.up * 1.7f, Suelo(AparicionPerrita) + Vector3.up * 1.2f);
        }
    }
}
