using System.Collections.Generic;
using HuellasDeLuz.Jardines;
using UnityEngine;
using static HuellasDeLuz.Jardines.MundoJardines;

namespace HuellasDeLuz.EditorTools.Jardines
{
    /// <summary>
    /// Las almas de Los Jardines (todas humanas, como en los mundos anteriores: rostro oscuro y sencillo, ojos de luz,
    /// telas suaves con contorno de luz). Cada una con su silueta:
    ///  - Olmo, el jardinero: alto y algo encorvado, sombrero de ala ancha, delantal con bolsa de semillas, un bastón
    ///    con hojas. Recibe a la protagonista y la despide en el promontorio.
    ///  - Bruno, el pintor: boina, caballete y un lienzo que nunca termina, en el mirador.
    ///  - Abril: sentada en una piedra junto a la Poza seca, con una trenza larga y las rodillas recogidas.
    ///  - Celia: manto sobre la cabeza, una maceta pequeña con un brote entre las manos, frente al Árbol dormido.
    /// </summary>
    public static class Personajes
    {
        static Color C(float r, float g, float b) => Terreno.C(r, g, b);

        public struct Figura
        {
            public float Alto, Ancho, Encorvado;
            public Color Tela, Manto, Rostro;
            public int Tocado;     // 0 nada, 1 sombrero de ala, 2 manto sobre la cabeza, 3 boina, 4 trenza
            public bool Sentada;
        }

        static void Cuerpo(Malla v, Marco m, Figura f)
        {
            float h = f.Alto, w = f.Ancho;
            v.Col = f.Tela;
            v.Balanceo = 0.4f;
            if (f.Sentada)
            {
                v.Torno(new[] { new Vector2(w * 1.15f, 0f), new Vector2(w * 1.05f, h * 0.2f), new Vector2(w * 0.72f, h * 0.4f), new Vector2(w * 0.5f, h * 0.5f) }, 12,
                    new Marco(m.P(0, 0, 0), m.Rot), (a, y) => 1f + 0.05f * Mathf.Sin(a * 6f + y * 4f), false);
                // Rodillas recogidas.
                v.Bola(m.P(0, h * 0.25f, w * 0.85f), new Vector3(w * 0.8f, w * 0.45f, w * 0.6f), 4, 8, null, m.Rot);
            }
            else
            {
                var cuerpo = new Marco(m.O, m.Rot * Quaternion.Euler(f.Encorvado * 22f, 0f, 0f));
                v.Torno(new[]
                {
                    new Vector2(w * 1.05f, 0f), new Vector2(w * 0.95f, h * 0.2f), new Vector2(w * 0.78f, h * 0.45f),
                    new Vector2(w * 0.64f, h * 0.6f), new Vector2(w * 0.74f, h * 0.71f), new Vector2(w * 0.42f, h * 0.8f),
                }, 14, cuerpo, (a, y) => 1f + 0.06f * Mathf.Sin(a * 7f + y * 3f), false);
            }
            v.Balanceo = 0f;
        }

