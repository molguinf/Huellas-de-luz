using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HuellasDeLuz.UI
{
    /// <summary>
    /// La interfaz de la Bahía en los mundos que la siguen. Cada mundo (El Rescoldo, Las Ruinas, Los Jardines, El Reino)
    /// construye su HUD con las mismas piezas y los mismos nombres; este componente, común a todos, las viste con la
    /// receta de InterfazBahia: tipografía Cormorant, velos degradados en lugar de paneles opacos, un rombo y una línea
    /// fina como único ornamento, perla y oro apagado, la tecla en un círculo pequeño y el diálogo a lo ancho de la pantalla.
    /// No toca la Bahía (que se viste con su propio InterfazBahia) ni el comportamiento de cada HUD: solo su aspecto.
    /// </summary>
    [DefaultExecutionOrder(60)]
    public class InterfazMundo : MonoBehaviour
    {
        static readonly Color Perla = EstiloHuellas.Perla, Oro = EstiloHuellas.Oro, Niebla = EstiloHuellas.Niebla;
        static readonly Color Velo = new Color(0.02f, 0.03f, 0.07f, 1f);
        static Sprite degradadoV, degradadoH, circulo, punto;

        RectTransform raiz;
        Text accionOriginal, accionTexto, tecla, avanzarOriginal;
        RectTransform aro;
        Image romboContinuar;
        readonly HashSet<Object> vestidos = new HashSet<Object>();
        float repaso;

        public bool Aplicada { get; private set; }

        /// <summary>Viste el lienzo del HUD de un mundo. Se llama una vez, después de construirlo.</summary>
        public static InterfazMundo Vestir(Canvas canvas)
        {
            if (canvas == null) return null;
            var i = canvas.gameObject.GetComponent<InterfazMundo>();
            if (i == null) i = canvas.gameObject.AddComponent<InterfazMundo>();
            i.Aplicar();
            return i;
        }

        void Aplicar()
        {
            if (Aplicada) return;
            Sprites();
            raiz = (RectTransform)transform;
            Objetivo(raiz.Find("Objetivo_Actual"));
            Indicacion(raiz.Find("Interaccion_Contextual"));
            Aviso(raiz.Find("Aviso"));
            Dialogo(raiz.Find("Dialogo"));
            Teclas(raiz.Find("Acceso_Diario"));
            Eco(raiz.Find("Eco_Activo"));
            Aplicada = true;
        }

        void LateUpdate()
        {
            if (!Aplicada) return;
            // La indicación llega como «[E]  Hablar con…»: aquí se muestra sin la tecla, que va en su círculo.
            if (accionOriginal != null)
            {
                string t = accionOriginal.text ?? "";
                string letra = "E";
                if (t.StartsWith("["))
                {
                    int cierre = t.IndexOf(']');
                    if (cierre > 1 && cierre < 8) { letra = t.Substring(1, cierre - 1); t = t.Substring(cierre + 1).Trim(); }
                }
                if (accionTexto.text != t || tecla.text != letra)
                {
                    accionTexto.text = t;
                    tecla.text = letra;
                    float ancho = Mathf.Min(accionTexto.preferredWidth, 900f);
                    float lado = Mathf.Max(40f, 22f + 14f * letra.Length);
                    aro.sizeDelta = new Vector2(lado, 40f);
                    aro.anchoredPosition = new Vector2(-ancho * 0.5f - lado * 0.5f - 14f, 0f);
                    aro.gameObject.SetActive(!string.IsNullOrEmpty(t));
                }
            }
            if (romboContinuar != null && avanzarOriginal != null)
            {
                romboContinuar.enabled = avanzarOriginal.gameObject.activeInHierarchy && !string.IsNullOrEmpty(avanzarOriginal.text);
                romboContinuar.color = new Color(Oro.r, Oro.g, Oro.b, 0.45f + 0.45f * Mathf.Sin(Time.unscaledTime * 3f));
            }
            // El título del mundo y otras placas se crean al vuelo: se visten al aparecer.
            if (Time.unscaledTime > repaso)
            {
                repaso = Time.unscaledTime + 0.1f;
                foreach (Transform h in raiz)
                    if (h.name == "Título del mundo" && !vestidos.Contains(h)) Titulo(h);
            }
        }

        // ------------------------------------------------------------------ Piezas

        void Objetivo(Transform panel)
        {
            if (panel == null) return;
            var r = (RectTransform)panel;
            r.anchoredPosition = new Vector2(46f, -38f);
            r.sizeDelta = new Vector2(780f, 92f);
            Fondo(panel, degradadoH, 0.42f);
            Ocultar(panel.Find("Acento"));
            Text zona = panel.Find("Zona")?.GetComponent<Text>();
            if (zona != null)
            {
                Estilo(zona, EstiloHuellas.Texto, 19, new Color(Oro.r, Oro.g, Oro.b, 0.8f));
                Margen(zona.rectTransform, 44f, 60f, 16f, 4f);
                zona.alignment = TextAnchor.UpperLeft;
            }
            Text texto = panel.Find("Objetivo")?.GetComponent<Text>();
            if (texto != null)
            {
                Estilo(texto, EstiloHuellas.Cursiva, 29, Perla);
                Margen(texto.rectTransform, 44f, 6f, 16f, 26f);
                texto.alignment = TextAnchor.MiddleLeft;
                Sombra(texto, 0.6f);
            }
            Image d = Diamante(panel, "Rombo_Objetivo", 11f, Oro);
            d.rectTransform.anchorMin = d.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            d.rectTransform.anchoredPosition = new Vector2(22f, -8f);
            Linea(panel, "Linea_Objetivo", new Vector2(0f, 0f), new Vector2(18f, 0f), new Vector2(520f, 1.5f), new Color(Oro.r, Oro.g, Oro.b, 0.45f), true);
        }

        void Indicacion(Transform panel)
        {
            if (panel == null) return;
            var r = (RectTransform)panel;
            r.anchoredPosition = new Vector2(0f, 250f);
            r.sizeDelta = new Vector2(1100f, 64f);
            Fondo(panel, punto, 0.8f);
            accionOriginal = panel.Find("Accion")?.GetComponent<Text>();
            if (accionOriginal == null) return;
            accionOriginal.color = new Color(0f, 0f, 0f, 0f);
            foreach (Shadow s in accionOriginal.GetComponents<Shadow>()) s.enabled = false;
            accionTexto = Etiqueta(panel, "Texto_Huellas", EstiloHuellas.Cursiva, 31, Perla, TextAnchor.MiddleCenter);
            aro = new GameObject("Tecla", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            aro.SetParent(panel, false);
            aro.anchorMin = aro.anchorMax = new Vector2(0.5f, 0.5f);
            aro.sizeDelta = new Vector2(40f, 40f);
            Image i = aro.GetComponent<Image>();
            i.sprite = circulo;
            i.type = Image.Type.Simple;
            i.color = new Color(Oro.r, Oro.g, Oro.b, 0.9f);
            i.raycastTarget = false;
            tecla = Etiqueta(aro, "E", EstiloHuellas.Nombres, 24, Oro, TextAnchor.MiddleCenter);
            tecla.text = "E";
            tecla.rectTransform.offsetMin = new Vector2(0f, 2f);
        }

        void Aviso(Transform panel)
        {
            if (panel == null) return;
            var r = (RectTransform)panel;
            // Como los mensajes de la Bahía: centrados en la parte alta, sobre un velo ovalado.
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = new Vector2(0f, 300f);
            r.sizeDelta = new Vector2(1300f, 130f);
            Fondo(panel, punto, 0.5f);
            Text t = panel.Find("Texto")?.GetComponent<Text>();
            if (t == null) return;
            Estilo(t, EstiloHuellas.Cursiva, 32, Perla);
            t.alignment = TextAnchor.MiddleCenter;
            Margen(t.rectTransform, 120f, 10f, 120f, 10f);
            Sombra(t, 0.75f);
        }

        void Dialogo(Transform panel)
        {
            if (panel == null) return;
            var r = (RectTransform)panel;
            r.anchoredPosition = Vector2.zero;
            r.sizeDelta = new Vector2(1920f, 360f);
            Fondo(panel, degradadoV, 0.9f);
            Ocultar(panel.Find("Linea"));
            Text hablante = panel.Find("Hablante")?.GetComponent<Text>();
            Text cuerpo = panel.Find("Subtitulos")?.GetComponent<Text>();
            avanzarOriginal = panel.Find("Avanzar")?.GetComponent<Text>();
            if (hablante != null)
            {
                Estilo(hablante, EstiloHuellas.Nombres, 31, Oro);
                hablante.alignment = TextAnchor.UpperCenter;
                Margen(hablante.rectTransform, 360f, 0f, 360f, 92f);
            }
            if (cuerpo != null)
            {
                // El cuerpo conserva su fuente (cursiva en las acotaciones, la normal en lo que se dice).
                cuerpo.fontSize = 35;
                cuerpo.color = Perla;
                cuerpo.alignment = TextAnchor.UpperCenter;
                cuerpo.lineSpacing = 1.08f;
                Margen(cuerpo.rectTransform, 380f, 40f, 380f, 150f);
                vestidos.Add(cuerpo);
            }
            if (avanzarOriginal != null)
            {
                avanzarOriginal.color = new Color(0f, 0f, 0f, 0f);
                foreach (Shadow sh in avanzarOriginal.GetComponents<Shadow>()) sh.enabled = false;
            }
            Linea(panel, "Linea_I", new Vector2(0.5f, 1f), new Vector2(-96f, -142f), new Vector2(150f, 1.5f), new Color(Oro.r, Oro.g, Oro.b, 0.5f), true, true);
            Linea(panel, "Linea_D", new Vector2(0.5f, 1f), new Vector2(96f, -142f), new Vector2(150f, 1.5f), new Color(Oro.r, Oro.g, Oro.b, 0.5f), true);
            Image centro = Diamante(panel, "Rombo_Nombre", 9f, Oro);
            centro.rectTransform.anchorMin = centro.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            centro.rectTransform.anchoredPosition = new Vector2(0f, -142f);
            romboContinuar = Diamante(panel, "Rombo_Continuar", 12f, Oro);
            romboContinuar.rectTransform.anchorMin = romboContinuar.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            romboContinuar.rectTransform.anchoredPosition = new Vector2(0f, 34f);
        }

        /// <summary>La línea de teclas al pie, con «Q · Si te pierdes» primero: sin caja, sobre un velo que se desvanece.</summary>
        void Teclas(Transform panel)
        {
            if (panel == null) return;
            var r = (RectTransform)panel;
            r.sizeDelta = new Vector2(1500f, 46f);
            r.anchoredPosition = new Vector2(0f, 12f);
            Fondo(panel, punto, 0.42f);
            foreach (Text t in panel.GetComponentsInChildren<Text>(true))
            {
                Estilo(t, EstiloHuellas.Cursiva, 23, new Color(Niebla.r, Niebla.g, Niebla.b, 0.85f));
                Sombra(t, 0.6f);
            }
        }

        void Eco(Transform panel)
        {
            if (panel == null) return;
            Fondo(panel, punto, 0.55f);
        }

        void Titulo(Transform placa)
        {
            vestidos.Add(placa);
            var r = (RectTransform)placa;
            r.anchoredPosition = new Vector2(0f, 200f);
            r.sizeDelta = new Vector2(1600f, 230f);
            Fondo(placa, punto, 0.32f);
            Text nombre = placa.Find("Nombre")?.GetComponent<Text>();
            Text capitulo = placa.Find("Capítulo")?.GetComponent<Text>();
            if (nombre != null)
            {
                Estilo(nombre, EstiloHuellas.Texto, 82, Perla);
                nombre.alignment = TextAnchor.UpperCenter;
                Margen(nombre.rectTransform, 0f, 110f, 0f, 6f);
                Sombra(nombre, 0.7f);
            }
            if (capitulo != null)
            {
                Estilo(capitulo, EstiloHuellas.Cursiva, 36, Oro);
                capitulo.alignment = TextAnchor.LowerCenter;
                Margen(capitulo.rectTransform, 0f, 26f, 0f, 120f);
                Sombra(capitulo, 0.7f);
            }
            Transform linea = placa.Find("Línea");
            if (linea != null)
            {
                var l = (RectTransform)linea;
                l.anchorMin = l.anchorMax = l.pivot = new Vector2(0.5f, 0.5f);
                l.anchoredPosition = new Vector2(0f, -8f);
                l.sizeDelta = new Vector2(360f, 1.5f);
                Image li = linea.GetComponent<Image>();
                if (li != null) { li.sprite = null; li.color = new Color(Oro.r, Oro.g, Oro.b, 0.55f); }
            }
        }

        // ------------------------------------------------------------------ Utilidades (la misma receta que InterfazBahia)

        void Estilo(Text t, Font f, int talla, Color color)
        {
            t.font = f != null ? f : EstiloHuellas.Texto;
            t.fontSize = talla;
            t.fontStyle = FontStyle.Normal;
            t.color = color;
            vestidos.Add(t);
        }

        static void Fondo(Transform panel, Sprite sprite, float alfa)
        {
            Image fondo = panel.GetComponent<Image>();
            if (fondo == null) return;
            fondo.sprite = sprite;
            fondo.type = Image.Type.Simple;
            fondo.color = new Color(Velo.r, Velo.g, Velo.b, alfa);
        }

        static void Sombra(Text t, float alfa)
        {
            Shadow s = t.GetComponent<Shadow>();
            if (s == null) s = t.gameObject.AddComponent<Shadow>();
            s.enabled = true;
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

        static void Margen(RectTransform r, float izq, float abajo, float der, float arriba)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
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

        /// <summary>Texturas pequeñas hechas por código, las mismas que dibuja InterfazBahia.</summary>
        static void Sprites()
        {
            if (degradadoV != null) return;
            var v = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++)
            {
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
                    c.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(1f - Mathf.Abs(d - 0.86f) * 22f)));
                    p.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d) * 1.6f));
                }
            c.Apply();
            p.Apply();
            circulo = Sprite.Create(c, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
            punto = Sprite.Create(p, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        }
    }
}
