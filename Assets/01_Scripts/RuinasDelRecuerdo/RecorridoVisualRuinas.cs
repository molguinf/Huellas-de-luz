using System.Collections.Generic;
using HuellasDeLuz.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HuellasDeLuz.RuinasDelRecuerdo
{
    /// <summary>
    /// Recorrido de solo mirar por los encuadres de la escena (los puntos del grupo «Camaras»). Era el modo de Las Ruinas
    /// mientras el mundo solo era visual. Desde la implementación de A0–A2 (2026-12-11) ya no se añade solo:
    /// el mundo se juega (InstaladorRuinas). Se conserva para revisiones visuales: añadir el componente a mano.
    /// Flechas: encuadre anterior o siguiente. Esc: volver al menú principal.
    /// </summary>
    public class RecorridoVisualRuinas : MonoBehaviour
    {
        const string Escena = "Mundo3_RuinasDelRecuerdo";
        const float PorEncuadre = 9f, Transicion = 3.5f;

        readonly List<Transform> encuadres = new List<Transform>();
        Camera cam;
        int actual;
        float desde;
        Vector3 posA;
        Quaternion rotA;
        CanvasGroup aviso;

        /// <summary>Añade el recorrido visual a la escena de Las Ruinas abierta (solo revisiones; el juego no lo usa).</summary>
        public static void Iniciar()
        {
            if (SceneManager.GetActiveScene().name == Escena && FindAnyObjectByType<RecorridoVisualRuinas>() == null)
                new GameObject("Recorrido_Visual").AddComponent<RecorridoVisualRuinas>();
        }

        void Start()
        {
            Time.timeScale = 1f;
            cam = Camera.main;
            foreach (Transform t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
                if (t.parent != null && t.parent.name == "Camaras" && t.childCount == 0 && t.GetComponents<Component>().Length == 1)
                    encuadres.Add(t);
            encuadres.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            if (cam != null)
            {
                foreach (Behaviour b in cam.GetComponents<Behaviour>())
                    if (b.GetType().Name == "CinemachineBrain")
                        b.enabled = false;
                if (encuadres.Count > 0)
                {
                    cam.transform.SetPositionAndRotation(encuadres[0].position, encuadres[0].rotation);
                }
            }
            posA = cam != null ? cam.transform.position : Vector3.zero;
            rotA = cam != null ? cam.transform.rotation : Quaternion.identity;
            desde = Time.time;
            Interfaz();
        }

        void Interfaz()
        {
            UiKit.EnsureEventSystem();
            RectTransform canvas = UiKit.Canvas(transform, "Ruinas_Canvas", 40);
            var centro = new Vector2(0.5f, 0.5f);
            RectTransform placa = UiKit.Box(canvas, "Aviso", centro, new Vector2(0f, 160f), new Vector2(1100f, 250f), new Color(0.02f, 0.03f, 0.07f, 0.72f));
            aviso = placa.gameObject.AddComponent<CanvasGroup>();
            UiKit.Label(placa, "Capitulo", "MUNDO 3", 26, EstiloHuellas.Oro, TextAnchor.MiddleCenter, centro, new Vector2(0f, 86f), new Vector2(1000f, 36f));
            Text n = UiKit.Label(placa, "Nombre", "Las Ruinas del Recuerdo", 66, EstiloHuellas.Perla, TextAnchor.MiddleCenter, centro, new Vector2(0f, 26f), new Vector2(1000f, 80f));
            n.font = EstiloHuellas.Nombres;
            Text c = UiKit.Label(placa, "Nota", "Por ahora este mundo es solo visual: todavía no se puede jugar.\nMira cómo será mientras se construye.",
                30, EstiloHuellas.Niebla, TextAnchor.MiddleCenter, centro, new Vector2(0f, -62f), new Vector2(1000f, 90f));
            c.font = EstiloHuellas.Cursiva;
            RectTransform pie = UiKit.Box(canvas, "Teclas", new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(1300f, 40f), new Color(0.02f, 0.03f, 0.07f, 0.45f));
            UiKit.Label(pie, "Texto", "Solo visual      ·      Flechas  Cambiar vista      ·      Esc  Volver al menú", 22, EstiloHuellas.Niebla,
                TextAnchor.MiddleCenter, centro, Vector2.zero, new Vector2(1300f, 40f));
        }

        void Update()
        {
            Keyboard k = Keyboard.current;
            if (k != null)
            {
                if (k.escapeKey.wasPressedThisFrame)
                {
                    SceneManager.LoadScene("Menu_Principal");
                    return;
                }
                if (k.rightArrowKey.wasPressedThisFrame) Ir(actual + 1);
                if (k.leftArrowKey.wasPressedThisFrame) Ir(actual - 1);
            }
            // El aviso se queda 7 s y se desvanece; la línea de teclas permanece.
            float t = Time.timeSinceLevelLoad;
            if (aviso != null)
                aviso.alpha = t < 1f ? t : Mathf.Clamp01(1f - (t - 7f) / 2f);
            if (cam == null || encuadres.Count == 0)
                return;
            if (Time.time - desde > PorEncuadre)
                Ir(actual + 1);
            Transform meta = encuadres[actual];
            float a = Mathf.SmoothStep(0f, 1f, (Time.time - desde) / Transicion);
            // Deriva lenta sobre el encuadre para que nunca quede quieto del todo.
            Vector3 deriva = meta.right * Mathf.Sin(Time.time * 0.12f) * 1.2f + Vector3.up * Mathf.Sin(Time.time * 0.09f) * 0.4f;
            cam.transform.SetPositionAndRotation(Vector3.Lerp(posA, meta.position + deriva, a), Quaternion.Slerp(rotA, meta.rotation, a));
        }

        void Ir(int i)
        {
            if (encuadres.Count == 0 || cam == null)
                return;
            actual = (i % encuadres.Count + encuadres.Count) % encuadres.Count;
            posA = cam.transform.position;
            rotA = cam.transform.rotation;
            desde = Time.time;
        }
    }
}
