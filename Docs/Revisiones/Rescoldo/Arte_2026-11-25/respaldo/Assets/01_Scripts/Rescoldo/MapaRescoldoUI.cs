using HuellasDeLuz.Player;
using UnityEngine;
using UnityEngine.UI;

namespace HuellasDeLuz.Rescoldo
{
    /// <summary>Esquema local de la caldera: posición real y distinción entre El Ojo disponible y los hitos lejanos.</summary>
    public class MapaRescoldoUI : MonoBehaviour
    {
        RectTransform plano, jugador;
        ProgresoRescoldo progreso;
        PlayerController player;
        Text indicaciones;
        static readonly Color Claro = new Color(0.94f, 0.91f, 0.88f), Ambar = new Color(0.95f, 0.7f, 0.42f), Lejos = new Color(0.6f, 0.57f, 0.62f);
        RectTransform Caja(string nombre, Transform padre, Vector2 posicion, Vector2 tam, Color color)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            var r = go.GetComponent<RectTransform>(); r.SetParent(padre, false); r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f); r.anchoredPosition = posicion; r.sizeDelta = tam;
            Image im = go.GetComponent<Image>(); im.color = color; im.raycastTarget = false; return r;
        }
        Text Etiqueta(Transform padre, string contenido, Vector2 posicion, Vector2 tam, int talla, Color color)
        {
            var go = new GameObject(contenido, typeof(RectTransform), typeof(Text));
            RectTransform r = go.GetComponent<RectTransform>(); r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f); r.anchoredPosition = posicion; r.sizeDelta = tam;
            Text t = go.GetComponent<Text>(); t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); t.text = contenido; t.fontSize = talla; t.color = color; t.alignment = TextAnchor.UpperLeft; t.raycastTarget = false; return t;
        }
        Vector2 Proyectar(Vector3 p) => new Vector2(p.x, p.z) * 0.78f;
        void Linea(Vector2 a, Vector2 b, Color color)
        {
            RectTransform r = Caja("Trazo", plano, (a + b) / 2, new Vector2(Vector2.Distance(a, b), 2), color);
            r.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
        }
        void Circulo(Vector2 centro, float radio, Color color)
        {
            for (int i = 0; i < 48; i++)
            { float a = i * Mathf.PI / 24, b = (i + 1) * Mathf.PI / 24; Linea(centro + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radio, centro + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * radio, color); }
        }
        void Lugar(string nombre, Vector3 posicion, Vector2 desplazamiento, Color color)
        {
            Vector2 p = Proyectar(posicion);
            Caja("Lugar_" + nombre, plano, p, new Vector2(10, 10), color);
            Etiqueta(plano, nombre, p + desplazamiento, new Vector2(260, 58), 24, color);
        }
        public void Inicializar(ProgresoRescoldo estado, PlayerController protagonista)
        {
            progreso = estado; player = protagonista;
            plano = Caja("Caldera", transform, new Vector2(-320, -10), new Vector2(740, 640), Color.clear);
            Circulo(Vector2.zero, 250, Lejos);
            Circulo(Proyectar(RescoldoMapa.Ojo), 70 * 0.78f, Ambar);
            Lugar("El Ojo · disponible", RescoldoMapa.Ojo, new Vector2(115, -36), Ambar);
            Lugar("Fragua", RescoldoMapa.Fragua, new Vector2(138, -22), Lejos);
            Lugar("Celdas", RescoldoMapa.Celdas_Pie, new Vector2(-38, -34), Lejos);
            Lugar("Obsidiana", RescoldoMapa.Obsidiana_Entrada, new Vector2(94, -30), Lejos);
            Lugar("Fuelles", RescoldoMapa.Fuelles, new Vector2(-5, 36), Lejos);
            Lugar("Gran Escala", RescoldoMapa.Pie_Escala, new Vector2(112, 34), Lejos);
            Etiqueta(plano, "NORTE", new Vector2(0, 300), new Vector2(120, 40), 22, Claro);
            Etiqueta(plano, "SUR", new Vector2(0, -300), new Vector2(100, 36), 22, Claro);
            jugador = Caja("Tu_posicion", plano, Vector2.zero, new Vector2(14, 14), Claro);
            jugador.localRotation = Quaternion.Euler(0, 0, 45);
            Etiqueta(transform, "EL OJO Y LA CALDERA", new Vector2(440, 252), new Vector2(550, 54), 30, Ambar);
            indicaciones = Etiqueta(transform, "", new Vector2(440, -5), new Vector2(550, 450), 27, Claro);
            Etiqueta(transform, "Blanco: tú   ·   Ámbar: zona disponible\nGris: lugares lejanos, aún inaccesibles", new Vector2(250, -280), new Vector2(900, 70), 23, Claro);
            Actualizar();
        }
        void Update() => Actualizar();
        void Actualizar()
        {
            if (player == null || jugador == null) return;
            jugador.anchoredPosition = Proyectar(player.transform.position);
            indicaciones.text = "Estás en El Ojo, al sur de la caldera.\n\n" + ContenidoRescoldo.Objetivo(progreso) +
                "\n\n[Q] Señal hacia el destino actual.\n\n[E] Interactuar al acercarte.\n\nLos lugares grises siguen cerrados. En esta etapa no hay acertijos allí.";
        }
    }
}
