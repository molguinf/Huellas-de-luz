using HuellasDeLuz.Player;
using Unity.Cinemachine;
using UnityEngine;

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
        bool terminada;

        public bool Terminada => terminada;

        void Start()
        {
            if (camaraLlegada == null || Saltar || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-rescoldotest") >= 0)
            {
                Acabar();
                return;
            }
            inicio = Time.time;
            desde = camaraLlegada.transform.position;
            giro = camaraLlegada.transform.rotation;
            camaraLlegada.Priority = 50;
            if (protagonista != null)
                protagonista.InputEnabled = false;
        }

        void Update()
        {
            if (terminada)
                return;
            float t = Mathf.Clamp01((Time.time - inicio) / duracion);
            float k = t * t * (3f - 2f * t);
            camaraLlegada.transform.SetPositionAndRotation(desde + giro * avance * k, giro * Quaternion.Euler(-subirMirada * k, 0f, 0f));
            if (t >= 1f)
                Acabar();
        }

        void Acabar()
        {
            terminada = true;
            if (camaraLlegada != null)
                camaraLlegada.Priority = -10;
            if (protagonista != null)
                protagonista.InputEnabled = true;
        }
    }
}
