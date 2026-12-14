using System.Collections.Generic;
using HuellasDeLuz.Interaction;
using UnityEngine;
using UnityEngine.UI;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// Viste la interfaz de la Bahía sin tocar el HUD compartido: se aplica sobre lo que GameHUD construye, solo en
    /// esta escena. Tipografía serif (Cormorant Garamond, OFL), velos degradados en lugar de paneles opacos, un rombo
    /// y una línea fina como único ornamento, colores perla y oro apagado, y la tecla en un círculo pequeño.
    /// El menú de pausa y el Cuaderno reciben la misma tipografía.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class InterfazBahia : MonoBehaviour
    {
        [SerializeField] GameHUD hud = null;
        [SerializeField] Font texto = null;
        [SerializeField] Font cursiva = null;
        [SerializeField] Font nombres = null;

        public static readonly Color Perla = new Color(0.90f, 0.92f, 0.97f);
        public static readonly Color Oro = new Color(0.93f, 0.80f, 0.56f);
        public static readonly Color Niebla = new Color(0.70f, 0.75f, 0.86f);
        static readonly Color Velo = new Color(0.02f, 0.03f, 0.07f, 1f);

        Text promptOriginal, promptTexto, continuarOriginal, objetivoTexto;
        Image rombo;
        GameObject promptRaiz;
        RectTransform tecla;
        readonly List<Text> vestidos = new List<Text>();
        static Sprite degradadoV, degradadoH, circulo, punto;

        public bool Aplicada { get; private set; }

        void Start()
        {
            if (hud == null)
                hud = GetComponent<GameHUD>();
            if (hud == null || texto == null)
                return;
            Sprites();
            Transform canvas = hud.transform.Find("HUD_Canvas");
            if (canvas == null)
                return;
            Objetivo(canvas.Find("Objetivo"));
            Indicacion(canvas.Find("Indicacion"));
            Dialogo(canvas.Find("Dialogo"));
            Mensaje(canvas.Find("Mensaje"));
            Destacado(canvas.Find("Mensaje_Destacado"));
            Titulo(canvas.Find("Titulo_Zona"));
            Aplicada = true;
        }

        float siguienteRepaso;

        void LateUpdate()
        {
            if (!Aplicada)
                return;
            // La indicación: el texto original lleva «[E]»; aquí se muestra sin ella, con la tecla en su círculo.
            if (promptOriginal != null)
            {
                string t = promptOriginal.text;
                if (t.StartsWith("[E]"))
                    t = t.Substring(3).Trim();
                if (promptTexto.text != t)
                {
                    promptTexto.text = t;
                    float ancho = Mathf.Min(promptTexto.preferredWidth, 900f);
                    tecla.anchoredPosition = new Vector2(-ancho * 0.5f - 34f, 0f);
                }
            }
            if (continuarOriginal != null && rombo != null)
            {
                rombo.enabled = continuarOriginal.enabled;
                float a = 0.45f + 0.45f * Mathf.Sin(Time.unscaledTime * 3f);
                rombo.color = new Color(Oro.r, Oro.g, Oro.b, a);
            }
            // El menú de pausa y el Cuaderno se construyen por su cuenta: se visten cuando aparecen.
            if (Time.unscaledTime > siguienteRepaso)
            {
                siguienteRepaso = Time.unscaledTime + 0.5f;
                VestirResto();
            }
        }

        void VestirResto()
        {
            Transform raiz = hud.transform.parent != null ? hud.transform.parent : hud.transform;
            foreach (Text t in raiz.GetComponentsInChildren<Text>(true))
            {
                if (t.font == texto || t.font == cursiva || t.font == nombres || vestidos.Contains(t))
                    continue;
                vestidos.Add(t);
                t.font = texto;
                t.fontSize = Mathf.RoundToInt(t.fontSize * 1.12f);
                if (t.color == UI.UiKit.Gold) t.color = Oro;
                else if (t.color == UI.UiKit.SoftWhite) t.color = Perla;
            }
        }

        // ------------------------------------------------------------------ Piezas

        void Objetivo(Transform panel)
        {
            if (panel == null) return;
            var r = (RectTransform)panel;
            r.anchoredPosition = new Vector2(46f, -38f);
            r.sizeDelta = new Vector2(760f, 64f);
            Image fondo = panel.GetComponent<Image>();
            fondo.sprite = degradadoH;
            fondo.color = new Color(Velo.r, Velo.g, Velo.b, 0.42f);
            Ocultar(panel.Find("Acento"));
            Ocultar(panel.Find("Titulo"));
            objetivoTexto = panel.Find("Texto")?.GetComponent<Text>();
            if (objetivoTexto != null)
            {
                Estilo(objetivoTexto, cursiva, 29, Perla);
                Margen(objetivoTexto.rectTransform, 44f, 6f, 16f, 6f);
                objetivoTexto.alignment = TextAnchor.MiddleLeft;
            }
            Image diamante = Diamante(panel, "Rombo_Objetivo", 11f, Oro);
            var d = diamante.rectTransform;
            d.anchorMin = d.anchorMax = new Vector2(0f, 0.5f);
            d.anchoredPosition = new Vector2(22f, 0f);
            Linea(panel, "Linea_Objetivo", new Vector2(0f, 0f), new Vector2(18f, 0f), new Vector2(520f, 1.5f), new Color(Oro.r, Oro.g, Oro.b, 0.45f), true);
        }

        void Indicacion(Transform panel)
        {
            if (panel == null) return;
            promptRaiz = panel.gameObject;
            var r = (RectTransform)panel;
            r.anchoredPosition = new Vector2(0f, 250f);
            r.sizeDelta = new Vector2(1100f, 64f);
            Image fondo = panel.GetComponent<Image>();
            fondo.sprite = punto;
            fondo.color = new Color(Velo.r, Velo.g, Velo.b, 0.8f);
            promptOriginal = panel.Find("Texto")?.GetComponent<Text>();
            if (promptOriginal == null) return;
            promptOriginal.color = new Color(0f, 0f, 0f, 0f);
            foreach (Shadow s in promptOriginal.GetComponents<Shadow>()) s.enabled = false;
            promptTexto = Etiqueta(panel, "Texto_Bahia", cursiva, 31, Perla, TextAnchor.MiddleCenter);
            tecla = new GameObject("Tecla", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            tecla.SetParent(panel, false);
            tecla.anchorMin = tecla.anchorMax = new Vector2(0.5f, 0.5f);
            tecla.sizeDelta = new Vector2(40f, 40f);
            Image aro = tecla.GetComponent<Image>();
            aro.sprite = circulo;
            aro.color = new Color(Oro.r, Oro.g, Oro.b, 0.9f);
            aro.raycastTarget = false;
            Text e = Etiqueta(tecla, "E", nombres, 24, Oro, TextAnchor.MiddleCenter);
            e.text = "E";
            e.rectTransform.offsetMin = new Vector2(0f, 2f);
        }

        void Dialogo(Transform panel)
        {
            if (panel == null) return;
            var r = (RectTransform)panel;
            r.anchoredPosition = new Vector2(0f, 0f);
            r.sizeDelta = new Vector2(1920f, 360f);
            Image fondo = panel.GetComponent<Image>();
            fondo.sprite = degradadoV;
            fondo.color = new Color(Velo.r, Velo.g, Velo.b, 0.9f);
            Ocultar(panel.Find("Borde"));
            Text hablante = panel.Find("Hablante")?.GetComponent<Text>();
            Text cuerpo = panel.Find("Texto")?.GetComponent<Text>();
            continuarOriginal = panel.Find("Continuar")?.GetComponent<Text>();
            if (hablante != null)
            {
                Estilo(hablante, nombres, 31, Oro);
                hablante.alignment = TextAnchor.UpperCenter;
                Margen(hablante.rectTransform, 360f, 0f, 360f, 92f);
            }
            if (cuerpo != null)
            {
                Estilo(cuerpo, texto, 35, Perla);
                cuerpo.alignment = TextAnchor.UpperCenter;
                cuerpo.lineSpacing = 1.08f;
                Margen(cuerpo.rectTransform, 380f, 40f, 380f, 150f);
            }
            if (continuarOriginal != null)
            {
                continuarOriginal.color = new Color(0f, 0f, 0f, 0f);
                foreach (Shadow sh in continuarOriginal.GetComponents<Shadow>()) sh.enabled = false;
            }
            // Ornamento bajo el nombre: dos líneas finas y un rombo.
            Linea(panel, "Linea_I", new Vector2(0.5f, 1f), new Vector2(-96f, -142f), new Vector2(150f, 1.5f), new Color(Oro.r, Oro.g, Oro.b, 0.5f), true, true);
            Linea(panel, "Linea_D", new Vector2(0.5f, 1f), new Vector2(96f, -142f), new Vector2(150f, 1.5f), new Color(Oro.r, Oro.g, Oro.b, 0.5f), true);
            Image centro = Diamante(panel, "Rombo_Nombre", 9f, Oro);
            centro.rectTransform.anchorMin = centro.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            centro.rectTransform.anchoredPosition = new Vector2(0f, -142f);
            rombo = Diamante(panel, "Rombo_Continuar", 12f, Oro);
            rombo.rectTransform.anchorMin = rombo.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            rombo.rectTransform.anchoredPosition = new Vector2(0f, 34f);
        }

        void Mensaje(Transform panel)
        {
            if (panel == null) return;
            ((RectTransform)panel).anchoredPosition = new Vector2(0f, 300f);
            Velado(panel, 0.5f);
            Text t = panel.Find("Texto")?.GetComponent<Text>();
            if (t != null)
            {
                Estilo(t, cursiva, 33, Perla);
                Sombra(t, 0.75f);
            }
        }

        void Destacado(Transform panel)
        {
            if (panel == null) return;
            Velado(panel, 0.55f);
            Text t = panel.Find("Texto")?.GetComponent<Text>();
            if (t == null) return;
            Estilo(t, texto, 56, Oro);
            foreach (Outline o in t.GetComponents<Outline>()) o.enabled = false;
            Sombra(t, 0.8f);
            Linea(panel, "Linea_Destacado", new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(420f, 1.5f), new Color(Oro.r, Oro.g, Oro.b, 0.55f), false);
            Image d = Diamante(panel, "Rombo_Destacado", 10f, Oro);
            d.rectTransform.anchorMin = d.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            d.rectTransform.anchoredPosition = new Vector2(0f, 18f);
        }

        void Titulo(Transform panel)
        {
            if (panel == null) return;
            Text t = panel.Find("Titulo")?.GetComponent<Text>();
            Text s = panel.Find("Subtitulo")?.GetComponent<Text>();
            if (t != null) { Estilo(t, texto, 82, Perla); Sombra(t, 0.7f); }
            if (s != null) { Estilo(s, cursiva, 36, Oro); Sombra(s, 0.7f); }
            Linea(panel, "Linea_Titulo", new Vector2(0.5f, 0.5f), new Vector2(0f, -8f), new Vector2(360f, 1.5f), new Color(Oro.r, Oro.g, Oro.b, 0.55f), false);
        }

        // ------------------------------------------------------------------ Utilidades

        void Estilo(Text t, Font f, int talla, Color color)
        {
            t.font = f != null ? f : texto;
            t.fontSize = talla;
            t.fontStyle = FontStyle.Normal;
            t.color = color;
            vestidos.Add(t);
        }

        static void Sombra(Text t, float alfa)
        {
            Shadow s = t.GetComponent<Shadow>();
            if (s == null) s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0.02f, alfa);
            s.effectDistance = new Vector2(1.5f, -2f);
        }

        Text Etiqueta(Transform padre, string nombre, Font f, int talla, Color color, TextAnchor alinea)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Text));
            var r = (RectTransform)go.transform;
            r.SetParent(padre, false);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            Text t = go.GetComponent<Text>();
            Estilo(t, f, talla, color);
            t.alignment = alinea;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            Sombra(t, 0.6f);
            return t;
        }

        /// <summary>Un velo ovalado muy suave detrás del texto: se lee sobre la piedra clara sin tapar el paisaje.</summary>
        static void Velado(Transform panel, float alfa)
        {
            Image fondo = panel.GetComponent<Image>();
            if (fondo == null) return;
            fondo.sprite = punto;
            fondo.color = new Color(Velo.r, Velo.g, Velo.b, alfa);
            var r = (RectTransform)panel;
            r.sizeDelta = new Vector2(Mathf.Min(r.sizeDelta.x, 1300f), r.sizeDelta.y + 40f);
        }

        static void Margen(RectTransform r, float izq, float abajo, float der, float arriba)
        {
            r.offsetMin = new Vector2(izq, abajo);
            r.offsetMax = new Vector2(-der, -arriba);
        }

        static void Ocultar(Transform t)
        {
            if (t != null) t.gameObject.SetActive(false);
        }

        static Image Diamante(Transform padre, string nombre, float lado, Color color)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            var r = (RectTransform)go.transform;
            r.SetParent(padre, false);
            r.sizeDelta = new Vector2(lado, lado);
            r.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Image i = go.GetComponent<Image>();
            i.color = color;
            i.raycastTarget = false;
            return i;
        }

        static void Linea(Transform padre, string nombre, Vector2 ancla, Vector2 pos, Vector2 tam, Color color, bool desvanece, bool invertida = false)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            var r = (RectTransform)go.transform;
            r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = ancla;
            r.pivot = new Vector2(ancla.x == 0f ? 0f : 0.5f, 0.5f);
            r.anchoredPosition = pos;
            r.sizeDelta = tam;
            if (invertida) r.localScale = new Vector3(-1f, 1f, 1f);
            Image i = go.GetComponent<Image>();
            i.sprite = desvanece ? degradadoH : null;
            i.color = color;
            i.raycastTarget = false;
        }

        /// <summary>Texturas pequeñas hechas por código: no hace falta ningún recurso de imagen.</summary>
        static void Sprites()
        {
            if (degradadoV != null)
                return;
            var v = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++)
            {
                // Denso donde va el texto y desvanecido arriba: no se ve el borde del panel.
                float k = y / 63f;
                float a = k < 0.6f ? 1f : Mathf.Pow(1f - (k - 0.6f) / 0.4f, 1.8f);
                v.SetPixel(0, y, new Color(1f, 1f, 1f, a));
            }
            v.Apply();
            degradadoV = Sprite.Create(v, new Rect(0, 0, 1, 64), new Vector2(0.5f, 0.5f));

            var h = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 64; x++)
                h.SetPixel(x, 0, new Color(1f, 1f, 1f, Mathf.Pow(1f - x / 63f, 1.3f)));
            h.Apply();
            degradadoH = Sprite.Create(h, new Rect(0, 0, 64, 1), new Vector2(0.5f, 0.5f));

            const int n = 64;
            var c = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var p = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x - n / 2f + 0.5f) / (n / 2f), dy = (y - n / 2f + 0.5f) / (n / 2f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float aro = Mathf.Clamp01(1f - Mathf.Abs(d - 0.86f) * 22f);
                    c.SetPixel(x, y, new Color(1f, 1f, 1f, aro));
                    // Velo ovalado para la indicación: denso en el centro y nada en los bordes.
                    float e = Mathf.Sqrt(dx * dx * 1f + dy * dy * 1f);
                    p.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(1f - e) * Mathf.Clamp01(1f - e) * 1.6f));
                }
            c.Apply();
            p.Apply();
            circulo = Sprite.Create(c, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
            punto = Sprite.Create(p, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        }
    }
}
