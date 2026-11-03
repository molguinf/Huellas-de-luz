using System.Collections;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Player;
using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.Checkpoints
{
    /// <summary>
    /// Devuelve al protagonista al último checkpoint válido al caer al vacío y lo coloca al cargar la partida.
    /// Una caída no deshace progreso: solo cambia la posición (GDD §7.2).
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class RespawnController : MonoBehaviour
    {
        [SerializeField] float killHeight = -50f;
        [SerializeField] Transform fallbackPoint = null;
        [SerializeField] GameHUD hud = null;

        PlayerController controller;
        bool respawning;

        public int Falls { get; private set; }

        void Awake() => controller = GetComponent<PlayerController>();

        void Start() => PlaceAtSavedCheckpoint();

        /// <summary>Si el checkpoint guardado ya no existe se usa el inicio del mundo (GDD §8.4).</summary>
        public void PlaceAtSavedCheckpoint()
        {
            Checkpoint checkpoint = Checkpoint.Find(GameState.Data.checkpointId);
            if (checkpoint != null)
                controller.Teleport(checkpoint.SpawnPosition, checkpoint.SpawnRotation);
            else if (fallbackPoint != null && !string.IsNullOrEmpty(GameState.Data.checkpointId))
                controller.Teleport(fallbackPoint.position, fallbackPoint.rotation);
        }

        void Update()
        {
            if (!respawning && transform.position.y < killHeight)
                StartCoroutine(Respawn());
        }

        IEnumerator Respawn()
        {
            respawning = true;
            Falls++;
            if (hud != null)
                yield return hud.FadeTo(1f, 0.35f);

            Checkpoint checkpoint = Checkpoint.Find(GameState.Data.checkpointId);
            Vector3 position = checkpoint != null ? checkpoint.SpawnPosition : fallbackPoint.position;
            Quaternion rotation = checkpoint != null ? checkpoint.SpawnRotation : fallbackPoint.rotation;
            controller.Teleport(position, rotation);

            yield return new WaitForSeconds(0.15f);
            if (hud != null)
                yield return hud.FadeTo(0f, 0.5f);
            respawning = false;
        }
    }
}
