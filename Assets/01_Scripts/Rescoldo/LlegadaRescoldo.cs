using HuellasDeLuz.Player;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HuellasDeLuz.Rescoldo
{
    /// <summary>
    /// La vista de llegada: al salir de la luz, una cámara propia en contrapicado muestra la caldera, la chimenea y la
    /// Escala rota; después pasa con suavidad a la cámara de juego, que no se modifica. Mientras dura, la protagonista
    /// no se mueve. Con -rescoldotest se salta, para que la prueba mida el juego normal.
    /// </summary>
    public class LlegadaRescoldo : MonoBehaviour
    {
        [SerializeField] CinemachineCamera camaraLlegada = null;
        [SerializeField] PlayerController protagonista = null;
        [SerializeField] float duracion = 7f;
        [SerializeField] Vector3 avance = new Vector3(0f, 0.25f, 1.6f);
        [SerializeField] float subirMirada = 3f;

        public static bool Saltar;
        float inicio;
        Vector3 desde;
        Quaternion giro;
        Vector3[] posiciones, miradas;
        LensSettings lenteOriginal;
        bool terminada;

        public bool Terminada => terminada;
        /// <summary>True si no se mostró: prueba, o se vuelve a una partida en la que la llegada ya se vio.</summary>
        public bool Omitida { get; private set; }

        void Start()
        {
            // Volver a El Rescoldo con progreso guardado no repite la llegada (ni la columna de luz abierta).
            ProgresoRescoldo progreso = FindAnyObjectByType<ProgresoRescoldo>();
            bool vista = progreso != null && progreso.Tiene(ContenidoRescoldo.Ojo);
            if (camaraLlegada == null || Saltar || vista || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-rescoldotest") >= 0)
            {
                Omitida = true;
                Acabar();
                return;
            }
            inicio = Time.time;
            desde = camaraLlegada.transform.position;
            giro = camaraLlegada.transform.rotation;
            lenteOriginal = camaraLlegada.Lens;
            Vector3 ojo = RescoldoMapa.Ojo;
            posiciones = new[] {
                desde, ojo + new Vector3(47, 75, 18), new Vector3(190,174,-116),
                new Vector3(96,209,-61), new Vector3(-111,181,-91),
                ojo + new Vector3(-41,74,45), desde + giro * avance
            };
            miradas = new[] {
                desde + giro * Vector3.forward * 130f,
                new Vector3(24,94,-34), new Vector3(-80,98,23),
                new Vector3(17,142,125), new Vector3(-87,85,47),
                ojo + Vector3.up*4f, posiciones[posiciones.Length-1] + giro * Quaternion.Euler(-subirMirada,0,0) * Vector3.forward * 130f
            };
            camaraLlegada.Priority = 50;
            if (protagonista != null)
                protagonista.InputEnabled = false;
        }

        void Update()
        {
            if (terminada)
                return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Acabar();
                return;
            }
            float t = Mathf.Clamp01((Time.time - inicio) / Mathf.Max(12f, duracion));
            float k = Mathf.SmoothStep(0f, 1f, t);
            Vector3 posicion = Evaluar(posiciones, k);
            Vector3 mirada = Evaluar(miradas, k);
            camaraLlegada.transform.SetPositionAndRotation(posicion, Quaternion.LookRotation(mirada - posicion));
            LensSettings lente = lenteOriginal;
            lente.FieldOfView = Mathf.Lerp(lenteOriginal.FieldOfView, 67f, Mathf.Sin(Mathf.PI * t));
            camaraLlegada.Lens = lente;
            if (t >= 1f)
                Acabar();
        }

        static Vector3 Evaluar(Vector3[] puntos, float progreso)
        {
            float tramo = progreso * (puntos.Length - 1);
            int i = Mathf.Min(Mathf.FloorToInt(tramo), puntos.Length - 2);
            float t = tramo - i;
            Vector3 a = puntos[Mathf.Max(0, i - 1)], b = puntos[i], c = puntos[i + 1];
            Vector3 d = puntos[Mathf.Min(puntos.Length - 1, i + 2)];
            return .5f * (2f*b + (c-a)*t + (2f*a-5f*b+4f*c-d)*t*t + (-a+3f*b-3f*c+d)*t*t*t);
        }

        void Acabar()
        {
            terminada = true;
            if (camaraLlegada != null)
            {
                if (!Omitida) camaraLlegada.Lens = lenteOriginal;
                camaraLlegada.Priority = -10;
            }
            if (protagonista != null)
                protagonista.InputEnabled = true;
        }
    }
}
