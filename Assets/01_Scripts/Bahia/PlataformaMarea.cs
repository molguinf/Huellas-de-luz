using HuellasDeLuz.Player;
using HuellasDeLuz.World;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>Flota sobre las nubes: sube y baja con la marea y lleva encima a quien esté de pie. La barca y las tablas de la capilla.</summary>
    public class PlataformaMarea : MonoBehaviour
    {
        [SerializeField] float sobreNivel = 0.85f;
        [SerializeField] float vaiven = 0.06f;
        [SerializeField] Vector3 semiCaja = new Vector3(4.8f, 1.5f, 1.4f);
        [Tooltip("Altura mínima: una vez amarrada, la barca cuelga de la cadena y no baja con las nubes.")]
        public float alturaMinima = -100f;

        PlayerController jugador;
        float fase;

        public bool JugadorEncima { get; private set; }

        void Start()
        {
            jugador = FindAnyObjectByType<PlayerController>();
            fase = transform.position.x * 0.31f;
        }

        void LateUpdate()
        {
            MareaDeNubes marea = MareaDeNubes.Instancia;
            if (marea == null)
                return;
            Vector3 p = transform.position;
            float y = Mathf.Max(marea.Nivel + sobreNivel + Mathf.Sin(Time.time * 0.9f + fase) * vaiven, alturaMinima);
            float delta = y - p.y;
            p.y = y;
            transform.position = p;

            Vector3 local = transform.InverseTransformPoint(jugador.transform.position);
            JugadorEncima = Mathf.Abs(local.x) < semiCaja.x && Mathf.Abs(local.z) < semiCaja.z && local.y > -0.3f && local.y < semiCaja.y;
            if (JugadorEncima && jugador.IsGrounded && Mathf.Abs(delta) > 0.0001f)
                jugador.Empujar(Vector3.up * delta);
        }
    }
}
