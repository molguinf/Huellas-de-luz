using HuellasDeLuz.Player;
using UnityEngine;

namespace HuellasDeLuz.World
{
    /// <summary>
    /// PROVISIONAL, solo para la demostración: si el protagonista cae por debajo de una altura,
    /// vuelve al punto de inicio. No es el sistema de checkpoints (T-3.1 / T-3.2), que lo sustituirá.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class FallRespawn : MonoBehaviour
    {
        [SerializeField] float killHeight = -25f;
        [Tooltip("Punto de reaparición. Si está vacío se usa la posición inicial.")]
        [SerializeField] Transform respawnPoint = null;

        PlayerController player;
        Vector3 startPosition;
        Quaternion startRotation;

        void Awake()
        {
            player = GetComponent<PlayerController>();
            startPosition = transform.position;
            startRotation = transform.rotation;
        }

        void Update()
        {
            if (transform.position.y >= killHeight)
                return;

            if (respawnPoint != null)
                player.Teleport(respawnPoint.position, respawnPoint.rotation);
            else
                player.Teleport(startPosition, startRotation);
        }
    }
}
