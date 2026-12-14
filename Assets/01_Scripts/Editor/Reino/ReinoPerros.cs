using System.Collections.Generic;
using HuellasDeLuz.Reino;
using UnityEngine;
using static HuellasDeLuz.Reino.MundoReino;

namespace HuellasDeLuz.EditorTools.Reino
{
    /// <summary>
    /// Los perritos del Reino, modelados por piezas (cuerpo, cabeza, orejas, cola y cuatro patas) con los pivotes que
    /// anima <see cref="PerritoReino"/>: patas que giran en la cadera, cabeza en el cuello, orejas en su base, cola en su
    /// raíz. Estilo suave y estilizado (esferas blandas con contorno de luz), no realista. La perrita es un modelo
    /// PROVISIONAL construido con los rasgos aprobados (pequeña, pelaje semidorado, orejas caídas, mirada tierna): el
    /// modelo de la intro no existe en Unity; cuando llegue, sustituye a este con la misma jerarquía de nombres.
    /// </summary>
    public static class Perros
    {
        static Color C(float r, float g, float b) => Terreno.C(r, g, b);

        public enum Orejas { Caidas, Tiesas, Semi }
        public enum Cola { Plumosa, Enroscada, Larga, Corta }

        public class Raza
        {
            public string Nombre;
            public float Tam = 1f, Patas = 1f, Largo = 1f, Pelo = 1f, Cabeza = 1f, Hocico = 1f;
            public Color Base, Acento, Silla, Orejas_, Nariz = new Color(0.12f, 0.09f, 0.08f);
            public bool ConSilla, AcentoPecho = true, AcentoPatas, AcentoHocico = true;
            public Orejas TipoOreja = Orejas.Caidas;
            public Cola TipoCola = Cola.Plumosa;
        }

        // ---------------------------------------------------------------- catálogo (colores en sRGB; se pasan a lineal)

        static Raza R(string n, float tam, Color b, Color a, Orejas o, Cola c, float patas = 1f, float largo = 1f, float pelo = 1f,
            float cabeza = 1f, float hocico = 1f, Color? silla = null, Color? orejas = null, bool patasClaras = false)
        {
            var r = new Raza
            {
                Nombre = n, Tam = tam, Base = b, Acento = a, TipoOreja = o, TipoCola = c, Patas = patas, Largo = largo, Pelo = pelo,
                Cabeza = cabeza, Hocico = hocico, ConSilla = silla.HasValue, Silla = silla ?? b, Orejas_ = orejas ?? b, AcentoPatas = patasClaras,
            };
            return r;
        }

        static readonly Color Dorado = new Color(0.90f, 0.70f, 0.40f), Crema = new Color(0.98f, 0.92f, 0.80f), Blanco = new Color(0.97f, 0.96f, 0.94f);
        static readonly Color Negro = new Color(0.16f, 0.14f, 0.14f), Chocolate = new Color(0.42f, 0.28f, 0.20f), Canela = new Color(0.82f, 0.52f, 0.30f);
        static readonly Color Gris = new Color(0.62f, 0.62f, 0.66f), Rojizo = new Color(0.86f, 0.50f, 0.26f), Albaricoque = new Color(0.96f, 0.78f, 0.58f);
        static readonly Color Fuego = new Color(0.72f, 0.40f, 0.22f), Plata = new Color(0.78f, 0.78f, 0.80f), Arena = new Color(0.86f, 0.74f, 0.56f);

