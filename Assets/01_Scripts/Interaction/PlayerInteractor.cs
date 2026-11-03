using HuellasDeLuz.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HuellasDeLuz.Interaction
{
    /// <summary>
    /// Detecta el interactuable más cercano, muestra su indicación y lo activa con la acción Interact (E).
    /// Mientras hay un diálogo abierto, E avanza el diálogo y el movimiento queda bloqueado.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerInteractor : MonoBehaviour
    {
        [Header("Entrada (Assets/InputSystem_Actions)")]
        [SerializeField] InputActionAsset actions = null;
        [SerializeField] string interactAction = "Player/Interact";

        [Header("Referencias")]
        [SerializeField] GameHUD hud = null;

        [Header("Detección")]
        [SerializeField] float maxHeightDifference = 2.5f;

        PlayerController player;
        InputAction interact;
        Interactable focused;

        public GameHUD Hud => hud;
        public PlayerController Player => player;

        /// <summary>Durante una secuencia (por ejemplo, una cámara cinemática) bloquea movimiento e interacción; E sigue avanzando los diálogos.</summary>
        public bool Suspended { get; set; }

        bool automationPress;

        /// <summary>Simula una pulsación de E (solo pruebas automáticas).</summary>
        public void AutomationPress() => automationPress = true;

        public Interactable Focused => focused;

        void Awake()
        {
            player = GetComponent<PlayerController>();
            if (actions != null)
                interact = actions.FindAction(interactAction, true);
            else
                Debug.LogError("PlayerInteractor: falta asignar el Input Actions Asset.", this);
        }

        void OnEnable() => interact?.Enable();
        void OnDisable() => interact?.Disable();

        void Update()
        {
            if (interact == null || hud == null)
                return;

            // WasPressedThisFrame responde a la pulsación aunque la acción tenga la interacción Hold.
            bool pressed = interact.WasPressedThisFrame() || automationPress;
            automationPress = false;

            if (hud.IsDialogueOpen)
            {
                player.InputEnabled = false;
                SetFocus(null);
                if (pressed)
                    hud.AdvanceDialogue();
                return;
            }

            if (Suspended)
            {
                player.InputEnabled = false;
                SetFocus(null);
                hud.SetPrompt(null);
                return;
            }

            player.InputEnabled = true;
            SetFocus(FindBest());

            if (focused != null && pressed)
                focused.Interact(this);

            bool showPrompt = focused != null && focused.CanInteract && !hud.IsDialogueOpen;
            hud.SetPrompt(showPrompt ? focused.Prompt : null);
        }

        Interactable FindBest()
        {
            Interactable best = null;
            float bestDistance = float.MaxValue;
            Vector3 position = transform.position;

            var candidates = Interactable.Active;
            for (int i = 0; i < candidates.Count; i++)
            {
                Interactable candidate = candidates[i];
                if (!candidate.CanInteract)
                    continue;

                Vector3 offset = candidate.InteractionPosition - position;
                if (Mathf.Abs(offset.y) > maxHeightDifference)
                    continue;
                offset.y = 0f;
                float distance = offset.magnitude;
                if (distance <= candidate.InteractionRadius && distance < bestDistance)
                {
                    best = candidate;
                    bestDistance = distance;
                }
            }
            return best;
        }

        void SetFocus(Interactable target)
        {
            if (target == focused)
                return;
            if (focused != null)
                focused.SetFocused(false);
            focused = target;
            if (focused != null)
                focused.SetFocused(true);
        }
    }
}
