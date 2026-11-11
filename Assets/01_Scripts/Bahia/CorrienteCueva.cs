using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// Corriente de aire: respira a intervalos. El polvo en suspensión avisa hacia dónde corre y cuándo llega:
    /// primero se agita, y después pasa la ráfaga. Los refugios de la pared quedan fuera de su alcance.
    /// </summary>
    public class CorrienteCueva : MonoBehaviour
    {
        [SerializeField] Bounds zona = default;
        [SerializeField] Bounds[] refugios = null;
        [SerializeField] float calma = 6.5f;
        [SerializeField] float rafaga = 4.5f;
        [SerializeField] float aviso = 1.6f;
        [SerializeField] float desfase = 0f;
        [SerializeField] ParticleSystem polvo = null;
        [SerializeField] Vector3 direccion = Vector3.forward;

        Transform jugador;

        public bool Soplando { get; private set; }
        public Bounds Zona => zona;
        public Bounds[] Refugios => refugios;

        void Start() => jugador = GameObject.FindWithTag("Player").transform;

        void Update()
        {
            float t = Mathf.Repeat(Time.time + desfase, calma + rafaga);
            Soplando = t >= calma;
            bool avisando = t >= calma - aviso;
            if (polvo != null)
            {
                ParticleSystem.VelocityOverLifetimeModule v = polvo.velocityOverLifetime;
                float fuerza = Soplando ? 11f : avisando ? 4f : 0.4f;
                v.x = direccion.x * fuerza;
                v.y = direccion.y * fuerza;
                v.z = direccion.z * fuerza;
            }
            if (!Soplando || !zona.Contains(jugador.position))
                return;
            if (refugios != null)
                foreach (Bounds b in refugios)
                    if (b.Contains(jugador.position))
                        return;
            Ascua.Instancia?.Viento(Time.deltaTime);
        }
    }
}