        public static readonly Raza[] Razas =
        {
            R("Dorado", 1.15f, Dorado, Crema, Orejas.Caidas, Cola.Plumosa, pelo: 1.1f),
            R("Nube", 1.1f, Blanco, Blanco, Orejas.Tiesas, Cola.Enroscada, pelo: 1.25f),
            R("Pastor", 1.0f, Negro, Blanco, Orejas.Semi, Cola.Plumosa, pelo: 1.05f, patasClaras: true),
            R("Galletita", 0.72f, Rojizo, Blanco, Orejas.Tiesas, Cola.Corta, patas: 0.5f, largo: 1.15f, patasClaras: true),
            R("Rastreador", 0.85f, Blanco, Blanco, Orejas.Caidas, Cola.Larga, silla: Negro, orejas: Canela, hocico: 1.1f),
            R("Salchicha", 0.7f, Chocolate, Fuego, Orejas.Caidas, Cola.Larga, patas: 0.42f, largo: 1.45f, hocico: 1.2f),
            R("Rizos", 0.8f, Albaricoque, Albaricoque, Orejas.Caidas, Cola.Corta, pelo: 1.3f),
            R("Lobito", 1.1f, Gris, Blanco, Orejas.Tiesas, Cola.Enroscada, pelo: 1.1f, silla: new Color(0.42f, 0.42f, 0.46f)),
            R("Carlitos", 0.65f, Arena, Arena, Orejas.Semi, Cola.Enroscada, hocico: 0.45f, cabeza: 1.15f, orejas: Negro),
            R("Sombra", 1.1f, Negro, Negro, Orejas.Caidas, Cola.Larga),
            R("Cacao", 1.1f, Chocolate, Chocolate, Orejas.Caidas, Cola.Larga),
            R("Zorrito", 0.85f, Rojizo, Crema, Orejas.Tiesas, Cola.Enroscada),
            R("Montaña", 1.25f, Negro, Blanco, Orejas.Caidas, Cola.Plumosa, pelo: 1.2f, silla: Negro, patasClaras: true),
            R("Plata", 1.1f, Plata, Plata, Orejas.Caidas, Cola.Larga, hocico: 1.15f),
            R("Miel", 0.75f, Crema, Blanco, Orejas.Caidas, Cola.Plumosa, cabeza: 1.15f),
            R("Canela", 0.9f, Canela, Crema, Orejas.Semi, Cola.Plumosa),
        };

        /// <summary>La perrita: pequeña, de pelaje semidorado (color de golden, no golden adulto), orejas caídas, cara tierna.</summary>
        public static readonly Raza Perrita = new Raza
        {
            Nombre = "Perrita", Tam = 0.66f, Patas = 0.95f, Largo = 0.86f, Pelo = 1.12f, Cabeza = 1.28f, Hocico = 0.72f,
            Base = new Color(0.95f, 0.78f, 0.52f), Acento = new Color(1f, 0.93f, 0.80f), Orejas_ = new Color(0.86f, 0.62f, 0.36f),
            TipoOreja = Orejas.Caidas, TipoCola = Cola.Plumosa, AcentoPatas = true,
        };

        // ---------------------------------------------------------------- un perro

        static Malla Parte(Pieza p) => p[MatR.Pelaje];

