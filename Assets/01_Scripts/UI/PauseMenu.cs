using System.Text;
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
    /// Pausa (Esc) y Cuaderno (Tab). Detienen el tiempo y liberan el cursor.
    /// Volver al menú y Salir guardan antes de irse (GDD §8.2). No se abre sobre un diálogo o una secuencia.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] GameHUD hud = null;
        [SerializeField] string menuScene = "Menu_Principal";

        GameObject pause, options, journal, confirm;
        Text journalText;
        string[] categories = { "Pistas", "Recuerdos", "Páginas" };
        int category;
        Text categoryTitle;
        bool confirmQuit;
        Text confirmText;

        public bool IsOpen => pause.activeSelf || options.activeSelf || journal.activeSelf || confirm.activeSelf;

        void Start()
        {
            UiKit.EnsureEventSystem();
            RectTransform canvas = UiKit.Canvas(transform, "Pausa_Canvas", 30);
            var center = new Vector2(0.5f, 0.5f);

            RectTransform panel = UiKit.FullScreen(canvas, "Pausa", new Color(0.01f, 0.02f, 0.05f, 0.78f));
            UiKit.Label(panel, "Titulo", "Pausa", 64, UiKit.Gold, TextAnchor.MiddleCenter, center, new Vector2(0f, 250f), new Vector2(800f, 90f));
            UiKit.Button(panel, "Reanudar", center, new Vector2(0f, 110f), new Vector2(420f, 64f), Close);
            UiKit.Button(panel, "Cuaderno", center, new Vector2(0f, 30f), new Vector2(420f, 64f), OpenJournal);
            UiKit.Button(panel, "Opciones", center, new Vector2(0f, -50f), new Vector2(420f, 64f), () => Show(options));
            UiKit.Button(panel, "Volver al menú principal", center, new Vector2(0f, -130f), new Vector2(420f, 64f), () => AskConfirm(false));
            UiKit.Button(panel, "Salir al escritorio", center, new Vector2(0f, -210f), new Vector2(420f, 64f), () => AskConfirm(true));
            pause = panel.gameObject;

            options = UiKit.OptionsPanel(canvas, () => Show(pause));

            RectTransform book = UiKit.FullScreen(canvas, "Cuaderno", new Color(0.03f, 0.04f, 0.07f, 0.96f));
            UiKit.Label(book, "Titulo", "Cuaderno", 54, UiKit.Gold, TextAnchor.MiddleCenter, center, new Vector2(0f, 440f), new Vector2(800f, 80f));
            categoryTitle = UiKit.Label(book, "Categoria", "", 34, UiKit.SoftWhite, TextAnchor.MiddleCenter, center, new Vector2(0f, 370f), new Vector2(800f, 50f));
            UiKit.Button(book, "‹", center, new Vector2(-260f, 370f), new Vector2(70f, 56f), () => Turn(-1));
            UiKit.Button(book, "›", center, new Vector2(260f, 370f), new Vector2(70f, 56f), () => Turn(1));
            journalText = UiKit.Label(book, "Notas", "", 28, UiKit.SoftWhite, TextAnchor.UpperLeft, center, new Vector2(0f, -30f), new Vector2(1380f, 700f));
            journalText.supportRichText = true;
            UiKit.Button(book, "Cerrar", center, new Vector2(0f, -470f), new Vector2(300f, 60f), Close);
            journal = book.gameObject;

            RectTransform ask = UiKit.FullScreen(canvas, "Confirmar", UiKit.Panel);
            confirmText = UiKit.Label(ask, "Pregunta", "", 38, UiKit.SoftWhite, TextAnchor.MiddleCenter, center, new Vector2(0f, 90f), new Vector2(1100f, 150f));
            UiKit.Button(ask, "Sí", center, new Vector2(-190f, -70f), new Vector2(320f, 64f), Leave);
            UiKit.Button(ask, "No", center, new Vector2(190f, -70f), new Vector2(320f, 64f), () => Show(pause));
            confirm = ask.gameObject;

            Show(null);
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;
            bool blocked = hud.IsDialogueOpen || (CinematicDirector.Instance != null && CinematicDirector.Instance.IsPlaying);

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
                    OpenJournal();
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

        void OpenJournal()
        {
            RefreshJournal();
            Show(journal);
        }

        void Turn(int delta)
        {
            category = (category + delta + categories.Length) % categories.Length;
            RefreshJournal();
        }

        void RefreshJournal()
        {
            string current = categories[category];
            categoryTitle.text = current;
            var text = new StringBuilder();
            foreach (JournalEntry entry in Mundo1Guion.Journal)
                if (entry.Category == current && GameState.Has(entry.Flag))
                    text.Append("<color=#FFD180>").Append(entry.Title).Append("</color>\n").Append(entry.Text).Append("\n\n");
            journalText.text = text.Length > 0 ? text.ToString() : "Todavía no hay nada anotado aquí.";
        }

        void AskConfirm(bool quit)
        {
            confirmQuit = quit;
            confirmText.text = quit ? "¿Salir al escritorio?\nTu progreso se guardará." : "¿Volver al menú principal?\nTu progreso se guardará.";
            Show(confirm);
        }

        void Leave()
        {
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
