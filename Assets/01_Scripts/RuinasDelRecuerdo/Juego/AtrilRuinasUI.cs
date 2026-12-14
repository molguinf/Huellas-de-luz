using System;
using HuellasDeLuz.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HuellasDeLuz.Ruinas
{
    /// <summary>
    /// Panel del atril de Silas (A4), con la composición del HUD de las Ruinas y la estética de Bahía: velo carbón, perla y
    /// oro, Cormorant. Tres ranuras (I, II, III): pulsar una ranura —o 1, 2, 3— la cambia por la siguiente página que se
    /// lleva (o la deja vacía); si esa página ya estaba en otra ranura, las dos se intercambian. «Comprobar el orden» (Intro)
    /// y «Dejar el atril» (Esc). Cuenta como panel modal del HUD: bloquea el control y muestra el cursor.
    /// </summary>
    public class AtrilRuinasUI : MonoBehaviour
    {
        static readonly Color Carbon = new Color(0.02f, 0.03f, 0.07f, 0.9f);
        static readonly string[] Romanos = { "I", "II", "III" };

        A4PaginasPerdidas acertijo;
        HudRuinas hud;
        GameObject raiz;
        readonly Text[] simbolo = new Text[3], titulo = new Text[3];
        readonly Image[] marco = new Image[3];
        Text respuesta, llevas;

        public bool Abierto => raiz != null && raiz.activeSelf;
        public string Respuesta => respuesta != null ? respuesta.text : "";

        public static AtrilRuinasUI Crear(HudRuinas hud, A4PaginasPerdidas acertijo)
        {
            var ui = hud.gameObject.AddComponent<AtrilRuinasUI>();
            ui.hud = hud;
            ui.acertijo = acertijo;
            ui.Construir(hud.Canvas.transform);
            hud.PanelAcertijoAbierto = () => ui.Abierto;
            hud.CerrarPanelAcertijo = ui.Cerrar;
            return ui;
        }

        void Construir(Transform canvas)
        {
            RectTransform r = Caja(canvas, "Atril_Silas", new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(1240f, 660f), Carbon);
            raiz = r.gameObject;
            Caja(r, "Linea", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1240f, 2f), EstiloHuellas.Oro);
            Text t = Texto(r, "Titulo", "El atril de Silas", 50, EstiloHuellas.Oro, new Vector2(0.5f, 1f), new Vector2(0f, -62f), new Vector2(1100f, 70f), TextAnchor.MiddleCenter);
            t.font = EstiloHuellas.Nombres;
            Text sub = Texto(r, "Subtitulo", "Coloca las páginas en el orden en que ocurrieron.", 28, EstiloHuellas.Niebla, new Vector2(0.5f, 1f), new Vector2(0f, -118f), new Vector2(1100f, 44f), TextAnchor.MiddleCenter);
            sub.font = EstiloHuellas.Cursiva;

            for (int i = 0; i < 3; i++)
            {
                int ranura = i + 1;
                RectTransform c = Caja(r, "Ranura_" + ranura, new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 380f, 40f), new Vector2(340f, 250f), new Color(1f, 1f, 1f, 0.05f));
                marco[i] = c.GetComponent<Image>();
                marco[i].raycastTarget = true;
                Button b = c.gameObject.AddComponent<Button>();
                b.targetGraphic = marco[i];
                ColorBlock cb = b.colors; cb.highlightedColor = new Color(1f, 0.86f, 0.66f); cb.selectedColor = cb.highlightedColor; b.colors = cb;
                b.onClick.AddListener(() => Cambiar(ranura));
                Text n = Texto(c, "Numero", Romanos[i], 40, EstiloHuellas.Oro, new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(300f, 54f), TextAnchor.MiddleCenter);
                n.font = EstiloHuellas.Nombres;
                Caja(c, "Filete", new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(60f, 1.5f), new Color(EstiloHuellas.Oro.r, EstiloHuellas.Oro.g, EstiloHuellas.Oro.b, 0.6f));
                simbolo[i] = Texto(c, "Simbolo", "", 34, EstiloHuellas.Perla, new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(320f, 50f), TextAnchor.MiddleCenter);
                titulo[i] = Texto(c, "Pagina", "", 25, EstiloHuellas.Niebla, new Vector2(0.5f, 0.5f), new Vector2(0f, -46f), new Vector2(310f, 70f), TextAnchor.MiddleCenter);
                titulo[i].font = EstiloHuellas.Cursiva;
                Texto(c, "Tecla", $"[{ranura}]  Cambiar", 20, new Color(EstiloHuellas.Niebla.r, EstiloHuellas.Niebla.g, EstiloHuellas.Niebla.b, 0.7f),
                    new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(300f, 30f), TextAnchor.MiddleCenter);
            }

            llevas = Texto(r, "Llevas", "", 24, EstiloHuellas.Niebla, new Vector2(0.5f, 0.5f), new Vector2(0f, -122f), new Vector2(1100f, 36f), TextAnchor.MiddleCenter);
            respuesta = Texto(r, "Respuesta", "", 27, EstiloHuellas.Perla, new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(1100f, 70f), TextAnchor.MiddleCenter);
            respuesta.font = EstiloHuellas.Cursiva;

            UiKit.Button(r, "Comprobar el orden  [Intro]", new Vector2(0.5f, 0f), new Vector2(-320f, 60f), new Vector2(420f, 62f), Comprobar);
            UiKit.Button(r, "Retirar todas", new Vector2(0.5f, 0f), new Vector2(60f, 60f), new Vector2(280f, 62f), () => { acertijo.RetirarTodas(); respuesta.text = ""; Refrescar(); });
            UiKit.Button(r, "Dejar el atril  [Esc]", new Vector2(0.5f, 0f), new Vector2(400f, 60f), new Vector2(320f, 62f), Cerrar);
            foreach (Text x in r.GetComponentsInChildren<Text>(true)) if (x.font == UiKit.Font) x.font = EstiloHuellas.Texto;
            raiz.SetActive(false);
        }

        public void Abrir()
        {
            respuesta.text = "";
            Refrescar();
            raiz.SetActive(true);
            hud.SetIndicacion(null);
        }

        public void Cerrar()
        {
            if (!Abierto) return;
            raiz.SetActive(false);
            acertijo.AlCerrarAtril();
        }

        public void Cambiar(int ranura)
        {
            acertijo.Cambiar(ranura);
            respuesta.text = "";
            Refrescar();
        }

        public void Comprobar()
        {
            string r = acertijo.Comprobar();
            if (Abierto) { respuesta.text = r; Refrescar(); }
        }

        void Refrescar()
        {
            for (int i = 0; i < 3; i++)
            {
                int p = acertijo.EnRanura(i + 1);
                simbolo[i].text = p == 0 ? "vacía" : Mayuscula(A4PaginasPerdidas.Simbolos[p - 1]);
                simbolo[i].color = p == 0 ? new Color(EstiloHuellas.Niebla.r, EstiloHuellas.Niebla.g, EstiloHuellas.Niebla.b, 0.55f) : EstiloHuellas.Perla;
                titulo[i].text = p == 0 ? "" : A4PaginasPerdidas.Titulos[p - 1];
            }
            int sueltas = 0;
            var nombres = new System.Collections.Generic.List<string>();
            for (int p = 1; p <= 3; p++)
            {
                if (!acertijo.Recogida(p)) continue;
                bool puesta = false;
                for (int r = 1; r <= 3; r++) puesta |= acertijo.EnRanura(r) == p;
                if (!puesta) { sueltas++; nombres.Add(A4PaginasPerdidas.Simbolos[p - 1]); }
            }
            llevas.text = acertijo.Recogidas == 0 ? "Todavía no llevas ninguna página. Están en los nichos del Archivo."
                : sueltas == 0 ? $"Todas las páginas que llevas están en el atril ({acertijo.Recogidas} de 3)."
                : "Páginas en la mano: " + string.Join(", ", nombres) + ".";
        }

        static string Mayuscula(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        void Update()
        {
            if (!Abierto) return;
            Keyboard k = Keyboard.current;
            if (k == null) return;
            if (k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame) Cambiar(1);
            else if (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame) Cambiar(2);
            else if (k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame) Cambiar(3);
            else if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) Comprobar();
        }

        // ---------------------------------------------------------------- piezas

        static RectTransform Caja(Transform padre, string nombre, Vector2 ancla, Vector2 pos, Vector2 tam, Color color)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            var r = (RectTransform)go.transform;
            r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = ancla;
            r.anchoredPosition = pos;
            r.sizeDelta = tam;
            Image im = go.GetComponent<Image>();
            im.color = color;
            im.raycastTarget = false;
            return r;
        }

        static Text Texto(Transform padre, string nombre, string texto, int tam, Color color, Vector2 ancla, Vector2 pos, Vector2 caja, TextAnchor alineacion)
        {
            Text t = UiKit.Label(padre, nombre, texto, tam, color, alineacion, ancla, pos, caja);
            t.font = EstiloHuellas.Texto;
            return t;
        }
    }
}
