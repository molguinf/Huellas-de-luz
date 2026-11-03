using System.Collections.Generic;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Save;
using HuellasDeLuz.World;
using UnityEngine;

namespace HuellasDeLuz.Checkpoints
{
    /// <summary>
    /// Piedra de Luz: punto seguro con identificador estable. Se activa al acercarse (D-05),
    /// guarda la partida y se ilumina. El protagonista reaparece en su punto seguro.
    /// </summary>
    public class Checkpoint : MonoBehaviour
    {
        static readonly Dictionary<string, Checkpoint> registry = new Dictionary<string, Checkpoint>();

        [SerializeField] string id = "";
        [SerializeField] string displayName = "";
        [SerializeField] float activationRadius = 4.5f;
        [SerializeField] Transform spawnPoint = null;
        [SerializeField] Light glow = null;
        [SerializeField] Material particleMaterial = null;

        Transform player;
        bool active;

        public string Id => id;
        public Vector3 SpawnPosition => spawnPoint != null ? spawnPoint.position : transform.position + transform.forward * 2f;
        public Quaternion SpawnRotation => spawnPoint != null ? spawnPoint.rotation : transform.rotation;

        public static Checkpoint Find(string checkpointId)
        {
            if (string.IsNullOrEmpty(checkpointId))
                return null;
            registry.TryGetValue(checkpointId, out Checkpoint found);
            return found;
        }

        void OnEnable() => registry[id] = this;
        void OnDisable() => registry.Remove(id);

        void Start()
        {
            GameObject playerObject = GameObject.FindWithTag("Player");
            if (playerObject != null)
                player = playerObject.transform;
            SetVisual(GameState.Has(Flag));
        }

        string Flag => "checkpoint." + id;

        void Update()
        {
            if (player == null || GameState.Data.checkpointId == id)
                return;
            if ((player.position - transform.position).sqrMagnitude < activationRadius * activationRadius)
                Activate();
        }

        /// <summary>Registra este punto como último seguro y guarda.</summary>
        public void Activate()
        {
            bool first = !GameState.Has(Flag);
            GameState.SetCheckpoint(id);
            GameState.Set(Flag);
            SetVisual(true);
            GameState.Save();
            if (!first)
                return;
            Audio.AudioDirector.Sfx("checkpoint");
            LightBurst.Spawn(transform.position + Vector3.up * 1.6f, new Color(1f, 0.85f, 0.55f), particleMaterial,
                burstCount: 40, speed: 2.4f, size: 0.2f, lifetime: 1.3f);
            GameHUD hud = FindAnyObjectByType<GameHUD>();
            if (hud != null)
                hud.ShowToast($"Piedra de Luz despierta: {displayName}");
        }

        void SetVisual(bool lit)
        {
            active = lit;
            if (glow != null)
                glow.intensity = lit ? 3.5f : 0.5f;
        }

        void OnValidate()
        {
            activationRadius = Mathf.Max(1f, activationRadius);
        }
    }
}
