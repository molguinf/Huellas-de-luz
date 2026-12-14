using HuellasDeLuz.Player;
using UnityEngine;

namespace HuellasDeLuz.Rescoldo
{
    /// <summary>
    /// Límite PROVISIONAL de lo construido. Hasta A0 solo existía El Ojo (círculo de <see cref="radio"/> m). Con A0 se abre
    /// además un corredor a lo largo de la Senda de Amparo, de <see cref="anchoCorredor"/> m a cada lado del eje, hasta el
    /// pie de las Celdas (antes del talud que sube a su terraza, que pertenece a A1). Fuera de eso empuja con suavidad
    /// hacia dentro, sin teletransportar. Se retira cuando se construya el resto del recorrido.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class LimiteDeVista : MonoBehaviour
    {
        [SerializeField] Vector3 centro = Vector3.zero;
        [SerializeField] float radio = 70f;
        [SerializeField] Vector3 aparicion = Vector3.zero;
        [Tooltip("A0: medio ancho del corredor transitable a lo largo de la Senda de Amparo.")]
        [SerializeField] float anchoCorredor = 7.5f;
        [Tooltip("A0: hasta dónde llega el corredor, en metros de senda desde el Ojo (pie de las Celdas).")]
        [SerializeField] float finCorredor = SendaRescoldo.DistanciaPieCeldas;

        PlayerController player;
        A1Celdas celdas;
        RescoldoSesion sesion;

        public float Radio => radio;
        public Vector3 Centro => centro;
        public int Devoluciones { get; private set; }

        void Awake() => player = GetComponent<PlayerController>();
        void Start()
        {
            celdas = FindAnyObjectByType<A1Celdas>();
            sesion = FindAnyObjectByType<RescoldoSesion>();
        }

        /// <summary>True si (x, z) está dentro de lo que se puede recorrer ahora.</summary>
        public bool Permitido(Vector3 p, float margen = 0f)
        {
            if (sesion != null && sesion.Paso != null && sesion.Paso.Permitido(p)) return true;
            if (celdas != null && celdas.Activo && A1Celdas.Contiene(p)) return true;
            Vector3 d = p - centro; d.y = 0f;
            if (d.magnitude <= radio - margen) return true;
            SendaRescoldo.Proyectar(p, out float lateral, finCorredor);
            float a = SendaRescoldo.Proyectar(p, out _, float.MaxValue);
            return lateral <= anchoCorredor - margen && a <= finCorredor + 0.5f;
        }

        /// <summary>El punto permitido más cercano (en planta).</summary>
        public Vector3 Contener(Vector3 p)
        {
            if (Permitido(p)) return p;
            Vector3 d = p - centro; d.y = 0f;
            Vector3 enCirculo = centro + d.normalized * (radio - 0.05f); enCirculo.y = p.y;
            float s = SendaRescoldo.Proyectar(p, out float lateral, finCorredor);
            Vector3 eje = SendaRescoldo.Punto(s); eje.y = p.y;
            Vector3 fuera = p - eje; fuera.y = 0f;
            Vector3 enCorredor = fuera.magnitude > anchoCorredor ? eje + fuera.normalized * (anchoCorredor - 0.05f) : eje;
            return (enCirculo - p).sqrMagnitude < (enCorredor - p).sqrMagnitude ? enCirculo : enCorredor;
        }

        void LateUpdate()
        {
            Vector3 p = transform.position;
            RegresoDeCeniza regreso = GetComponent<RegresoDeCeniza>();
            if (p.y < RescoldoMapa.LimiteCaida && (regreso == null || !regreso.isActiveAndEnabled))
            {
                Devoluciones++;
                player.Teleport(aparicion, transform.rotation);
                return;
            }
            if (player.Guiada || Permitido(p)) return;
            if (p.y > 12f && !player.IsGrounded && sesion != null && sesion.Paso != null && sesion.Paso.Activo)
                return;
            Vector3 delta = Contener(p) - p; delta.y = 0f;
            player.Empujar(delta);
        }
    }
}
