using HuellasDeLuz.Player;
using UnityEngine;
using UnityEngine.UI;

namespace HuellasDeLuz.Rescoldo
{
    public class MapaRescoldoUI : MonoBehaviour
    {
        static readonly Color Claro = new Color(0.96f, 0.92f, 0.87f);
        static readonly Color Ambar = new Color(0.98f, 0.73f, 0.40f);
        static readonly Color Lejos = new Color(0.65f, 0.61f, 0.70f);
        static readonly Color Fondo = new Color(0.13f, 0.11f, 0.16f);
        static readonly Color Borde = new Color(0.33f, 0.28f, 0.39f);
        static readonly Color RutaFutura = new Color(0.39f, 0.35f, 0.45f);

        RectTransform diseno, plano, jugador, destino;
        RectTransform[] pasoOriental, cornisa, vado, granEscala;
        RectTransform sendaFutura;
        bool sendaIluminada;
        RescoldoSesion sesion;
        ProgresoRescoldo progreso;
        PlayerController player;
        LlamadaRescoldo llamada;
        Text indicaciones;
        string objetivoAnterior;
        const float FinA0 = SendaRescoldo.DistanciaUmbral;
        const float Escala = 0.62f;

        public static Vector2 Proyectar(Vector3 p) => new Vector2(p.x, p.z) * Escala;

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

        static Text Etiqueta(Transform padre, string contenido, Vector2 posicion, Vector2 tam, int talla, Color color,
            TextAnchor alineacion = TextAnchor.MiddleLeft)
        {
            var go = new GameObject(contenido, typeof(RectTransform), typeof(Text));
            var r = go.GetComponent<RectTransform>();
            r.SetParent(padre, false);
            r.anchoredPosition = posicion;
            r.sizeDelta = tam;
            var t = go.GetComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text = contenido;
            t.fontSize = talla;
            t.color = color;
            t.alignment = alineacion;
            t.raycastTarget = false;
            return t;
        }

        RectTransform Linea(Vector2 a, Vector2 b, Color color, float ancho, Transform padre = null)
        {
            Vector2 delta = b - a;
            RectTransform r = Caja("Trazo", padre != null ? padre : plano, (a + b) * 0.5f,
                new Vector2(delta.magnitude + ancho * 0.35f, ancho), color);
            r.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            return r;
        }

        void Contorno(System.Func<float, float> radio, Color color, float ancho, bool abertura = false)
        {
            const int lados = 80;
            Vector2 Punto(float angulo) => new Vector2(Mathf.Cos(angulo), Mathf.Sin(angulo)) * (radio(angulo) * Escala);
            for (int i = 0; i < lados; i++)
            {
                if (abertura && (i == 58 || i == 59)) continue;
                Linea(Punto(i * Mathf.PI * 2f / lados), Punto((i + 1) * Mathf.PI * 2f / lados), color, ancho);
            }
        }

        static float RadioPared(float a) => 310f + 12f * Mathf.Sin(a * 5f) + 8f * Mathf.Cos(a * 3f);

        RectTransform[] Camino(Vector3[] puntos, Color color, float ancho)
        {
            var trazos = new RectTransform[puntos.Length - 1];
            for (int i = 1; i < puntos.Length; i++)
                trazos[i - 1] = Linea(Proyectar(puntos[i - 1]), Proyectar(puntos[i]), color, ancho);
            return trazos;
        }

        void Lugar(string nombre, Vector3 punto, Vector2 desplazamiento, Color color, int talla = 21)
        {
            Vector2 p = Proyectar(punto);
            Caja(nombre, plano, p, new Vector2(8, 8), color).localRotation = Quaternion.Euler(0, 0, 45);
            Vector2 etiqueta = p + desplazamiento;
            var fondo = Caja("Fondo de " + nombre, plano, etiqueta, new Vector2(228, 27), Fondo);
            Text texto = Etiqueta(plano, nombre, etiqueta, new Vector2(228, 27), talla, color, TextAnchor.MiddleCenter);
            fondo.sizeDelta = new Vector2(texto.preferredWidth + 14f, 27f);
        }

