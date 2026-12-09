using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.EditorTools.Ruinas
{
    /// <summary>
    /// Símbolos del mundo 3 como trazos (polilíneas en el cuadrado [-1, 1]², y hacia arriba). Los mismos trazos sirven
    /// para tallarlos en piedra, encenderlos en las anclas y dibujar los iconos del Cuaderno y del mapa.
    /// Identificadores: circulo, taza, carta, farol, gota, cuenco, cuenco2, hoja, nube, puerta, casa_vacia, puente, pagina,
    /// desague, y los dígitos 0-9 (para las esferas de los relojes).
    /// </summary>
    public static class RuinasSimbolos
    {
        public static readonly string[] Todos =
        {
            "circulo", "taza", "carta", "farol", "gota", "cuenco", "cuenco2", "hoja", "nube", "puerta", "casa_vacia", "puente", "pagina", "desague",
        };

        static List<Vector2> Arco(Vector2 c, float r, float a0, float a1, int n)
        {
            var l = new List<Vector2>();
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.Lerp(a0, a1, i / (float)n) * Mathf.Deg2Rad;
                l.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
            }
            return l;
        }

        static List<Vector2> Elipse(Vector2 c, float rx, float ry, float a0, float a1, int n)
        {
            var l = new List<Vector2>();
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.Lerp(a0, a1, i / (float)n) * Mathf.Deg2Rad;
                l.Add(c + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry));
            }
            return l;
        }

        static List<Vector2> L(params float[] xy)
        {
            var l = new List<Vector2>();
            for (int i = 0; i + 1 < xy.Length; i += 2)
                l.Add(new Vector2(xy[i], xy[i + 1]));
            return l;
        }

        static List<Vector2> Gota(Vector2 c, float s)
        {
            var l = new List<Vector2> { c + new Vector2(0, 1f) * s };
            foreach (Vector2 p in Arco(c + new Vector2(0, -0.25f) * s, 0.55f * s, 150f, 390f, 14))
                l.Add(p);
            l.Add(c + new Vector2(0, 1f) * s);
            return l;
        }

        public static List<List<Vector2>> Trazos(string id)
        {
            var t = new List<List<Vector2>>();
            switch (id)
            {
                case "circulo":
                    t.Add(Arco(Vector2.zero, 0.85f, 0, 360, 28));
                    t.Add(Arco(Vector2.zero, 0.42f, 0, 360, 18));
                    break;
                case "taza":
                    var cuerpo = L(-0.62f, 0.35f, -0.55f, -0.2f);
                    cuerpo.AddRange(Elipse(new Vector2(0f, -0.2f), 0.55f, 0.42f, 180f, 360f, 10));
                    cuerpo.Add(new Vector2(0.62f, 0.35f));
                    t.Add(cuerpo);
                    t.Add(L(-0.62f, 0.35f, 0.62f, 0.35f));
                    t.Add(Elipse(new Vector2(0.66f, 0.02f), 0.26f, 0.22f, 90f, -90f, 8));
                    t.Add(L(-0.9f, -0.72f, 0.9f, -0.72f));
                    t.Add(L(-0.18f, 0.55f, -0.08f, 0.72f, -0.2f, 0.9f));
                    t.Add(L(0.18f, 0.55f, 0.28f, 0.72f, 0.16f, 0.9f));
                    break;
                case "carta":
                    t.Add(L(-0.9f, -0.6f, 0.9f, -0.6f, 0.9f, 0.6f, -0.9f, 0.6f, -0.9f, -0.6f));
                    t.Add(L(-0.9f, 0.6f, 0f, -0.08f, 0.9f, 0.6f));
                    t.Add(L(-0.9f, -0.6f, -0.25f, 0.05f));
                    t.Add(L(0.9f, -0.6f, 0.25f, 0.05f));
                    break;
                case "farol":
                    t.Add(Arco(new Vector2(0f, 0.85f), 0.14f, 0f, 360f, 10));
                    t.Add(L(-0.38f, 0.62f, 0.38f, 0.62f, 0.5f, 0.42f, 0.42f, -0.62f, -0.42f, -0.62f, -0.5f, 0.42f, -0.38f, 0.62f));
                    t.Add(L(-0.5f, 0.42f, 0.5f, 0.42f));
                    t.Add(L(-0.6f, -0.62f, 0.6f, -0.62f, 0.45f, -0.85f, -0.45f, -0.85f, -0.6f, -0.62f));
                    t.Add(Gota(new Vector2(0f, -0.15f), 0.28f));
                    break;
                case "gota":
                    t.Add(Gota(new Vector2(0f, -0.1f), 0.88f));
                    t.Add(Arco(new Vector2(-0.2f, -0.35f), 0.25f, 200f, 260f, 4));
                    break;
                case "cuenco":
                case "cuenco2":
                    var c = new List<Vector2> { new Vector2(-0.9f, 0.1f) };
                    c.AddRange(Elipse(new Vector2(0f, 0.1f), 0.9f, 0.65f, 180f, 360f, 14));
                    t.Add(c);
                    t.Add(L(-0.9f, 0.1f, 0.9f, 0.1f));
                    t.Add(L(-0.35f, -0.72f, 0.35f, -0.72f));
                    if (id == "cuenco2")
                    {
                        t.Add(L(-0.25f, 0.4f, -0.25f, 0.8f));
                        t.Add(L(0.25f, 0.4f, 0.25f, 0.8f));
                    }
                    else
                        t.Add(L(0f, 0.4f, 0f, 0.8f));
                    break;
                case "hoja":
                    var h = Arco(new Vector2(-0.75f, -0.35f), 1.25f, -18f, 72f, 12);
                    var h2 = Arco(new Vector2(0.75f, 0.35f), 1.25f, 162f, 252f, 12);
                    var hoja = new List<Vector2>(h);
                    hoja.AddRange(h2);
                    t.Add(hoja);
                    t.Add(L(-0.85f, -0.85f, 0.45f, 0.45f));
                    t.Add(L(-0.2f, -0.2f, -0.3f, 0.25f));
                    t.Add(L(0.1f, 0.1f, 0.0f, 0.5f));
                    t.Add(L(-0.2f, -0.2f, 0.22f, -0.32f));
                    t.Add(L(0.1f, 0.1f, 0.48f, 0.0f));
                    break;
                case "nube":
                    var n = new List<Vector2>();
                    n.AddRange(Arco(new Vector2(-0.5f, 0.15f), 0.32f, 270f, 90f, 7));
                    n.AddRange(Arco(new Vector2(-0.05f, 0.42f), 0.4f, 200f, 10f, 9));
                    n.AddRange(Arco(new Vector2(0.52f, 0.18f), 0.3f, 110f, -90f, 7));
                    n.Add(new Vector2(-0.5f, -0.17f));
                    t.Add(n);
                    t.Add(L(-0.45f, -0.4f, -0.58f, -0.8f));
                    t.Add(L(0f, -0.4f, -0.13f, -0.8f));
                    t.Add(L(0.45f, -0.4f, 0.32f, -0.8f));
                    break;
                case "puerta":
                    var p = L(-0.6f, -0.9f, -0.6f, 0.25f);
                    p.AddRange(Arco(new Vector2(0f, 0.25f), 0.6f, 180f, 0f, 12));
                    p.Add(new Vector2(0.6f, -0.9f));
                    t.Add(p);
                    t.Add(L(0f, -0.9f, 0f, 0.85f));
                    t.Add(L(-0.9f, -0.9f, 0.9f, -0.9f));
                    t.Add(Arco(new Vector2(0.18f, -0.1f), 0.06f, 0, 360, 6));
                    break;
                case "casa_vacia":
                    t.Add(L(-0.25f, -0.85f, -0.75f, -0.85f, -0.75f, 0.2f, 0f, 0.85f, 0.75f, 0.2f, 0.75f, -0.85f, 0.25f, -0.85f));
                    t.Add(L(-0.25f, -0.85f, -0.25f, -0.25f, 0.25f, -0.25f, 0.25f, -0.85f));
                    t.Add(L(-0.9f, 0.05f, 0f, 0.95f, 0.9f, 0.05f));
                    break;
                case "puente":
                    t.Add(L(-0.95f, 0.35f, 0.95f, 0.35f));
                    t.Add(L(-0.95f, 0.55f, 0.95f, 0.55f));
                    var a1 = Arco(new Vector2(0f, -0.45f), 0.62f, 180f, 0f, 12);
                    t.Add(a1);
                    t.Add(L(-0.62f, -0.45f, -0.62f, -0.9f));
                    t.Add(L(0.62f, -0.45f, 0.62f, -0.9f));
                    t.Add(L(-0.95f, 0.35f, -0.95f, -0.9f));
                    t.Add(L(0.95f, 0.35f, 0.95f, -0.9f));
                    break;
                case "pagina":
                    t.Add(L(-0.62f, -0.9f, 0.62f, -0.9f, 0.62f, 0.55f, 0.27f, 0.9f, -0.62f, 0.9f, -0.62f, -0.9f));
                    t.Add(L(0.27f, 0.9f, 0.27f, 0.55f, 0.62f, 0.55f));
                    t.Add(L(-0.4f, 0.4f, 0.1f, 0.4f));
                    t.Add(L(-0.4f, 0.1f, 0.4f, 0.1f));
                    t.Add(L(-0.4f, -0.2f, 0.4f, -0.2f));
                    t.Add(L(-0.4f, -0.5f, 0.2f, -0.5f));
                    break;
                case "desague":
                    var s = new List<Vector2>();
                    for (int i = 0; i <= 30; i++)
                    {
                        float k = i / 30f;
                        float a = k * 720f * Mathf.Deg2Rad;
                        s.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (0.1f + 0.75f * k));
                    }
                    t.Add(s);
                    break;
                default:
                    if (id.Length == 1 && char.IsDigit(id[0]))
                        t.AddRange(Digito(id[0] - '0'));
                    else
                        t.Add(Arco(Vector2.zero, 0.8f, 0, 360, 20));
                    break;
            }
            return t;
        }

        /// <summary>Dígitos de trazo sencillo (como relojes antiguos grabados), en [-0.55, 0.55] x [-0.9, 0.9].</summary>
        static List<List<Vector2>> Digito(int d)
        {
            var t = new List<List<Vector2>>();
            switch (d)
            {
                case 0: t.Add(Elipse(Vector2.zero, 0.5f, 0.85f, 0, 360, 18)); break;
                case 1: t.Add(L(-0.25f, 0.55f, 0.08f, 0.88f, 0.08f, -0.88f)); t.Add(L(-0.3f, -0.88f, 0.45f, -0.88f)); break;
                case 2:
                    var dos = Arco(new Vector2(0f, 0.42f), 0.45f, 160f, -40f, 10);
                    dos.Add(new Vector2(-0.5f, -0.88f));
                    dos.Add(new Vector2(0.5f, -0.88f));
                    t.Add(dos);
                    break;
                case 3:
                    t.Add(Arco(new Vector2(0f, 0.45f), 0.42f, 150f, -90f, 9));
                    t.Add(Arco(new Vector2(0f, -0.43f), 0.45f, 90f, -150f, 9));
                    break;
                case 4: t.Add(L(0.25f, -0.88f, 0.25f, 0.88f, -0.5f, -0.3f, 0.55f, -0.3f)); break;
                case 5:
                    var cinco = L(0.45f, 0.88f, -0.4f, 0.88f, -0.45f, 0.05f);
                    cinco.AddRange(Arco(new Vector2(0f, -0.38f), 0.5f, 120f, -150f, 10));
                    t.Add(cinco);
                    break;
                case 6:
                    var seis = Arco(new Vector2(0.05f, 0.1f), 0.8f, 75f, 180f, 6);
                    seis.AddRange(Arco(new Vector2(0f, -0.42f), 0.46f, 180f, 540f, 16));
                    t.Add(seis);
                    break;
                case 7: t.Add(L(-0.5f, 0.88f, 0.5f, 0.88f, -0.1f, -0.88f)); break;
                case 8:
                    t.Add(Arco(new Vector2(0f, 0.47f), 0.38f, 0, 360, 14));
                    t.Add(Arco(new Vector2(0f, -0.4f), 0.48f, 0, 360, 16));
                    break;
                case 9:
                    var nueve = Arco(new Vector2(0f, 0.42f), 0.46f, 0f, 360f, 16);
                    nueve.AddRange(Arco(new Vector2(-0.05f, -0.1f), 0.8f, 0f, -105f, 6));
                    t.Add(nueve);
                    break;
            }
            return t;
        }

        /// <summary>Talla los trazos de un símbolo sobre el plano XY de un marco (el relieve sale hacia -Z, hacia quien mira).</summary>
        public static void Tallar(Malla m, Marco marco, string id, float tam, float grosor, float relieve)
        {
            foreach (List<Vector2> trazo in Trazos(id))
                Trazo(m, marco, trazo, tam, grosor, relieve);
        }

        public static void Trazo(Malla m, Marco marco, List<Vector2> trazo, float tam, float grosor, float relieve)
        {
            for (int i = 0; i + 1 < trazo.Count; i++)
            {
                Vector2 a = trazo[i] * tam, b = trazo[i + 1] * tam;
                Vector2 d = b - a;
                float largo = d.magnitude;
                if (largo < 1e-4f)
                    continue;
                Vector2 dir = d / largo;
                Vector3 centro = marco.P(new Vector3((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f, -relieve * 0.5f));
                Vector3 ex = marco.D(new Vector3(dir.x, dir.y, 0f)) * (largo * 0.5f + grosor * 0.35f);
                Vector3 ey = marco.D(new Vector3(-dir.y, dir.x, 0f)) * grosor * 0.5f;
                Vector3 ez = marco.Z * relieve * 0.5f;
                m.Caja(centro, ex, ey, ez, false);
            }
        }

        /// <summary>Número de dos cifras centrado (por ejemplo, "08") en el plano XY del marco.</summary>
        public static void Numero(Malla m, Marco marco, string texto, float alto, float grosor, float relieve)
        {
            float paso = alto * 0.75f;
            float x0 = -(texto.Length - 1) * paso * 0.5f;
            for (int i = 0; i < texto.Length; i++)
                Tallar(m, new Marco(marco.P(x0 + i * paso, 0f, 0f), marco.Rot), texto[i].ToString(), alto * 0.5f, grosor, relieve);
        }
    }
}
