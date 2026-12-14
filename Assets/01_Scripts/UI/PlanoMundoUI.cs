using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HuellasDeLuz.UI
{
    /// <summary>
    /// El mapa del Cuaderno (M), igual en todos los mundos: el diseño del mapa de El Rescoldo (MapaRescoldoUI), que es la
    /// referencia aprobada. A la izquierda la planta del mundo con el norte arriba sobre fondo carbón: la tierra en bandas
    /// anchas, los caminos abiertos en ámbar, los aún cerrados en violeta apagado, los lugares con su rombo y su nombre en
    /// una placa, el norte y la escala. A la derecha el nombre del mundo, el objetivo actual, la leyenda y las teclas.
    /// Cada mundo solo aporta sus datos (Datos) y de dónde leer la protagonista, el destino y el objetivo.
    /// </summary>
    public class PlanoMundoUI : MonoBehaviour
    {
        // Paleta de MapaRescoldoUI.
        public static readonly Color Claro = new Color(0.96f, 0.92f, 0.87f);
        public static readonly Color Ambar = new Color(0.98f, 0.73f, 0.40f);
        public static readonly Color Lejos = new Color(0.65f, 0.61f, 0.70f);
        public static readonly Color Fondo = new Color(0.13f, 0.11f, 0.16f);
        public static readonly Color Borde = new Color(0.33f, 0.28f, 0.39f);
        public static readonly Color RutaFutura = new Color(0.39f, 0.35f, 0.45f);
        public static readonly Color Tierra = new Color(0.24f, 0.20f, 0.30f);
        public static readonly Color Parcela = new Color(0.19f, 0.16f, 0.24f);

        const float AnchoDiseno = 1270f, AltoDiseno = 520f;
        const float AnchoPlano = 630f, AltoPlano = 520f;

        public enum Estado { Abierta, Cerrada, Tenue }

        /// <summary>Lo que dibuja un mundo. Se pide de nuevo cada vez que se abre el mapa (el progreso cambia).</summary>
        public sealed class Datos
        {
            public string Titulo = "";
            /// <summary>Planta que se ve: x y z del mundo.</summary>
            public Rect Limites;
            /// <summary>Siluetas de tierra: bandas anchas bajo los caminos (los caminos y zonas conocidos o no).</summary>
            public readonly List<Vector3[]> Tierra = new List<Vector3[]>();
            /// <summary>Zonas como parcelas de tierra (x, z).</summary>
            public readonly List<Rect> Parcelas = new List<Rect>();
            public readonly List<(Vector3[] puntos, Estado estado)> Rutas = new List<(Vector3[], Estado)>();
            /// <summary>Pasos aún cerrados: se marcan con un rombo apagado y lo que los abre.</summary>
            public readonly List<(Vector3 punto, string requisito)> Cierres = new List<(Vector3, string)>();
            /// <summary>Lugares con nombre. «Aqui»: el lugar donde está la protagonista (en ámbar).</summary>
            public readonly List<(string nombre, Vector3 punto, bool aqui)> Lugares = new List<(string, Vector3, bool)>();
            /// <summary>Leyenda (texto enriquecido). Vacía: la de El Rescoldo.</summary>
            public string Leyenda = "";
        }

        Func<Datos> fuente;
        Func<Transform> protagonista;
        Func<IEnumerable<Vector3>> destinos;
        Func<string> objetivo;

        RectTransform diseno, plano, jugador;
        readonly List<RectTransform> metas = new List<RectTransform>();
        readonly List<Rect> ocupado = new List<Rect>();
        Text indicaciones;
        string objetivoAnterior;
        Rect limites;
        float escala = 1f;
        Vector2 centroPlano;
        static Font letra;

        static Font Letra => letra != null ? letra : letra = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public void Configurar(Func<Datos> datos, Func<Transform> jugadora, Func<IEnumerable<Vector3>> destino, Func<string> textoObjetivo)
        {
            fuente = datos;
            protagonista = jugadora;
            destinos = destino;
            objetivo = textoObjetivo;
        }

        public Vector2 Proyectar(Vector3 p) => new Vector2(p.x - limites.center.x, p.z - limites.center.y) * escala;

        /// <summary>Vuelve a dibujar todo (al abrir el mapa).</summary>
        public void Redibujar()
        {
            if (fuente == null)
                return;
            Datos d = fuente();
            if (diseno != null)
                Destroy(diseno.gameObject);
            metas.Clear();
            ocupado.Clear();
            objetivoAnterior = null;

            limites = d.Limites;
            escala = Mathf.Min((AnchoPlano - 40f) / Mathf.Max(1f, limites.width), (AltoPlano - 40f) / Mathf.Max(1f, limites.height));

            diseno = Caja("Mapa del mundo", transform, Vector2.zero, new Vector2(AnchoDiseno, AltoDiseno), Color.clear);
            plano = Caja("Planta", diseno, new Vector2(-290f, 0f), new Vector2(AnchoPlano, AltoPlano), Fondo);
            Caja("Marco", plano, new Vector2(0f, AltoPlano * 0.5f), new Vector2(AnchoPlano, 2f), Borde);
            Caja("Marco", plano, new Vector2(0f, -AltoPlano * 0.5f), new Vector2(AnchoPlano, 2f), Borde);
            Caja("Marco", plano, new Vector2(AnchoPlano * 0.5f, 0f), new Vector2(2f, AltoPlano), Borde);
            Caja("Marco", plano, new Vector2(-AnchoPlano * 0.5f, 0f), new Vector2(2f, AltoPlano), Borde);
            var capaTierra = Caja("Tierra", plano, Vector2.zero, Vector2.zero, Color.clear);
            var capaRutas = Caja("Rutas", plano, Vector2.zero, Vector2.zero, Color.clear);
            var capaLugares = Caja("Lugares", plano, Vector2.zero, Vector2.zero, Color.clear);

            // Tierra: parcelas y bandas anchas, como el contorno de la caldera de El Rescoldo.
            foreach (Rect r in d.Parcelas)
                Caja("Parcela", capaTierra, Proyectar(new Vector3(r.center.x, 0f, r.center.y)), new Vector2(r.width, r.height) * escala, Parcela);
            float banda = Mathf.Clamp(24f * escala, 10f, 26f);
            foreach (Vector3[] t in d.Tierra)
                for (int i = 1; i < t.Length; i++)
                    Linea(capaTierra, Proyectar(t[i - 1]), Proyectar(t[i]), Tierra, banda);

            foreach ((Vector3[] puntos, Estado estado) in d.Rutas)
            {
                Color c = estado == Estado.Abierta ? Ambar : estado == Estado.Cerrada ? RutaFutura : new Color(Lejos.r, Lejos.g, Lejos.b, 0.45f);
                float ancho = estado == Estado.Abierta ? 4f : estado == Estado.Cerrada ? 3f : 2f;
                for (int i = 1; i < puntos.Length; i++)
                {
                    if (estado == Estado.Cerrada)
                        Discontinua(capaRutas, Proyectar(puntos[i - 1]), Proyectar(puntos[i]), c, ancho);
                    else
                        Linea(capaRutas, Proyectar(puntos[i - 1]), Proyectar(puntos[i]), c, ancho);
                }
            }

            foreach ((Vector3 punto, string requisito) in d.Cierres)
            {
                Vector2 p = Proyectar(punto);
                Caja("Cierre", capaLugares, p, new Vector2(13f, 13f), Fondo).localRotation = Quaternion.Euler(0f, 0f, 45f);
                Caja("Cierre_Borde", capaLugares, p, new Vector2(8f, 8f), RutaFutura).localRotation = Quaternion.Euler(0f, 0f, 45f);
                if (!string.IsNullOrEmpty(requisito))
                    Placa(capaLugares, "requiere " + requisito, p, 17, Lejos, true);
            }

            foreach ((string nombre, Vector3 punto, bool aqui) in d.Lugares)
            {
                Vector2 p = Proyectar(punto);
                Caja(nombre, capaLugares, p, new Vector2(8f, 8f), aqui ? Ambar : Lejos).localRotation = Quaternion.Euler(0f, 0f, 45f);
                Placa(capaLugares, nombre, p, 21, aqui ? Ambar : Lejos, false);
            }

            // Norte y escala.
            Etiqueta(plano, "↑ N", new Vector2(AnchoPlano * 0.5f - 46f, AltoPlano * 0.5f - 34f), new Vector2(62f, 32f), 21, Claro, TextAnchor.MiddleCenter);
            float metros = 100f;
            foreach (float m in new[] { 25f, 50f, 100f, 200f, 500f })
                if (m * escala >= 45f) { metros = m; break; }
            float largo = metros * escala;
            Vector2 inicio = new Vector2(-AnchoPlano * 0.5f + 24f, -AltoPlano * 0.5f + 46f);
            Linea(plano, inicio, inicio + new Vector2(largo, 0f), Claro, 2f);
            Etiqueta(plano, metros.ToString("0") + " m", inicio + new Vector2(largo * 0.5f, -22f), new Vector2(90f, 26f), 18, Claro, TextAnchor.MiddleCenter);

            jugador = Caja("Tu_posicion", plano, Vector2.zero, new Vector2(12f, 12f), Claro);

            // Columna derecha.
            Etiqueta(diseno, d.Titulo.ToUpperInvariant(), new Vector2(343f, 171f), new Vector2(505f, 58f), 45, Claro, TextAnchor.MiddleLeft)
                .resizeTextForBestFit = true;
            indicaciones = Etiqueta(diseno, "", new Vector2(343f, 65f), new Vector2(505f, 132f), 28, Ambar, TextAnchor.MiddleLeft);
            string leyenda = string.IsNullOrEmpty(d.Leyenda)
                ? "■  Tu posición     <color=#FAB966>◆  Destino actual</color>\n<color=#FAB966>—  Senda abierta</color>     <color=#A69CB3>- -  Pasos aún cerrados</color>"
                : d.Leyenda;
            Etiqueta(diseno, leyenda, new Vector2(343f, -79f), new Vector2(505f, 96f), 22, Claro, TextAnchor.MiddleLeft).supportRichText = true;
            Etiqueta(diseno, "[M] Cerrar mapa   ·   [Q] Orientarte al volver", new Vector2(343f, -181f), new Vector2(505f, 56f), 21, Lejos, TextAnchor.MiddleLeft);

            // Destinos del objetivo: rombos ámbar, por encima de todo.
            if (destinos != null)
                foreach (Vector3 meta in destinos() ?? Array.Empty<Vector3>())
                {
                    RectTransform r = Caja("Destino actual", plano, Proyectar(meta), new Vector2(14f, 14f), Ambar);
                    r.localRotation = Quaternion.Euler(0f, 0f, 45f);
                    metas.Add(r);
                }
            jugador.SetAsLastSibling();
            Actualizar();
        }

        void Update() => Actualizar();

        void Actualizar()
        {
            if (diseno == null)
                return;
            Vector2 espacio = ((RectTransform)transform).rect.size;
            if (espacio.x > 10f && espacio.y > 10f)
                diseno.localScale = Vector3.one * Mathf.Min(1.35f, Mathf.Min(espacio.x / AnchoDiseno, espacio.y / AltoDiseno));
            Transform t = protagonista != null ? protagonista() : null;
            if (t != null && jugador != null)
            {
                Vector2 p = Proyectar(t.position);
                Vector2 medio = new Vector2(AnchoPlano, AltoPlano) * 0.5f - new Vector2(8f, 8f);
                jugador.anchoredPosition = new Vector2(Mathf.Clamp(p.x, -medio.x, medio.x), Mathf.Clamp(p.y, -medio.y, medio.y));
            }
            float k = 1f + 0.18f * Mathf.Sin(Time.unscaledTime * 3f);
            foreach (RectTransform m in metas)
                if (m != null) m.localScale = new Vector3(k, k, 1f);
            string o = objetivo != null ? objetivo() ?? "" : "";
            if (indicaciones != null && o != objetivoAnterior)
                indicaciones.text = objetivoAnterior = o;
        }

        // ------------------------------------------------------------------ piezas (las de MapaRescoldoUI)

        static RectTransform Caja(string nombre, Transform padre, Vector2 posicion, Vector2 tam, Color color)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            var r = go.GetComponent<RectTransform>();
            r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = posicion;
            r.sizeDelta = tam;
            Image im = go.GetComponent<Image>();
            im.color = color;
            im.raycastTarget = false;
            return r;
        }

        static Text Etiqueta(Transform padre, string contenido, Vector2 posicion, Vector2 tam, int talla, Color color, TextAnchor alineacion)
        {
            var go = new GameObject("Texto", typeof(RectTransform), typeof(Text));
            var r = go.GetComponent<RectTransform>();
            r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = posicion;
            r.sizeDelta = tam;
            var t = go.GetComponent<Text>();
            t.font = Letra;
            t.text = contenido;
            t.fontSize = talla;
            t.resizeTextMinSize = Mathf.Max(12, talla - 14);
            t.resizeTextMaxSize = talla;
            t.color = color;
            t.alignment = alineacion;
            t.raycastTarget = false;
            t.supportRichText = true;
            return t;
        }

        /// <summary>Nombre en su placa oscura, junto al rombo, buscando un sitio libre (arriba, abajo, a un lado).</summary>
        void Placa(Transform padre, string nombre, Vector2 punto, int talla, Color color, bool pequena)
        {
            Text medida = Etiqueta(padre, nombre, Vector2.zero, new Vector2(400f, 27f), talla, color, TextAnchor.MiddleCenter);
            float ancho = medida.preferredWidth + 14f;
            Vector2 tam = new Vector2(ancho, 27f);
            Vector2[] sitios = pequena
                ? new[] { new Vector2(ancho * 0.5f + 12f, 0f), new Vector2(-ancho * 0.5f - 12f, 0f), new Vector2(0f, -24f), new Vector2(0f, 24f) }
                : new[] { new Vector2(0f, 24f), new Vector2(0f, -24f), new Vector2(ancho * 0.5f + 12f, 0f), new Vector2(-ancho * 0.5f - 12f, 0f),
                          new Vector2(0f, 50f), new Vector2(0f, -50f) };
            Vector2 elegido = punto + sitios[0];
            foreach (Vector2 s in sitios)
            {
                Vector2 c = punto + s;
                var rect = new Rect(c - tam * 0.5f, tam);
                bool libre = rect.xMin > -AnchoPlano * 0.5f + 4f && rect.xMax < AnchoPlano * 0.5f - 4f
                    && rect.yMin > -AltoPlano * 0.5f + 4f && rect.yMax < AltoPlano * 0.5f - 4f;
                foreach (Rect o in ocupado)
                    if (o.Overlaps(rect)) { libre = false; break; }
                if (libre) { elegido = c; break; }
            }
            ocupado.Add(new Rect(elegido - tam * 0.5f, tam));
            Caja("Fondo de " + nombre, padre, elegido, tam, new Color(Fondo.r, Fondo.g, Fondo.b, 0.92f));
            medida.rectTransform.anchoredPosition = elegido;
            medida.rectTransform.sizeDelta = tam;
            medida.transform.SetAsLastSibling();
        }

        static void Linea(Transform padre, Vector2 a, Vector2 b, Color color, float ancho)
        {
            Vector2 delta = b - a;
            if (delta.sqrMagnitude < 0.01f)
                return;
            RectTransform r = Caja("Trazo", padre, (a + b) * 0.5f, new Vector2(delta.magnitude + ancho * 0.35f, ancho), color);
            r.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }

        static void Discontinua(Transform padre, Vector2 a, Vector2 b, Color color, float ancho)
        {
            float largo = Vector2.Distance(a, b);
            int n = Mathf.Max(2, Mathf.FloorToInt(largo / 9f));
            for (int i = 0; i < n; i += 2)
                Linea(padre, Vector2.Lerp(a, b, i / (float)n), Vector2.Lerp(a, b, (i + 1) / (float)n), color, ancho);
        }

        /// <summary>Límites de la planta que abarcan todos los puntos, con margen.</summary>
        public static Rect Abarcar(IEnumerable<Vector3> puntos, float margen)
        {
            float x0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, z1 = float.MinValue;
            foreach (Vector3 p in puntos)
            {
                x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x);
                z0 = Mathf.Min(z0, p.z); z1 = Mathf.Max(z1, p.z);
            }
            if (x0 > x1)
                return new Rect(-100f, -100f, 200f, 200f);
            return Rect.MinMaxRect(x0 - margen, z0 - margen, x1 + margen, z1 + margen);
        }

        /// <summary>Nombre en mayúsculas del contenido («JARDINES PETRIFICADOS») escrito como título.</summary>
        public static string ComoTitulo(string mayusculas)
        {
            string s = (mayusculas ?? "").ToLowerInvariant();
            string[] palabras = s.Split(' ');
            for (int i = 0; i < palabras.Length; i++)
                if (palabras[i].Length > 0 && (palabras[i].Length > 3 || i == 0))
                    palabras[i] = char.ToUpperInvariant(palabras[i][0]) + palabras[i].Substring(1);
            return string.Join(" ", palabras);
        }
    }
}