        /// <summary>Construye la figura; devuelve las posiciones (pecho, cabeza, manos izquierda y derecha) en el mundo.</summary>
        public static (Vector3 pecho, Vector3 cabeza, Vector3 manoI, Vector3 manoD) Construir(Malla v, Vector3 pies, Vector3 mira, Figura f, Vector3? manosLocal = null)
        {
            mira.y = 0f;
            Quaternion giro = Quaternion.LookRotation(mira.sqrMagnitude > 1e-4f ? mira.normalized : Vector3.forward);
            var m = new Marco(pies, giro);
            float h = f.Alto, w = f.Ancho;
            Cuerpo(v, m, f);
            float yPecho = f.Sentada ? h * 0.5f : h * 0.72f;
            float yCabeza = f.Sentada ? h * 0.66f : h * 0.88f;
            Vector3 avance = Vector3.forward * f.Encorvado * h * 0.45f;
            Vector3 pecho = new Vector3(0, yPecho, 0) + avance * 0.6f;
            Vector3 cabeza = new Vector3(0, yCabeza, 0) + avance;

            // Hombros.
            v.Col = f.Manto;
            v.Balanceo = 0.2f;
            v.Torno(new[] { new Vector2(w * 0.1f, h * 0.12f), new Vector2(w * 0.82f, h * 0.05f), new Vector2(w * 0.95f, -h * 0.05f), new Vector2(w * 0.72f, -h * 0.3f) }, 12,
                new Marco(m.P(pecho - Vector3.up * h * 0.04f), giro), null, false);
            v.Balanceo = 0f;

            // Cabeza oscura con ojos de luz.
            float r = h * 0.085f;
            var mc = new Marco(m.P(cabeza), giro);
            v.Col = f.Rostro;
            v.Torno(new[] { new Vector2(0.01f, -r), new Vector2(r * 0.8f, -r * 0.7f), new Vector2(r, 0f), new Vector2(r * 0.85f, r * 0.6f), new Vector2(0.01f, r) }, 10, mc, null, false);
            v.Emision = 1.4f;
            v.Col = new Color(1f, 0.92f, 0.72f);
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 ojo = mc.P(s * r * 0.4f, r * 0.08f, r * 0.9f);
                v.Caja(ojo, mc.X * r * 0.12f, mc.Y * r * 0.06f, mc.Z * r * 0.05f);
            }
            v.Emision = 0f;

            // Tocado.
            v.Col = f.Manto * 0.95f;
            switch (f.Tocado)
            {
                case 1:
                    v.Torno(new[] { new Vector2(r * 2.3f, r * 0.55f), new Vector2(r * 2.2f, r * 0.7f), new Vector2(r * 1.05f, r * 0.75f), new Vector2(r * 0.95f, r * 1.5f), new Vector2(0.01f, r * 1.6f) },
                        14, mc, (a, y) => 1f + (y < r * 0.8f ? 0.06f * Mathf.Sin(a * 3f) : 0f), true);
                    break;
                case 2:
                    v.Balanceo = 0.3f;
                    v.Torno(new[] { new Vector2(r * 2.1f, -r * 3.2f), new Vector2(r * 1.7f, -r * 1.2f), new Vector2(r * 1.3f, r * 0.4f), new Vector2(r * 1.05f, r * 1.1f), new Vector2(0.01f, r * 1.35f) }, 12,
                        new Marco(mc.P(0, 0, -r * 0.2f), giro), (a, y) => Mathf.Sin(a) > 0.45f && y > -r * 1.4f ? 0.6f : 1f, false);
                    v.Balanceo = 0f;
                    break;
                case 3:
                    v.Torno(new[] { new Vector2(r * 1.05f, r * 0.35f), new Vector2(r * 1.35f, r * 0.75f), new Vector2(r * 1.1f, r * 1.05f), new Vector2(0.01f, r * 1.1f) }, 12,
                        new Marco(mc.P(r * 0.15f, 0, 0), giro * Quaternion.Euler(0, 0, -10f)), null, false);
                    break;
                case 4:
                    v.Col = f.Rostro * 1.4f;
                    v.Torno(new[] { new Vector2(r * 1.05f, -r * 0.1f), new Vector2(r * 1.08f, r * 0.6f), new Vector2(r * 0.6f, r * 1.05f), new Vector2(0.01f, r * 1.1f) }, 10, mc, null, false);
                    v.Balanceo = 0.3f;
                    var trenza = new List<Vector3>();
                    var rad = new List<float>();
                    for (int k = 0; k <= 6; k++)
                    {
                        float t = k / 6f;
                        trenza.Add(mc.P(r * 0.3f * Mathf.Sin(t * 3f), -r * 0.2f - t * h * 0.32f, -r * 1.0f - t * r * 0.4f));
                        rad.Add(r * Mathf.Lerp(0.32f, 0.12f, t) * (1f + 0.2f * Mathf.Sin(t * 30f)));
                    }
                    v.Tubo(trenza, rad, 6, true);
                    v.Balanceo = 0f;
                    break;
            }