        /// <summary>Construye un perro mirando a +z con los pies en el origen del mundo, y lo coloca en <paramref name="pie"/>.</summary>
        public static PerritoReino Construir(Obra o, string grupo, string nombre, Raza r, Vector3 pie, float giroY, int semilla)
        {
            float t = r.Tam;
            float L = 0.34f * t * r.Patas;
            float rb = 0.15f * t * r.Pelo;
            float lb = 0.27f * t * r.Largo;
            float H = L + rb * 0.75f;
            float hr = 0.12f * t * r.Cabeza * (r.Pelo > 1.15f ? 1.08f : 1f);
            Color baseC = r.Base.linear, acento = r.Acento.linear, silla = r.Silla.linear, orejaC = r.Orejas_.linear, nariz = r.Nariz.linear;

            var raiz = new GameObject(nombre).transform;
            raiz.SetParent(o.Grupo(grupo), false);

            GameObject Cerrar(Pieza p, Transform padre)
            {
                GameObject go = o.Cerrar(p, grupo, false);
                go.transform.SetParent(padre, true);
                return go;
            }

            // Cuerpo: tronco, pecho, grupa; vientre y pecho claros; silla oscura si la tiene.
            var pc = new Pieza("Cuerpo", new Vector3(0f, H, 0f), Quaternion.identity, semilla) { Estatico = false };
            Malla m = Parte(pc);
            m.Col = baseC;
            m.Bola(new Vector3(0, H, 0), new Vector3(rb, rb * 1.02f, lb), 6, 10);
            m.Bola(new Vector3(0, H + rb * 0.05f, lb * 0.62f), new Vector3(rb * 1.02f, rb * 1.08f, rb * 1.0f), 6, 10);
            m.Bola(new Vector3(0, H + rb * 0.05f, -lb * 0.7f), new Vector3(rb * 0.98f, rb * 1.0f, rb * 0.95f), 6, 10);
            if (r.AcentoPecho)
            {
                m.Col = acento;
                m.Bola(new Vector3(0, H - rb * 0.25f, lb * 0.86f), new Vector3(rb * 0.72f, rb * 0.8f, rb * 0.55f), 5, 8);
                m.Bola(new Vector3(0, H - rb * 0.52f, lb * 0.1f), new Vector3(rb * 0.68f, rb * 0.5f, lb * 0.75f), 5, 8);
            }
            if (r.ConSilla)
            {
                m.Col = silla;
                m.Bola(new Vector3(0, H + rb * 0.32f, -lb * 0.1f), new Vector3(rb * 0.93f, rb * 0.72f, lb * 0.82f), 5, 8);
            }
            Transform cuerpo = Cerrar(pc, raiz).transform;

            // Patas: pivote en hombro/cadera, bajan hasta el suelo; la trasera con corvejón.
            var patas = new (string n, float x, float z, bool del)[]
            {
                ("Pata_DI", -1f, lb * 0.66f, true), ("Pata_DD", 1f, lb * 0.66f, true), ("Pata_TI", -1f, -lb * 0.7f, false), ("Pata_TD", 1f, -lb * 0.7f, false),
            };
            foreach (var pt in patas)
            {
                Vector3 piv = new Vector3(pt.x * rb * 0.55f, H - rb * 0.25f, pt.z);
                var pp = new Pieza(pt.n, piv, Quaternion.identity, semilla + pt.n.GetHashCode()) { Estatico = false };
                Malla mp = Parte(pp);
                mp.Col = baseC;
                float g = 0.058f * t * Mathf.Lerp(1f, r.Pelo, 0.5f);
                var pts = pt.del
                    ? new List<Vector3> { piv + Vector3.up * 0.04f, new Vector3(piv.x, L * 0.5f, piv.z + 0.01f * t), new Vector3(piv.x, 0.05f * t, piv.z + 0.015f * t) }
                    : new List<Vector3> { piv + Vector3.up * 0.04f, new Vector3(piv.x, L * 0.55f, piv.z + 0.05f * t), new Vector3(piv.x, L * 0.28f, piv.z - 0.04f * t), new Vector3(piv.x, 0.05f * t, piv.z - 0.01f * t) };
                var rad = new List<float>();
                for (int i = 0; i < pts.Count; i++) rad.Add(g * Mathf.Lerp(1.45f, 0.78f, i / (float)(pts.Count - 1)));
                mp.Tubo(pts, rad, 7, true);
                if (!pt.del) mp.Bola(piv + new Vector3(0, -0.02f, -0.01f), new Vector3(g * 1.9f, g * 2.3f, g * 2.1f), 5, 8);
                mp.Col = r.AcentoPatas ? acento : baseC;
                mp.Bola(new Vector3(piv.x, 0.045f * t, pts[pts.Count - 1].z + 0.025f * t), new Vector3(g * 1.15f, g * 0.8f, g * 1.5f), 4, 8);
                Cerrar(pp, cuerpo);
            }

            // Cabeza: pivote en el cuello; cráneo redondo, hocico, nariz, ojos grandes y tiernos.
            Vector3 cuello = new Vector3(0f, H + rb * 0.55f, lb * 0.85f);
            var ph = new Pieza("Cabeza", cuello, Quaternion.identity, semilla + 7) { Estatico = false };
            Malla mh = Parte(ph);
            Vector3 cc = cuello + new Vector3(0f, hr * 0.95f, hr * 0.7f);
            mh.Col = baseC;
            mh.Tubo(new List<Vector3> { cuello + new Vector3(0, -rb * 0.35f, -rb * 0.3f), Vector3.Lerp(cuello, cc, 0.5f) }, new List<float> { rb * 0.78f, hr * 0.8f }, 8, false);
            mh.Bola(cc, new Vector3(hr * 1.0f, hr * 0.95f, hr * 0.98f), 7, 12);
            Vector3 hocico = cc + new Vector3(0f, -hr * 0.3f, hr * (0.72f + 0.25f * r.Hocico));
            mh.Col = r.AcentoHocico ? Color.Lerp(baseC, acento, 0.7f) : baseC;
            mh.Bola(hocico, new Vector3(hr * 0.5f, hr * 0.42f, hr * 0.5f * Mathf.Max(0.55f, r.Hocico)), 5, 9);
            mh.Col = nariz;
            mh.Bola(hocico + new Vector3(0f, hr * 0.2f, hr * 0.48f * Mathf.Max(0.55f, r.Hocico)), new Vector3(hr * 0.15f, hr * 0.11f, hr * 0.1f), 4, 6);
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 ojo = cc + new Vector3(s * hr * 0.4f, hr * 0.1f, hr * 0.82f);
                mh.Col = C(0.13f, 0.09f, 0.07f);
                mh.Bola(ojo, Vector3.one * hr * 0.16f, 4, 8);
                mh.Col = Color.white;
                mh.Emision = 1.2f;
                mh.Bola(ojo + new Vector3(s * hr * 0.03f + hr * 0.04f, hr * 0.06f, hr * 0.13f), Vector3.one * hr * 0.045f, 3, 5);
                mh.Emision = 0f;
            }
            Transform cabeza = Cerrar(ph, cuerpo).transform;

