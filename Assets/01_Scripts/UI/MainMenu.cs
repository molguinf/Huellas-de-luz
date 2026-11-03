using System.Collections;
using HuellasDeLuz.Audio;
using HuellasDeLuz.Save;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HuellasDeLuz.UI
{
    /// <summary>Menú principal: Continuar, Nueva partida (con confirmación), Opciones y Salir (GDD §12.2).</summary>
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] string worldScene = GameState.DefaultScene;

        GameObject main, confirm, options;
        Text status;

        void Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            UiKit.EnsureEventSystem();
            AudioDirector.Music("menu");

            RectTransform canvas = UiKit.Canvas(transform, "Menu_Canvas", 20);
            var center = new Vector2(0.5f, 0.5f);
            main = new GameObject("Principal", typeof(RectTransform));
            var root = (RectTransform)main.transform;
            root.SetParent(canvas, false);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;

            UiKit.Label(root, "Titulo", "Huellas de luz", 104, UiKit.SoftWhite, TextAnchor.MiddleCenter, center, new Vector2(0f, 270f), new Vector2(1400f, 150f));
            UiKit.Label(root, "Subtitulo", "El Faro de las Huellas", 34, UiKit.Gold, TextAnchor.MiddleCenter, center, new Vector2(0f, 180f), new Vector2(1000f, 60f), FontStyle.Italic);

            bool hasSave = SaveSystem.TryRead(out SaveData data);
            float y = 60f;
            Button continueButton = UiKit.Button(root, "Continuar", center, new Vector2(0f, y), new Vector2(420f, 66f), Continue);
            continueButton.interactable = hasSave;
            UiKit.Button(root, "Nueva partida", center, new Vector2(0f, y - 84f), new Vector2(420f, 66f), () =>
            {
                if (hasSave)
                    Show(confirm);
                else
                    StartNew();
            });
            UiKit.Button(root, "Opciones", center, new Vector2(0f, y - 168f), new Vector2(420f, 66f), () => Show(options));
            UiKit.Button(root, "Salir", center, new Vector2(0f, y - 252f), new Vector2(420f, 66f), Application.Quit);

            string message = hasSave ? $"Última partida: {data.savedAt}" : "";
            if (!string.IsNullOrEmpty(SaveSystem.LastError))
                message = SaveSystem.LastError;
            status = UiKit.Label(root, "Estado", message, 24, UiKit.Muted, TextAnchor.MiddleCenter, center, new Vector2(0f, -330f), new Vector2(1000f, 40f));

            RectTransform confirmPanel = UiKit.FullScreen(canvas, "Confirmacion", UiKit.Panel);
            UiKit.Label(confirmPanel, "Pregunta", "Hay una partida guardada.\nSi empiezas de nuevo, se perderá.", 38, UiKit.SoftWhite, TextAnchor.MiddleCenter, center, new Vector2(0f, 90f), new Vector2(1100f, 150f));
            UiKit.Button(confirmPanel, "Empezar de nuevo", center, new Vector2(-230f, -70f), new Vector2(420f, 66f), StartNew);
            UiKit.Button(confirmPanel, "Cancelar", center, new Vector2(230f, -70f), new Vector2(420f, 66f), () => Show(main));
            confirm = confirmPanel.gameObject;
            options = UiKit.OptionsPanel(canvas, () => Show(main));
            Show(main);
        }

        void Show(GameObject panel)
        {
            main.SetActive(panel == main);
            confirm.SetActive(panel == confirm);
            options.SetActive(panel == options);
        }

        void Continue()
        {
            if (!GameState.LoadFromDisk())
            {
                status.text = "No se pudo cargar la partida. Empieza una nueva.";
                return;
            }
            StartCoroutine(Load(GameState.Data.scene));
        }

        void StartNew()
        {
            SaveSystem.Delete();
            GameState.NewGame(GameState.DefaultSeed);
            StartCoroutine(Load(worldScene));
        }

        IEnumerator Load(string scene)
        {
            status.text = "Cargando…";
            yield return null;
            SceneManager.LoadScene(scene);
        }
    }
}
