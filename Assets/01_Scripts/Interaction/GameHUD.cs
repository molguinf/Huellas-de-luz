using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HuellasDeLuz.Interaction
{
    /// <summary>
    /// Interfaz mínima del prototipo: indicación de interacción, cuadro de diálogo con texto progresivo,
    /// objetivo actual, mensajes breves y un mensaje destacado. Se construye por código (uGUI)
    /// para no depender de prefabs ni de recursos de TextMeshPro.
    /// Provisional hasta la interfaz definitiva (T-15.4).
    /// </summary>
    public class GameHUD : MonoBehaviour
    {
        [SerializeField] string initialObjective = "";
        [SerializeField] float charactersPerSecond = 45f;

        static readonly Color PanelColor = new Color(0.02f, 0.035f, 0.07f, 0.86f);
        static readonly Color Gold = new Color(1f, 0.82f, 0.5f);
        static readonly Color SoftWhite = new Color(0.92f, 0.94f, 1f);

        Font font;
        GameObject promptRoot;
        Text promptText;
        GameObject dialogueRoot;
        Text speakerText, dialogueText, continueText;
        CanvasGroup objectiveGroup;
        Text objectiveText;
        CanvasGroup toastGroup, bannerGroup;
        Text toastText, bannerText;
        Coroutine objectiveRoutine, toastRoutine, bannerRoutine;
        CanvasGroup fadeGroup;
        CanvasGroup titleGroup;
        Text titleText, subtitleText;

        IList<string> lines;
        int lineIndex;
        float revealed;
        Action onDialogueFinished;

        public bool IsDialogueOpen => dialogueRoot != null && dialogueRoot.activeSelf;

        void Awake()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildInterface();
            dialogueRoot.SetActive(false);
            promptRoot.SetActive(false);
            toastGroup.alpha = 0f;
            bannerGroup.alpha = 0f;
            SetObjective(initialObjective);
        }

        void Update()
        {
            if (!IsDialogueOpen)
                return;

            string line = lines[lineIndex];
            if (revealed < line.Length)
            {
                revealed = Mathf.Min(line.Length, revealed + charactersPerSecond * Time.unscaledDeltaTime);
                dialogueText.text = line.Substring(0, (int)revealed);
            }

            bool complete = revealed >= line.Length;
            continueText.enabled = complete;
            if (complete)
            {
                Color c = continueText.color;
                c.a = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 4f);
                continueText.color = c;
            }
        }

        // ------------------------------------------------------------------ API

        public void SetPrompt(string prompt)
        {
            bool show = !string.IsNullOrEmpty(prompt) && !IsDialogueOpen;
            if (promptRoot.activeSelf != show)
                promptRoot.SetActive(show);
            if (show)
            {
                string text = $"[E]   {prompt}";
                if (promptText.text != text)
                    promptText.text = text;
            }
        }

        public void ShowDialogue(string speaker, IList<string> dialogueLines, Action onFinished = null)
        {
            if (dialogueLines == null || dialogueLines.Count == 0)
            {
                onFinished?.Invoke();
                return;
            }

            lines = dialogueLines;
            lineIndex = 0;
            revealed = 0f;
            onDialogueFinished = onFinished;
            speakerText.text = speaker;
            dialogueText.text = string.Empty;
            continueText.enabled = false;
            dialogueRoot.SetActive(true);
            promptRoot.SetActive(false);
        }

        /// <summary>Primera pulsación: completa la línea. Siguiente: pasa a la siguiente o cierra el diálogo.</summary>
        public void AdvanceDialogue()
        {
            if (!IsDialogueOpen)
                return;

            string line = lines[lineIndex];
            if (revealed < line.Length)
            {
                revealed = line.Length;
                dialogueText.text = line;
                return;
            }

            lineIndex++;
            if (lineIndex < lines.Count)
            {
                revealed = 0f;
                dialogueText.text = string.Empty;
                continueText.enabled = false;
                return;
            }

            dialogueRoot.SetActive(false);
            Action callback = onDialogueFinished;
            onDialogueFinished = null;
            callback?.Invoke();
        }

        /// <summary>El objetivo que se muestra ahora (vacío si no hay): lo repite el mapa del Cuaderno.</summary>
        public string ObjectiveText => objectiveGroup != null && objectiveGroup.gameObject.activeSelf && objectiveText != null ? objectiveText.text : "";

        public void SetObjective(string objective)
        {
            bool show = !string.IsNullOrEmpty(objective);
            objectiveGroup.gameObject.SetActive(show);
            if (!show)
                return;

            objectiveText.text = objective;
            if (objectiveRoutine != null)
                StopCoroutine(objectiveRoutine);
            objectiveRoutine = StartCoroutine(Fade(objectiveGroup, 0f, 1f, 0.8f));
        }

        public void ShowToast(string message, float duration = 2.6f)
        {
            if (toastRoutine != null)
                StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(ShowMessage(toastText, toastGroup, message, 0.25f, duration, 0.6f));
        }

        public void ShowBanner(string message, float duration = 3.5f)
        {
            if (bannerRoutine != null)
                StopCoroutine(bannerRoutine);
            bannerRoutine = StartCoroutine(ShowMessage(bannerText, bannerGroup, message, 1.2f, duration, 1.5f));
        }

        /// <summary>Fundido a negro (1) o a la imagen (0). Se puede esperar desde una corrutina.</summary>
        public IEnumerator FadeTo(float alpha, float time, Color? color = null)
        {
            if (color.HasValue)
                fadeGroup.GetComponent<Image>().color = color.Value;
            yield return Fade(fadeGroup, fadeGroup.alpha, alpha, time);
        }

        public void SetFadeInstant(float alpha) => fadeGroup.alpha = alpha;

        /// <summary>Título de zona o capítulo, grande y centrado.</summary>
        public IEnumerator ShowTitle(string title, string subtitle, float hold = 3f)
        {
            titleText.text = title;
            subtitleText.text = subtitle;
            yield return Fade(titleGroup, 0f, 1f, 1.2f);
            yield return new WaitForSecondsRealtime(hold);
            yield return Fade(titleGroup, 1f, 0f, 1.4f);
        }

        static IEnumerator ShowMessage(Text text, CanvasGroup group, string message, float fadeIn, float hold, float fadeOut)
        {
            text.text = message;
            yield return Fade(group, group.alpha, 1f, fadeIn);
            yield return new WaitForSecondsRealtime(hold);
            yield return Fade(group, 1f, 0f, fadeOut);
        }

        static IEnumerator Fade(CanvasGroup group, float from, float to, float time)
        {
            for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(from, to, t / time);
                yield return null;
            }
            group.alpha = to;
        }

        // ------------------------------------------------------------------ Construcción

        void BuildInterface()
        {
            var canvasObject = new GameObject("HUD_Canvas", typeof(RectTransform));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var root = (RectTransform)canvasObject.transform;

            // Objetivo actual (arriba a la izquierda, discreto).
            RectTransform objective = Panel(root, "Objetivo", new Vector2(0f, 1f), new Vector2(40f, -40f),
                new Vector2(640f, 96f), new Color(0.02f, 0.035f, 0.07f, 0.6f));
            objectiveGroup = objective.gameObject.AddComponent<CanvasGroup>();
            Panel(objective, "Acento", new Vector2(0f, 0.5f), Vector2.zero, new Vector2(4f, 96f), Gold);
            Label(objective, "Titulo", "OBJETIVO", 17, Gold, TextAnchor.UpperLeft, FontStyle.Bold, new Vector4(24f, 0f, 16f, 12f));
            objectiveText = Label(objective, "Texto", string.Empty, 26, SoftWhite, TextAnchor.LowerLeft, FontStyle.Normal,
                new Vector4(24f, 14f, 16f, 0f));

            // Indicación de interacción (abajo, centrada).
            RectTransform prompt = Panel(root, "Indicacion", new Vector2(0.5f, 0f), new Vector2(0f, 270f),
                new Vector2(640f, 58f), new Color(0f, 0f, 0f, 0.55f));
            promptRoot = prompt.gameObject;
            promptText = Label(prompt, "Texto", string.Empty, 26, SoftWhite, TextAnchor.MiddleCenter, FontStyle.Normal, Vector4.zero);

            // Cuadro de diálogo (abajo).
            RectTransform dialogue = Panel(root, "Dialogo", new Vector2(0.5f, 0f), new Vector2(0f, 50f),
                new Vector2(1240f, 230f), PanelColor);
            dialogueRoot = dialogue.gameObject;
            Panel(dialogue, "Borde", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1240f, 3f), new Color(Gold.r, Gold.g, Gold.b, 0.8f));
            speakerText = Label(dialogue, "Hablante", string.Empty, 26, Gold, TextAnchor.UpperLeft, FontStyle.Bold,
                new Vector4(36f, 0f, 36f, 18f));
            dialogueText = Label(dialogue, "Texto", string.Empty, 30, SoftWhite, TextAnchor.UpperLeft, FontStyle.Normal,
                new Vector4(36f, 44f, 36f, 62f));
            continueText = Label(dialogue, "Continuar", "[E]  Continuar", 20, new Color(0.75f, 0.78f, 0.85f), TextAnchor.LowerRight,
                FontStyle.Normal, new Vector4(36f, 16f, 30f, 0f));

            // Mensajes breves (parte superior central).
            RectTransform toast = Panel(root, "Mensaje", new Vector2(0.5f, 0.5f), new Vector2(0f, 270f),
                new Vector2(1200f, 90f), new Color(0f, 0f, 0f, 0f));
            toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
            toastText = Label(toast, "Texto", string.Empty, 30, SoftWhite, TextAnchor.MiddleCenter, FontStyle.Normal, Vector4.zero);

            // Mensaje destacado (centro).
            RectTransform banner = Panel(root, "Mensaje_Destacado", new Vector2(0.5f, 0.5f), new Vector2(0f, 110f),
                new Vector2(1600f, 140f), new Color(0f, 0f, 0f, 0f));
            bannerGroup = banner.gameObject.AddComponent<CanvasGroup>();
            bannerText = Label(banner, "Texto", string.Empty, 58, Gold, TextAnchor.MiddleCenter, FontStyle.Normal, Vector4.zero);
            var outline = bannerText.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.1f, 0.05f, 0f, 0.6f);
            outline.effectDistance = new Vector2(2f, -2f);

            // Título de zona.
            RectTransform title = Panel(root, "Titulo_Zona", new Vector2(0.5f, 0.5f), new Vector2(0f, 200f),
                new Vector2(1600f, 210f), new Color(0f, 0f, 0f, 0f));
            titleGroup = title.gameObject.AddComponent<CanvasGroup>();
            titleGroup.alpha = 0f;
            titleText = Label(title, "Titulo", string.Empty, 72, SoftWhite, TextAnchor.UpperCenter, FontStyle.Normal, Vector4.zero);
            subtitleText = Label(title, "Subtitulo", string.Empty, 30, Gold, TextAnchor.LowerCenter, FontStyle.Italic, Vector4.zero);

            // Fundido a pantalla completa (por encima de todo lo demás).
            var fade = new GameObject("Fundido", typeof(RectTransform), typeof(Image));
            var fadeRect = (RectTransform)fade.transform;
            fadeRect.SetParent(root, false);
            fadeRect.anchorMin = Vector2.zero;
            fadeRect.anchorMax = Vector2.one;
            fadeRect.offsetMin = Vector2.zero;
            fadeRect.offsetMax = Vector2.zero;
            fade.GetComponent<Image>().color = Color.black;
            fade.GetComponent<Image>().raycastTarget = false;
            fadeGroup = fade.AddComponent<CanvasGroup>();
            fadeGroup.alpha = 0f;
            fadeGroup.blocksRaycasts = false;
        }

        static RectTransform Panel(Transform parent, string name, Vector2 anchor, Vector2 anchoredPosition, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        /// <param name="padding">Márgenes interiores: izquierda, abajo, derecha, arriba.</param>
        Text Label(Transform parent, string name, string content, int size, Color color, TextAnchor alignment,
            FontStyle style, Vector4 padding)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(padding.x, padding.y);
            rect.offsetMax = new Vector2(-padding.z, -padding.w);

            var text = go.GetComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.fontStyle = style;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.lineSpacing = 1.1f;
            text.raycastTarget = false;

            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            return text;
        }
    }
}
