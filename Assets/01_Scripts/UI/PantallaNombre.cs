using System;
using System.Collections;
using HuellasDeLuz.Save;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HuellasDeLuz.UI
{
    /// <summary>
    /// Antes de una partida nueva: el nombre de quien juega y el de su perrita, en dos pasos y con la estética de la Bahía.
    /// Pregunta en Cormorant cursiva sobre el faro velado, un campo sin caja con una línea de oro debajo
    /// (como las líneas del Cuaderno) y una sola nota al pie. Solo valida y entrega los nombres: guardarlos es del menú.
    /// </summary>
    public class PantallaNombre : MonoBehaviour
    {
        const string PreguntaJugador = "Antes de comenzar, ¿cómo te llamas?";
        const string PreguntaPerrita = "¿Y cómo se llama tu perrita?";
        const string Nota = "Solo aparecerá al principio y al final del viaje.";
        static readonly Color Aviso = new Color(0.96f, 0.72f, 0.62f);
        static readonly Color NotaColor = new Color(EstiloHuellas.Niebla.r, EstiloHuellas.Niebla.g, EstiloHuellas.Niebla.b, 0.75f);

        Action<string, string> alTerminar;
        Action alVolver;
        CanvasGroup contenido;
        Text pregunta, nota, textoSeguir;
        InputField campo;
        int paso;
        string jugador = "", perrita = "";
        bool ocupada;

        /// <summary>Paso actual: 0 el nombre de quien juega, 1 el de la perrita. Lo usan las pruebas.</summary>
        public int Paso => paso;

        public static PantallaNombre Crear(RectTransform canvas, Action<string, string> alTerminar, Action alVolver)
        {
            // Velo casi opaco: el faro se adivina detrás, sin competir con la pregunta.
            RectTransform panel = UiKit.FullScreen(canvas, "Nombre", new Color(0.01f, 0.015f, 0.05f, 0.8f));
            var pantalla = panel.gameObject.AddComponent<PantallaNombre>();
            pantalla.alTerminar = alTerminar;
            pantalla.alVolver = alVolver;
            pantalla.Construir(panel);
            panel.gameObject.SetActive(false);
            return pantalla;
        }

        void Construir(RectTransform panel)
        {
            var centro = new Vector2(0.5f, 0.5f);
            var raiz = new GameObject("Contenido", typeof(RectTransform));
            var r = (RectTransform)raiz.transform;
            r.SetParent(panel, false);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            contenido = raiz.AddComponent<CanvasGroup>();

            pregunta = UiKit.Label(r, "Pregunta", PreguntaJugador, 60, EstiloHuellas.Perla, TextAnchor.MiddleCenter, centro, new Vector2(0f, 170f), new Vector2(1400f, 90f));
            pregunta.font = EstiloHuellas.Cursiva;
            Sombra(pregunta);
            Linea(r, "Adorno", new Vector2(0f, 105f), 90f, 0.6f);

            campo = Campo(r, new Vector2(0f, 10f), new Vector2(760f, 96f));
            Linea(r, "Linea_Campo", new Vector2(0f, -40f), 760f, 0.55f);

            nota = UiKit.Label(r, "Nota", Nota, 27, NotaColor, TextAnchor.MiddleCenter, centro, new Vector2(0f, -90f), new Vector2(1200f, 40f));
            nota.font = EstiloHuellas.Cursiva;

            UiKit.Button(r, "Volver", centro, new Vector2(-210f, -210f), new Vector2(340f, 64f), Volver);
            Button seguir = UiKit.Button(r, "Continuar", centro, new Vector2(210f, -210f), new Vector2(340f, 64f), Confirmar);
            textoSeguir = seguir.GetComponentInChildren<Text>();
            // Al volver a escribir, el aviso se retira y vuelve la nota tranquila.
            campo.onValueChanged.AddListener(_ =>
            {
                nota.text = Nota;
                nota.color = NotaColor;
            });

            UiKit.Label(panel, "Teclas", "Intro  Continuar  ·  Esc  Volver", 22, new Color(EstiloHuellas.Niebla.r, EstiloHuellas.Niebla.g, EstiloHuellas.Niebla.b, 0.7f),
                TextAnchor.LowerCenter, new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(1200f, 34f));
        }

        /// <summary>Campo de texto sin caja: solo el nombre, centrado, con el cursor en oro.</summary>
        static InputField Campo(RectTransform parent, Vector2 pos, Vector2 tam)
        {
            var centro = new Vector2(0.5f, 0.5f);
            // Casi invisible: el campo es la línea de oro de debajo, como un renglón del Cuaderno.
            RectTransform caja = UiKit.Box(parent, "Campo", centro, pos, tam, new Color(1f, 1f, 1f, 0.012f));
            Text texto = UiKit.Label(caja, "Texto", "", 58, EstiloHuellas.Perla, TextAnchor.MiddleCenter, centro, Vector2.zero, tam);
            texto.font = EstiloHuellas.Texto;
            texto.supportRichText = false;
            texto.horizontalOverflow = HorizontalWrapMode.Overflow;
            Text sugerencia = UiKit.Label(caja, "Sugerencia", "tu nombre", 44, new Color(EstiloHuellas.Niebla.r, EstiloHuellas.Niebla.g, EstiloHuellas.Niebla.b, 0.4f),
                TextAnchor.MiddleCenter, centro, Vector2.zero, tam);
            sugerencia.font = EstiloHuellas.Cursiva;

            var campo = caja.gameObject.AddComponent<InputField>();
            campo.textComponent = texto;
            campo.placeholder = sugerencia;
            campo.targetGraphic = caja.GetComponent<Image>();
            campo.lineType = InputField.LineType.SingleLine;
            campo.characterLimit = NombresDeLaHistoria.Maximo;
            campo.customCaretColor = true;
            campo.caretColor = EstiloHuellas.Oro;
            campo.caretWidth = 2;
            campo.selectionColor = new Color(EstiloHuellas.Oro.r, EstiloHuellas.Oro.g, EstiloHuellas.Oro.b, 0.3f);
            // Lo que no podría ser un nombre (cifras, símbolos, etiquetas) ni siquiera llega a escribirse.
            campo.onValidateInput = (_, __, c) => NombresDeLaHistoria.CaracterPermitido(c) ? c : '\0';
            ColorBlock colores = campo.colors;
            colores.normalColor = colores.highlightedColor = colores.selectedColor = colores.pressedColor = Color.white;
            campo.colors = colores;
            return campo;
        }

        static void Linea(RectTransform parent, string nombre, Vector2 pos, float ancho, float alfa)
        {
            Image l = UiKit.Box(parent, nombre, new Vector2(0.5f, 0.5f), pos, new Vector2(ancho, 1.5f),
                new Color(EstiloHuellas.Oro.r, EstiloHuellas.Oro.g, EstiloHuellas.Oro.b, alfa)).GetComponent<Image>();
            l.raycastTarget = false;
        }

        static void Sombra(Text t)
        {
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0.02f, 0.7f);
            s.effectDistance = new Vector2(2f, -2f);
        }

        /// <summary>Empieza desde el primer paso, con los campos vacíos.</summary>
        public void Abrir()
        {
            gameObject.SetActive(true);
            jugador = perrita = "";
            ocupada = false;
            MostrarPaso(0, "");
            StartCoroutine(Fundido(0f, 1f, 0.8f));
        }

        /// <summary>El texto escrito en el campo, para las pruebas.</summary>
        public void Escribir(string texto) => campo.text = texto;

        /// <summary>Intro o «Continuar»: valida el campo y pasa a la perrita o termina.</summary>
        public void Confirmar()
        {
            if (ocupada || !gameObject.activeInHierarchy)
                return;
            if (!NombresDeLaHistoria.Validar(campo.text, out string limpio, out string motivo))
            {
                nota.text = motivo;
                nota.color = Aviso;
                Enfocar();
                return;
            }
            if (paso == 0)
            {
                jugador = limpio;
                StartCoroutine(CambiarPaso(1, perrita));
            }
            else
            {
                perrita = limpio;
                ocupada = true;
                alTerminar?.Invoke(jugador, perrita);
            }
        }

        /// <summary>Esc o «Volver»: de la perrita al nombre propio, o de vuelta al menú.</summary>
        public void Volver()
        {
            if (ocupada)
                return;
            if (paso == 1)
            {
                perrita = NombresDeLaHistoria.Limpiar(campo.text);
                StartCoroutine(CambiarPaso(0, jugador));
                return;
            }
            gameObject.SetActive(false);
            alVolver?.Invoke();
        }

        void MostrarPaso(int nuevo, string valor)
        {
            paso = nuevo;
            pregunta.text = nuevo == 0 ? PreguntaJugador : PreguntaPerrita;
            ((Text)campo.placeholder).text = nuevo == 0 ? "tu nombre" : "su nombre";
            textoSeguir.text = nuevo == 0 ? "Continuar" : "Comenzar";
            nota.text = Nota;
            nota.color = NotaColor;
            campo.text = valor;
            Enfocar();
        }

        IEnumerator CambiarPaso(int nuevo, string valor)
        {
            ocupada = true;
            yield return Fundido(1f, 0f, 0.35f);
            MostrarPaso(nuevo, valor);
            yield return Fundido(0f, 1f, 0.5f);
            ocupada = false;
        }

        IEnumerator Fundido(float de, float a, float tiempo)
        {
            for (float t = 0f; t < tiempo; t += Time.unscaledDeltaTime)
            {
                contenido.alpha = Mathf.SmoothStep(de, a, t / tiempo);
                yield return null;
            }
            contenido.alpha = a;
        }

        void Enfocar()
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(campo.gameObject);
            campo.ActivateInputField();
            campo.MoveTextEnd(false);
        }

        void Update()
        {
            var k = UnityEngine.InputSystem.Keyboard.current;
            if (k == null)
                return;
            if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)
                Confirmar();
        }
    }
}
