using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HuellasDeLuz.CameraSystem
{
    /// <summary>
    /// Lee la acción Look y orienta la órbita de CinemachineOrbitalFollow (ratón o stick derecho).
    /// Solo actúa con el cursor bloqueado, para no girar la cámara mientras se usa el ratón fuera del juego.
    /// </summary>
    [RequireComponent(typeof(CinemachineOrbitalFollow))]
    public class OrbitCameraInput : MonoBehaviour
    {
        [Header("Entrada (Assets/InputSystem_Actions)")]
        [SerializeField] InputActionAsset actions = null;
        [SerializeField] string lookAction = "Player/Look";

        [Header("Sensibilidad")]
        [Tooltip("Grados por píxel de movimiento del ratón.")]
        [SerializeField] float mouseSensitivity = 0.12f;
        [Tooltip("Grados por segundo con el stick a fondo.")]
        [SerializeField] float gamepadSensitivity = 160f;
        [SerializeField] bool invertY = false;

        [Header("Límites verticales (grados)")]
        [SerializeField] Vector2 verticalLimits = new Vector2(-10f, 60f);

        CinemachineOrbitalFollow orbital;
        InputAction look;

        void Awake()
        {
            orbital = GetComponent<CinemachineOrbitalFollow>();
            orbital.VerticalAxis.Range = verticalLimits;
            if (actions != null)
                look = actions.FindAction(lookAction, true);
            else
                Debug.LogError("OrbitCameraInput: falta asignar el Input Actions Asset.", this);
        }

        void OnEnable() => look?.Enable();
        void OnDisable() => look?.Disable();

        void Update()
        {
            if (look == null || Cursor.lockState != CursorLockMode.Locked)
                return;

            Vector2 delta = look.ReadValue<Vector2>();
            bool fromPointer = look.activeControl != null && look.activeControl.device is Pointer;
            float scale = fromPointer ? mouseSensitivity * UI.GameSettings.MouseSensitivity : gamepadSensitivity * Time.deltaTime;

            float yaw = orbital.HorizontalAxis.Value + delta.x * scale;
            orbital.HorizontalAxis.Value = Mathf.Repeat(yaw + 180f, 360f) - 180f;

            float pitchSign = invertY ? 1f : -1f;
            float pitch = orbital.VerticalAxis.Value + delta.y * scale * pitchSign;
            orbital.VerticalAxis.Value = Mathf.Clamp(pitch, verticalLimits.x, verticalLimits.y);
        }
    }
}