            // Orejas (giradas 180°: así vuelan hacia atrás al correr).
            foreach (var (nombreOreja, s) in new[] { ("Oreja_I", -1f), ("Oreja_D", 1f) })
            {
                // Las caídas nacen en lo alto del lateral del cráneo y cuelgan por fuera de él (antes quedaban casi
                // enteras dentro de la cabeza); las demás, donde estaban.
                Vector3 piv = r.TipoOreja == Orejas.Caidas
                    ? cc + new Vector3(s * hr * 0.74f, hr * 0.5f, -hr * 0.1f)
                    : cc + new Vector3(s * hr * 0.6f, hr * 0.55f, -hr * 0.08f);
                var po = new Pieza(nombreOreja, piv, Quaternion.Euler(0f, 180f, 0f), semilla + (int)(s * 31)) { Estatico = false };
                Malla mo = Parte(po);
                mo.Col = orejaC;
                switch (r.TipoOreja)
                {
                    case Orejas.Caidas:
                        // Solapa blanda y algo más ancha abajo, pegada al cráneo por arriba y separada abajo.
                        mo.Bola(piv + new Vector3(s * hr * 0.26f, -hr * 0.5f, hr * 0.02f), new Vector3(hr * 0.13f, hr * 0.56f, hr * 0.4f), 5, 8,
                            d => d.y < 0f ? 1f + (-d.y) * 0.25f : 1f - d.y * 0.2f, Quaternion.Euler(0f, 0f, s * 10f));
                        break;
                    case Orejas.Tiesas:
                        mo.Bola(piv + new Vector3(s * hr * 0.05f, hr * 0.32f, 0f), new Vector3(hr * 0.12f, hr * 0.46f, hr * 0.26f), 5, 8,
                            d => d.y > 0.3f ? 1f - (d.y - 0.3f) * 0.9f : 1f, Quaternion.Euler(0f, 0f, -s * 14f));
                        break;
                    default:
                        mo.Bola(piv + new Vector3(s * hr * 0.08f, hr * 0.18f, hr * 0.08f), new Vector3(hr * 0.12f, hr * 0.32f, hr * 0.26f), 5, 8,
                            null, Quaternion.Euler(28f, 0f, -s * 22f));
                        break;
                }
                Cerrar(po, cabeza);
            }

