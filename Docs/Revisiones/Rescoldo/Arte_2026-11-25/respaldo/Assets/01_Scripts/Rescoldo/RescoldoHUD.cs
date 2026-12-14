using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace HuellasDeLuz.Rescoldo
{
    /// <summary>Presentación uGUI local. No usa UiKit, GameHUD, PauseMenu ni Guion.</summary>
    [DefaultExecutionOrder(-150)]
    public class RescoldoHUD : MonoBehaviour
    {
        static readonly Color Carbon = new Color(0.114f, 0.102f, 0.133f, 0.96f);
        static readonly Color Claro = new Color(0.94f, 0.91f, 0.88f);
        static readonly Color Ambar = new Color(0.95f, 0.70f, 0.42f);
        static readonly Color Suave = new Color(0.77f, 0.73f, 0.70f);
        Font fuente;
        Canvas canvas;
        GameObject objetivo, indicacion, dialogo, cuaderno, pausa, accesoDiario;
        Text textoObjetivo, textoIndicacion, hablante, textoDialogo, continuar, aviso, lectura;
        CanvasGroup grupoObjetivo, grupoIndicacion, grupoAviso, fundido;
        RectTransform listaContenido, lecturaContenido;
        ScrollRect listaScroll, lecturaScroll;
        readonly List<GameObject> botonesNotas = new List<GameObject>();
        readonly List<Text> etiquetasCategorias = new List<Text>();
        readonly List<string> paginas = new List<string>();
        ProgresoRescoldo progreso;
        string categoria = "Pistas", seleccion = "";
        string objetivoActual = "";
        float hastaAviso, revelado;
        int pagina;
        bool avisoError, habilitada;
        Action alCerrarDialogo;
        int cuerpo = 32;
        RectTransform mapaPanel;
        MapaRescoldoUI mapa;
        public Action SolicitarRecordatorio, SolicitarGuardar;
        public bool DialogoAbierto => dialogo != null && dialogo.activeSelf;
        public bool DiarioAbierto => cuaderno != null && cuaderno.activeSelf;
        public bool PausaAbierta => pausa != null && pausa.activeSelf;
        public bool Modal => DialogoAbierto || DiarioAbierto || PausaAbierta;
        public bool IndicacionVisible => indicacion.activeSelf && !string.IsNullOrEmpty(textoIndicacion.text);
        public bool ObjetivoVisible => grupoObjetivo.alpha > 0.01f;
        public string TextoLectura => lectura.text;
        public string TextoIndicacion => textoIndicacion.text;
        public int NumeroPaginas => paginas.Count;
        public Canvas Canvas => canvas;

        void Awake()
        {
            fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            cuerpo = Mathf.Clamp(PlayerPrefs.GetInt("rescoldo.ui.cuerpo", 32), 30, 38);
            Construir();
            dialogo.SetActive(false); cuaderno.SetActive(false); pausa.SetActive(false);
            objetivo.SetActive(false); indicacion.SetActive(false);
        }
        void Start()
        {
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var go = new GameObject("Eventos_UI_Rescoldo", typeof(EventSystem), typeof(InputSystemUIInputModule));
                go.transform.SetParent(transform, false);
            }
        }
        public void Conectar(ProgresoRescoldo estado) => progreso = estado;
        public void Habilitar(bool valor)
        {
            habilitada = valor;
            if (!valor) SetIndicacion(null);
        }
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            accesoDiario.SetActive(habilitada && !Modal);
            bool mostrarObjetivo = habilitada && !Modal && !string.IsNullOrEmpty(objetivoActual);
            objetivo.SetActive(mostrarObjetivo || grupoObjetivo.alpha > 0.01f);
            grupoObjetivo.alpha = Mathf.MoveTowards(grupoObjetivo.alpha, mostrarObjetivo ? 1f : 0f, dt * 4f);
            grupoAviso.alpha = Mathf.MoveTowards(grupoAviso.alpha,
                habilitada && !Modal && (avisoError || Time.unscaledTime < hastaAviso) ? 1f : 0f, dt * 4f);
            if (DialogoAbierto && paginas.Count > 0)
            {
                string linea = paginas[pagina];
                revelado = Mathf.Min(linea.Length, revelado + 45f * dt);
                textoDialogo.text = linea.Substring(0, (int)revelado);
                continuar.text = revelado < linea.Length ? "[E]  Mostrar texto" : "[E]  Continuar";
            }
        }
        public void MostrarObjetivo(string texto)
        {
            objetivoActual = texto;
            textoObjetivo.text = texto;
        }
        public void OcultarObjetivo() => objetivoActual = "";
        public void SetIndicacion(string texto)
        {
            bool mostrar = habilitada && !Modal && !string.IsNullOrEmpty(texto);
            indicacion.SetActive(mostrar);
            textoIndicacion.text = mostrar ? "[E]   " + texto : "";
            grupoIndicacion.alpha = mostrar ? 1f : 0f;
        }
        public void Avisar(string texto, bool error = false)
        {
            if (avisoError && !error) return;
            aviso.text = texto;
            avisoError = error;
            hastaAviso = Time.unscaledTime + 3.5f;
        }
        public void LimpiarError() { avisoError = false; hastaAviso = 0f; }
        public void AbrirDialogo(string nombre, IList<string> lineas, Action alFinal)
        {
            if (Modal) return;
            paginas.Clear();
            foreach (string linea in lineas)
            {
                var actual = new StringBuilder();
                foreach (string palabra in linea.Split(new[] { ' ', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    if (actual.Length > 0 && actual.Length + palabra.Length + 1 > 145)
                    { paginas.Add(actual.ToString()); actual.Clear(); }
                    if (actual.Length > 0) actual.Append(' ');
                    actual.Append(palabra);
                }
                if (actual.Length > 0) paginas.Add(actual.ToString());
            }
            if (paginas.Count == 0) { alFinal?.Invoke(); return; }
            pagina = 0; revelado = 0;
            hablante.text = nombre;
            textoDialogo.text = "";
            alCerrarDialogo = alFinal;
            dialogo.SetActive(true);
            SetIndicacion(null);
        }
        public void AvanzarDialogo()
        {
            if (!DialogoAbierto) return;
            if (revelado < paginas[pagina].Length)
            { revelado = paginas[pagina].Length; textoDialogo.text = paginas[pagina]; return; }
            pagina++;
            if (pagina < paginas.Count) { revelado = 0; textoDialogo.text = ""; return; }
            dialogo.SetActive(false);
            Action callback = alCerrarDialogo;
            alCerrarDialogo = null;
            callback?.Invoke();
        }
        public void AbrirDiario()
        {
            if (DialogoAbierto) return;
            pausa.SetActive(false); cuaderno.SetActive(true);
            ActualizarDiario(); SetIndicacion(null);
        }
        public void AbrirMapa() { AbrirDiario(); SeleccionarCategoria("Mapa"); }
        public bool MapaAbierto => DiarioAbierto && categoria == "Mapa";
        public void AbrirPausa()
        {
            if (DialogoAbierto) return;
            cuaderno.SetActive(false); pausa.SetActive(true); SetIndicacion(null);
        }
        public void CerrarPaneles() { cuaderno.SetActive(false); pausa.SetActive(false); }
        public void SeleccionarCategoria(string nombre)
        {
            if (Array.IndexOf(ContenidoRescoldo.Categorias, nombre) < 0) return;
            categoria = nombre; seleccion = ""; ActualizarDiario();
        }
        public void SeleccionarNota(string id) { seleccion = id; ActualizarLectura(); }
        public void ActualizarDiario()
        {
            if (progreso == null) return;
            bool verMapa = categoria == "Mapa";
            listaScroll.gameObject.SetActive(!verMapa);
            lecturaScroll.gameObject.SetActive(!verMapa);
            mapaPanel.gameObject.SetActive(verMapa);
            if (verMapa && mapa == null)
            {
                mapa = mapaPanel.gameObject.AddComponent<MapaRescoldoUI>();
                mapa.Inicializar(progreso, FindAnyObjectByType<HuellasDeLuz.Player.PlayerController>());
            }
            foreach (GameObject g in botonesNotas) { g.SetActive(false); Destroy(g); }
            botonesNotas.Clear();
            int i = 0;
            foreach (NotaRescoldo n in ContenidoRescoldo.Notas)
            {
                if (n.Categoria != categoria || !progreso.Tiene(n.Id)) continue;
                string id = n.Id;
                var b = Boton(listaContenido, "Nota_" + i, n.Titulo, new Vector2(0, 1), new Vector2(0, -i * 80), new Vector2(360, 68), () => SeleccionarNota(id));
                botonesNotas.Add(b.gameObject);
                if (string.IsNullOrEmpty(seleccion)) seleccion = id;
                i++;
            }
            listaContenido.sizeDelta = new Vector2(0, Mathf.Max(1, i * 80));
            foreach (Text t in etiquetasCategorias) t.color = t.text == categoria ? Ambar : Suave;
            listaScroll.verticalNormalizedPosition = 1;
            if (!verMapa) ActualizarLectura();
        }
        void ActualizarLectura()
        {
            NotaRescoldo n = ContenidoRescoldo.Nota(seleccion);
            bool valida = n != null && n.Categoria == categoria && progreso.Tiene(n.Id);
            lectura.text = valida
                ? "<color=#F2B26B><size=38>" + n.Titulo + "</size></color>\n\n" + n.Texto
                : "<color=#F2B26B><size=38>" + (categoria == "Páginas" ? "Registro de la Fragua" : categoria) + "</size></color>\n\n" +
                  (categoria == "Páginas" ? "Aún no has encontrado hojas del Registro." : "Todavía no hay nada anotado aquí.");
            UnityEngine.Canvas.ForceUpdateCanvases();
            lecturaContenido.sizeDelta = new Vector2(0, Mathf.Max(lectura.preferredHeight + 32, 100));
            lecturaScroll.verticalNormalizedPosition = 1;
        }
        public void OpacidadFundido(float alpha) => fundido.alpha = Mathf.Clamp01(alpha);

        RectTransform Caja(Transform padre, string nombre, Vector2 ancla, Vector2 posicion, Vector2 tam, Color color)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            var r = go.GetComponent<RectTransform>(); r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = r.pivot = ancla; r.anchoredPosition = posicion; r.sizeDelta = tam;
            Image image = go.GetComponent<Image>(); image.color = color; image.raycastTarget = false;
            return r;
        }
        RectTransform Rellenar(Transform padre, string nombre, Color color, Vector4 margen)
        {
            RectTransform r = Caja(padre, nombre, Vector2.zero, Vector2.zero, Vector2.zero, color);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(margen.x, margen.y); r.offsetMax = new Vector2(-margen.z, -margen.w);
            return r;
        }
        Text Texto(Transform padre, string nombre, string texto, int tam, Color color, Vector4 margen, TextAnchor alineacion = TextAnchor.UpperLeft)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Text));
            var r = go.GetComponent<RectTransform>(); r.SetParent(padre, false);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(margen.x, margen.y); r.offsetMax = new Vector2(-margen.z, -margen.w);
            Text t = go.GetComponent<Text>(); t.font = fuente; t.fontSize = tam; t.color = color; t.text = texto;
            t.alignment = alineacion; t.lineSpacing = 1.15f; t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            return t;
        }
        Button Boton(Transform padre, string nombre, string etiqueta, Vector2 ancla, Vector2 pos, Vector2 tam, Action accion)
        {
            RectTransform r = Caja(padre, nombre, ancla, pos, tam, new Color(0.23f, 0.18f, 0.23f, 1));
            Image image = r.GetComponent<Image>(); image.raycastTarget = true;
            Button b = r.gameObject.AddComponent<Button>(); b.targetGraphic = image;
            ColorBlock c = b.colors; c.highlightedColor = new Color(1, 0.86f, 0.66f); c.selectedColor = c.highlightedColor; b.colors = c;
            b.onClick.AddListener(() => accion?.Invoke());
            Texto(r, "Etiqueta", etiqueta, 28, Claro, new Vector4(16, 6, 16, 6), TextAnchor.MiddleLeft);
            return b;
        }
        ScrollRect Scroll(Transform padre, string nombre, Vector4 margen, out RectTransform contenido)
        {
            RectTransform r = Rellenar(padre, nombre, Color.clear, margen);
            r.GetComponent<Image>().raycastTarget = true;
            r.gameObject.AddComponent<RectMask2D>();
            ScrollRect scroll = r.gameObject.AddComponent<ScrollRect>(); scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 42; scroll.viewport = r;
            var go = new GameObject("Contenido", typeof(RectTransform));
            contenido = go.GetComponent<RectTransform>(); contenido.SetParent(r, false);
            contenido.anchorMin = new Vector2(0, 1); contenido.anchorMax = Vector2.one; contenido.pivot = new Vector2(0, 1);
            contenido.anchoredPosition = Vector2.zero; contenido.sizeDelta = Vector2.zero;
            scroll.content = contenido;
            return scroll;
        }
        void Construir()
        {
            var go = new GameObject("Rescoldo_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false); canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 40;
            CanvasScaler scaler = go.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
            RectTransform root = go.GetComponent<RectTransform>();
            RectTransform o = Caja(root, "Objetivo_Actual", new Vector2(0, 1), new Vector2(48, -48), new Vector2(700, 112), Carbon);
            objetivo = o.gameObject; grupoObjetivo = objetivo.AddComponent<CanvasGroup>(); grupoObjetivo.alpha = 0;
            Caja(o, "Acento", Vector2.zero, Vector2.zero, new Vector2(3, 112), Ambar);
            Texto(o, "Zona", "EL OJO", 20, Ambar, new Vector4(24, 70, 20, 12));
            textoObjetivo = Texto(o, "Objetivo", "", 28, Claro, new Vector4(24, 14, 20, 42));
            RectTransform p = Caja(root, "Interaccion_Contextual", new Vector2(0.5f, 0), new Vector2(0, 104), new Vector2(620, 64), Carbon);
            indicacion = p.gameObject; grupoIndicacion = indicacion.AddComponent<CanvasGroup>();
            textoIndicacion = Texto(p, "Accion", "", 28, Claro, new Vector4(18, 8, 18, 8), TextAnchor.MiddleCenter);
            RectTransform ayuda = Caja(root, "Acceso_Diario", new Vector2(1, 0), new Vector2(-48, 36), new Vector2(650, 42), Carbon);
            accesoDiario = ayuda.gameObject;
            Texto(ayuda, "Tecla", "[Q] Señal    [M] Mapa    [Tab] Cuaderno", 22, Suave, Vector4.zero, TextAnchor.MiddleCenter);
            RectTransform a = Caja(root, "Aviso", new Vector2(1, 1), new Vector2(-48, -48), new Vector2(800, 116), Carbon);
            grupoAviso = a.gameObject.AddComponent<CanvasGroup>(); grupoAviso.alpha = 0;
            aviso = Texto(a, "Texto", "", 26, Claro, new Vector4(24, 12, 24, 12), TextAnchor.MiddleLeft);
            RectTransform d = Caja(root, "Dialogo", new Vector2(0.5f, 0), new Vector2(0, 48), new Vector2(1240, 290), Carbon);
            dialogo = d.gameObject;
            Caja(d, "Linea", new Vector2(0, 1), Vector2.zero, new Vector2(1240, 2), Ambar);
            hablante = Texto(d, "Hablante", "", 26, Ambar, new Vector4(36, 240, 36, 18));
            textoDialogo = Texto(d, "Subtitulos", "", cuerpo, Claro, new Vector4(36, 72, 36, 64));
            continuar = Texto(d, "Avanzar", "[E]  Continuar", 22, Suave, new Vector4(36, 18, 36, 234), TextAnchor.LowerRight);
            RectTransform book = Rellenar(root, "Cuaderno", Carbon, new Vector4(80, 60, 80, 60)); cuaderno = book.gameObject;
            Texto(book, "Mundo", "HUELLAS DE LUZ · EL RESCOLDO", 20, Ambar, new Vector4(44, 0, 44, 26));
            RectTransform titulo = Caja(book, "Cabecera", new Vector2(0, 1), new Vector2(44, -60), new Vector2(600, 64), Color.clear);
            Texto(titulo, "Titulo", "Cuaderno", 48, Claro, Vector4.zero);
            Boton(book, "Cerrar", "Cerrar  [Tab]", new Vector2(1, 1), new Vector2(-44, -42), new Vector2(240, 64), CerrarPaneles);
            for (int i = 0; i < ContenidoRescoldo.Categorias.Length; i++)
            {
                string c = ContenidoRescoldo.Categorias[i];
                Button b = Boton(book, "Categoria_" + c, c, new Vector2(0, 1), new Vector2(44 + i * 220, -148), new Vector2(208, 58), () => SeleccionarCategoria(c));
                etiquetasCategorias.Add(b.GetComponentInChildren<Text>());
            }
            listaScroll = Scroll(book, "Indice", new Vector4(44, 100, 1330, 236), out listaContenido);
            // El indice conserva ancho propio y la lectura se adapta al ancho de pantalla.
            RectTransform indice = listaScroll.GetComponent<RectTransform>();
            indice.anchorMin = new Vector2(0, 0); indice.anchorMax = new Vector2(0, 1);
            indice.offsetMin = new Vector2(44, 100); indice.offsetMax = new Vector2(420, -236);
            lecturaScroll = Scroll(book, "Lectura", new Vector4(476, 100, 44, 236), out lecturaContenido);
            lectura = Texto(lecturaContenido, "Texto", "", cuerpo, Claro, new Vector4(0, 16, 16, 0));
            mapaPanel = Rellenar(book, "Mapa_Orientacion", Carbon, new Vector4(44, 100, 44, 236));
            mapaPanel.gameObject.SetActive(false);
            Texto(book, "Pie", "Lo que descubres queda aquí.", 22, Suave, new Vector4(44, 28, 44, 880), TextAnchor.LowerLeft);
            Boton(book, "Recordar", "Recordar objetivo", new Vector2(1, 0), new Vector2(-44, 24), new Vector2(310, 56), () => { CerrarPaneles(); SolicitarRecordatorio?.Invoke(); });
            RectTransform pause = Rellenar(root, "Pausa", Carbon, Vector4.zero); pausa = pause.gameObject;
            RectTransform t = Caja(pause, "Titulo", new Vector2(0.5f, 0.5f), new Vector2(0, 290), new Vector2(600, 90), Color.clear);
            Texto(t, "Texto", "El Rescoldo", 56, Ambar, Vector4.zero, TextAnchor.MiddleCenter);
            Boton(pause, "Reanudar", "Reanudar", new Vector2(0.5f, 0.5f), new Vector2(0, 160), new Vector2(450, 66), CerrarPaneles);
            Boton(pause, "Diario", "Cuaderno", new Vector2(0.5f, 0.5f), new Vector2(0, 74), new Vector2(450, 66), AbrirDiario);
            Boton(pause, "Guardar", "Guardar estado", new Vector2(0.5f, 0.5f), new Vector2(0, -12), new Vector2(450, 66), () => { CerrarPaneles(); SolicitarGuardar?.Invoke(); });
            Boton(pause, "Tamano", "Cambiar tamaño del texto", new Vector2(0.5f, 0.5f), new Vector2(0, -98), new Vector2(450, 66), () =>
            {
                cuerpo = cuerpo == 32 ? 36 : 32; textoDialogo.fontSize = lectura.fontSize = cuerpo;
                PlayerPrefs.SetInt("rescoldo.ui.cuerpo", cuerpo); PlayerPrefs.Save();
            });
            Texto(pause, "Estado", "[Esc]  Volver al juego", 24, Suave, new Vector4(100, 100, 100, 800), TextAnchor.LowerCenter);
            RectTransform fade = Rellenar(root, "Fundido_Ceniza", new Color(0.14f, 0.11f, 0.16f), Vector4.zero);
            fundido = fade.gameObject.AddComponent<CanvasGroup>(); fundido.alpha = 0; fundido.blocksRaycasts = false;
        }
    }
}
