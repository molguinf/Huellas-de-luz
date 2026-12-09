using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.EditorTools.Ruinas
{
    public enum Pose { DePie, Sentado, Caminando, Senalando, Entregando, Recibiendo, Abrazando, MirandoAtras, Cargando, Leyendo, Nino }

    /// <summary>
    /// Habitantes de Las Ruinas del Recuerdo y personas recordadas. Mismo lenguaje que las almas de la Bahía (rostro
    /// oscuro y sencillo, ojos de luz, telas suaves), pero cada uno con una silueta propia:
    ///  - Iriel, guardián de los recuerdos: el más alto, capucha apuntada, báculo con cristal cian y aro de luz.
    ///  - Elian, constructor: ancho y firme, delantal claro, un sillar bajo el brazo y un mazo.
    ///  - Mara, del barrio: manto sobre la cabeza, inclinada hacia delante, abraza un hatillo con los objetos de su familia.
    ///  - Nerea, del acueducto: esbelta, trenza larga, ánfora al hombro, tonos de agua.
    ///  - Silas, archivista: anciano y encorvado, barba larga, anteojos de luz, un libro abierto y un estuche de pergaminos.
    /// Las figuras de los recuerdos son personas (nunca almas animales) en material espectral, en poses de escena.
    /// </summary>
    public static class Personajes
    {
        public struct Figura
        {
            public float Alto, Ancho, Encorvado;
            public Color Tela, Manto, Rostro;
            public int Capucha;   // 0 sin, 1 capucha, 2 manto sobre la cabeza, 3 gorro
            public Pose Pose;
        }

        /// <summary>Construye una figura en <paramref name="pieza"/> con el material dado (Alma o EcoFigura).</summary>
        public static void Construir(Pieza pieza, Mat mat, Vector3 pies, Vector3 mira, Figura f, System.Action<Malla, Marco, Figura> accesorio = null)
        {
            Malla v = pieza[mat];
            mira.y = 0f;
            Quaternion giro = Quaternion.LookRotation(mira.sqrMagnitude > 1e-4f ? mira.normalized : Vector3.forward);
            var m = new Marco(pies, giro);
            float h = f.Alto, w = f.Ancho;
            bool sentado = f.Pose == Pose.Sentado;
            float inclina = f.Encorvado + (f.Pose == Pose.Caminando ? 0.06f : 0f) + (f.Pose == Pose.Leyendo ? 0.08f : 0f);

            // Cuerpo: túnica de campana con pliegues que se mecen.
            v.Col = f.Tela;
            v.Balanceo = 0.35f;
            if (sentado)
            {
                // Sentado sobre un poyo: las rodillas hacia delante.
                v.Torno(m.P(0, 0, 0), new[] { new Vector2(w * 1.1f, 0f), new Vector2(w * 1.0f, h * 0.22f), new Vector2(w * 0.75f, h * 0.42f), new Vector2(w * 0.45f, h * 0.52f) }, 12, 0f,
                    (a, y) => 1f + 0.05f * Mathf.Sin(a * 6f + y * 4f), false, new Marco(m.P(0, 0, 0.05f), giro));
                v.Caja(m, new Vector3(0f, h * 0.24f, w * 0.75f), new Vector3(w * 1.5f, w * 0.5f, w * 1.3f));
            }
            else
            {
                var perfil = new[]
                {
                    new Vector2(w * 1.05f, 0f), new Vector2(w * 0.95f, h * 0.2f), new Vector2(w * 0.78f, h * 0.45f),
                    new Vector2(w * 0.64f, h * 0.6f), new Vector2(w * 0.74f, h * 0.71f), new Vector2(w * 0.42f, h * 0.8f),
                };
                var cuerpo = new Marco(m.P(0, 0, 0), giro * Quaternion.Euler(inclina * 25f, 0f, 0f));
                v.Torno(Vector3.zero, perfil, 14, 0f, (a, y) => 1f + 0.06f * Mathf.Sin(a * 7f + y * 3f), false, cuerpo);
            }
            v.Balanceo = 0f;
            float yPecho = sentado ? h * 0.5f : h * 0.72f;
            float yCabeza = sentado ? h * 0.66f : h * 0.88f;
            Vector3 avance = Vector3.forward * inclina * h * 0.45f;
            Vector3 pecho = new Vector3(0, yPecho, 0) + avance * 0.6f;
            Vector3 cabeza = new Vector3(0, yCabeza, 0) + avance;
            if (f.Pose == Pose.MirandoAtras)
                cabeza += Vector3.back * 0.02f;

            // Hombros y manto.
            v.Col = f.Manto;
            v.Balanceo = 0.15f;
            v.Torno(Vector3.zero, new[] { new Vector2(w * 0.1f, h * 0.12f), new Vector2(w * 0.82f, h * 0.05f), new Vector2(w * 0.95f, -h * 0.05f), new Vector2(w * 0.72f, -h * 0.3f) }, 12, 0f,
                null, false, new Marco(m.P(pecho - Vector3.up * h * 0.04f), giro));
            v.Balanceo = 0f;

            // Cabeza oscura con ojos de luz.
            float r = h * 0.085f;
            Quaternion giroCabeza = giro * Quaternion.Euler(0f, f.Pose == Pose.MirandoAtras ? 150f : 0f, 0f);
            var mc = new Marco(m.P(cabeza), giroCabeza);
            v.Col = f.Rostro;
            v.Torno(Vector3.zero, new[] { new Vector2(0.01f, -r), new Vector2(r * 0.8f, -r * 0.7f), new Vector2(r, 0f), new Vector2(r * 0.85f, r * 0.6f), new Vector2(0.01f, r) }, 10, 0f, null, false, mc);
            float e = v.Emision, eco = v.Eco;
            v.Emision = 1.2f;
            v.Eco = 1f;
            v.Col = new Color(0.85f, 0.95f, 1f);
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 ojo = mc.P(s * r * 0.4f, r * 0.08f, r * 0.9f);
                v.Caja(ojo, mc.X * r * 0.12f, mc.Y * r * 0.06f, mc.Z * r * 0.05f);
            }
            v.Emision = e;
            v.Eco = eco;

            // Capucha, manto sobre la cabeza o gorro.
            v.Col = f.Manto * 0.95f;
            if (f.Capucha == 1)
                v.Torno(Vector3.zero, new[] { new Vector2(r * 1.45f, -r * 0.9f), new Vector2(r * 1.35f, r * 0.3f), new Vector2(r * 1.1f, r * 1.1f), new Vector2(r * 0.4f, r * 1.9f), new Vector2(0.01f, r * 2.4f) }, 10, 0f,
                    (a, y) => Mathf.Sin(a) > 0.35f && y < r * 1.2f ? 0.55f : 1f, false, new Marco(mc.P(0, 0, -r * 0.25f), giroCabeza));
            else if (f.Capucha == 2)
            {
                v.Balanceo = 0.25f;
                v.Torno(Vector3.zero, new[] { new Vector2(r * 2.1f, -r * 3.2f), new Vector2(r * 1.7f, -r * 1.2f), new Vector2(r * 1.3f, r * 0.4f), new Vector2(r * 1.05f, r * 1.1f), new Vector2(0.01f, r * 1.35f) }, 12, 0f,
                    (a, y) => Mathf.Sin(a) > 0.45f && y > -r * 1.4f ? 0.6f : 1f, false, new Marco(mc.P(0, 0, -r * 0.2f), giroCabeza));
                v.Balanceo = 0f;
            }
            else if (f.Capucha == 3)
                v.Torno(Vector3.zero, new[] { new Vector2(r * 1.05f, r * 0.4f), new Vector2(r * 1.1f, r * 0.8f), new Vector2(r * 0.9f, r * 1.05f), new Vector2(0.01f, r * 1.1f) }, 10, 0f, null, false, mc);

            // Brazos con mangas anchas según la pose.
            v.Col = f.Tela * 0.92f;
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 hombro = pecho + new Vector3(s * w * 0.72f, -h * 0.02f, 0f);
                (Vector3 codo, Vector3 mano) = Brazo(f.Pose, s, hombro, h, w);
                v.Tubo(new[] { m.P(hombro), m.P(codo), m.P(mano) }, new[] { h * 0.045f, h * 0.05f, h * 0.075f }, 7, true);
                v.Col = f.Rostro;
                v.Torno(Vector3.zero, new[] { new Vector2(0.01f, -h * 0.03f), new Vector2(h * 0.03f, 0f), new Vector2(0.01f, h * 0.03f) }, 6, 0f, null, false, new Marco(m.P(mano + Vector3.down * h * 0.02f), giro));
                v.Col = f.Tela * 0.92f;
            }
            accesorio?.Invoke(v, m, f);
            if (mat == Mat.Alma)
                pieza.Colision.Caja(m, new Vector3(0, h * 0.5f, 0), new Vector3(w * 1.8f, h, w * 1.8f));
        }

        static (Vector3 codo, Vector3 mano) Brazo(Pose pose, int s, Vector3 hombro, float h, float w)
        {
            switch (pose)
            {
                case Pose.Senalando when s > 0:
                    return (hombro + new Vector3(s * w * 0.3f, h * 0.06f, h * 0.18f), hombro + new Vector3(s * w * 0.5f, h * 0.16f, h * 0.42f));
                case Pose.Entregando:
                case Pose.Recibiendo:
                    return (hombro + new Vector3(s * w * 0.15f, -h * 0.12f, h * 0.1f), hombro + new Vector3(s * w * 0.05f, -h * 0.1f, h * 0.3f));
                case Pose.Abrazando:
                    return (hombro + new Vector3(s * w * 0.2f, -h * 0.08f, h * 0.16f), hombro + new Vector3(-s * w * 0.55f, -h * 0.05f, h * 0.24f));
                case Pose.Cargando:
                case Pose.Leyendo:
                    return (hombro + new Vector3(s * w * 0.12f, -h * 0.16f, h * 0.08f), hombro + new Vector3(-s * w * 0.35f, -h * 0.14f, h * 0.2f));
                case Pose.Caminando:
                    return (hombro + new Vector3(s * w * 0.15f, -h * 0.17f, s * h * 0.05f), hombro + new Vector3(s * w * 0.2f, -h * 0.32f, s * h * 0.1f));
                case Pose.Sentado:
                    return (hombro + new Vector3(s * w * 0.1f, -h * 0.13f, h * 0.06f), hombro + new Vector3(s * w * 0.0f, -h * 0.16f, h * 0.22f));
                default:
                    return (hombro + new Vector3(s * w * 0.18f, -h * 0.17f, 0.02f), hombro + new Vector3(s * w * 0.14f, -h * 0.34f, h * 0.05f));
            }
        }

        // ------------------------------------------------------------------ los cinco habitantes

        public static readonly Color RostroOscuro = new Color(0.05f, 0.06f, 0.10f);

        public static Figura Iriel => new Figura
        {
            Alto = 2.05f, Ancho = 0.3f, Tela = new Color(0.24f, 0.22f, 0.45f), Manto = new Color(0.33f, 0.36f, 0.62f),
            Rostro = RostroOscuro, Capucha = 1, Pose = Pose.DePie,
        };

        public static void AccIriel(Malla v, Marco m, Figura f)
        {
            float h = f.Alto;
            v.Col = new Color(0.10f, 0.18f, 0.22f);
            Vector3 b = m.P(f.Ancho * 1.25f, 0f, 0.18f);
            v.Tubo(new[] { b, b + Vector3.up * h * 1.08f }, 0.032f, 6);
            // Cristal cian del báculo dentro de un aro.
            float e = v.Emision, eco = v.Eco;
            v.Emision = 1.5f;
            v.Eco = 1f;
            v.Col = Kit.Cian;
            Vector3 c = b + Vector3.up * h * 1.15f;
            v.Torno(Vector3.zero, new[] { new Vector2(0.01f, -0.12f), new Vector2(0.07f, 0f), new Vector2(0.01f, 0.14f) }, 6, 0f, null, false, new Marco(c, m.Rot));
            var aro = new List<Vector3>();
            for (int i = 0; i <= 16; i++)
            {
                float a = i / 16f * Mathf.PI * 2f;
                aro.Add(c + m.X * Mathf.Cos(a) * 0.18f + Vector3.up * Mathf.Sin(a) * 0.18f);
            }
            v.Tubo(aro, 0.012f, 4, false);
            // Aro de luz tras la cabeza y estola con círculos (el símbolo de A0).
            var halo = new List<Vector3>();
            Vector3 hc = m.P(0f, h * 0.9f, -0.18f);
            for (int i = 0; i <= 24; i++)
            {
                float a = i / 24f * Mathf.PI * 2f;
                halo.Add(hc + m.X * Mathf.Cos(a) * 0.32f + Vector3.up * Mathf.Sin(a) * 0.32f);
            }
            v.Emision = 0.8f;
            v.Tubo(halo, 0.014f, 4, false);
            for (int i = 0; i < 6; i++)
            {
                Vector3 q = m.P(0.06f, h * (0.66f - i * 0.1f), f.Ancho * (0.62f + i * 0.06f));
                v.Caja(q, m.X * 0.045f, Vector3.up * 0.045f, m.Z * 0.01f);
            }
            v.Emision = e;
            v.Eco = eco;
        }

        public static Figura Elian => new Figura
        {
            Alto = 1.8f, Ancho = 0.4f, Tela = new Color(0.22f, 0.30f, 0.36f), Manto = new Color(0.30f, 0.38f, 0.44f),
            Rostro = RostroOscuro, Capucha = 0, Pose = Pose.Cargando,
        };

        public static void AccElian(Malla v, Marco m, Figura f)
        {
            float h = f.Alto, w = f.Ancho;
            v.Col = new Color(0.55f, 0.56f, 0.62f);
            // Delantal de cantero.
            v.Caja(m, new Vector3(0f, h * 0.42f, w * 0.92f), new Vector3(w * 1.2f, h * 0.48f, 0.04f));
            v.Col = new Color(0.12f, 0.14f, 0.18f);
            v.Caja(m, new Vector3(0f, h * 0.6f, 0f), new Vector3(w * 1.62f, h * 0.05f, w * 1.62f));
            // Sillar tallado (con una moldura) sostenido contra el pecho.
            v.Col = Kit.PiedraClara;
            v.Caja(m, new Vector3(0f, h * 0.55f, w * 0.95f), new Vector3(0.45f, 0.3f, 0.3f));
            v.Col = Kit.PiedraLavanda;
            v.Caja(m, new Vector3(0f, h * 0.55f + 0.17f, w * 0.95f), new Vector3(0.5f, 0.05f, 0.34f));
            // Mazo colgado del cinto.
            v.Col = Kit.Madera;
            Vector3 c = m.P(w * 0.95f, h * 0.55f, 0.05f);
            v.Tubo(new[] { c, c + Vector3.down * 0.42f }, 0.022f, 5);
            v.Col = Kit.Metal;
            v.Caja(c + Vector3.down * 0.45f, m.X * 0.07f, Vector3.up * 0.06f, m.Z * 0.12f);
        }

        public static Figura Mara => new Figura
        {
            Alto = 1.64f, Ancho = 0.31f, Tela = new Color(0.20f, 0.24f, 0.42f), Manto = new Color(0.52f, 0.38f, 0.54f),
            Rostro = RostroOscuro, Capucha = 2, Pose = Pose.Cargando, Encorvado = 0.12f,
        };

        public static void AccMara(Malla v, Marco m, Figura f)
        {
            float h = f.Alto, w = f.Ancho;
            // Hatillo con los objetos de su familia, atado con una cinta clara.
            v.Col = new Color(0.42f, 0.42f, 0.55f);
            Vector3 c = m.P(0f, h * 0.5f, w * 1.05f);
            v.Torno(Vector3.zero, new[] { new Vector2(0.01f, -0.16f), new Vector2(0.2f, -0.1f), new Vector2(0.22f, 0.05f), new Vector2(0.12f, 0.16f), new Vector2(0.03f, 0.22f) }, 8, 0f,
                (a, y) => 1f + 0.12f * Mathf.Sin(a * 3f), false, new Marco(c, m.Rot));
            v.Col = new Color(0.78f, 0.74f, 0.80f);
            v.Caja(c + Vector3.up * 0.02f, m.X * 0.23f, Vector3.up * 0.02f, m.Z * 0.03f);
        }

        public static Figura Nerea => new Figura
        {
            Alto = 1.74f, Ancho = 0.27f, Tela = new Color(0.20f, 0.40f, 0.50f), Manto = new Color(0.35f, 0.55f, 0.62f),
            Rostro = RostroOscuro, Capucha = 0, Pose = Pose.DePie,
        };

        public static void AccNerea(Malla v, Marco m, Figura f)
        {
            float h = f.Alto, w = f.Ancho;
            // Ánfora sobre el hombro izquierdo.
            v.Col = new Color(0.50f, 0.58f, 0.70f);
            Vector3 c = m.P(-w * 0.95f, h * 0.83f, -0.02f);
            var marco = new Marco(c, m.Rot * Quaternion.Euler(0f, 0f, 35f));
            v.Torno(Vector3.zero, new[] { new Vector2(0.03f, -0.28f), new Vector2(0.15f, -0.2f), new Vector2(0.19f, 0f), new Vector2(0.11f, 0.2f), new Vector2(0.06f, 0.28f), new Vector2(0.09f, 0.32f) }, 10, 0f, null, false, marco);
            // Trenza larga por la espalda.
            v.Col = new Color(0.08f, 0.10f, 0.16f);
            for (int i = 0; i < 9; i++)
            {
                Vector3 q = m.P(0f, h * (0.86f - i * 0.055f), -w * 0.42f - i * 0.006f);
                v.Torno(Vector3.zero, new[] { new Vector2(0.01f, -0.04f), new Vector2(0.045f - i * 0.002f, 0f), new Vector2(0.01f, 0.04f) }, 6, 0f, null, false, new Marco(q, m.Rot));
            }
            // Cinta de agua (cian tenue) en la cintura.
            float e = v.Emision, eco = v.Eco;
            v.Emision = 0.6f;
            v.Eco = 1f;
            v.Col = Kit.Cian;
            v.Torno(m.P(0f, h * 0.6f, 0f), new[] { new Vector2(w * 0.68f, 0f), new Vector2(w * 0.7f, 0.04f) }, 14);
            v.Emision = e;
            v.Eco = eco;
        }

        public static Figura Silas => new Figura
        {
            Alto = 1.6f, Ancho = 0.33f, Tela = new Color(0.16f, 0.19f, 0.36f), Manto = new Color(0.28f, 0.27f, 0.44f),
            Rostro = RostroOscuro, Capucha = 3, Pose = Pose.Leyendo, Encorvado = 0.22f,
        };

        public static void AccSilas(Malla v, Marco m, Figura f)
        {
            float h = f.Alto, w = f.Ancho;
            Vector3 cara = m.P(0f, h * 0.86f, h * 0.15f);
            // Barba larga.
            v.Col = new Color(0.62f, 0.64f, 0.72f);
            v.Torno(Vector3.zero, new[] { new Vector2(0.09f, 0f), new Vector2(0.07f, -0.14f), new Vector2(0.01f, -0.34f) }, 8, 0f, null, false, new Marco(cara + m.Z * 0.05f - Vector3.up * 0.04f, m.Rot));
            // Anteojos de luz.
            float e = v.Emision, eco = v.Eco;
            v.Emision = 1f;
            v.Eco = 1f;
            v.Col = Kit.Cian;
            foreach (int s in new[] { -1, 1 })
            {
                var aro = new List<Vector3>();
                Vector3 c = cara + m.X * s * 0.055f + m.Z * 0.13f + Vector3.up * 0.02f;
                for (int i = 0; i <= 10; i++)
                {
                    float a = i / 10f * Mathf.PI * 2f;
                    aro.Add(c + m.X * Mathf.Cos(a) * 0.04f + Vector3.up * Mathf.Sin(a) * 0.04f);
                }
                v.Tubo(aro, 0.006f, 3, false);
            }
            v.Emision = e;
            v.Eco = eco;
            // Libro abierto en las manos.
            v.Col = Kit.Papel;
            Vector3 lb = m.P(0f, h * 0.56f, w * 1.15f);
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 centro = lb + m.X * s * 0.12f + Vector3.up * 0.03f;
                v.Caja(centro, (m.X * s * 0.95f + Vector3.up * 0.3f).normalized * 0.12f, (Vector3.up * 0.95f - m.X * s * 0.3f).normalized * 0.012f, m.Z * 0.16f);
            }
            v.Col = new Color(0.2f, 0.22f, 0.36f);
            v.Caja(lb, m.X * 0.25f, Vector3.up * 0.01f, m.Z * 0.17f);
            // Estuche de pergaminos a la espalda.
            v.Col = new Color(0.25f, 0.28f, 0.34f);
            Vector3 eb = m.P(w * 0.2f, h * 0.45f, -w * 0.9f);
            v.Torno(Vector3.zero, new[] { new Vector2(0.07f, 0f), new Vector2(0.07f, 0.6f), new Vector2(0.01f, 0.62f) }, 8, 0f, null, false, new Marco(eb, m.Rot * Quaternion.Euler(0f, 0f, -22f)));
        }

        // ------------------------------------------------------------------ personas recordadas

        public static Figura Recordado(Pose pose, float alto, int semilla)
        {
            var rng = new System.Random(semilla);
            return new Figura
            {
                Alto = alto, Ancho = alto * (0.16f + 0.03f * (float)rng.NextDouble()), Pose = pose,
                Tela = new Color(0.5f, 0.6f, 0.7f), Manto = new Color(0.62f, 0.7f, 0.8f), Rostro = new Color(0.3f, 0.36f, 0.46f),
                Capucha = rng.Next(3), Encorvado = pose == Pose.Caminando ? 0.08f : 0f,
            };
        }

        /// <summary>Objetos que acompañan a las personas recordadas (sin lógica: solo forma).</summary>
        public static void Hatillo(Malla v, Marco m, Figura f)
        {
            Vector3 c = m.P(0f, f.Alto * 0.52f, f.Ancho * 1.05f);
            v.Torno(Vector3.zero, new[] { new Vector2(0.01f, -0.14f), new Vector2(0.18f, -0.08f), new Vector2(0.2f, 0.06f), new Vector2(0.02f, 0.18f) }, 8, 0f, null, false, new Marco(c, m.Rot));
        }

        public static void FarolMano(Malla v, Marco m, Figura f)
        {
            Vector3 c = m.P(f.Ancho * 1.05f, f.Alto * 0.36f, f.Alto * 0.07f);
            v.Tubo(new[] { c + Vector3.up * 0.14f, c + Vector3.up * 0.02f }, 0.01f, 3);
            float e = v.Emision;
            v.Emision = 1.5f;
            v.Torno(Vector3.zero, new[] { new Vector2(0.01f, -0.1f), new Vector2(0.08f, -0.06f), new Vector2(0.08f, 0.06f), new Vector2(0.01f, 0.1f) }, 6, 0f, null, false, new Marco(c - Vector3.up * 0.1f, m.Rot));
            v.Emision = e;
        }

        public static void Carta(Malla v, Marco m, Figura f)
        {
            Vector3 c = m.P(0f, f.Alto * 0.6f, f.Alto * 0.22f);
            v.Caja(c, m.X * 0.11f, Vector3.up * 0.075f, m.Z * 0.006f);
        }

        public static void Taza(Malla v, Marco m, Figura f)
        {
            Vector3 c = m.P(f.Ancho * 0.2f, f.Alto * 0.42f, f.Alto * 0.16f);
            v.Torno(Vector3.zero, new[] { new Vector2(0.01f, 0f), new Vector2(0.05f, 0.005f), new Vector2(0.055f, 0.08f) }, 8, 0f, null, false, new Marco(c, m.Rot));
        }

        // ------------------------------------------------------------------ objetos del recuerdo de la perrita (Palacio)

        /// <summary>Correa enrollada en el suelo (objeto independiente, sin lógica).</summary>
        public static void Correa(Malla v, Vector3 c)
        {
            v.Col = new Color(0.62f, 0.42f, 0.58f);
            var pts = new List<Vector3>();
            for (int i = 0; i <= 60; i++)
            {
                float t = i / 60f;
                float a = t * Mathf.PI * 2f * 3.2f;
                float r = 0.12f + 0.08f * t;
                pts.Add(c + new Vector3(Mathf.Cos(a) * r, 0.015f + t * 0.012f, Mathf.Sin(a) * r));
            }
            for (int i = 1; i <= 10; i++)
                pts.Add(pts[pts.Count - 1] + new Vector3(0.045f, 0f, 0.02f * Mathf.Sin(i)));
            v.Tubo(pts, 0.012f, 4);
            v.Col = new Color(0.55f, 0.62f, 0.7f);
            Vector3 fin = pts[pts.Count - 1];
            v.Caja(fin + Vector3.right * 0.03f, Vector3.right * 0.03f, Vector3.up * 0.012f, Vector3.forward * 0.02f);
        }

        /// <summary>Manta doblada sobre un poyo de piedra.</summary>
        public static void Manta(Malla v, Vector3 c, Quaternion giro)
        {
            var m = new Marco(c, giro);
            v.Col = new Color(0.58f, 0.52f, 0.70f);
            v.Caja(m, new Vector3(0f, 0.05f, 0f), new Vector3(0.7f, 0.1f, 0.5f));
            v.Col = new Color(0.66f, 0.62f, 0.78f);
            v.Caja(m, new Vector3(0.02f, 0.12f, 0.02f), new Vector3(0.66f, 0.05f, 0.46f));
            v.Col = new Color(0.45f, 0.40f, 0.58f);
            for (int i = 0; i < 3; i++)
                v.Caja(m, new Vector3(-0.2f + i * 0.2f, 0.152f, 0f), new Vector3(0.04f, 0.01f, 0.47f));
        }

        /// <summary>Huellas de luz de una perrita caminando (marcas en el suelo, no un animal).</summary>
        public static void Huellas(Malla v, Vector3 desde, Vector3 hacia, int pasos)
        {
            Vector3 d = hacia - desde;
            d.y = 0;
            Vector3 dir = d.normalized, lado = Vector3.Cross(Vector3.up, dir);
            v.Col = new Color(0.9f, 0.9f, 0.86f);
            float e = v.Emision;
            v.Emision = 1.2f;
            for (int i = 0; i < pasos; i++)
            {
                Vector3 c = desde + d * (i / (float)Mathf.Max(pasos - 1, 1)) + lado * ((i % 2 == 0) ? 0.08f : -0.08f) + Vector3.up * 0.012f;
                Almohadilla(v, c, dir, lado, 0.045f, 0.035f);
                for (int k = -1; k <= 2; k++)
                {
                    float off = (k - 0.5f) * 0.035f;
                    Almohadilla(v, c + dir * (0.055f + Mathf.Abs(off) * -0.3f) + lado * off, dir, lado, 0.016f, 0.014f);
                }
            }
            v.Emision = e;
        }

        static void Almohadilla(Malla v, Vector3 c, Vector3 dir, Vector3 lado, float rl, float rw)
        {
            const int n = 8;
            for (int i = 0; i < n; i++)
            {
                float a0 = i / (float)n * Mathf.PI * 2f, a1 = (i + 1) / (float)n * Mathf.PI * 2f;
                Vector3 p0 = c + dir * Mathf.Cos(a0) * rl + lado * Mathf.Sin(a0) * rw;
                Vector3 p1 = c + dir * Mathf.Cos(a1) * rl + lado * Mathf.Sin(a1) * rw;
                v.Tri(c, p0, p1, Vector3.up);
            }
        }
    }
}
