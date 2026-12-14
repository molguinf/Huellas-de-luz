using UnityEngine;
using UnityEngine.InputSystem;

namespace HuellasDeLuz.World
{
    /// <summary>
    /// La marea de nubes: un fenómeno de toda la bahía, no una plataforma. Una sola variable mueve a la vez el nivel
    /// del mar, la bruma pegada a la roca, la humedad de los acantilados y el color de la luz.
    /// En la prueba de la Orilla, la tecla T pasa a la siguiente hora de la noche.
    /// </summary>
    [ExecuteAlways]
    public class MareaDeNubes : MonoBehaviour
    {
        [System.Serializable]
        public struct Hora
        {
            public string nombre;
            public float nivel;
            public Color aire, brillo, luz, cenit, suelo;
            [Range(0f, 0.01f)] public float densidad;
        }

        [SerializeField] Hora[] horas = new Hora[0];
        [SerializeField] int horaActual = 1;
        [SerializeField] float duracion = 22f;
        [SerializeField] Vector3 haciaSol = new Vector3(0.97f, 0.14f, -0.17f);
        [SerializeField] float caidaAltura = 0.0042f;
        [SerializeField] float resplandor = 0.72f;
        [SerializeField] float brumaBaja = 12f;
        [SerializeField] Transform seguir = null;
        [Tooltip("Solo la prueba visual: la tecla T pasa a la hora siguiente.")]
        [SerializeField] bool teclaDePrueba = true;
        [Tooltip("Segundos que dura cada hora cuando el reloj anda.")]
        [SerializeField] float permanencia = 150f;
        [Tooltip("Segundos antes del cambio en que suena la campana.")]
        [SerializeField] float aviso = 24f;
        [SerializeField] float permanenciaBaja = 0f;
        public System.Func<bool> ConservarBajamar { get; set; }
        float PermanenciaActual => horaActual == 0 && permanenciaBaja > 0f ? permanenciaBaja : permanencia;
        [Tooltip("Bandera que pone en marcha el reloj. Vacío: la marea no avanza sola.")]
        [SerializeField] string banderaEnMarcha = "";

        static readonly int Sol = Shader.PropertyToID("_OR_Sol"), Marea = Shader.PropertyToID("_OR_Marea"), Aire = Shader.PropertyToID("_OR_Aire"),
            Lejos = Shader.PropertyToID("_OR_Lejos"), Brillo = Shader.PropertyToID("_OR_Brillo"), Luz = Shader.PropertyToID("_OR_Luz"),
            Cenit = Shader.PropertyToID("_OR_Cenit"), Suelo = Shader.PropertyToID("_OR_Suelo"), FaroId = Shader.PropertyToID("_OR_Faro");

        float progreso = 1f;
        int horaAnterior;
        float enHora;
        bool avisado;
        float faro, faroObjetivo;

        public static MareaDeNubes Instancia { get; private set; }

        /// <summary>Nivel actual de las nubes, en metros.</summary>
        public float Nivel { get; private set; }
        public int HoraActual => horaActual;
        public int Horas => horas.Length;
        public bool Cambiando => progreso < 1f;
        public bool EnMarcha => !string.IsNullOrEmpty(banderaEnMarcha) && Save.GameState.Has(banderaEnMarcha);
        /// <summary>Segundos que faltan para que la marea empiece a cambiar.</summary>
        public float Restante => Mathf.Max(0f, PermanenciaActual - enHora);

        /// <summary>Nivel de una hora concreta, para las reglas de los caminos.</summary>
        public float NivelDeHora(int hora) => horas[Mathf.Clamp(hora, 0, horas.Length - 1)].nivel;

        /// <summary>El faro arde: la bahía entera se calienta poco a poco.</summary>
        public void EncenderFaro(bool inmediato)
        {
            faroObjetivo = 1f;
            if (inmediato)
                faro = 1f;
        }

        /// <summary>Deja pasar el tiempo hasta la hora siguiente. Solo el reloj en marcha mueve la marea.</summary>
        public void AvanzarHora()
        {
            if (horas.Length == 0 || progreso < 1f)
                return;
            horaAnterior = horaActual;
            horaActual = (horaActual + 1) % horas.Length;
            progreso = 0f;
            enHora = 0f;
            avisado = false;
        }

