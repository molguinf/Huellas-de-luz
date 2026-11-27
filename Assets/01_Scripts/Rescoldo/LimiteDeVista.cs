using HuellasDeLuz.Player;
using UnityEngine;

namespace HuellasDeLuz.Rescoldo
{
    /// <summary>
    /// Límite PROVISIONAL de la vista de llegada: mientras solo existe El Ojo, la protagonista puede pasear alrededor
    /// sin salir de la zona construida. Se retira cuando se construya el resto del mundo y RegresoDeCeniza.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class LimiteDeVista : MonoBehaviour
    {
        [SerializeField] Vector3 centro = Vector3.zero;
        [SerializeField] float radio = 70f;
        [SerializeField] Vector3 aparicion = Vector3.zero;

        PlayerController player;

        public float Radio => radio;
        public Vector3 Centro => centro;
        public int Devoluciones { get; private set; }

        void Awake() => player = GetComponent<PlayerController>();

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
            Vector3 d = p - centro;
            d.y = 0f;
            float m = d.magnitude;
            if (m > radio)
                player.Empujar(-d / m * (m - radio));
        }
    }
}
