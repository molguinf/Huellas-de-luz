using System.Collections;
using HuellasDeLuz.Audio;
using HuellasDeLuz.Save;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HuellasDeLuz.UI
{
    /// <summary>
    /// Menú principal: Continuar, Nueva partida (con confirmación y la pantalla del nombre), Opciones y Salir (GDD §12.2).
    /// Con la estética de la Bahía: el faro entre nubes al fondo, velos azul noche, Cormorant y una línea de oro.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] string worldScene = GameState.DefaultScene;

        GameObject main, confirm, options;
        PantallaNombre nombre;
        Text status;
        RectTransform fondo;
        CanvasGroup entrada;

        void Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            UiKit.EnsureEventSystem();
            AudioDirector.Music("menu");

            RectTransform canvas = UiKit.Canvas(transform, "Menu_Canvas", 20);
            var center = new Vector2(0.5f, 0.5f);
            Fondo(canvas);

            main = new GameObject("Principal", typeof(RectTransform));
            var root = (RectTransform)main.transform;
            root.SetParent(canvas, false);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            entrada = main.AddComponent<CanvasGroup>();

            // Columna izquierda: el faro queda libre a la derecha del centro.
            var izq = new Vector2(0f, 0.5f);
            Text titulo = UiKit.Label(root, "Titulo", "Huellas de luz", 118, EstiloHuellas.Perla, TextAnchor.MiddleLeft, izq, new Vector2(150f, 250f), new Vector2(1000f, 150f));
            titulo.font = EstiloHuellas.Nombres;
            Sombra(titulo);
            Text sub = UiKit.Label(root, "Subtitulo", "El faro de las huellas", 40, EstiloHuellas.Oro, TextAnchor.MiddleLeft, izq, new Vector2(156f, 165f), new Vector2(900f, 60f));
            sub.font = EstiloHuellas.Cursiva;
            Sombra(sub);
            Image linea = UiKit.Box(root, "Linea", izq, new Vector2(158f, 125f), new Vector2(360f, 1.5f), new Color(EstiloHuellas.Oro.r, EstiloHuellas.Oro.g, EstiloHuellas.Oro.b, 0.6f)).GetComponent<Image>();
            linea.raycastTarget = false;

            bool hasSave = SaveSystem.TryRead(out SaveData data);
            float y = 30f;
            var tam = new Vector2(440f, 64f);
            Button continueButton = Opcion(root, "Continuar", new Vector2(150f, y), tam, Continue);
            continueButton.interactable = hasSave;
            if (!hasSave)
                continueButton.GetComponentInChildren<Text>().color = new Color(EstiloHuellas.Perla.r, EstiloHuellas.Perla.g, EstiloHuellas.Perla.b, 0.35f);
            Opcion(root, "Nueva partida", new Vector2(150f, y - 80f), tam, () =>
            {
                if (hasSave)
                    Show(confirm);
                else
                    PedirNombre();
            });
            Opcion(root, "Opciones", new Vector2(150f, y - 160f), tam, () => Show(options));
            Opcion(root, "Salir", new Vector2(150f, y - 240f), tam, Application.Quit);

            string message = hasSave ? $"Última partida: {data.savedAt}" : "";
            if (!string.IsNullOrEmpty(SaveSystem.LastError))
                message = SaveSystem.LastError;
            status = UiKit.Label(root, "Estado", message, 26, EstiloHuellas.Niebla, TextAnchor.MiddleLeft, izq, new Vector2(156f, -340f), new Vector2(1000f, 40f));
            status.font = EstiloHuellas.Cursiva;
            UiKit.Label(root, "Teclas", "Ratón o teclado  ·  Esc vuelve", 22, new Color(EstiloHuellas.Niebla.r, EstiloHuellas.Niebla.g, EstiloHuellas.Niebla.b, 0.7f),
                TextAnchor.LowerCenter, new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(1200f, 34f));

            RectTransform confirmPanel = UiKit.FullScreen(canvas, "Confirmacion", new Color(0.02f, 0.03f, 0.07f, 0.82f));
            UiKit.Label(confirmPanel, "Pregunta", "Hay una partida guardada.\nSi empiezas de nuevo, se perderá.", 42, UiKit.SoftWhite, TextAnchor.MiddleCenter, center, new Vector2(0f, 90f), new Vector2(1100f, 150f));
            UiKit.Button(confirmPanel, "Empezar de nuevo", center, new Vector2(-230f, -70f), new Vector2(420f, 66f), PedirNombre);
            UiKit.Button(confirmPanel, "Cancelar", center, new Vector2(230f, -70f), new Vector2(420f, 66f), () => Show(main));
            confirm = confirmPanel.gameObject;
            options = UiKit.OptionsPanel(canvas, () => Show(main));
            options.GetComponent<Image>().color = new Color(0.02f, 0.03f, 0.07f, 0.82f);
            nombre = PantallaNombre.Crear(canvas, StartNew, () => Show(main));
            Show(main);
            StartCoroutine(Aparecer());
        }

        /// <summary>El faro de la Bahía entre nubes, con un velo que oscurece el lado del texto y los bordes.</summary>
        void Fondo(RectTransform canvas)
        {
            Texture2D imagen = Resources.Load<Texture2D>("Huellas/Bahia_Menu");
            fondo = UiKit.FullScreen(canvas, "Fondo", imagen != null ? Color.white : new Color(0.05f, 0.07f, 0.16f));
            Image img = fondo.GetComponent<Image>();
            img.raycastTarget = false;
            if (imagen != null)
            {
                img.sprite = Sprite.Create(imagen, new Rect(0, 0, imagen.width, imagen.height), new Vector2(0.5f, 0.5f));
                img.preserveAspect = false;
                // Un poco más grande que la pantalla: deja margen para la deriva lenta.
                fondo.offsetMin = new Vector2(-60f, -40f);
                fondo.offsetMax = new Vector2(60f, 40f);
            }
            // Velo horizontal (oscuro a la izquierda, donde está el texto) y viñeta inferior.
            var velo = new Texture2D(256, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 256; x++)
            {
                float k = x / 255f;
                velo.SetPixel(x, 0, new Color(0.01f, 0.015f, 0.05f, Mathf.Lerp(0.88f, 0.05f, Mathf.SmoothStep(0f, 1f, k * 1.35f))));
            }
            velo.Apply();
            RectTransform v = UiKit.FullScreen(canvas, "Velo", Color.white);
            v.GetComponent<Image>().sprite = Sprite.Create(velo, new Rect(0, 0, 256, 1), new Vector2(0.5f, 0.5f));
            v.GetComponent<Image>().raycastTarget = false;
            var abajo = new Texture2D(1, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 128; y++)
                abajo.SetPixel(0, y, new Color(0.01f, 0.015f, 0.05f, Mathf.Lerp(0.7f, 0f, Mathf.SmoothStep(0f, 1f, y / 127f * 2.2f))));
            abajo.Apply();
            RectTransform b = UiKit.FullScreen(canvas, "Vineta", Color.white);
            b.GetComponent<Image>().sprite = Sprite.Create(abajo, new Rect(0, 0, 1, 128), new Vector2(0.5f, 0.5f));
            b.GetComponent<Image>().raycastTarget = false;
        }

        Button Opcion(RectTransform root, string texto, Vector2 pos, Vector2 tam, System.Action accion)
        {
            Button b = UiKit.Button(root, texto, new Vector2(0f, 0.5f), pos, tam, accion);
            var r = (RectTransform)b.transform;
            r.pivot = new Vector2(0f, 0.5f);
            Text t = b.GetComponentInChildren<Text>();
            t.alignment = TextAnchor.MiddleLeft;
            t.fontSize = 40;
            Sombra(t);
            Transform linea = b.transform.Find("Linea");
            if (linea != null)
            {
                var lr = (RectTransform)linea;
                lr.anchorMin = lr.anchorMax = lr.pivot = new Vector2(0f, 0f);
                lr.sizeDelta = new Vector2(70f, 1.5f);
            }
            ColorBlock c = b.colors;
            c.highlightedColor = new Color(1f, 1f, 1f, 0.07f);
            c.selectedColor = new Color(1f, 1f, 1f, 0.07f);
            c.pressedColor = new Color(1f, 1f, 1f, 0.12f);
            c.normalColor = new Color(1f, 1f, 1f, 0f);
            c.disabledColor = new Color(1f, 1f, 1f, 0f);
            c.colorMultiplier = 1f;
            b.colors = c;
            b.GetComponent<Image>().color = Color.white;
            return b;
        }

        static void Sombra(Text t)
        {
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0.02f, 0.7f);
            s.effectDistance = new Vector2(2f, -2f);
        }

        IEnumerator Aparecer()
        {
            for (float t = 0f; t < 1.6f; t += Time.unscaledDeltaTime)
            {
                entrada.alpha = Mathf.SmoothStep(0f, 1f, t / 1.6f);
                yield return null;
            }
            entrada.alpha = 1f;
        }

        void Update()
        {
            // Deriva muy lenta del fondo: el faro respira entre las nubes.
            if (fondo != null)
                fondo.anchoredPosition = new Vector2(Mathf.Sin(Time.unscaledTime * 0.05f) * 40f, Mathf.Sin(Time.unscaledTime * 0.037f) * 18f);
            var k = UnityEngine.InputSystem.Keyboard.current;
            if (k != null && k.escapeKey.wasPressedThisFrame && !main.activeSelf)
            {
                if (nombre.gameObject.activeSelf)
                    nombre.Volver();
                else
                    Show(main);
            }
        }

        void Show(GameObject panel)
        {
            main.SetActive(panel == main);
            confirm.SetActive(panel == confirm);
            options.SetActive(panel == options);
            nombre.gameObject.SetActive(panel == nombre.gameObject);
        }

        /// <summary>Solo al empezar de cero: Continuar nunca vuelve a preguntar. La partida anterior sigue intacta hasta confirmar.</summary>
        void PedirNombre()
        {
            Show(nombre.gameObject);
            nombre.Abrir();
        }

        void Continue()
        {
            if (!GameState.LoadFromDisk())
            {
                status.text = "No se pudo cargar la partida. Empieza una nueva.";
                return;
            }
            const string rescoldo = "Mundo2_Rescoldo";
            string escena = GameState.Has(HuellasDeLuz.Quests.Ids.Completo) && Application.CanStreamedLevelBeLoaded(rescoldo)
                ? rescoldo : GameState.Data.scene;
            // Si el viaje ya pasó a mundos posteriores, se continúa en el más lejano al que se llegó.
            HuellasDeLuz.Viaje.Mundo lejano = HuellasDeLuz.Viaje.Mundos.MasLejano();
            if (lejano != null && lejano.Numero > 2) escena = lejano.Escena;
            StartCoroutine(Load(escena));
        }

        void StartNew(string jugador, string perrita)
        {
            SaveSystem.Delete();
            // El progreso propio de cada mundo empieza también de cero (si no, se encontraría resuelto al llegar).
            HuellasDeLuz.Viaje.Mundos.BorrarProgresoDeMundos();
            GameState.NewGame(GameState.DefaultSeed);
            NombresDeLaHistoria.Establecer(jugador, perrita);
            // Se escriben ya: si se cierra el juego antes del primer guardado automático, los nombres no se pierden.
            GameState.Save();
            // Solo una partida nueva pasa por la introducción (que acaba en la Bahía). «Continuar» nunca la repite: la
            // partida ya apunta a la Bahía, así que aunque se cierre el juego a mitad de la introducción, se sigue allí.
            string intro = HuellasDeLuz.Intro.IntroHistoria.Escena;
            StartCoroutine(Load(Application.CanStreamedLevelBeLoaded(intro) ? intro : worldScene));
        }

        IEnumerator Load(string scene)
        {
            status.text = "Cargando…";
            yield return null;
            SceneManager.LoadScene(scene);
        }
    }
}
