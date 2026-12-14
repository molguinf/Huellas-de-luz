using System;
using System.Collections;
using HuellasDeLuz.Save;
using HuellasDeLuz.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HuellasDeLuz.Viaje
{
    /// <summary>
    /// El paso de un mundo al siguiente, igual para todos los que siguen a la Bahía (la Bahía conserva su propio final):
    ///  1. «Fin del mundo: …» con la tipografía y los ornamentos de la Bahía;
    ///  2. la pantalla se ilumina despacio hasta un blanco cálido (el mismo de los créditos de la Bahía) y el sonido se apaga;
    ///  3. se carga el mundo siguiente por debajo de la luz;
    ///  4. la luz se abre sobre el mundo nuevo, que empieza su presentación (PresentacionMundo).
    /// La capa vive por encima de las escenas (no se destruye al cargar) y solo existe mientras dura el paso.
    /// Progreso: antes de salir se guardan en la partida común «viaje.fin.&lt;mundo&gt;», «viaje.llegada.&lt;siguiente&gt;»
    /// y la escena donde continuar. Un final nunca se repite: si el paso ya está en curso, se ignora.
    /// En las pruebas automáticas no se escribe la partida real y, salvo con «-viaje-prueba», no se carga el mundo siguiente.
    /// </summary>
    public class ViajeEntreMundos : MonoBehaviour
    {
        public static readonly Color LuzCalida = new Color(1f, 0.96f, 0.86f);
        public static bool EnCurso { get; private set; }
        /// <summary>Mundo al que se acaba de llegar por un paso (la presentación lo consume para abrir la luz).</summary>
        public static string LlegadaPendiente { get; private set; }
        /// <summary>Para las pruebas: lo último que mostró la capa.</summary>
        public static string UltimoTitulo { get; private set; }
        public static float Luz { get; private set; }

        /// <summary>
        /// Pruebas que sí cruzan al mundo siguiente: «-viaje-prueba» y la prueba final de El Rescoldo, que siempre ha
        /// comprobado que la Puerta del Alba carga Las Ruinas.
        /// </summary>
        static bool PruebaDeViaje => Array.IndexOf(Environment.GetCommandLineArgs(), "-viaje-prueba") >= 0
            || Array.IndexOf(Environment.GetCommandLineArgs(), "-rescoldo-final-test") >= 0;

        /// <summary>
        /// Un paso interrumpido (salir del modo juego a mitad, o un error) no debe dejar «EnCurso» puesto para siempre:
        /// si no, ningún final volvería a llevar al mundo siguiente.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reiniciar()
        {
            EnCurso = false;
            LlegadaPendiente = null;
            Luz = 0f;
        }

        void OnDestroy() => EnCurso = false;

        CanvasGroup grupoTitulo;
        Image velo;
        Text nombre, encabezado;

        /// <summary>
        /// Termina el mundo actual. <paramref name="alSalir"/> se llama justo antes de cargar el siguiente (para guardar lo
        /// propio del mundo). Devuelve falso si ya había un paso en curso.
        /// </summary>
        public static bool Terminar(Mundo actual, Action alSalir = null)
        {
            if (EnCurso || actual == null) return false;
            EnCurso = true;
            var go = new GameObject("Viaje entre mundos");
            DontDestroyOnLoad(go);
            var v = go.AddComponent<ViajeEntreMundos>();
            v.StartCoroutine(v.Paso(actual, alSalir));
            return true;
        }

        /// <summary>La presentación del mundo nuevo pide abrir la luz cuando está lista para enseñar el paisaje.</summary>
        public static bool ConsumirLlegada(string escena)
        {
            if (LlegadaPendiente != escena) return false;
            LlegadaPendiente = null;
            return true;
        }

        IEnumerator Paso(Mundo actual, Action alSalir)
        {
            Construir();
            Mundo siguiente = Mundos.Siguiente(actual);
            UltimoTitulo = "Fin del mundo: " + actual.Nombre;

            // 1 · El título del final, sobre la imagen todavía.
            AudioDirectorSuave(0.8f);
            for (float t = 0f; t < 1.6f; t += Time.unscaledDeltaTime) { grupoTitulo.alpha = Mathf.SmoothStep(0f, 1f, t / 1.6f); yield return null; }
            grupoTitulo.alpha = 1f;
            yield return new WaitForSecondsRealtime(3.2f);

            // 2 · La luz sube despacio; el título se funde con ella y el sonido se apaga.
            float volumen = AudioListener.volume;
            for (float t = 0f; t < 3.4f; t += Time.unscaledDeltaTime)
            {
                float k = t / 3.4f;
                Luz = Mathf.SmoothStep(0f, 1f, k);
                velo.color = new Color(LuzCalida.r, LuzCalida.g, LuzCalida.b, Luz);
                grupoTitulo.alpha = 1f - Mathf.SmoothStep(0.55f, 1f, k);
                AudioListener.volume = volumen * (1f - Mathf.SmoothStep(0.2f, 1f, k));
                yield return null;
            }
            Luz = 1f;
            velo.color = LuzCalida;
            grupoTitulo.alpha = 0f;

            // 3 · Progreso: el final queda dicho y el mundo siguiente, desbloqueado.
            // Solo con una partida de verdad en memoria (empezada o cargada desde el menú, con sus nombres): abrir un mundo
            // suelto en el editor no debe sobrescribir la partida guardada con una vacía.
            bool partidaReal = !string.IsNullOrEmpty(GameState.Data.nombreJugador) || !SaveSystem.HasValidSave();
            if (!Mundos.EnPrueba && partidaReal)
            {
                GameState.Set(actual.Fin);
                if (siguiente != null)
                {
                    GameState.Set(siguiente.Llegada);
                    GameState.Data.scene = siguiente.Escena;
                    GameState.SetCheckpoint("");
                }
                GameState.Save();
            }
            try { alSalir?.Invoke(); }
            catch (Exception e) { Debug.LogException(e); }

            bool cargar = siguiente != null && (!Mundos.EnPrueba || PruebaDeViaje);
            if (siguiente == null)
                Debug.LogWarning("Viaje: " + actual.Nombre + " es el último mundo de la compilación; el paso se queda en la luz y vuelve al menú.");
            if (cargar)
            {
                LlegadaPendiente = siguiente.Escena;
                AsyncOperation op = SceneManager.LoadSceneAsync(siguiente.Escena, LoadSceneMode.Single);
                while (op != null && !op.isDone) yield return null;
                // Unos fotogramas para que el mundo nuevo se instale bajo la luz.
                for (int i = 0; i < 4; i++) yield return null;
                // Si la presentación no la recoge en unos segundos (mundo sin presentación), la luz se abre igual.
                float espera = Time.unscaledTime + 6f;
                while (LlegadaPendiente == siguiente.Escena && Time.unscaledTime < espera) yield return null;
                LlegadaPendiente = null;
            }
            else if (siguiente == null && !Mundos.EnPrueba)
            {
                AsyncOperation op = SceneManager.LoadSceneAsync("Menu_Principal", LoadSceneMode.Single);
                while (op != null && !op.isDone) yield return null;
            }
            else
            {
                Debug.Log("VIAJE_PRUEBA paso hasta " + (siguiente != null ? siguiente.Escena : "(ninguno)") + " sin cargar la escena");
                yield return new WaitForSecondsRealtime(1f);
            }

            // 4 · La luz se abre sobre el mundo nuevo y vuelve el sonido.
            for (float t = 0f; t < 3.2f; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 3.2f);
                Luz = 1f - k;
                velo.color = new Color(LuzCalida.r, LuzCalida.g, LuzCalida.b, Luz);
                AudioListener.volume = Mathf.Lerp(0f, volumen <= 0.001f ? 1f : volumen, k);
                yield return null;
            }
            Luz = 0f;
            AudioListener.volume = volumen <= 0.001f ? 1f : volumen;
            EnCurso = false;
            Destroy(gameObject);
        }

        static void AudioDirectorSuave(float volumen) => Audio.AudioDirector.Sfx("restauracion", volumen);

        void Construir()
        {
            var cgo = new GameObject("Capa", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            cgo.transform.SetParent(transform, false);
            var canvas = cgo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 9000;
            var esc = cgo.GetComponent<CanvasScaler>();
            esc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            esc.referenceResolution = new Vector2(1920f, 1080f);
            esc.matchWidthOrHeight = 0.5f;
            var raiz = (RectTransform)cgo.transform;

            velo = Pieza(raiz, "Luz", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            velo.color = new Color(LuzCalida.r, LuzCalida.g, LuzCalida.b, 0f);
            velo.raycastTarget = false;

            RectTransform t = Pieza(raiz, "Final", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(1600f, 260f));
            grupoTitulo = t.gameObject.AddComponent<CanvasGroup>();
            grupoTitulo.alpha = 0f;
            grupoTitulo.blocksRaycasts = false;
            // Un velo ovalado muy suave detrás del texto, como los títulos de la Bahía.
            Image fondo = t.gameObject.AddComponent<Image>();
            fondo.sprite = Ovalo();
            fondo.color = new Color(0.02f, 0.03f, 0.07f, 0.38f);
            fondo.raycastTarget = false;
            encabezado = Texto(t, "Encabezado", "Fin del mundo", EstiloHuellas.Cursiva, 38, EstiloHuellas.Oro, new Vector2(0f, 150f), new Vector2(0f, 20f));
            nombre = Texto(t, "Nombre", "", EstiloHuellas.Texto, 84, EstiloHuellas.Perla, new Vector2(0f, 30f), new Vector2(0f, 120f));
            nombre.text = UltimoTitulo != null ? UltimoTitulo.Replace("Fin del mundo: ", "") : "";
            Image linea = Pieza(t, "Linea", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 46f), new Vector2(360f, 1.5f)).gameObject.AddComponent<Image>();
            linea.color = new Color(EstiloHuellas.Oro.r, EstiloHuellas.Oro.g, EstiloHuellas.Oro.b, 0.55f);
            linea.raycastTarget = false;
            Image rombo = Pieza(t, "Rombo", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 46f), new Vector2(10f, 10f)).gameObject.AddComponent<Image>();
            rombo.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            rombo.color = EstiloHuellas.Oro;
            rombo.raycastTarget = false;
        }

        void LateUpdate()
        {
            if (nombre != null && UltimoTitulo != null) nombre.text = UltimoTitulo.Replace("Fin del mundo: ", "");
        }

        static RectTransform Pieza(Transform padre, string n, Vector2 min, Vector2 max, Vector2 pos, Vector2 tam)
        {
            var go = new GameObject(n, typeof(RectTransform));
            var r = (RectTransform)go.transform;
            r.SetParent(padre, false);
            r.anchorMin = min; r.anchorMax = max; r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = pos; r.sizeDelta = tam;
            return r;
        }

        static Text Texto(Transform padre, string n, string contenido, Font f, int talla, Color color, Vector2 offsetMin, Vector2 offsetMax)
        {
            RectTransform r = Pieza(padre, n, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            r.offsetMin = offsetMin; r.offsetMax = -offsetMax;
            Text t = r.gameObject.AddComponent<Text>();
            t.font = f; t.fontSize = talla; t.color = color; t.text = contenido;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var s = r.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0.02f, 0.7f);
            s.effectDistance = new Vector2(1.5f, -2f);
            return t;
        }

        static Sprite ovalo;
        static Sprite Ovalo()
        {
            if (ovalo != null) return ovalo;
            const int n = 64;
            var p = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x - n / 2f + 0.5f) / (n / 2f), dy = (y - n / 2f + 0.5f) / (n / 2f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    p.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d) * 1.6f));
                }
            p.Apply();
            return ovalo = Sprite.Create(p, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        }
    }
}