            // Cola (girada 180°: el giro positivo la alza).
            Vector3 raizCola = new Vector3(0f, H + rb * 0.45f, -lb * 0.95f - rb * 0.2f);
            var pcola = new Pieza("Cola", raizCola, Quaternion.Euler(0f, 180f, 0f), semilla + 99) { Estatico = false };
            Malla mc = Parte(pcola);
            mc.Col = r.TipoCola == Cola.Plumosa ? Color.Lerp(baseC, acento, 0.25f) : baseC;
            var cpts = new List<Vector3>();
            var crad = new List<float>();
            float largoCola = t * (r.TipoCola == Cola.Corta ? 0.12f : r.TipoCola == Cola.Enroscada ? 0.3f : 0.36f);
            float grosor = t * (r.TipoCola == Cola.Plumosa ? 0.055f * r.Pelo : 0.035f);
            for (int i = 0; i <= 6; i++)
            {
                float k = i / 6f;
                Vector3 q;
                if (r.TipoCola == Cola.Enroscada)
                {
                    float a = k * Mathf.PI * 1.15f;
                    q = raizCola + new Vector3(0f, Mathf.Sin(a) * largoCola * 0.55f, -Mathf.Sin(a * 0.5f) * largoCola * 0.35f + (1f - Mathf.Cos(a)) * largoCola * 0.18f);
                }
                else
                    q = raizCola + new Vector3(0f, largoCola * (0.35f * k - 0.15f * k * k), -largoCola * k);
                cpts.Add(q);
                crad.Add(grosor * (r.TipoCola == Cola.Plumosa ? Mathf.Sin(Mathf.PI * Mathf.Lerp(0.3f, 0.95f, k)) * 1.2f + 0.2f : Mathf.Lerp(1f, 0.45f, k)));
            }
            mc.Tubo(cpts, crad, 7, true);
            Cerrar(pcola, cuerpo);

            // Componente y colocación.
            var perro = raiz.gameObject.AddComponent<PerritoReino>();
            perro.tamano = t;
            perro.semilla = semilla;
            perro.orejasCaidas = r.TipoOreja == Orejas.Caidas;
            raiz.SetPositionAndRotation(pie, Quaternion.Euler(0f, giroY, 0f));
            return perro;
        }

        // ---------------------------------------------------------------- manadas

        static PerritoReino Uno(Obra o, string nombre, Raza r, Vector2 p, float giro, int semilla, PerritoReino.Modo modo, float radio, Vector2 centro, float curiosidad = 0.5f)
        {
            PerritoReino d = Construir(o, "Personajes", nombre, r, Suelo(p), giro, semilla);
            d.modo = modo;
            d.radio = radio;
            d.centro = Suelo(centro);
            d.curiosidad = curiosidad;
            return d;
        }

        static void Pareja(PerritoReino a, PerritoReino b) { a.companero = b; b.companero = a; }

