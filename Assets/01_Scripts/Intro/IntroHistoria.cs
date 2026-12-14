using System.Collections;
using System.Collections.Generic;
using HuellasDeLuz.Reino;
using HuellasDeLuz.Save;
using HuellasDeLuz.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HuellasDeLuz.Intro
{
    /// <summary>
    /// La introducción de una partida nueva (escena Intro_Historia): los días felices, en casa, algo ha cambiado, el
    /// veterinario y el silencio. Después, sobre el negro, el mar; y la Bahía, cuyo Despertar de siempre es la escena 6
    /// (el nombre en el negro, el título, el paisaje y la vuelta a la cámara de juego, con el control).
    ///
    /// Todo pasa dentro de Unity con los modelos reales: la protagonista es el mismo modelo del juego con su textura
    /// «viva» (piel morena, ojos vivos) y solo las animaciones que ya tiene (quieta, andar, correr); lo único añadido es
    /// la caricia (CariciaIntro). La perrita es la misma del Reino (ReinoPerros), con su animación procedural.
    /// Los planos se dirigen desde aquí, con tiempo escalado (las pruebas pueden acelerar), y el texto aparece de uno en
    /// uno, sin subtítulos fijos. Mantener Espacio, Intro, Esc o el botón A/Start durante un segundo la omite.
    ///
    /// No crea ni toca la partida: MainMenu ya la ha creado y guardado (con los nombres) antes de cargar esta escena.
    /// Si se cierra el juego a mitad, «Continuar» lleva a la Bahía y la introducción no se repite.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public partial class IntroHistoria : MonoBehaviour
    {
        public const string Escena = "Intro_Historia";
        const float SegundosParaOmitir = 1f;

        [SerializeField] string escenaBahia = GameState.DefaultScene;

        [Header("Cámara y luz")]
        [SerializeField] Camera camara = null;
        [SerializeField] Light sol = null;
        [SerializeField] Volume volumen = null;
        [SerializeField] Material cieloDia = null, cieloAtardecer = null, cieloNoche = null;

        [Header("Decorados (origen de cada uno)")]
        [SerializeField] Transform pradera = null;
        [SerializeField] Transform habitacion = null;
        [SerializeField] Transform clinica = null;
        [SerializeField] GameObject lucesTarde = null, lucesNoche = null, lucesClinica = null, lucesPradera = null;

        [Header("Reparto")]
        [SerializeField] Transform protagonista = null;
        [SerializeField] PerritoReino perrita = null;
        [SerializeField] GameObject collarPerrita = null, collarEnMano = null;

        [Header("Sonido")]
        [SerializeField] AudioClip musicaFeliz = null;
        [SerializeField] AudioClip musicaTriste = null;
        [SerializeField] AudioClip sonidoMar = null;

        // ---------------------------------------------------------------- estado

        public static IntroHistoria Activa { get; private set; }
        /// <summary>Escena en curso (1–5; 6 = saliendo hacia la Bahía). Lo usan las pruebas.</summary>
        public int EscenaActual { get; private set; }
        public bool Omitida { get; private set; }
        public bool Saliendo => saliendo;
        /// <summary>Lo que se ha leído en pantalla, sin etiquetas de color, en orden.</summary>
        public IReadOnlyList<string> TextosMostrados => mostrados;
        public float TiempoTranscurrido => Time.time - inicio;
        /// <summary>Las pruebas «mantienen» el botón de omitir sin teclado real.</summary>
        public bool PruebaMantener { get; set; }
        public Camera Camara => camara;
        public Canvas Lienzo { get; private set; }

        readonly List<string> mostrados = new List<string>();
        IntroNarracion.Nombres nombres;
        Animator animator;
        CariciaIntro caricia;
        AudioSource musica1, musica2;
        float nivelMusica;
        bool saliendo;
        float inicio;
        float mantener, avisoHasta;
        Coroutine rutinaCamara, rutinaProta;
        float velocidadProta;

        // UI
        CanvasGroup fundido, textoGrupo, avisoGrupo;
        Text texto;
        RectTransform barraArriba, barraAbajo, avisoProgreso;

        static readonly int ParamVelocidad = Animator.StringToHash("Velocidad");

        void Awake()
        {
            Activa = this;
            nombres = IntroNarracion.Leer();
            animator = protagonista != null ? protagonista.GetComponentInChildren<Animator>() : null;
            if (protagonista != null)
            {
                // Nada de posturas que el personaje no tiene: fuera PoseReencuentro si el prefab la trajera.
                foreach (PoseReencuentro p in protagonista.GetComponentsInChildren<PoseReencuentro>(true))
                    p.enabled = false;
                caricia = protagonista.GetComponent<CariciaIntro>();
                if (caricia == null) caricia = protagonista.gameObject.AddComponent<CariciaIntro>();
            }
            if (perrita != null)
            {
                perrita.alturaPropia = true;
                perrita.modo = PerritoReino.Modo.Guion;
            }
            if (collarEnMano != null) collarEnMano.SetActive(false);
        }

        void OnDestroy()
        {
            if (Activa == this) Activa = null;
        }

        void Start()
        {
            inicio = Time.time;
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;
            nivelMusica = 0.9f * GameSettings.MusicVolume;
            musica1 = Fuente(musicaFeliz);
            musica2 = Fuente(musicaTriste);
            ConstruirUI();
            avisoHasta = 5f;
            StartCoroutine(Secuencia());
        }

        AudioSource Fuente(AudioClip clip)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = false;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.volume = 0f;
            return s;
        }

        // ---------------------------------------------------------------- la secuencia

        IEnumerator Secuencia()
        {
            fundido.alpha = 1f;
            // Las dos canciones se descomprimen ahora, bajo el negro: que Intro2 no dé un tirón al entrar en la escena 3.
            foreach (AudioClip c in new[] { musicaFeliz, musicaTriste, sonidoMar })
                if (c != null) c.LoadAudioData();
            for (float t = 0f; t < 8f && Cargando(musicaFeliz, musicaTriste); t += Time.unscaledDeltaTime)
                yield return null;
            yield return Esperar(0.6f);
            if (musica1.clip != null) musica1.Play();
            StartCoroutine(Volumen(musica1, nivelMusica, 2.5f));
            StartCoroutine(Barras(1f, 2f));
            yield return Esperar(1.2f);

            yield return EscenaDiasFelices();
            yield return EscenaEnCasa();
            yield return EscenaAlgoHaCambiado();
            yield return EscenaVeterinario();
            yield return EscenaSilencio();
            yield return Salir();
        }

        /// <summary>Omitir: lleva a la Bahía por el mismo camino que el final, sin tocar la partida.</summary>
        public void Omitir()
        {
            if (saliendo) return;
            Omitida = true;
            StopAllCoroutines();
            rutinaCamara = rutinaProta = null;
            StartCoroutine(Salir());
        }

        IEnumerator Salir()
        {
            saliendo = true;
            EscenaActual = 6;
            avisoGrupo.alpha = 0f;
            StartCoroutine(Alfa(textoGrupo, 0f, 0.6f));
            StartCoroutine(Volumen(musica1, 0f, Omitida ? 1.6f : 2f));
            StartCoroutine(Volumen(musica2, 0f, Omitida ? 1.6f : 4f));
            yield return Alfa(fundido, 1f, Omitida ? 0.9f : 3f);
            // El mar sobre el negro: sigue sonando al llegar a la Bahía y se apaga despacio mientras despierta.
            MarQueSeApaga.Empezar(sonidoMar, Omitida ? 1.2f : 2.5f);
            yield return Esperar(Omitida ? 1.2f : 3f);
            string destino = Application.CanStreamedLevelBeLoaded(escenaBahia) ? escenaBahia : "Menu_Principal";
            AsyncOperation carga = SceneManager.LoadSceneAsync(destino);
            while (carga != null && !carga.isDone)
                yield return null;
        }

        void Update()
        {
            if (saliendo) return;
            bool cualquiera = false;
            bool mantiene = PruebaMantener;
            var k = Keyboard.current;
            if (k != null)
            {
                cualquiera |= k.anyKey.wasPressedThisFrame;
                mantiene |= k.spaceKey.isPressed || k.enterKey.isPressed || k.numpadEnterKey.isPressed || k.escapeKey.isPressed;
            }
            var g = Gamepad.current;
            if (g != null)
            {
                cualquiera |= g.buttonSouth.wasPressedThisFrame || g.startButton.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame;
                mantiene |= g.buttonSouth.isPressed || g.startButton.isPressed;
            }
            var m = Mouse.current;
            if (m != null)
                cualquiera |= m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame;
            if (cualquiera || mantiene) avisoHasta = TiempoTranscurrido + 3f;

            float dt = Time.unscaledDeltaTime;
            mantener = mantiene ? mantener + dt : Mathf.Max(0f, mantener - dt * 2f);
            float visible = TiempoTranscurrido < avisoHasta || mantener > 0f ? 1f : 0f;
            avisoGrupo.alpha = Mathf.MoveTowards(avisoGrupo.alpha, visible * 0.85f, dt * 2f);
            avisoProgreso.localScale = new Vector3(Mathf.Clamp01(mantener / SegundosParaOmitir), 1f, 1f);
            if (mantener >= SegundosParaOmitir)
                Omitir();

            if (animator != null)
                animator.SetFloat(ParamVelocidad, velocidadProta, 0.12f, Time.deltaTime);
        }

        // ---------------------------------------------------------------- texto

        /// <summary>Una frase sola, que aparece, se queda y se va. No bloquea.</summary>
        void Decir(string conColor, float segundos)
        {
            mostrados.Add(IntroNarracion.Plano(conColor));
            Debug.Log("INTRO texto: " + IntroNarracion.Plano(conColor));
            StartCoroutine(Frase(conColor, segundos));
        }

        IEnumerator Frase(string conColor, float segundos)
        {
            texto.text = conColor;
            yield return Alfa(textoGrupo, 1f, 1.3f);
            yield return Esperar(Mathf.Max(0.5f, segundos - 2.6f));
            yield return Alfa(textoGrupo, 0f, 1.3f);
        }

        // ---------------------------------------------------------------- utilidades de tiempo y fundidos

        static WaitForSeconds Esperar(float s) => new WaitForSeconds(s);

        static bool Cargando(params AudioClip[] clips)
        {
            foreach (AudioClip c in clips)
                if (c != null && c.loadState == AudioDataLoadState.Loading) return true;
            return false;
        }

        static IEnumerator Alfa(CanvasGroup g, float a, float segundos)
        {
            float de = g.alpha;
            for (float t = 0f; t < segundos; t += Time.deltaTime)
            {
                g.alpha = Mathf.Lerp(de, a, Mathf.SmoothStep(0f, 1f, t / segundos));
                yield return null;
            }
            g.alpha = a;
        }

        static IEnumerator Volumen(AudioSource s, float v, float segundos)
        {
            if (s == null) yield break;
            float de = s.volume;
            for (float t = 0f; t < segundos; t += Time.deltaTime)
            {
                s.volume = Mathf.Lerp(de, v, t / segundos);
                yield return null;
            }
            s.volume = v;
            if (v <= 0f) s.Stop();
        }

        IEnumerator Barras(float a, float segundos)
        {
            float de = barraArriba.sizeDelta.y / 112f;
            for (float t = 0f; t < segundos; t += Time.deltaTime)
            {
                float h = Mathf.Lerp(de, a, Mathf.SmoothStep(0f, 1f, t / segundos)) * 112f;
                barraArriba.sizeDelta = barraAbajo.sizeDelta = new Vector2(0f, h);
                yield return null;
            }
            barraArriba.sizeDelta = barraAbajo.sizeDelta = new Vector2(0f, a * 112f);
        }

        // ---------------------------------------------------------------- interfaz

        void ConstruirUI()
        {
            RectTransform lienzo = UiKit.Canvas(transform, "Intro_Lienzo", 30);
            Lienzo = lienzo.GetComponent<Canvas>();

            // Franjas de cine: arriba y abajo, negras.
            barraArriba = UiKit.Box(lienzo, "Franja_Arriba", new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero, Color.black);
            barraArriba.anchorMin = new Vector2(0f, 1f);
            barraArriba.anchorMax = new Vector2(1f, 1f);
            barraArriba.pivot = new Vector2(0.5f, 1f);
            barraAbajo = UiKit.Box(lienzo, "Franja_Abajo", new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero, Color.black);
            barraAbajo.anchorMin = new Vector2(0f, 0f);
            barraAbajo.anchorMax = new Vector2(1f, 0f);
            barraAbajo.pivot = new Vector2(0.5f, 0f);

            // La frase: Cormorant cursiva, perla, centrada sobre la franja de abajo, con sombra suave.
            var grupo = new GameObject("Narracion", typeof(RectTransform));
            var r = (RectTransform)grupo.transform;
            r.SetParent(lienzo, false);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            textoGrupo = grupo.AddComponent<CanvasGroup>();
            textoGrupo.alpha = 0f;
            textoGrupo.blocksRaycasts = false;
            texto = UiKit.Label(r, "Frase", "", 50, EstiloHuellas.Perla, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 205f), new Vector2(1500f, 150f));
            texto.font = EstiloHuellas.Cursiva;
            texto.supportRichText = true;
            texto.resizeTextForBestFit = true;
            texto.resizeTextMinSize = 34;
            texto.resizeTextMaxSize = 50;
            texto.verticalOverflow = VerticalWrapMode.Truncate;
            var sombra = texto.gameObject.AddComponent<Shadow>();
            sombra.effectColor = new Color(0f, 0f, 0.02f, 0.75f);
            sombra.effectDistance = new Vector2(2f, -2f);
            var contorno = texto.gameObject.AddComponent<Outline>();
            contorno.effectColor = new Color(0f, 0f, 0.03f, 0.25f);
            contorno.effectDistance = new Vector2(1f, -1f);

            fundido = UiKit.FullScreen(lienzo, "Fundido", Color.black).gameObject.AddComponent<CanvasGroup>();
            fundido.GetComponent<Image>().raycastTarget = false;
            fundido.blocksRaycasts = false;

            // Omitir: abajo a la derecha, por encima del negro; aparece al pulsar cualquier tecla.
            var aviso = new GameObject("Omitir", typeof(RectTransform));
            var ra = (RectTransform)aviso.transform;
            ra.SetParent(lienzo, false);
            ra.anchorMin = ra.anchorMax = ra.pivot = new Vector2(1f, 0f);
            ra.anchoredPosition = new Vector2(-60f, 34f);
            ra.sizeDelta = new Vector2(520f, 60f);
            avisoGrupo = aviso.AddComponent<CanvasGroup>();
            avisoGrupo.alpha = 0f;
            avisoGrupo.blocksRaycasts = false;
            Text t = UiKit.Label(ra, "Texto", "Mantén  Espacio  para omitir", 26, EstiloHuellas.Niebla, TextAnchor.MiddleRight,
                new Vector2(1f, 0.5f), new Vector2(0f, 8f), new Vector2(520f, 40f));
            t.font = EstiloHuellas.Cursiva;
            RectTransform base_ = UiKit.Box(ra, "Linea", new Vector2(1f, 0f), new Vector2(0f, 4f), new Vector2(230f, 1.5f),
                new Color(EstiloHuellas.Oro.r, EstiloHuellas.Oro.g, EstiloHuellas.Oro.b, 0.25f));
            avisoProgreso = UiKit.Box(base_, "Progreso", new Vector2(0f, 0.5f), Vector2.zero, new Vector2(230f, 1.5f), EstiloHuellas.Oro);
            avisoProgreso.localScale = new Vector3(0f, 1f, 1f);
        }
    }

    /// <summary>
    /// El mar del final de la introducción: empieza sobre el negro, sobrevive al cambio de escena y se apaga solo unos
    /// segundos después de llegar a la Bahía, mientras ella despierta. No depende de nada de la Bahía.
    /// </summary>
    public class MarQueSeApaga : MonoBehaviour
    {
        AudioSource fuente;
        float entrada, objetivo;
        string escenaInicial;

        public static void Empezar(AudioClip clip, float entrada)
        {
            if (clip == null) return;
            var go = new GameObject("Intro_Mar");
            DontDestroyOnLoad(go);
            var m = go.AddComponent<MarQueSeApaga>();
            m.fuente = go.AddComponent<AudioSource>();
            m.fuente.clip = clip;
            m.fuente.loop = true;
            m.fuente.spatialBlend = 0f;
            m.fuente.volume = 0f;
            m.fuente.Play();
            m.entrada = entrada;
            m.objetivo = 0.75f * GameSettings.EffectsVolume;
            m.escenaInicial = SceneManager.GetActiveScene().name;
        }

        IEnumerator Start()
        {
            for (float t = 0f; t < entrada; t += Time.unscaledDeltaTime)
            {
                fuente.volume = objetivo * t / entrada;
                yield return null;
            }
            fuente.volume = objetivo;
            while (SceneManager.GetActiveScene().name == escenaInicial)
                yield return null;
            // Ya en la Bahía: el mar sigue un poco bajo el nombre y el título, y se retira.
            yield return new WaitForSecondsRealtime(4f);
            const float salida = 9f;
            for (float t = 0f; t < salida; t += Time.unscaledDeltaTime)
            {
                fuente.volume = objetivo * (1f - t / salida);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
