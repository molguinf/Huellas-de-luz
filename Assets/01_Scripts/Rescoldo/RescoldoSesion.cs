using System.Collections;
using HuellasDeLuz.CameraSystem;
using HuellasDeLuz.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace HuellasDeLuz.Rescoldo
{
    [DefaultExecutionOrder(-100)]
    public class RescoldoSesion : MonoBehaviour
    {
        [SerializeField] PlayerController protagonista;
        [SerializeField] LlegadaRescoldo llegada;
        [SerializeField] OrbitCameraInput orbita;
        ProgresoRescoldo progreso;
        RescoldoHUD hud;
        RegresoDeCeniza regreso;
        InputAction interactuar, diario, pausa, senal, mapa;
        LlamadaRescoldo llamada;
        bool lista, pausada, orbitaInicial;
        float tiempoAnterior = 1;
        AudioSource fuente;
        AudioClip pulso;
        public ProgresoRescoldo Progreso => progreso;
        public RescoldoHUD Hud => hud;
        public PlayerController Protagonista => protagonista;
        public InteractuableRescoldo Enfocado { get; private set; }
        public bool Lista => lista;
        /// <summary>Mientras haya una vista guiada (conversación encuadrada, camino hacia las Celdas), no se mueve ni se orbita.</summary>
        public bool EnCinematica { get; set; }
        A0Amparo a0;
        public A0Amparo A0 => a0;
        public A1Celdas A1 { get; private set; }
        public PasoRescoldo Paso { get; private set; }
        public string ObjetivoActual => Paso != null && Paso.Activo ? Paso.Objetivo() :
            A1 != null && A1.Activo ? A1.Objetivo() :
            a0 != null ? a0.Objetivo() : ContenidoRescoldo.Objetivo(progreso);

        void Awake()
        {
            progreso = GetComponent<ProgresoRescoldo>(); hud = GetComponent<RescoldoHUD>();
            hud.Conectar(progreso);
            regreso = protagonista.GetComponent<RegresoDeCeniza>();
            orbitaInicial = orbita != null && orbita.enabled;
            interactuar = new InputAction("Rescoldo_Interactuar", InputActionType.Button, "<Keyboard>/e");
            diario = new InputAction("Rescoldo_Diario", InputActionType.Button, "<Keyboard>/tab");
            pausa = new InputAction("Rescoldo_Pausa", InputActionType.Button, "<Keyboard>/escape");
            senal = new InputAction("Rescoldo_Senal", InputActionType.Button, "<Keyboard>/q");
            mapa = new InputAction("Rescoldo_Mapa", InputActionType.Button, "<Keyboard>/m");
            llamada = GetComponent<LlamadaRescoldo>() ?? gameObject.AddComponent<LlamadaRescoldo>();
            hud.SolicitarRecordatorio = RecordarObjetivo;
            hud.SolicitarReinicio = () =>
            {
                if (!progreso.Reiniciar()) return;
                Time.timeScale = 1; pausada = false;
#if UNITY_EDITOR
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(gameObject.scene.path,
                    new LoadSceneParameters(LoadSceneMode.Single));
#else
                SceneManager.LoadScene(gameObject.scene.buildIndex);
#endif
            };
            hud.SolicitarSalida = salir =>
            {
                if (!progreso.Guardar()) return;
                Time.timeScale = 1f;
                if (salir) Application.Quit();
                else SceneManager.LoadScene("Menu_Principal");
            };
            progreso.Cambio += AlCambiar; progreso.Error += AlError;
            fuente = gameObject.AddComponent<AudioSource>(); fuente.playOnAwake = false; fuente.spatialBlend = 0;
            const int n = 4410;
            var muestras = new float[n];
            for (int i = 0; i < n; i++) muestras[i] = Mathf.Sin(i * 2f * Mathf.PI * 660 / 44100) * Mathf.Sin(i * Mathf.PI / n) * 0.08f;
            pulso = AudioClip.Create("Rescoldo_UI_Pulso", n, 1, 44100, false); pulso.SetData(muestras, 0);
        }
        void OnEnable() { interactuar?.Enable(); diario?.Enable(); pausa?.Enable(); senal?.Enable(); mapa?.Enable(); }
        void OnDisable()
        {
            interactuar?.Disable(); diario?.Disable(); pausa?.Disable();
            senal?.Disable(); mapa?.Disable();
            if (pausada) Time.timeScale = tiempoAnterior;
            if (orbita != null) orbita.enabled = orbitaInicial;
            if (protagonista != null && !protagonista.Guiada) protagonista.InputEnabled = true;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }
        void OnDestroy()
        {
            if (progreso != null) { progreso.Cambio -= AlCambiar; progreso.Error -= AlError; }
            interactuar?.Dispose(); diario?.Dispose(); pausa?.Dispose();
            senal?.Dispose(); mapa?.Dispose();
            if (pulso != null) Destroy(pulso);
        }
        IEnumerator Start()
        {
            a0 = FindAnyObjectByType<A0Amparo>();
            A1 = FindAnyObjectByType<A1Celdas>();
            if (A1 != null)
            {
                Paso = new GameObject("Continuación de El Rescoldo").AddComponent<PasoRescoldo>();
                Paso.transform.SetParent(transform, false);
                Paso.Conectar(this);
            }
            if (!progreso.Tiene(ContenidoRescoldo.Ojo))
                StartCoroutine(hud.MostrarTituloInicial());
            while (llegada != null && !llegada.Terminada) yield return null;
            lista = true; hud.Habilitar(true);
            progreso.Activar(ContenidoRescoldo.Ojo);
            RecordarObjetivo();
            if (progreso.UltimoError != null) hud.Avisar(progreso.UltimoError, true);
        }
        void AlError(string error) => hud.Avisar(error, true);
        void AlCambiar(string id)
        {
            NotaRescoldo nota = ContenidoRescoldo.Nota(id);
            if (nota != null)
            {
                hud.Avisar("Anotado en el Cuaderno: " + nota.Titulo);
                hud.ActualizarDiario();
                fuente.PlayOneShot(pulso);
            }
            RecordarObjetivo();
            progreso.Guardar();
        }
        public void RecordarObjetivo() => hud.MostrarObjetivo(ObjetivoActual);
        public void AplicarBloqueos()
        {
            bool recuperar = regreso != null && regreso.Recuperando;
            bool detener = hud.DiarioAbierto || hud.PausaAbierta;
            if (detener && !pausada) { tiempoAnterior = Time.timeScale; Time.timeScale = 0; pausada = true; }
            else if (!detener && pausada) { Time.timeScale = tiempoAnterior; pausada = false; }
            bool bloqueada = !lista || hud.Modal || recuperar || protagonista.Guiada || EnCinematica;
            protagonista.InputEnabled = !bloqueada;
            if (orbita != null) orbita.enabled = orbitaInicial && !hud.Modal && !recuperar && !EnCinematica;
            bool cursor = hud.Modal;
            Cursor.lockState = cursor ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = cursor;
        }
        void Update()
        {
            AplicarBloqueos();
            Vector3 alOjo = protagonista.transform.position - RescoldoMapa.Ojo; alOjo.y = 0;
            hud.MostrarZona(Paso?.Zona(protagonista.transform.position) ??
                (A1 != null && A1.Activo && A1Celdas.Contiene(protagonista.transform.position) ?
                "LAS CELDAS" : ContenidoRescoldo.Zona(alOjo.magnitude)));
            if (!lista || protagonista.Guiada || EnCinematica || (regreso != null && regreso.Recuperando))
            { Enfocado = null; hud.SetIndicacion(null); return; }
            if (hud.DialogoAbierto)
            {
                Enfocado = null; hud.SetIndicacion(null);
                if (interactuar.WasPressedThisFrame()) hud.AvanzarDialogo();
                AplicarBloqueos(); return;
            }
            if (pausa.WasPressedThisFrame())
            {
                if (hud.Modal) hud.CerrarPaneles(); else hud.AbrirPausa();
            }
            else if (diario.WasPressedThisFrame())
            {
                if (hud.DiarioAbierto) hud.CerrarPaneles(); else hud.AbrirDiario();
            }
            else if (mapa.WasPressedThisFrame())
            {
                if (hud.MapaAbierto) hud.CerrarPaneles(); else hud.AbrirMapa();
            }
            if (!hud.Modal && senal.WasPressedThisFrame()) llamada.Solicitar();
            Enfocado = hud.Modal ? null : BuscarInteraccion();
            hud.SetIndicacion(Enfocado != null ? Enfocado.Indicacion : null);
            if (Enfocado != null && interactuar.WasPressedThisFrame())
            {
                fuente.PlayOneShot(pulso); Enfocado.Interactuar(this);
                hud.SetIndicacion(null);
            }
            AplicarBloqueos();
        }
        void LateUpdate() => AplicarBloqueos();
        public InteractuableRescoldo BuscarInteraccion()
        {
            InteractuableRescoldo mejor = null;
            float distancia = float.MaxValue;
            Vector3 origen = protagonista.transform.position + Vector3.up;
            foreach (InteractuableRescoldo candidato in InteractuableRescoldo.Activos)
            {
                if (candidato == null || !candidato.Disponible(progreso)) continue;
                Vector3 delta = candidato.Punto - origen;
                float plano = new Vector2(delta.x, delta.z).magnitude;
                if (Mathf.Abs(delta.y) > 2.5f || plano > candidato.Radio || plano >= distancia) continue;
                bool tapado = false;
                foreach (RaycastHit hit in Physics.RaycastAll(origen, delta.normalized, delta.magnitude, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.transform.IsChildOf(protagonista.transform) || hit.transform.IsChildOf(candidato.transform)) continue;
                    if (hit.distance < delta.magnitude - 0.1f) { tapado = true; break; }
                }
                if (tapado) continue;
                mejor = candidato; distancia = plano;
            }
            return mejor;
        }
    }
}
