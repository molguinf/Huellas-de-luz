using System;
using System.Collections;
using System.Collections.Generic;
using HuellasDeLuz.CameraSystem;
using HuellasDeLuz.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace HuellasDeLuz.Ruinas
{
    /// <summary>
    /// Sesión de juego de Las Ruinas del Recuerdo (equivalente a RescoldoSesion, sin compartir su código ni su estado).
    /// Teclas del juego: E interactuar, Q orientación, M mapa, Tab Cuaderno, Esc pausa. Bloquea el control durante
    /// conversaciones, encuadres, paneles y regresos; guarda al cambiar el progreso y al pasar por un punto seguro.
    /// La escena aprobada no se modifica: InstaladorRuinas crea esta sesión al cargarla y los acertijos encuentran sus
    /// objetos por la ruta del inventario.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class SesionRuinas : MonoBehaviour
    {
        public static readonly Vector3 LlegadaPorDefecto = new Vector3(0f, 4.1f, -36f);

        public ProgresoRuinas Progreso { get; private set; }
        public HudRuinas Hud { get; private set; }
        public PlayerController Protagonista { get; private set; }
        public RegresoRuinas Regreso { get; private set; }
        public GuiaRuinas Guia { get; private set; }
        public EncuadreRuinas Encuadre { get; private set; }
        public Transform Raiz { get; private set; }
        public bool Lista { get; private set; }
        public bool EnCinematica { get => cinematicas > 0; }
        public InteractuableRuinas Enfocado { get; private set; }
        public Vector3 Llegada { get; private set; } = LlegadaPorDefecto;
        public readonly List<AcertijoRuinas> Acertijos = new List<AcertijoRuinas>();
        public readonly Dictionary<string, Transform> Checkpoints = new Dictionary<string, Transform>();

        public A0PrimerEco A0 { get; private set; }
        public A1PuenteAusente A1 { get; private set; }
        public A2HoraDetenida A2 { get; private set; }
        public A3AguaQueRecuerda A3 { get; private set; }
        public A4PaginasPerdidas A4 { get; private set; }
        public A5PalacioDeLosEcos A5 { get; private set; }

        OrbitCameraInput orbita;
        bool orbitaInicial, pausada;
        float tiempoAnterior = 1f;
        int cinematicas;
        InputAction interactuar, diario, pausa, senal, mapa;
        string zonaMostrada;

        public AcertijoRuinas AcertijoActual
        {
            get
            {
                foreach (AcertijoRuinas a in Acertijos) if (!a.Completado) return a;
                return Acertijos.Count > 0 ? Acertijos[Acertijos.Count - 1] : null;
            }
        }

        public string ObjetivoActual => AcertijoActual?.Objetivo() ?? "";

        void Awake()
        {
            Progreso = GetComponent<ProgresoRuinas>();
            Hud = GetComponent<HudRuinas>();
            Hud.Conectar(Progreso, this);
            gameObject.AddComponent<SonidosRuinas>();
            Encuadre = gameObject.AddComponent<EncuadreRuinas>();

            GameObject raiz = GameObject.Find("Ruinas_del_Recuerdo");
            if (raiz == null) throw new InvalidOperationException("Ruinas: la escena no tiene el grupo «Ruinas_del_Recuerdo».");
            Raiz = raiz.transform;
            Protagonista = FindAnyObjectByType<PlayerController>();
            if (Protagonista == null) throw new InvalidOperationException("Ruinas: la escena no tiene protagonista.");
            Regreso = Protagonista.GetComponent<RegresoRuinas>();
            if (Regreso == null) Regreso = Protagonista.gameObject.AddComponent<RegresoRuinas>();
            Regreso.Conectar(this);
            orbita = FindAnyObjectByType<OrbitCameraInput>();
            orbitaInicial = orbita != null && orbita.enabled;
            // El cursor lo decide la sesión (igual que «managed» en El Rescoldo), sin tocar el componente de la escena.
            foreach (CursorLock c in FindObjectsByType<CursorLock>()) c.enabled = false;

            Transform llegada = Raiz.Find("Z01_Atrio/Puntos/Z01_Llegada");
            if (llegada != null) Llegada = llegada.position + Vector3.up * 0.1f;
            foreach (Transform zona in Raiz)
            {
                Transform grupo = zona.Find("Checkpoints");
                if (grupo == null) continue;
                foreach (Transform cp in grupo) Checkpoints[ContenidoRuinas.PuntoSeguro(cp.name)] = cp;
            }

            interactuar = new InputAction("Ruinas_Interactuar", InputActionType.Button, "<Keyboard>/e");
            diario = new InputAction("Ruinas_Cuaderno", InputActionType.Button, "<Keyboard>/tab");
            pausa = new InputAction("Ruinas_Pausa", InputActionType.Button, "<Keyboard>/escape");
            senal = new InputAction("Ruinas_Senal", InputActionType.Button, "<Keyboard>/q");
            mapa = new InputAction("Ruinas_Mapa", InputActionType.Button, "<Keyboard>/m");

            Hud.SolicitarRecordatorio = RecordarObjetivo;
            Hud.SolicitarReinicio = Reiniciar;
            Hud.SolicitarSalida = Salir;
            Progreso.Cambio += AlCambiar;
            Progreso.Error += e => Hud.Avisar(e, true);

            // Los seis acertijos, en el orden del recorrido: AcertijoActual es el primero sin resolver.
            A0 = Nuevo<A0PrimerEco>("A0 · El primer eco");
            A1 = Nuevo<A1PuenteAusente>("A1 · El puente ausente");
            A2 = Nuevo<A2HoraDetenida>("A2 · La hora detenida");
            A3 = Nuevo<A3AguaQueRecuerda>("A3 · El agua que recuerda");
            A4 = Nuevo<A4PaginasPerdidas>("A4 · Las páginas perdidas");
            A5 = Nuevo<A5PalacioDeLosEcos>("A5 · El Palacio de los Ecos");

            var guia = new GameObject("Guia_Q");
            guia.transform.SetParent(transform, false);
            Guia = guia.AddComponent<GuiaRuinas>();
        }

        T Nuevo<T>(string nombre) where T : AcertijoRuinas
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(transform, false);
            T a = go.AddComponent<T>();
            a.Conectar(this);
            Acertijos.Add(a);
            return a;
        }

        void OnEnable() { interactuar.Enable(); diario.Enable(); pausa.Enable(); senal.Enable(); mapa.Enable(); }

        void OnDisable()
        {
            interactuar.Disable(); diario.Disable(); pausa.Disable(); senal.Disable(); mapa.Disable();
            if (pausada) Time.timeScale = tiempoAnterior;
            if (orbita != null) orbita.enabled = orbitaInicial;
            if (Protagonista != null && !Protagonista.Guiada) Protagonista.InputEnabled = true;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }

        void OnDestroy()
        {
            if (Progreso != null) Progreso.Cambio -= AlCambiar;
            interactuar?.Dispose(); diario?.Dispose(); pausa?.Dispose(); senal?.Dispose(); mapa?.Dispose();
        }

        IEnumerator Start()
        {
            foreach (AcertijoRuinas a in Acertijos) a.Preparar();
            // Lo resuelto vuelve tal cual (piedra restaurada, puertas abiertas, agujas), sin cinemáticas.
            foreach (AcertijoRuinas a in Acertijos) a.AplicarEstadoGuardado();
            Guia.Conectar(this, Compuertas());
            Physics.SyncTransforms();

            // Continuar: solo en puntos seguros de la escena (nunca sobre un eco, que no se guarda).
            Transform punto = PuntoSeguroActual();
            if (punto != null) Protagonista.Teleport(punto.position + Vector3.up * 0.05f, punto.rotation);
            Regreso.Olvidar();

            bool primeraVez = !Progreso.Tiene(ContenidoRuinas.Llegada);
            if (primeraVez) Presentar();
            else if (punto == null) StartCoroutine(Hud.MostrarTitulo("Las Ruinas del Recuerdo", "MUNDO 3"));
            yield return null;
            Lista = true;
            Hud.Habilitar(true);
            // La ayuda progresiva de la Bahía: tras mucho rato sin avanzar, el medallón recuerda [Q] y luego señala solo.
            gameObject.AddComponent<HuellasDeLuz.UI.AyudaProgresivaMundo>().Configurar(() => Lista,
                () => (AcertijoActual != null ? AcertijoActual.ClaveAyuda : "fin") + "|" + ObjetivoActual,
                () => Hud.Modal || EnCinematica, () => Guia.Solicitudes, t => Hud.Avisar(t), () => Guia.Solicitar());
            Progreso.Activar(ContenidoRuinas.Llegada);
            RecordarObjetivo();
            if (Progreso.UltimoError != null) Hud.Avisar(Progreso.UltimoError, true);
            else if (!primeraVez) Hud.Avisar("Continúas donde lo dejaste.");
        }

        IEnumerable<GuiaRuinas.Compuerta> Compuertas()
        {
            yield return new GuiaRuinas.Compuerta { centro = new Vector3(0, 0, 23), radio = 3.5f, abierta = () => A0.Arcada.Solido };
            for (int k = 0; k < 3; k++)
            {
                EcoDelPasado tramo = A1.Tramos[k];
                yield return new GuiaRuinas.Compuerta { centro = new Vector3(0, 12, 72 + 18 * k), radio = 6.5f, abierta = () => tramo.Solido };
            }
            yield return new GuiaRuinas.Compuerta { centro = new Vector3(-24, 12, 136.5f), radio = 1.5f, abierta = () => Progreso.Tiene(ContenidoRuinas.A1) };
            yield return new GuiaRuinas.Compuerta { centro = new Vector3(45, 48, 325), radio = 1.5f, abierta = () => Progreso.Tiene(ContenidoRuinas.A2) };
            yield return new GuiaRuinas.Compuerta { centro = new Vector3(-30, 48, 385), radio = 1.5f, abierta = () => Progreso.Tiene(ContenidoRuinas.A2) };
            // A3: puerta interior del Archivo, escalera del atajo y su puerta en la plaza.
            yield return new GuiaRuinas.Compuerta { centro = new Vector3(-110, 65, 440.5f), radio = 1.5f, abierta = () => Progreso.Tiene(ContenidoRuinas.A3) };
            yield return new GuiaRuinas.Compuerta { centro = new Vector3(56, 59.5f, 399), radio = 5f, abierta = () => Progreso.Tiene(ContenidoRuinas.A3) };
            yield return new GuiaRuinas.Compuerta { centro = new Vector3(30, 48, 385), radio = 1.5f, abierta = () => Progreso.Tiene(ContenidoRuinas.A3) };
            // A3 + A4: puertas del Palacio (galería norte del Archivo y terraza alta de los Jardines).
            yield return new GuiaRuinas.Compuerta { centro = new Vector3(-110, 73, 499.3f), radio = 1.5f, abierta = () => Progreso.Tiene(ContenidoRuinas.A3) && Progreso.Tiene(ContenidoRuinas.A4) };
            yield return new GuiaRuinas.Compuerta { centro = new Vector3(86.6f, 81, 516.8f), radio = 1.5f, abierta = () => Progreso.Tiene(ContenidoRuinas.A3) && Progreso.Tiene(ContenidoRuinas.A4) };
            // A5: los tres tramos de la escalinata final.
            for (int k = 0; k < 3; k++)
            {
                EcoDelPasado tramo = A5.Tramos[k];
                yield return new GuiaRuinas.Compuerta { centro = new Vector3(0, 105 + 10 * k, 639 + 24 * k), radio = 6f, abierta = () => tramo.Solido };
            }
        }

        public Transform Zona(string id)
        {
            Transform z = Raiz.Find(id);
            if (z == null) throw new InvalidOperationException("Ruinas: falta la zona " + id);
            return z;
        }

        public Transform PuntoSeguroActual() =>
            !string.IsNullOrEmpty(Progreso.Estado.puntoSeguro) && Checkpoints.TryGetValue(Progreso.Estado.puntoSeguro, out Transform t) ? t : null;

        // ---------------------------------------------------------------- progreso

        void AlCambiar(string id)
        {
            NotaRuinas nota = ContenidoRuinas.Nota(id);
            if (nota != null)
            {
                Hud.Avisar("Anotado en el Cuaderno: " + nota.Titulo);
                Hud.ActualizarDiario();
            }
            RecordarObjetivo();
            Progreso.Guardar();
        }

        public void RecordarObjetivo() => Hud.MostrarObjetivo(ObjetivoActual);

        public void AlRecuperar()
        {
            Hud.Avisar("La niebla te devuelve a suelo firme.");
            RecordarObjetivo();
        }

        void ActualizarPuntosSeguros()
        {
            if (!Protagonista.IsGrounded) return;
            Vector3 p = Protagonista.transform.position;
            foreach (var kv in Checkpoints)
            {
                Vector3 d = kv.Value.position - p;
                if (Mathf.Abs(d.y) > 1.2f || new Vector2(d.x, d.z).magnitude > 2.6f) continue;
                if (Progreso.Estado.puntoSeguro == kv.Key) return;
                Progreso.FijarPuntoSeguro(kv.Key);
                Audio.AudioDirector.Sfx("checkpoint", 0.45f);
                return;
            }
        }

        void ActualizarZona()
        {
            ZonaRuinas z = ContenidoRuinas.Zona(Protagonista.transform.position);
            if (z.Nombre != zonaMostrada) { zonaMostrada = z.Nombre; Hud.MostrarZona(z.Nombre); }
            if (!Progreso.Tiene(z.Bandera)) Progreso.Activar(z.Bandera);
        }

        // ---------------------------------------------------------------- conversaciones y encuadres

        /// <summary>Conversación encuadrada con la CamaraDialogo del personaje; el control vuelve al terminar.</summary>
        public void Conversar(Transform camara, IList<LineaRuinas> lineas, Action alTerminar)
        {
            if (camara != null)
            {
                // El personaje (y la protagonista a su lado) en plano medio, desde el lado del punto de cámara de la escena.
                Transform personaje = camara.parent != null ? camara.parent : camara;
                Encuadre.Conversacion(personaje, Protagonista.transform.position, camara.position);
            }
            cinematicas++;
            bool abierta = Hud.AbrirConversacion(lineas, () =>
            {
                cinematicas = Mathf.Max(0, cinematicas - 1);
                if (camara != null) Encuadre.Soltar();
                alTerminar?.Invoke();
                RecordarObjetivo();
            });
            if (!abierta) { cinematicas = Mathf.Max(0, cinematicas - 1); if (camara != null) Encuadre.Soltar(); }
        }

        /// <summary>Encuadre breve (la protagonista no se mueve mientras dura).</summary>
        public IEnumerator Encuadrar(Vector3 posicion, Quaternion rotacion, float segundos)
        {
            cinematicas++;
            Hud.SetIndicacion(null);
            Encuadre.Mostrar(posicion, rotacion);
            yield return new WaitForSeconds(segundos);
            Encuadre.Soltar();
            cinematicas = Mathf.Max(0, cinematicas - 1);
        }

        /// <summary>
        /// Presentación común de los mundos (Viaje.PresentacionMundo): nombre con la estética de la Bahía, paisaje, el
        /// Guardián de la Bahía y El Rescoldo con una sola frase, y el control vuelve. Solo la primera vez que se llega.
        /// </summary>
        void Presentar()
        {
            var d = new Viaje.PresentacionMundo.Datos
            {
                Mundo = Viaje.Mundos.Ruinas,
                Capitulo = "MUNDO 3",
                Encuadre = Encuadre,
                Protagonista = Protagonista.transform,
                // Propuesta de frase: breve, en la voz del Guardián (pendiente de aprobación narrativa).
                Frase = "Aquí las piedras recuerdan lo que la gente olvidó. Escúchalas, y sube.",
                Titulo = (n, c) => Hud.MostrarTitulo(n, c),
                Decir = (f, fin) => Hud.AbrirDialogo("El Guardián", new[] { f }, fin),
                Bloquear = b => { if (b) EmpezarCinematica(); else { TerminarCinematica(); RecordarObjetivo(); } },
            };
            d.Paisaje.AddRange(Viaje.PresentacionMundo.PlanosDesde(Protagonista.transform));
            Viaje.PresentacionMundo.Empezar(this, d);
        }

        public void EmpezarCinematica() => cinematicas++;
        public void TerminarCinematica() => cinematicas = Mathf.Max(0, cinematicas - 1);

        // ---------------------------------------------------------------- bucle

        public void AplicarBloqueos()
        {
            bool recuperar = Regreso != null && Regreso.Recuperando;
            bool detener = Hud.DiarioAbierto || Hud.PausaAbierta;
            if (detener && !pausada) { tiempoAnterior = Time.timeScale; Time.timeScale = 0; pausada = true; }
            else if (!detener && pausada) { Time.timeScale = tiempoAnterior; pausada = false; }
            bool bloqueada = !Lista || Hud.Modal || recuperar || Protagonista.Guiada || EnCinematica;
            Protagonista.InputEnabled = !bloqueada;
            if (orbita != null) orbita.enabled = orbitaInicial && !Hud.Modal && !recuperar && !EnCinematica;
            bool cursor = Hud.Modal;
            Cursor.lockState = cursor ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = cursor;
        }

        void Update()
        {
            AplicarBloqueos();
            if (!Lista) return;
            ActualizarZona();
            if (Hud.DialogoAbierto)
            {
                Enfocado = null; Hud.SetIndicacion(null);
                if (interactuar.WasPressedThisFrame()) Hud.AvanzarDialogo();
                AplicarBloqueos();
                return;
            }
            if (Protagonista.Guiada || EnCinematica || Regreso.Recuperando) { Enfocado = null; Hud.SetIndicacion(null); return; }
            ActualizarPuntosSeguros();
            if (pausa.WasPressedThisFrame()) { if (Hud.Modal) Hud.CerrarPaneles(); else Hud.AbrirPausa(); }
            else if (diario.WasPressedThisFrame()) { if (Hud.DiarioAbierto && !Hud.MapaAbierto) Hud.CerrarPaneles(); else Hud.AbrirDiario(); }
            else if (mapa.WasPressedThisFrame()) { if (Hud.MapaAbierto) Hud.CerrarPaneles(); else Hud.AbrirMapa(); }
            if (!Hud.Modal && senal.WasPressedThisFrame()) Guia.Solicitar();
            Enfocado = Hud.Modal ? null : BuscarInteraccion();
            Hud.SetIndicacion(Enfocado != null ? Enfocado.Indicacion : null);
            if (Enfocado != null && interactuar.WasPressedThisFrame())
            {
                InteractuableRuinas objetivo = Enfocado;
                Hud.SetIndicacion(null);
                objetivo.Interactuar(this);
            }
            AplicarBloqueos();
        }

        void LateUpdate() => AplicarBloqueos();

        public InteractuableRuinas BuscarInteraccion()
        {
            InteractuableRuinas mejor = null;
            float distancia = float.MaxValue;
            Vector3 pie = Protagonista.transform.position;
            Vector3 ojos = pie + Vector3.up * 1.3f;
            foreach (InteractuableRuinas c in InteractuableRuinas.Activos)
            {
                if (c == null || !c.Disponible(this)) continue;
                Vector3 d = c.Punto - pie;
                float plano = new Vector2(d.x, d.z).magnitude;
                if (Mathf.Abs(d.y) > 2f || plano > c.Radio || plano >= distancia) continue;
                // Nada sólido entre los ojos y el objeto (paredes de las casas, pretiles).
                Vector3 meta = c.Centro;
                bool tapado = false;
                foreach (RaycastHit hit in Physics.RaycastAll(ojos, (meta - ojos).normalized, Vector3.Distance(ojos, meta), ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.transform.IsChildOf(Protagonista.transform) || hit.transform.IsChildOf(c.transform)) continue;
                    if (hit.distance < Vector3.Distance(ojos, meta) - 0.6f) { tapado = true; break; }
                }
                if (tapado) continue;
                mejor = c; distancia = plano;
            }
            return mejor;
        }

        // ---------------------------------------------------------------- pausa: reinicio y salida

        void Reiniciar()
        {
            if (!Progreso.Reiniciar()) return;
            Time.timeScale = 1f; pausada = false;
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(gameObject.scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(gameObject.scene.buildIndex);
#endif
        }

        void Salir(bool alEscritorio)
        {
            if (!Progreso.Guardar() && Progreso.EscrituraPermitida) return;
            Time.timeScale = 1f;
            if (alEscritorio) Application.Quit();
            else SceneManager.LoadScene("Menu_Principal");
        }
    }
}
