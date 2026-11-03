using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace HuellasDeLuz.UI
{
    /// <summary>Piezas de interfaz (uGUI por código, D-23) con el mismo estilo que el HUD.</summary>
    public static class UiKit
    {
        public static readonly Color Panel = new Color(0.02f, 0.035f, 0.07f, 0.92f);
        public static readonly Color Gold = new Color(1f, 0.82f, 0.5f);
        public static readonly Color SoftWhite = new Color(0.92f, 0.94f, 1f);
        public static readonly Color Muted = new Color(0.68f, 0.72f, 0.8f);

        static Font font;
        public static Font Font => font != null ? font : font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static RectTransform Canvas(Transform parent, string name, int order)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return (RectTransform)go.transform;
        }

        public static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null)
                return;
            var go = new GameObject("EventSystem", typeof(EventSystem));
            go.AddComponent<InputSystemUIInputModule>();
        }

        public static RectTransform Box(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            go.GetComponent<Image>().color = color;
            return rect;
        }

        public static RectTransform FullScreen(Transform parent, string name, Color color)
        {
            RectTransform rect = Box(parent, name, Vector2.zero, Vector2.zero, Vector2.zero, color);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        public static Text Label(Transform parent, string name, string content, int size, Color color, TextAnchor alignment,
            Vector2 anchor, Vector2 position, Vector2 box, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = box;
            var text = go.GetComponent<Text>();
            text.font = Font;
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.fontStyle = style;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.lineSpacing = 1.12f;
            text.raycastTarget = false;
            return text;
        }

        public static Button Button(Transform parent, string label, Vector2 anchor, Vector2 position, Vector2 size, Action onClick)
        {
            RectTransform rect = Box(parent, "Boton_" + label, anchor, position, size, new Color(1f, 1f, 1f, 0.06f));
            var button = rect.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.82f, 0.5f, 4f);
            colors.pressedColor = new Color(1f, 0.7f, 0.35f, 6f);
            colors.selectedColor = new Color(1f, 0.82f, 0.5f, 3f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0.3f);
            button.colors = colors;
            button.onClick.AddListener(() => onClick());
            Text text = Label(rect, "Texto", label, 32, SoftWhite, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            text.raycastTarget = false;
            return button;
        }

        public static Slider Slider(Transform parent, string label, Vector2 position, float value, float min, float max, Action<float> onChange)
        {
            var anchor = new Vector2(0.5f, 0.5f);
            Label(parent, "Etiqueta_" + label, label, 28, SoftWhite, TextAnchor.MiddleLeft, anchor, position + new Vector2(-220f, 0f), new Vector2(360f, 44f));
            RectTransform track = Box(parent, "Barra_" + label, anchor, position + new Vector2(230f, 0f), new Vector2(460f, 12f), new Color(1f, 1f, 1f, 0.15f));
            var fillArea = new GameObject("Relleno", typeof(RectTransform)).GetComponent<RectTransform>();
            fillArea.SetParent(track, false);
            fillArea.anchorMin = Vector2.zero;
            fillArea.anchorMax = Vector2.one;
            fillArea.offsetMin = fillArea.offsetMax = Vector2.zero;
            RectTransform fill = Box(fillArea, "Valor", Vector2.zero, Vector2.zero, Vector2.zero, Gold);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            var handleArea = new GameObject("Tirador", typeof(RectTransform)).GetComponent<RectTransform>();
            handleArea.SetParent(track, false);
            handleArea.anchorMin = Vector2.zero;
            handleArea.anchorMax = Vector2.one;
            handleArea.offsetMin = handleArea.offsetMax = Vector2.zero;
            RectTransform handle = Box(handleArea, "Punto", new Vector2(0f, 0.5f), Vector2.zero, new Vector2(26f, 26f), SoftWhite);

            var slider = track.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = value;
            slider.onValueChanged.AddListener(v => onChange(v));
            return slider;
        }

        /// <summary>Panel de opciones compartido por el menú principal y el de pausa.</summary>
        public static GameObject OptionsPanel(Transform parent, Action onBack)
        {
            RectTransform panel = FullScreen(parent, "Opciones", Panel);
            var center = new Vector2(0.5f, 0.5f);
            Label(panel, "Titulo", "Opciones", 56, Gold, TextAnchor.MiddleCenter, center, new Vector2(0f, 240f), new Vector2(800f, 80f));
            Slider(panel, "Música", new Vector2(0f, 110f), GameSettings.MusicVolume, 0f, 1f, v => GameSettings.MusicVolume = v);
            Slider(panel, "Efectos", new Vector2(0f, 30f), GameSettings.EffectsVolume, 0f, 1f, v => GameSettings.EffectsVolume = v);
            Slider(panel, "Sensibilidad del ratón", new Vector2(0f, -50f), GameSettings.MouseSensitivity, 0.3f, 2f, v => GameSettings.MouseSensitivity = v);
            Button(panel, "Volver", center, new Vector2(0f, -210f), new Vector2(320f, 64f), onBack);
            panel.gameObject.SetActive(false);
            return panel.gameObject;
        }
    }
}
