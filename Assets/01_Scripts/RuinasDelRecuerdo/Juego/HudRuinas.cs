using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using HuellasDeLuz.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace HuellasDeLuz.Ruinas
{
    /// <summary>Una intervención de una conversación. Hablante vacío = acotación (cursiva, sin nombre).</summary>
    public struct LineaRuinas
    {
        public string Hablante, Texto;
        public Action AlMostrar;
        public LineaRuinas(string hablante, string texto, Action alMostrar = null) { Hablante = hablante; Texto = texto; AlMostrar = alMostrar; }
    }

    /// <summary>
    /// Interfaz de Las Ruinas: la de la Bahía (EstiloHuellas: Cormorant, perla y oro sobre velos azul noche) con las
    /// funciones de El Rescoldo (objetivo y zona, indicación contextual, avisos, conversaciones, Cuaderno con mapa,
    /// pausa). Misma composición que RescoldoHUD; el contenido sale de ContenidoRuinas. No usa GameHUD ni PauseMenu.
    /// </summary>
    [DefaultExecutionOrder(-150)]
    public class HudRuinas : MonoBehaviour
    {
        static readonly Color Carbon = new Color(0.02f, 0.03f, 0.07f, 0.84f);
        static readonly Color Claro = EstiloHuellas.Perla;
        static readonly Color Ambar = EstiloHuellas.Oro;
        static readonly Color Suave = EstiloHuellas.Niebla;
        static readonly Color EcoCian = new Color(0.64f, 0.88f, 0.93f);
        public const string Protagonista = "Tú";

        Font fuente;
        Canvas canvas;
        GameObject objetivo, indicacion, dialogo, cuaderno, pausa, opciones, accesoDiario, eco;
        Text textoObjetivo, textoIndicacion, hablante, textoDialogo, continuar, aviso, lectura, zona, reiniciar, textoEco;
        CanvasGroup grupoObjetivo, grupoAviso, fundido, grupoEco;
        RectTransform listaContenido, lecturaContenido, barraEco, mapaPanel;
        ScrollRect listaScroll, lecturaScroll;
        readonly List<GameObject> botonesNotas = new List<GameObject>();
        readonly List<Text> etiquetasCategorias = new List<Text>();
        readonly List<string> paginas = new List<string>();
        readonly List<string> hablantesPagina = new List<string>();
        readonly List<Action> accionesPagina = new List<Action>();
        ProgresoRuinas progreso;
        SesionRuinas sesion;
        MapaRuinasUI mapa;
        string categoria = "Pistas", seleccion = "", objetivoActual = "";
        float hastaAviso, revelado, confirmarReinicio, ecoVisible;
        int pagina, cuerpo = 32;
        bool avisoError, habilitada;
        Action alCerrarDialogo;

        public Action SolicitarRecordatorio, SolicitarReinicio;
        public Action<bool> SolicitarSalida;
        public bool DialogoAbierto => dialogo != null && dialogo.activeSelf;
        public bool DiarioAbierto => cuaderno != null && cuaderno.activeSelf;
        public bool PausaAbierta => pausa != null && (pausa.activeSelf || opciones.activeSelf);
        /// <summary>Panel propio de un acertijo (el atril de A4): cuenta como modal y Esc o Tab lo cierran.</summary>
        public Func<bool> PanelAcertijoAbierto;
        public Action CerrarPanelAcertijo;
        public bool Modal => DialogoAbierto || DiarioAbierto || PausaAbierta || (PanelAcertijoAbierto != null && PanelAcertijoAbierto());
        public bool MapaAbierto => DiarioAbierto && categoria == "Mapa";
        public Canvas Canvas => canvas;
        public bool EcoEnPantalla => ecoVisible > 0f;
        public string TextoEco => textoEco.text;
        public string TextoIndicacion => textoIndicacion.text;
        public string TextoObjetivo => objetivoActual;
        public string TextoAviso => aviso.text;
        public string TextoLectura => lectura.text;
        public string Categoria => categoria;
        public string HablanteActual => DialogoAbierto ? hablante.text : "";
        public int NotasVisibles => botonesNotas.Count;

        void Awake()
        {
            fuente = EstiloHuellas.Texto;
            cuerpo = Mathf.Clamp(PlayerPrefs.GetInt("rescoldo.ui.cuerpo", 32), 30, 38);
            Construir();
            // La interfaz de la Bahía, común a todos los mundos (solo aspecto).
            HuellasDeLuz.UI.InterfazMundo.Vestir(canvas);
            dialogo.SetActive(false); cuaderno.SetActive(false); pausa.SetActive(false);
            objetivo.SetActive(false); indicacion.SetActive(false); eco.SetActive(false);
        }

        void Start()
        {
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var go = new GameObject("Eventos_UI_Ruinas", typeof(EventSystem), typeof(InputSystemUIInputModule));
                go.transform.SetParent(transform, false);
            }
        }

        public void Conectar(ProgresoRuinas estado, SesionRuinas s) { progreso = estado; sesion = s; }
        public void Habilitar(bool valor) { habilitada = valor; if (!valor) SetIndicacion(null); }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            accesoDiario.SetActive(habilitada && !Modal);
            bool mostrarObjetivo = habilitada && !Modal && !string.IsNullOrEmpty(objetivoActual);
            objetivo.SetActive(mostrarObjetivo || grupoObjetivo.alpha > 0.01f);
            grupoObjetivo.alpha = Mathf.MoveTowards(grupoObjetivo.alpha, mostrarObjetivo ? 1f : 0f, dt * 4f);
            grupoAviso.alpha = Mathf.MoveTowards(grupoAviso.alpha,
                habilitada && !Modal && (avisoError || Time.unscaledTime < hastaAviso) ? 1f : 0f, dt * 4f);
            grupoEco.alpha = Mathf.MoveTowards(grupoEco.alpha, habilitada && !Modal && ecoVisible > 0f ? 1f : 0f, dt * 5f);
            eco.SetActive(grupoEco.alpha > 0.01f || ecoVisible > 0f);
            ecoVisible = Mathf.Max(0f, ecoVisible - dt);
            if (confirmarReinicio > 0f && Time.unscaledTime > confirmarReinicio)
            { confirmarReinicio = 0f; reiniciar.text = "Reiniciar Las Ruinas"; }
            if (DialogoAbierto && paginas.Count > 0)
            {
                string linea = paginas[pagina];
                revelado = Mathf.Min(linea.Length, revelado + 45f * dt);
                textoDialogo.text = linea.Substring(0, (int)revelado);
                continuar.text = revelado < linea.Length ? "[E]  Mostrar texto" : "[E]  Continuar";
            }
        }

        // ---------------------------------------------------------------- objetivo, zona, indicación, avisos

        public void MostrarObjetivo(string texto) { objetivoActual = texto ?? ""; textoObjetivo.text = objetivoActual; }
        public void OcultarObjetivo() => objetivoActual = "";
        public void MostrarZona(string texto) { if (zona.text != texto) zona.text = texto; }

        public void SetIndicacion(string texto)
        {
            bool mostrar = habilitada && !Modal && !string.IsNullOrEmpty(texto);
            indicacion.SetActive(mostrar);
            textoIndicacion.text = mostrar ? "[E]   " + texto : "";
        }

        public void Avisar(string texto, bool error = false)
        {
            if (avisoError && !error) return;
            if (aviso.text != texto || Time.unscaledTime > hastaAviso)
                Audio.AudioDirector.Sfx(error ? "error" : "pista", error ? 0.4f : 0.45f);
            aviso.text = texto;
            avisoError = error;
            hastaAviso = Time.unscaledTime + Mathf.Clamp(texto.Length * 0.06f, 3.5f, 7f);
        }

        public void LimpiarError() { avisoError = false; hastaAviso = 0f; }

        /// <summary>Barra del eco activo: cuánto le queda al recuerdo. Con aviso, parpadea y cambia el texto.</summary>
        public void MostrarEco(float fraccion, bool avisoFinal, string nombre)
        {
            ecoVisible = 0.2f;
            barraEco.localScale = new Vector3(Mathf.Clamp01(fraccion), 1f, 1f);
            float pulso = avisoFinal ? 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f)) : 1f;
            barraEco.GetComponent<Image>().color = new Color(EcoCian.r, EcoCian.g, EcoCian.b, pulso);
            textoEco.text = avisoFinal ? nombre + " se desvanece" : nombre + " se sostiene";
        }

        public IEnumerator MostrarTitulo(string nombre, string capitulo)
        {
            var placa = Caja(canvas.GetComponent<RectTransform>(), "Título del mundo", new Vector2(0.5f, 0.5f), new Vector2(0, 145), new Vector2(820, 162),
                new Color(Carbon.r, Carbon.g, Carbon.b, 0.86f));
            var grupo = placa.gameObject.AddComponent<CanvasGroup>();
            grupo.blocksRaycasts = false;
            Texto(placa, "Capítulo", capitulo, 26, Ambar, new Vector4(0, 110, 0, 8), TextAnchor.MiddleCenter);
            Text n = Texto(placa, "Nombre", nombre, 60, Claro, new Vector4(0, 20, 0, 47), TextAnchor.MiddleCenter);
            n.font = EstiloHuellas.Nombres;
            Caja(placa, "Línea", new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(180, 2), Ambar);
            for (float t = 0; t < 4.5f; t += Time.unscaledDeltaTime)
            {
                grupo.alpha = Mathf.Min(Mathf.Clamp01(t / 0.6f), Mathf.Clamp01((4.5f - t) / 0.8f));
                yield return null;
            }
            Destroy(placa.gameObject);
        }

        public void OpacidadFundido(float alpha) => fundido.alpha = Mathf.Clamp01(alpha);

        // ---------------------------------------------------------------- conversaciones

        public bool AbrirDialogo(string nombre, IList<string> lineas, Action alFinal)
        {
            var conversacion = new List<LineaRuinas>();
            foreach (string l in lineas) conversacion.Add(new LineaRuinas(nombre, l));
            return AbrirConversacion(conversacion, alFinal);
        }

        public bool AbrirConversacion(IList<LineaRuinas> lineas, Action alFinal)
        {
            if (Modal) return false;
            Audio.AudioDirector.Sfx("voz", 0.8f);
            paginas.Clear(); hablantesPagina.Clear(); accionesPagina.Clear();
            foreach (LineaRuinas linea in lineas)
            {
                bool primera = true;
                var actual = new StringBuilder();
                foreach (string palabra in (linea.Texto ?? "").Split(new[] { ' ', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    if (actual.Length > 0 && actual.Length + palabra.Length + 1 > 150)
                    {
                        paginas.Add(actual.ToString()); hablantesPagina.Add(linea.Hablante ?? "");
                        accionesPagina.Add(primera ? linea.AlMostrar : null); primera = false; actual.Clear();
                    }
                    if (actual.Length > 0) actual.Append(' ');
                    actual.Append(palabra);
                }
                if (actual.Length > 0)
                {
                    paginas.Add(actual.ToString()); hablantesPagina.Add(linea.Hablante ?? "");
                    accionesPagina.Add(primera ? linea.AlMostrar : null);
                }
            }
            if (paginas.Count == 0) { alFinal?.Invoke(); return true; }
            alCerrarDialogo = alFinal;
            dialogo.SetActive(true);
            SetIndicacion(null);
            MostrarPagina(0);
            return true;
        }

        void MostrarPagina(int i)
        {
            pagina = i; revelado = 0; textoDialogo.text = "";
            string quien = hablantesPagina[i];
            bool acotacion = string.IsNullOrEmpty(quien);
            hablante.text = acotacion ? "" : quien;
            hablante.color = quien == Protagonista ? Claro : Ambar;
            textoDialogo.fontStyle = acotacion ? FontStyle.Italic : FontStyle.Normal;
            textoDialogo.color = acotacion ? Suave : Claro;
            accionesPagina[i]?.Invoke();
        }

        public void AvanzarDialogo()
        {
            if (!DialogoAbierto) return;
            if (revelado < paginas[pagina].Length) { revelado = paginas[pagina].Length; textoDialogo.text = paginas[pagina]; return; }
            if (pagina + 1 < paginas.Count) { MostrarPagina(pagina + 1); return; }
            dialogo.SetActive(false);
            Action callback = alCerrarDialogo;
            alCerrarDialogo = null;
            callback?.Invoke();
        }

        /// <summary>Cierra la conversación al instante, ejecutando su final (pruebas automáticas).</summary>
        public void TerminarDialogo()
        {
            int guarda = 0;
            while (DialogoAbierto && guarda++ < 400) AvanzarDialogo();
        }

        // ---------------------------------------------------------------- Cuaderno, mapa y pausa

        public void AbrirDiario()
        {
            if (DialogoAbierto) return;
            CerrarPaneles();
            Audio.AudioDirector.Sfx("hojas", 0.5f);
            cuaderno.SetActive(true);
            if (categoria == "Mapa") categoria = "Pistas";
            ActualizarDiario(); SetIndicacion(null);
        }

        public void AbrirMapa()
        {
            if (DialogoAbierto) return;
            CerrarPaneles();
            cuaderno.SetActive(true);
            SeleccionarCategoria("Mapa");
            SetIndicacion(null);
        }

        public void AbrirPausa()
        {
            if (DialogoAbierto) return;
            CerrarPaneles();
            pausa.SetActive(true);
            SetIndicacion(null);
        }

        public void CerrarPaneles()
        {
            CerrarPanelAcertijo?.Invoke();
            cuaderno.SetActive(false);
            pausa.SetActive(false);
            opciones.SetActive(false);
            confirmarReinicio = 0f;
            reiniciar.text = "Reiniciar Las Ruinas";
        }

        public void SeleccionarCategoria(string nombre)
        {
            if (Array.IndexOf(ContenidoRuinas.Categorias, nombre) < 0) return;
            categoria = nombre; seleccion = ""; ActualizarDiario();
        }

        public void SeleccionarNota(string id) { seleccion = id; ActualizarLectura(); }

        public void ActualizarDiario()
        {
            if (progreso == null || !DiarioAbierto) return;
            bool verMapa = categoria == "Mapa";
            listaScroll.gameObject.SetActive(!verMapa);
            lecturaScroll.gameObject.SetActive(!verMapa);
            mapaPanel.gameObject.SetActive(verMapa);
            if (verMapa)
            {
                if (mapa == null) { mapa = mapaPanel.gameObject.AddComponent<MapaRuinasUI>(); mapa.Inicializar(sesion, fuente); }
                mapa.Redibujar();
            }
            foreach (GameObject g in botonesNotas) { g.SetActive(false); Destroy(g); }
            botonesNotas.Clear();
            int i = 0;
            foreach (NotaRuinas n in ContenidoRuinas.Notas)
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
            NotaRuinas n = ContenidoRuinas.Nota(seleccion);
            bool valida = n != null && n.Categoria == categoria && progreso.Tiene(n.Id);
            string vacio = categoria == "Páginas" ? "Aún no has encontrado páginas del Archivo." :
                categoria == "Personas" ? "Todavía no has hablado con nadie aquí." : "Todavía no hay nada anotado aquí.";
            lectura.text = valida
                ? "<color=#EDCC8F><size=38>" + n.Titulo + "</size></color>\n\n" + n.Texto
                : "<color=#EDCC8F><size=38>" + categoria + "</size></color>\n\n" + vacio;
            Canvas.ForceUpdateCanvases();
            lecturaContenido.sizeDelta = new Vector2(0, Mathf.Max(lectura.preferredHeight + 32, 100));
            lecturaScroll.verticalNormalizedPosition = 1;
        }

        // ---------------------------------------------------------------- construcción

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
            t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false; t.supportRichText = true;
            return t;
        }

        Button Boton(Transform padre, string nombre, string etiqueta, Vector2 ancla, Vector2 pos, Vector2 tam, Action accion)
        {
            RectTransform r = Caja(padre, nombre, ancla, pos, tam, new Color(1f, 1f, 1f, 0.06f));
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
            var go = new GameObject("Ruinas_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false); canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 40;
            CanvasScaler scaler = go.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
            RectTransform root = go.GetComponent<RectTransform>();

            RectTransform o = Caja(root, "Objetivo_Actual", new Vector2(0, 1), new Vector2(48, -48), new Vector2(720, 112), Carbon);
            objetivo = o.gameObject; grupoObjetivo = objetivo.AddComponent<CanvasGroup>(); grupoObjetivo.alpha = 0;
            Caja(o, "Acento", Vector2.zero, Vector2.zero, new Vector2(3, 112), Ambar);
            zona = Texto(o, "Zona", "ATRIO DEL SILENCIO", 20, Ambar, new Vector4(24, 70, 20, 12));
            textoObjetivo = Texto(o, "Objetivo", "", 28, Claro, new Vector4(24, 14, 20, 42));

            RectTransform p = Caja(root, "Interaccion_Contextual", new Vector2(0.5f, 0), new Vector2(0, 104), new Vector2(660, 64), Carbon);
            indicacion = p.gameObject;
            textoIndicacion = Texto(p, "Accion", "", 28, Claro, new Vector4(18, 8, 18, 8), TextAnchor.MiddleCenter);

            RectTransform e = Caja(root, "Eco_Activo", new Vector2(0.5f, 0), new Vector2(0, 186), new Vector2(520, 54), new Color(Carbon.r, Carbon.g, Carbon.b, 0.6f));
            eco = e.gameObject; grupoEco = eco.AddComponent<CanvasGroup>(); grupoEco.alpha = 0;
            textoEco = Texto(e, "Texto", "", 22, Suave, new Vector4(16, 18, 16, 2), TextAnchor.MiddleCenter);
            textoEco.font = EstiloHuellas.Cursiva;
            RectTransform fondoBarra = Caja(e, "Fondo", new Vector2(0.5f, 0), new Vector2(0, 9), new Vector2(440, 4), new Color(1, 1, 1, 0.12f));
            barraEco = Caja(fondoBarra, "Barra", new Vector2(0, 0.5f), Vector2.zero, new Vector2(440, 4), EcoCian);

            RectTransform ayuda = Caja(root, "Acceso_Diario", new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(1500, 40), new Color(0.02f, 0.03f, 0.07f, 0.45f));
            accesoDiario = ayuda.gameObject;
            Texto(ayuda, "Tecla", EstiloHuellas.Teclas, 22, Suave, Vector4.zero, TextAnchor.MiddleCenter);

            RectTransform a = Caja(root, "Aviso", new Vector2(1, 1), new Vector2(-48, -48), new Vector2(820, 130), Carbon);
            grupoAviso = a.gameObject.AddComponent<CanvasGroup>(); grupoAviso.alpha = 0;
            aviso = Texto(a, "Texto", "", 26, Claro, new Vector4(24, 12, 24, 12), TextAnchor.MiddleLeft);

            RectTransform d = Caja(root, "Dialogo", new Vector2(0.5f, 0), new Vector2(0, 48), new Vector2(1240, 290), Carbon);
            dialogo = d.gameObject;
            Caja(d, "Linea", new Vector2(0, 1), Vector2.zero, new Vector2(1240, 2), Ambar);
            hablante = Texto(d, "Hablante", "", 26, Ambar, new Vector4(36, 240, 36, 18));
            textoDialogo = Texto(d, "Subtitulos", "", cuerpo, Claro, new Vector4(36, 72, 36, 64));
            continuar = Texto(d, "Avanzar", "[E]  Continuar", 22, Suave, new Vector4(36, 18, 36, 234), TextAnchor.LowerRight);

            RectTransform book = Rellenar(root, "Cuaderno", Carbon, new Vector4(80, 60, 80, 60)); cuaderno = book.gameObject;
            Texto(book, "Mundo", "HUELLAS DE LUZ · LAS RUINAS DEL RECUERDO", 20, Ambar, new Vector4(44, 0, 44, 26));
            RectTransform titulo = Caja(book, "Cabecera", new Vector2(0, 1), new Vector2(44, -60), new Vector2(600, 64), Color.clear);
            Texto(titulo, "Titulo", "Cuaderno", 48, Claro, Vector4.zero);
            Boton(book, "Cerrar", "Cerrar  [Tab]", new Vector2(1, 1), new Vector2(-44, -42), new Vector2(240, 64), CerrarPaneles);
            for (int i = 0; i < ContenidoRuinas.Categorias.Length; i++)
            {
                string c = ContenidoRuinas.Categorias[i];
                Button b = Boton(book, "Categoria_" + c, c, new Vector2(0, 1), new Vector2(44 + i * 220, -148), new Vector2(208, 58), () => SeleccionarCategoria(c));
                etiquetasCategorias.Add(b.GetComponentInChildren<Text>());
            }
            listaScroll = Scroll(book, "Indice", new Vector4(44, 100, 1330, 236), out listaContenido);
            RectTransform indice = listaScroll.GetComponent<RectTransform>();
            indice.anchorMin = new Vector2(0, 0); indice.anchorMax = new Vector2(0, 1);
            indice.offsetMin = new Vector2(44, 100); indice.offsetMax = new Vector2(420, -236);
            lecturaScroll = Scroll(book, "Lectura", new Vector4(476, 100, 44, 236), out lecturaContenido);
            lectura = Texto(lecturaContenido, "Texto", "", cuerpo, Claro, new Vector4(0, 16, 16, 0));
            mapaPanel = Rellenar(book, "Mapa_Orientacion", new Color(0.03f, 0.05f, 0.10f, 0.9f), new Vector4(44, 100, 44, 236));
            mapaPanel.gameObject.SetActive(false);
            Texto(book, "Pie", "Lo que recuerdas queda aquí.", 22, Suave, new Vector4(44, 28, 44, 880), TextAnchor.LowerLeft);
            Boton(book, "Recordar", "Recordar objetivo", new Vector2(1, 0), new Vector2(-44, 24), new Vector2(310, 56), () => { CerrarPaneles(); SolicitarRecordatorio?.Invoke(); });

            RectTransform pause = Rellenar(root, "Pausa", Carbon, Vector4.zero); pausa = pause.gameObject;
            RectTransform t = Caja(pause, "Titulo", new Vector2(0.5f, 0.5f), new Vector2(0, 290), new Vector2(800, 90), Color.clear);
            Text tt = Texto(t, "Texto", "Las Ruinas del Recuerdo", 56, Ambar, Vector4.zero, TextAnchor.MiddleCenter);
            tt.font = EstiloHuellas.Nombres;
            Boton(pause, "Reanudar", "Reanudar", new Vector2(0.5f, 0.5f), new Vector2(0, 160), new Vector2(450, 66), CerrarPaneles);
            Boton(pause, "Diario", "Cuaderno", new Vector2(0.5f, 0.5f), new Vector2(0, 74), new Vector2(450, 66), AbrirDiario);
            opciones = UiKit.OptionsPanel(root, () => { opciones.SetActive(false); pausa.SetActive(true); });
            opciones.SetActive(false);
            Boton(pause, "Opciones", "Opciones", new Vector2(0.5f, 0.5f), new Vector2(0, -12), new Vector2(450, 66), () => { CerrarPaneles(); opciones.SetActive(true); });
            Boton(pause, "Menú", "Volver al menú principal", new Vector2(0.5f, 0.5f), new Vector2(0, -98), new Vector2(450, 66), () => SolicitarSalida?.Invoke(false));
            Boton(pause, "Salir", "Salir al escritorio", new Vector2(0.5f, 0.5f), new Vector2(0, -184), new Vector2(450, 66), () => SolicitarSalida?.Invoke(true));
            Button nuevo = Boton(pause, "Reiniciar", "Reiniciar Las Ruinas", new Vector2(0.5f, 0.5f), new Vector2(0, -270), new Vector2(450, 66), () =>
            {
                // Dos pulsaciones: la primera solo pide confirmación.
                if (confirmarReinicio <= 0f) { confirmarReinicio = Time.unscaledTime + 4f; reiniciar.text = "Pulsa otra vez para confirmar"; return; }
                confirmarReinicio = 0f; SolicitarReinicio?.Invoke();
            });
            reiniciar = nuevo.GetComponentInChildren<Text>();
            Texto(pause, "Estado", "[Esc]  Volver al juego", 24, Suave, new Vector4(100, 100, 100, 800), TextAnchor.LowerCenter);

            RectTransform fade = Rellenar(root, "Fundido", new Color(0.03f, 0.05f, 0.10f), Vector4.zero);
            fundido = fade.gameObject.AddComponent<CanvasGroup>(); fundido.alpha = 0; fundido.blocksRaycasts = false;
        }
    }
}
