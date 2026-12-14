using System.Collections;
using HuellasDeLuz.CameraSystem;
using HuellasDeLuz.Player;
using UnityEngine;
using UnityEngine.InputSystem;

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
            hud.SolicitarGuardar = () => { if (progreso.Guardar()) { hud.LimpiarError(); hud.Avisar("Estado de El Rescoldo guardado."); } };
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
            if (id == ContenidoRescoldo.Guardian || id == ContenidoRescoldo.Panorama || id == ContenidoRescoldo.A0) RecordarObjetivo();
            progreso.Guardar();
        }
        public void RecordarObjetivo() => hud.MostrarObjetivo(ContenidoRescoldo.Objetivo(progreso));
        public void AplicarBloqueos()
        {
            bool recuperar = regreso != null && regreso.Recuperando;
            bool detener = hud.DiarioAbierto || hud.PausaAbierta;
            if (detener && !pausada) { tiempoAnterior = Time.timeScale; Time.timeScale = 0; pausada = true; }
            else if (!detener && pausada) { Time.timeScale = tiempoAnterior; pausada = false; }
            bool bloqueada = !lista || hud.Modal || recuperar || protagonista.Guiada;
            protagonista.InputEnabled = !bloqueada;
            if (orbita != null) orbita.enabled = orbitaInicial && !hud.Modal && !recuperar;
            bool cursor = hud.Modal;
            Cursor.lockState = cursor ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = cursor;
        }
        void Update()
        {
            AplicarBloqueos();
            if (!lista || protagonista.Guiada || (regreso != null && regreso.Recuperando))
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
