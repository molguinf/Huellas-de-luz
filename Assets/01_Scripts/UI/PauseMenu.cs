using System.Collections.Generic;
using HuellasDeLuz.CameraSystem;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using HuellasDeLuz.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HuellasDeLuz.UI
{
    /// <summary>
    /// Pausa (Esc), Cuaderno (Tab) y Mapa (M). Detienen el tiempo y liberan el cursor.
    /// El Cuaderno sigue el de El Rescoldo: pestañas (Pistas, Recuerdos, Páginas, Mapa), índice a la izquierda y lectura
    /// a la derecha. En Pistas, lo primero es «Ahora»: el objetivo y lo que diría el medallón (Q).
    /// Volver al menú y Salir guardan antes de irse (GDD §8.2). No se abre sobre un diálogo o una secuencia.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] GameHUD hud = null;
        [SerializeField] string menuScene = "Menu_Principal";

        GameObject pause, options, journal, confirm, teclas;
        readonly string[] categories = { "Pistas", "Recuerdos", "Páginas", "Mapa" };
        int category;
        readonly List<Text> pestanas = new List<Text>();
        RectTransform indice, mapaPanel;
        GameObject lecturaRaiz;
        Text lecturaTitulo, lecturaTexto;
        readonly List<GameObject> entradas = new List<GameObject>();
        MapaBahiaUI mapa;
        bool confirmQuit, reinicio;
        Text confirmText;

        public bool IsOpen => pause.activeSelf || options.activeSelf || journal.activeSelf || confirm.activeSelf;
        static bool EnBahia => SceneManager.GetActiveScene().name == BahiaGuion.Escena;

        void Start()
        {
            UiKit.EnsureEventSystem();
            RectTransform canvas = UiKit.Canvas(transform, "Pausa_Canvas", 30);
            var center = new Vector2(0.5f, 0.5f);

            RectTransform panel = UiKit.FullScreen(canvas, "Pausa", new Color(0.01f, 0.02f, 0.05f, 0.8f));
            Text titulo = UiKit.Label(panel, "Titulo", "Pausa", 72, UiKit.Gold, TextAnchor.MiddleCenter, center, new Vector2(0f, 290f), new Vector2(800f, 100f));
            titulo.font = EstiloHuellas.Cursiva;
            UiKit.Button(panel, "Reanudar", center, new Vector2(0f, 170f), new Vector2(420f, 64f), Close);
            UiKit.Button(panel, "Cuaderno", center, new Vector2(0f, 90f), new Vector2(420f, 64f), () => OpenJournal(0));
            float y = 10f;
            if (EnBahia)
            {
                UiKit.Button(panel, "Mapa", center, new Vector2(0f, y), new Vector2(420f, 64f), () => OpenJournal(3));
                y -= 80f;
            }
            UiKit.Button(panel, "Opciones", center, new Vector2(0f, y), new Vector2(420f, 64f), () => Show(options));
            UiKit.Button(panel, "Volver al menú principal", center, new Vector2(0f, y - 80f), new Vector2(420f, 64f), () => AskConfirm(false));
            UiKit.Button(panel, "Salir al escritorio", center, new Vector2(0f, y - 160f), new Vector2(420f, 64f), () => AskConfirm(true));
            if (EnBahia)
                UiKit.Button(panel, "Reiniciar mundo", center, new Vector2(0f, y - 240f), new Vector2(420f, 64f), () =>
                {
                    reinicio = true;
                    confirmText.text = "¿Reiniciar Bahía desde el comienzo?";
                    Show(confirm);
                });
            UiKit.Label(panel, "Volver", "Esc  Volver al juego", 24, UiKit.Muted, TextAnchor.LowerCenter, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(800f, 40f));
            pause = panel.gameObject;

            options = UiKit.OptionsPanel(canvas, () => Show(pause));
            Cuaderno(canvas);

            RectTransform ask = UiKit.FullScreen(canvas, "Confirmar", UiKit.Panel);
            confirmText = UiKit.Label(ask, "Pregunta", "", 40, UiKit.SoftWhite, TextAnchor.MiddleCenter, center, new Vector2(0f, 90f), new Vector2(1100f, 150f));
            UiKit.Button(ask, "Sí", center, new Vector2(-190f, -70f), new Vector2(320f, 64f), Leave);
            UiKit.Button(ask, "No", center, new Vector2(190f, -70f), new Vector2(320f, 64f), () => Show(pause));
            confirm = ask.gameObject;

            // Línea de teclas al pie, siempre visible mientras se juega.
            RectTransform pie = UiKit.Box(canvas, "Teclas", new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(1500f, 40f), new Color(0.02f, 0.03f, 0.07f, 0.45f));
            pie.GetComponent<Image>().raycastTarget = false;
            string lineaTeclas = EnBahia ? EstiloHuellas.Teclas : EstiloHuellas.Teclas.Replace("      ·      M  Mapa", "");
            UiKit.Label(pie, "Texto", lineaTeclas, 22, UiKit.Muted, TextAnchor.MiddleCenter, center, Vector2.zero, new Vector2(1500f, 40f));
            teclas = pie.gameObject;

            Show(null);
        }

        void Cuaderno(RectTransform canvas)
        {
            var arriba = new Vector2(0f, 1f);
            RectTransform book = UiKit.FullScreen(canvas, "Cuaderno", new Color(0.02f, 0.03f, 0.07f, 0.95f));
            book.offsetMin = new Vector2(80f, 60f);
            book.offsetMax = new Vector2(-80f, -60f);
            UiKit.Label(book, "Mundo", EnBahia ? "HUELLAS DE LUZ · BAHÍA DEL FARO" : "HUELLAS DE LUZ", 20, UiKit.Gold, TextAnchor.UpperLeft, arriba, new Vector2(44f, -26f), new Vector2(900f, 30f));
            Text t = UiKit.Label(book, "Titulo", "Cuaderno", 56, UiKit.SoftWhite, TextAnchor.UpperLeft, arriba, new Vector2(44f, -60f), new Vector2(600f, 70f));
            t.font = EstiloHuellas.Cursiva;
            UiKit.Button(book, "Cerrar  [Tab]", new Vector2(1f, 1f), new Vector2(-44f, -42f), new Vector2(240f, 60f), Close);
            for (int i = 0; i < categories.Length; i++)
            {
                if (categories[i] == "Mapa" && !EnBahia)
                    continue;
                int k = i;
                Button b = UiKit.Button(book, categories[i], arriba, new Vector2(44f + i * 220f, -150f), new Vector2(208f, 56f), () => { category = k; RefreshJournal(); });
                ((RectTransform)b.transform).pivot = new Vector2(0f, 0.5f);
                pestanas.Add(b.GetComponentInChildren<Text>());
            }

            indice = new GameObject("Indice", typeof(RectTransform)).GetComponent<RectTransform>();
            indice.SetParent(book, false);
            indice.anchorMin = new Vector2(0f, 0f);
            indice.anchorMax = new Vector2(0f, 1f);
            indice.pivot = new Vector2(0f, 1f);
            indice.offsetMin = new Vector2(44f, 100f);
            indice.offsetMax = new Vector2(440f, -220f);

            lecturaRaiz = new GameObject("Lectura", typeof(RectTransform));
            var lr = (RectTransform)lecturaRaiz.transform;
            lr.SetParent(book, false);
            lr.anchorMin = Vector2.zero;
            lr.anchorMax = Vector2.one;
            lr.offsetMin = new Vector2(500f, 100f);
            lr.offsetMax = new Vector2(-60f, -220f);
            lecturaTitulo = UiKit.Label(lr, "Titulo", "", 40, UiKit.Gold, TextAnchor.UpperLeft, arriba, Vector2.zero, new Vector2(1100f, 60f));
            lecturaTitulo.font = EstiloHuellas.Cursiva;
            lecturaTexto = UiKit.Label(lr, "Texto", "", 32, UiKit.SoftWhite, TextAnchor.UpperLeft, arriba, new Vector2(0f, -76f), new Vector2(1100f, 600f));

            mapaPanel = UiKit.FullScreen(book, "Mapa", new Color(0f, 0f, 0f, 0f));
            mapaPanel.offsetMin = new Vector2(44f, 70f);
            mapaPanel.offsetMax = new Vector2(-44f, -200f);
            if (EnBahia)
                mapa = mapaPanel.gameObject.AddComponent<MapaBahiaUI>();
            mapaPanel.gameObject.SetActive(false);

            UiKit.Label(book, "Pie", "Lo que descubres queda aquí.   Q en el camino: el medallón señala adónde ir.", 22, UiKit.Muted, TextAnchor.LowerLeft,
                Vector2.zero, new Vector2(44f, 28f), new Vector2(1400f, 34f));
            journal = book.gameObject;
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;
            // El menú de las Piedras de Luz gestiona su propio Esc.
            if (HuellasDeLuz.Bahia.ViajeDeLuz.MenuAbierto)
                return;
            bool blocked = hud.IsDialogueOpen || (CinematicDirector.Instance != null && CinematicDirector.Instance.IsPlaying);
            if (teclas != null)
                teclas.SetActive(!IsOpen && !hud.IsDialogueOpen);

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (IsOpen)
                    Close();
                else if (!blocked)
                    Show(pause);
            }
            else if (keyboard.tabKey.wasPressedThisFrame)
            {
                if (journal.activeSelf)
                    Close();
                else if (!IsOpen && !blocked)
                    OpenJournal(category == 3 ? 0 : category);
            }
            else if (keyboard.mKey.wasPressedThisFrame && EnBahia)
            {
                if (journal.activeSelf && category == 3)
                    Close();
                else if (!blocked && (!IsOpen || journal.activeSelf))
                    OpenJournal(3);
            }
        }

        void Show(GameObject panel)
        {
            pause.SetActive(panel == pause);
            options.SetActive(panel == options);
            journal.SetActive(panel == journal);
            confirm.SetActive(panel == confirm);
            bool open = panel != null;
            Time.timeScale = open ? 0f : 1f;
            CursorLock.SetLocked(!open);
        }

        void Close() => Show(null);

        void OpenJournal(int cat)
        {
            category = cat;
            Audio.AudioDirector.Sfx("hojas", 0.5f);
            Show(journal);
            RefreshJournal();
        }

        struct Nota { public string titulo, texto; }

        List<Nota> Notas(string cat)
        {
            var r = new List<Nota>();
            if (cat == "Pistas")
            {
                string objetivo = Guion.Objective();
                string pista = EnBahia ? Bahia.BahiaGrafo.PistaActual() : objetivo;
                if (!string.IsNullOrEmpty(objetivo))
                    r.Add(new Nota
                    {
                        titulo = "Ahora",
                        texto = objetivo + (pista != objetivo && !string.IsNullOrEmpty(pista) ? "\n\n" + pista : "")
                            + "\n\nSi te pierdes, pulsa Q: el medallón deja una estela de estrellas por el camino hasta el siguiente paso.",
                    });
            }
            foreach (JournalEntry entry in Guion.Journal)
                if (entry.Category == cat && GameState.Has(entry.Flag))
                    r.Add(new Nota { titulo = entry.Title, texto = entry.Text });
            return r;
        }

        void RefreshJournal()
        {
            string current = categories[category];
            for (int i = 0, p = 0; i < categories.Length; i++)
            {
                if (categories[i] == "Mapa" && !EnBahia)
                    continue;
                pestanas[p++].color = i == category ? UiKit.Gold : UiKit.Muted;
            }
            bool esMapa = current == "Mapa";
            mapaPanel.gameObject.SetActive(esMapa);
            indice.gameObject.SetActive(!esMapa);
            lecturaRaiz.SetActive(!esMapa);
            if (esMapa)
            {
                mapa?.Refrescar();
                return;
            }

            foreach (GameObject e in entradas)
                Destroy(e);
            entradas.Clear();
            List<Nota> notas = Notas(current);
            for (int i = 0; i < notas.Count; i++)
            {
                Nota n = notas[i];
                Button b = UiKit.Button(indice, n.titulo, new Vector2(0f, 1f), new Vector2(0f, -i * 62f), new Vector2(396f, 56f), () => Leer(n));
                ((RectTransform)b.transform).pivot = new Vector2(0f, 1f);
                Text tt = b.GetComponentInChildren<Text>();
                // El texto ocupa todo el botón con un margen fijo y se ajusta a él: antes el margen se aplicaba a un
                // rectángulo sin estirar, y el título quedaba corrido a la derecha y hacia abajo, o se salía del botón.
                var rt = (RectTransform)tt.transform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.offsetMin = new Vector2(20f, 6f);
                rt.offsetMax = new Vector2(-14f, -6f);
                tt.alignment = TextAnchor.MiddleLeft;
                tt.fontSize = 28;
                tt.lineSpacing = 1f;
                tt.verticalOverflow = VerticalWrapMode.Truncate;
                tt.resizeTextForBestFit = true;
                tt.resizeTextMinSize = 18;
                tt.resizeTextMaxSize = 30;
                entradas.Add(b.gameObject);
            }
            if (notas.Count > 0)
                Leer(notas[0]);
            else
            {
                lecturaTitulo.text = current;
                lecturaTexto.text = "Todavía no hay nada anotado aquí.";
            }
        }

        void Leer(Nota n)
        {
            lecturaTitulo.text = n.titulo;
            lecturaTexto.text = n.texto;
        }

        void AskConfirm(bool quit)
        {
            reinicio = false;
            confirmQuit = quit;
            confirmText.text = quit ? "¿Salir al escritorio?\nTu progreso se guardará." : "¿Volver al menú principal?\nTu progreso se guardará.";
            Show(confirm);
        }

        void Leave()
        {
            if (reinicio)
            {
                GameState.RestartProgress(GameState.DefaultSeed);
                if (!GameState.Save())
                {
                    GameState.LoadFromDisk();
                    confirmText.text = "No se pudo reiniciar el mundo. Cancela e inténtalo otra vez.";
                    return;
                }
                Time.timeScale = 1f;
                SceneManager.LoadScene(BahiaGuion.Escena);
                return;
            }
            GameState.Save();
            Time.timeScale = 1f;
            if (confirmQuit)
                Application.Quit();
            else
                SceneManager.LoadScene(menuScene);
        }

        void OnDestroy() => Time.timeScale = 1f;
    }
}