            // Brazos con mangas anchas; las manos se juntan delante salvo que se indique.
            v.Col = f.Tela * 0.92f;
            Vector3 juntas = manosLocal ?? new Vector3(0f, yPecho - h * 0.2f, w * 0.6f);
            var manos = new Vector3[2];
            int idx = 0;
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 hombro = pecho + new Vector3(s * w * 0.72f, -h * 0.02f, 0f);
                Vector3 mano = juntas + new Vector3(s * w * 0.18f, 0, 0);
                Vector3 codo = Vector3.Lerp(hombro, mano, 0.5f) + new Vector3(s * w * 0.25f, -h * 0.08f, -w * 0.1f);
                v.Balanceo = 0.15f;
                v.Tubo(new[] { m.P(hombro), m.P(codo), m.P(mano) }, new[] { h * 0.045f, h * 0.05f, h * 0.075f }, 7, true);
                v.Balanceo = 0f;
                v.Col = f.Rostro;
                v.Bola(m.P(mano + Vector3.up * 0.0f + Vector3.forward * h * 0.03f), Vector3.one * h * 0.03f, 3, 6, null);
                v.Col = f.Tela * 0.92f;
                manos[idx++] = m.P(mano + Vector3.forward * h * 0.04f);
            }
            return (m.P(pecho), m.P(cabeza), manos[0], manos[1]);
        }

        static Transform Alma(Obra o, string nombre, Vector3 pies, Vector3 mira, Figura f, System.Action<Pieza, (Vector3 pecho, Vector3 cabeza, Vector3 manoI, Vector3 manoD)> accesorios,
            Vector3? manos = null, bool activa = true)
        {
            Transform raiz = new GameObject(nombre).transform;
            raiz.SetParent(o.Grupo("Personajes"), false);
            raiz.position = pies;
            raiz.rotation = Quaternion.LookRotation(new Vector3(mira.x, 0, mira.z).normalized);
            var p = new Pieza("Figura", pies) { Estatico = false };
            Malla v = p[MatJ.Alma];
            v.Luz = 1f;
            var puntos = Construir(v, pies, mira, f, manos);
            accesorios?.Invoke(p, puntos);
            GameObject go = o.Cerrar(p, "Personajes", false);
            go.transform.SetParent(raiz, true);
            var col = raiz.gameObject.AddComponent<CapsuleCollider>();
            col.center = Vector3.up * (f.Sentada ? 0.6f : 0.9f);
            col.height = f.Sentada ? 1.2f : 1.8f;
            col.radius = 0.4f;
            // Punto donde se coloca la protagonista para hablar y la cámara del encuadre.
            Vector3 frente = new Vector3(mira.x, 0, mira.z).normalized;
            Vector3 punto = pies + frente * 1.9f;
            punto.y = Altura(punto.x, punto.z);
            var pd = new GameObject("PuntoDialogo").transform;
            pd.SetParent(raiz, false);
            pd.position = punto;
            pd.rotation = Quaternion.LookRotation(-frente);
            Vector3 lado = Vector3.Cross(Vector3.up, frente);
            var cam = new GameObject("CamaraDialogo").transform;
            cam.SetParent(raiz, false);
            cam.position = Vector3.Lerp(pies, punto, 0.5f) + lado * 3.2f + frente * 1.2f + Vector3.up * 1.7f;
            cam.rotation = Quaternion.LookRotation(Vector3.Lerp(pies, punto, 0.45f) + Vector3.up * 1.35f - cam.position);
            var pc = new GameObject("PuntoCabeza").transform;
            pc.SetParent(raiz, false);
            pc.position = puntos.cabeza;
            raiz.gameObject.SetActive(activa);
            return raiz;
        }

        public static void Construir(Dictionary<string, Obra> z)
        {
            var olmo = new Figura
            {
                Alto = 1.95f, Ancho = 0.3f, Encorvado = 0.12f, Tocado = 1,
                Tela = C(0.42f, 0.50f, 0.36f), Manto = C(0.56f, 0.48f, 0.34f), Rostro = C(0.13f, 0.12f, 0.11f),
            };
            void AccOlmo(Pieza p, (Vector3 pecho, Vector3 cabeza, Vector3 manoI, Vector3 manoD) q)
            {
                // Bastón con hojas y delantal con bolsa de semillas.
                Malla mad = p[MatJ.Madera];
                mad.Col = C(0.46f, 0.36f, 0.24f);
                Vector3 pie = new Vector3(q.manoD.x, Altura(q.manoD.x, q.manoD.z), q.manoD.z) + (q.manoD - q.pecho).normalized * 0.15f;
                mad.Tubo(new[] { pie, q.manoD, q.manoD + Vector3.up * 0.35f }, new[] { 0.035f, 0.03f, 0.025f }, 5, true);
                Malla hj = p[MatJ.Planta];
                hj.Col = C(0.40f, 0.62f, 0.26f);
                Vector3 t = q.manoD + Vector3.up * 0.35f;
                for (int k = 0; k < 4; k++)
                {
                    float a = k * 1.6f;
                    Vector3 d = new Vector3(Mathf.Cos(a), 0.6f, Mathf.Sin(a)) * 0.18f;
                    hj.TriVivo(t, t + d + Vector3.Cross(d, Vector3.up) * 0.4f, t + d * 1.8f, hj.Col, hj.Col, hj.Col * 1.2f, 0.3f, 0.6f, 0.9f);
                }
                Malla a2 = p[MatJ.Alma];
                a2.Col = C(0.62f, 0.56f, 0.44f);
                a2.Bola(q.pecho + (q.manoI - q.pecho) * 0.6f + Vector3.down * 0.35f, new Vector3(0.12f, 0.15f, 0.1f), 4, 6, null);
            }
            Obra z1 = z["Z1_Bosque"];
            Alma(z1, "Olmo", Suelo(4.2f, -30f), new Vector3(-0.6f, 0, -1f), olmo, AccOlmo, new Vector3(0.05f, 1.05f, 0.45f));
            Obra z4 = z["Z4_Corazon"];
            Alma(z4, "Olmo_Final", Suelo(3.2f, 557.5f), new Vector3(-0.5f, 0, -1f), olmo, AccOlmo, new Vector3(0.05f, 1.05f, 0.45f), false);

            var bruno = new Figura
            {
                Alto = 1.78f, Ancho = 0.3f, Encorvado = 0.05f, Tocado = 3,
                Tela = C(0.36f, 0.44f, 0.58f), Manto = C(0.62f, 0.52f, 0.36f), Rostro = C(0.12f, 0.12f, 0.13f),
            };
            Vector3 pb = Suelo(42.5f, 159.5f);
            Alma(z["Z2_Sendero"], "Bruno", pb, new Vector3(1f, 0, 0.15f), bruno, (p, q) =>
            {
                // Caballete con un lienzo a medio pintar (manchas de verdes, oro y turquesa).
                Malla mad = p[MatJ.Madera];
                mad.Col = C(0.52f, 0.42f, 0.30f);
                Vector3 c = pb + new Vector3(1.0f, 0, 0.55f);
                c.y = Altura(c.x, c.z);
                Vector3 d = new Vector3(1f, 0, 0.15f).normalized, l = Vector3.Cross(Vector3.up, d);
                mad.Tubo(new[] { c - l * 0.4f - d * 0.15f, c + Vector3.up * 1.7f }, new[] { 0.025f, 0.02f }, 4, true);
                mad.Tubo(new[] { c + l * 0.4f - d * 0.15f, c + Vector3.up * 1.7f }, new[] { 0.025f, 0.02f }, 4, true);
                mad.Tubo(new[] { c + d * 0.5f, c + Vector3.up * 1.6f }, new[] { 0.02f, 0.02f }, 4, true);
                Malla lienzo = p[MatJ.Alma];
                Vector3 b0 = c + Vector3.up * 0.95f - d * 0.08f;
                float wl = 0.5f, hl = 0.38f;
                Color[] manchas = { C(0.94f, 0.92f, 0.86f), C(0.40f, 0.62f, 0.32f), C(0.30f, 0.50f, 0.30f), C(0.98f, 0.85f, 0.55f), C(0.55f, 0.85f, 0.80f) };
                for (int i = 0; i < 4; i++)
                    for (int k = 0; k < 3; k++)
                    {
                        lienzo.Col = i >= 3 ? manchas[0] : manchas[(i + k * 2) % manchas.Length];
                        lienzo.Emision = 0.15f;
                        Vector3 a = b0 + l * (-wl + i * wl * 0.5f) + Vector3.up * (k * hl * 0.66f);
                        lienzo.Quad(a, a + l * wl * 0.5f, a + l * wl * 0.5f + Vector3.up * hl * 0.66f, a + Vector3.up * hl * 0.66f, -d);
                    }
                lienzo.Emision = 0f;
                // Pincel en la mano.
                mad.Tubo(new[] { q.manoD, q.manoD + Vector3.up * 0.1f + d * 0.22f }, new[] { 0.012f, 0.01f }, 4, true);
            }, new Vector3(0.1f, 1.1f, 0.5f));

            var abril = new Figura
            {
                Alto = 1.68f, Ancho = 0.27f, Encorvado = 0.1f, Tocado = 4, Sentada = true,
                Tela = C(0.56f, 0.76f, 0.74f), Manto = C(0.88f, 0.88f, 0.84f), Rostro = C(0.12f, 0.12f, 0.13f),
            };
            Vector3 pa = new Vector3(-8.5f, 0f, 363.2f);
            pa.y = Altura(pa.x, pa.z) + 0.45f;
            Alma(z["Z3_Canon"], "Abril", pa, new Vector3(0.25f, 0, 1f), abril, (p, q) =>
            {
                Malla roca = p[MatJ.Roca];
                roca.Col = C(0.52f, 0.53f, 0.48f);
                roca.Bola(pa + Vector3.down * 0.25f, new Vector3(0.75f, 0.45f, 0.65f), 4, 7, null);
            }, new Vector3(0f, 0.55f, 0.55f));

            var celia = new Figura
            {
                Alto = 1.72f, Ancho = 0.29f, Encorvado = 0.04f, Tocado = 2,
                Tela = C(0.66f, 0.60f, 0.78f), Manto = C(0.86f, 0.82f, 0.90f), Rostro = C(0.12f, 0.11f, 0.13f),
            };
            Vector3 pcel = Suelo(6.8f, 477.5f);
            Alma(z4, "Celia", pcel, new Vector3(-0.4f, 0, 1f), celia, (p, q) =>
            {
                // Maceta pequeña con un brote, sostenida con las dos manos.
                Vector3 m = (q.manoI + q.manoD) * 0.5f;
                Malla mad = p[MatJ.Madera];
                mad.Col = C(0.62f, 0.44f, 0.34f);
                mad.Torno(new[] { new Vector2(0.07f, -0.1f), new Vector2(0.1f, 0.06f), new Vector2(0.11f, 0.08f), new Vector2(0.01f, 0.06f) }, 10, new Marco(m), null, false);
                Malla b = p[MatJ.Flor];
                b.Col = C(0.45f, 0.70f, 0.30f);
                b.Emision = 0.4f;
                b.Tubo(new[] { m + Vector3.up * 0.06f, m + Vector3.up * 0.2f }, new[] { 0.01f, 0.008f }, 4, false);
                b.TriVivo(m + Vector3.up * 0.18f, m + new Vector3(0.07f, 0.24f, 0), m + new Vector3(0.02f, 0.27f, 0.03f), b.Col, b.Col, b.Col, 0, 0.2f, 0.2f);
                b.TriVivo(m + Vector3.up * 0.18f, m + new Vector3(-0.07f, 0.23f, 0.01f), m + new Vector3(-0.02f, 0.27f, -0.02f), b.Col, b.Col, b.Col, 0, 0.2f, 0.2f);
                b.Emision = 0f;
            }, new Vector3(0f, 1.0f, 0.4f));
        }
    }
}