        public void Inicializar(ProgresoRescoldo estado, PlayerController protagonista)
        {
            progreso = estado;
            player = protagonista;
            sesion = FindAnyObjectByType<RescoldoSesion>();
            llamada = sesion != null ? sesion.GetComponent<LlamadaRescoldo>() : null;
            diseno = Caja("Mapa de El Rescoldo", transform, Vector2.zero, new Vector2(1270, 520), Color.clear);
            plano = Caja("Caldera", diseno, new Vector2(-290, 0), new Vector2(630, 520), Fondo);
            var contorno = new Color(0.24f, 0.20f, 0.30f);
            Contorno(a => RadioPared(a) + 14f, contorno, 35f, true);
            Contorno(RadioPared, Borde, 3f);
            Contorno(_ => 92f, new Color(0.52f, 0.27f, 0.21f), 3f);
            Camino(RescoldoMapa.Borde_Herida, RutaFutura, 3f);
            pasoOriental = Camino(PasoRescoldo.TrazadoOriental, RutaFutura, 3f);
            cornisa = Camino(PasoRescoldo.TrazadoCornisa, RutaFutura, 3f);
            var nodosVado = new Vector3[FinalRescoldoMapa.Vado.Length + 2];
            nodosVado[0] = RescoldoMapa.Pie_Escala;
            for (int i = 0; i < FinalRescoldoMapa.Vado.Length; i++) nodosVado[i + 1] = FinalRescoldoMapa.Vado[i].centro;
            nodosVado[nodosVado.Length - 1] = RescoldoMapa.Rellano;
            vado = Camino(nodosVado, RutaFutura, 2.5f);
            granEscala = Camino(FinalRescoldoMapa.Escala, RutaFutura, 3f);

            // El último tramo se ilumina al terminar A0, igual que el avance de la partida.
            sendaFutura = Caja("Tramo hacia Las Celdas", plano, Vector2.zero, Vector2.zero, Color.clear);
            Vector3 anterior = SendaRescoldo.Punto(0f);
            for (float d = 0f; d < SendaRescoldo.DistanciaPieCeldas;)
            {
                float siguiente = Mathf.Min(d + 6f, d < FinA0 ? FinA0 : SendaRescoldo.DistanciaPieCeldas);
                Vector3 actual = SendaRescoldo.Punto(siguiente);
                Linea(Proyectar(anterior), Proyectar(actual), d < FinA0 ? Ambar : RutaFutura, 4f, d < FinA0 ? plano : sendaFutura);
                anterior = actual;
                d = siguiente;
            }

            Lugar("El Ojo", RescoldoMapa.Ojo, new Vector2(95, -30), Ambar);
            Lugar("Llano de los Sentados", RescoldoMapa.Llano, new Vector2(0, 33), Ambar);
            Lugar("Las Celdas", SendaRescoldo.Punto(SendaRescoldo.DistanciaPieCeldas), new Vector2(-33, 27), Lejos);
            Lugar("La Fragua Mayor", RescoldoMapa.Fragua, new Vector2(2, 26), Lejos);
            Lugar("Cantera de Obsidiana", RescoldoMapa.Obsidiana_Entrada, new Vector2(33, 28), Lejos);
            Lugar("Los Fuelles", RescoldoMapa.Fuelles, new Vector2(-19, 24), Lejos);
            Lugar("Gran Escala", RescoldoMapa.Pie_Escala, new Vector2(36, 29), Lejos);
            Lugar("El Borde", RescoldoMapa.Puerta_Alba, new Vector2(-23, 25), Lejos);
            Etiqueta(plano, "↑ N", new Vector2(269, 205), new Vector2(62, 32), 21, Claro, TextAnchor.MiddleCenter);
            Linea(new Vector2(-274, -214), new Vector2(-212, -214), Claro, 2f);
            Etiqueta(plano, "100 m", new Vector2(-243, -236), new Vector2(86, 26), 18, Claro, TextAnchor.MiddleCenter);
            destino = Caja("Destino actual", plano, Vector2.zero, new Vector2(14, 14), Ambar);
            destino.localRotation = Quaternion.Euler(0f, 0f, 45f);
            jugador = Caja("Tu_posicion", plano, Vector2.zero, new Vector2(12, 12), Claro);

            Etiqueta(diseno, "EL RESCOLDO", new Vector2(343, 171), new Vector2(505, 58), 45, Claro);
            indicaciones = Etiqueta(diseno, "", new Vector2(343, 65), new Vector2(505, 132), 28, Ambar);
            Etiqueta(diseno, "■  Tu posición     <color=#FAB966>◆  Destino actual</color>\n<color=#FAB966>—  Senda abierta</color>     <color=#A69CB3>—  Rutas aún inaccesibles</color>",
                new Vector2(343, -79), new Vector2(505, 86), 22, Claro).supportRichText = true;
            Etiqueta(diseno, "[M] Cerrar mapa   ·   [Q] Orientarte al volver",
                new Vector2(343, -181), new Vector2(505, 56), 21, Lejos);
            Actualizar();
        }

        void Update() => Actualizar();
        void Actualizar()
        {
            if (player == null || jugador == null) return;
            Vector2 espacio = ((RectTransform)transform).rect.size;
            diseno.localScale = Vector3.one * Mathf.Clamp01(Mathf.Min(espacio.x / 1270f, espacio.y / 520f));
            jugador.anchoredPosition = Proyectar(player.transform.position);
            bool llego = progreso.Tiene(FinalRescoldo.Alba);
            PintarRuta(pasoOriental, progreso.Tiene(ContenidoRescoldo.A1));
            PintarRuta(cornisa, progreso.Tiene(PasoRescoldo.A2));
            PintarRuta(vado, progreso.Tiene(FinalRescoldo.A4));
            PintarRuta(granEscala, progreso.Tiene(FinalRescoldo.A5));
            destino.gameObject.SetActive(llamada != null && !llego);
            if (llamada != null && !llego) destino.anchoredPosition = Proyectar(llamada.DestinoActual);
            bool completado = progreso.Tiene(ContenidoRescoldo.A0);
            if (sendaIluminada != completado)
            {
                sendaIluminada = completado;
                foreach (Transform hijo in sendaFutura) hijo.GetComponent<Image>().color = completado ? Ambar : RutaFutura;
            }
            string objetivo = sesion != null ? sesion.ObjetivoActual : ContenidoRescoldo.Objetivo(progreso);
            if (objetivoAnterior != objetivo) indicaciones.text = objetivoAnterior = objetivo;
        }

        static void PintarRuta(RectTransform[] trazos, bool abierta)
        {
            Color color = abierta ? Ambar : RutaFutura;
            foreach (var trazo in trazos)
            {
                var imagen = trazo.GetComponent<Image>();
                if (imagen.color != color) imagen.color = color;
            }
        }
    }
}