        public static void Construir(Dictionary<string, Obra> z)
        {
            var R0 = Razas;
            // Praderas: un grupo que juega junto al camino, al pie del puente.
            Obra o = z["Z2_Praderas"];
            var c1 = new Vector2(-24f, 302f);
            Pareja(Uno(o, "Perro_Dorado", R0[0], c1 + new Vector2(-2, 1), 40, 11, PerritoReino.Modo.Juego, 9f, c1, 0.8f),
                   Uno(o, "Perro_Galletita", R0[3], c1 + new Vector2(2, -1), 220, 12, PerritoReino.Modo.Juego, 9f, c1, 0.9f));
            Uno(o, "Perro_Rastreador", R0[4], c1 + new Vector2(7, 6), 120, 13, PerritoReino.Modo.Olfateo, 12f, c1, 0.4f);
            Uno(o, "Perro_Nube", R0[1], c1 + new Vector2(-8, -6), 300, 14, PerritoReino.Modo.Siesta, 3f, c1 + new Vector2(-8, -6), 0.3f);
            Uno(o, "Perro_Miel", R0[14], c1 + new Vector2(3, 9), 10, 15, PerritoReino.Modo.Paseo, 14f, c1, 0.9f);
            // Colina oeste, junto al cenador: siesta al sol.
            var c2 = new Vector2(ColinaOeste.x + 6f, ColinaOeste.y + 2f);
            Uno(o, "Perro_Montana", R0[12], c2 + new Vector2(2, -3), 200, 21, PerritoReino.Modo.Siesta, 2f, c2 + new Vector2(2, -3), 0.3f);
            Uno(o, "Perro_Sombra", R0[9], c2 + new Vector2(-1, 4), 80, 22, PerritoReino.Modo.Siesta, 2f, c2 + new Vector2(-1, 4), 0.4f);
            Uno(o, "Perro_Canela", R0[15], c2 + new Vector2(5, 3), 150, 23, PerritoReino.Modo.Paseo, 10f, c2, 0.7f);
            // Colina este.
            var c3 = new Vector2(ColinaEste.x - 8f, ColinaEste.y);
            Pareja(Uno(o, "Perro_Lobito", R0[7], c3 + new Vector2(-2, 2), 30, 31, PerritoReino.Modo.Juego, 10f, c3, 0.6f),
                   Uno(o, "Perro_Zorrito", R0[11], c3 + new Vector2(2, -2), 210, 32, PerritoReino.Modo.Juego, 10f, c3, 0.7f));
            Uno(o, "Perro_Plata", R0[13], c3 + new Vector2(6, 5), 260, 33, PerritoReino.Modo.Olfateo, 12f, c3, 0.5f);
            // Praderas del norte, junto al arroyo.
            var c4 = new Vector2(24f, 448f);
            Uno(o, "Perro_Cacao", R0[10], c4, 180, 41, PerritoReino.Modo.Paseo, 14f, c4, 0.6f);
            Uno(o, "Perro_Carlitos", R0[8], c4 + new Vector2(-5, 3), 90, 42, PerritoReino.Modo.Paseo, 8f, c4, 1f);

            // Valle: perros junto al río y uno que duerme a la sombra del templete.
            o = z["Z3_Valle"];
            var c5 = new Vector2(6f, 566f);
            Pareja(Uno(o, "Perro_Pastor", R0[2], c5 + new Vector2(-2, 0), 0, 51, PerritoReino.Modo.Juego, 11f, c5, 0.7f),
                   Uno(o, "Perro_Rizos", R0[6], c5 + new Vector2(2, 2), 180, 52, PerritoReino.Modo.Juego, 11f, c5, 0.8f));
            Uno(o, "Perro_Salchicha", R0[5], new Vector2(4f, 600f), 200, 53, PerritoReino.Modo.Olfateo, 9f, new Vector2(4f, 600f), 0.9f);
            Uno(o, "Perro_Dorado2", R0[0], new Vector2(20f, 566f), 250, 54, PerritoReino.Modo.Siesta, 2f, new Vector2(20f, 566f), 0.5f);
            Uno(o, "Perro_Nube2", R0[1], new Vector2(-2f, 520f), 20, 55, PerritoReino.Modo.Paseo, 14f, new Vector2(-2f, 520f), 0.6f);

            // La perrita del reencuentro: inactiva hasta la secuencia final, en modo guion.
            Obra z5 = z["Z5_Prado"];
            PerritoReino perrita = Construir(z5, "Personajes", "Perrita", Perrita, Suelo(AparicionPerrita), 180f, 7);
            perrita.modo = PerritoReino.Modo.Guion;
            perrita.curiosidad = 1f;
            perrita.gameObject.SetActive(false);
        }
    }
}