        /// <summary>La marea empieza a moverse: solo cambia la velocidad a la que se puede pasar de hora.</summary>
        public void FijarDuracion(float segundos) => duracion = segundos;

        public void Fijar(int hora)
        {
            horaActual = horaAnterior = Mathf.Clamp(hora, 0, horas.Length - 1);
            progreso = 1f;
            Publicar(Application.isPlaying ? Time.time : 40f);
        }

        /// <summary>Punto intermedio entre dos horas, para capturar la marea en marcha.</summary>
        public void Interpolar(int desde, int hasta, float avance, float tiempo)
        {
            horaAnterior = desde;
            horaActual = hasta;
            progreso = avance;
            Publicar(tiempo);
        }

        void OnEnable()
        {
            Instancia = this;
            horaAnterior = horaActual;
            Publicar(40f);
        }

        void OnDisable()
        {
            if (Instancia == this)
                Instancia = null;
        }

        void Update()
        {
            if (Application.isPlaying)
            {
                Keyboard teclado = Keyboard.current;
                if (teclaDePrueba && teclado != null && teclado.tKey.wasPressedThisFrame)
                    AvanzarHora();
                progreso = Mathf.Min(1f, progreso + Time.deltaTime / duracion);
                faro = Mathf.MoveTowards(faro, faroObjetivo, Time.deltaTime / 14f);
                if (progreso >= 1f && EnMarcha)
                {
                    if (horaActual == 0 && ConservarBajamar?.Invoke() == true)
                    {
                        // El reloj conserva un margen de salida desde el último paso sobre la calzada.
                        enHora = Mathf.Min(enHora, Mathf.Max(0f, PermanenciaActual - aviso - 2f));
                        avisado = false;
                    }
                    else
                        enHora += Time.deltaTime;
                    if (!avisado && enHora > PermanenciaActual - aviso)
                    {
                        avisado = true;
                        Audio.AudioDirector.Sfx("campana", 0.45f);
                    }
                    if (enHora >= PermanenciaActual)
                        AvanzarHora();
                }
            }
            Publicar(Application.isPlaying ? Time.time : 40f);
        }

        void LateUpdate()
        {
            // El mar acompaña a la cámara; su forma depende de la posición en el mundo, así que no se nota.
            if (seguir != null)
                transform.position = new Vector3(seguir.position.x, 0f, seguir.position.z);
        }

        static Color Calida(Color c, float k) => Color.Lerp(c, new Color(c.r * 1.5f + 0.05f, c.g * 1.25f + 0.03f, c.b * 1.02f, 1f), k);

        void Publicar(float tiempo)
        {
            if (horas.Length == 0)
                return;
            Hora a = horas[Mathf.Clamp(horaAnterior, 0, horas.Length - 1)], b = horas[Mathf.Clamp(horaActual, 0, horas.Length - 1)];
            float k = Mathf.SmoothStep(0f, 1f, progreso);
            Nivel = Mathf.Lerp(a.nivel, b.nivel, k);
            Shader.SetGlobalVector(Sol, haciaSol.normalized);
            Shader.SetGlobalFloat(FaroId, faro);
            Shader.SetGlobalVector(Marea, new Vector4(Mathf.Lerp(a.nivel, b.nivel, k), tiempo, k, Mathf.Lerp(horaAnterior, horaActual, k)));
            Shader.SetGlobalVector(Aire, new Vector4(Mathf.Lerp(a.densidad, b.densidad, k), caidaAltura, resplandor, brumaBaja));
            // Con el faro encendido la noche se templa, sin dejar de ser un mundo bajo.
            float templar = faro * 0.32f;
            Shader.SetGlobalColor(Lejos, Calida(Color.Lerp(a.aire, b.aire, k), templar));
            Shader.SetGlobalColor(Brillo, Calida(Color.Lerp(a.brillo, b.brillo, k), templar));
            Shader.SetGlobalColor(Luz, Calida(Color.Lerp(a.luz, b.luz, k), templar));
            Shader.SetGlobalColor(Cenit, Calida(Color.Lerp(a.cenit, b.cenit, k), templar));
            Shader.SetGlobalColor(Suelo, Calida(Color.Lerp(a.suelo, b.suelo, k), templar));
        }
    }
}
