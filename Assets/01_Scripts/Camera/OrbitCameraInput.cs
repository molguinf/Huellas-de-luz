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
        CinemachineCamera cam;
        InputAction look;
        float fovBase, radioBase;

        // Guía suave: un banco o un deslizamiento colocan la cámara sin quitarle al jugador el ratón.
        bool guiada;
        float guiaYaw, guiaPitch, guiaFov, guiaRadio, guiaRapidez;
        float desvioYaw, desvioPitch;

        public static OrbitCameraInput Instancia { get; private set; }

        /// <summary>Lleva la cámara hacia una dirección (grados del mundo) y la deja ahí mientras dure la guía.</summary>
        public void Guiar(float yaw, float pitch, float fovExtra = 0f, float radioExtra = 0f, float rapidez = 1.5f)
        {
            if (!guiada)
                desvioYaw = desvioPitch = 0f;
            guiada = true;
            guiaYaw = yaw;
            guiaPitch = pitch;
            guiaFov = fovExtra;
            guiaRadio = radioExtra;
            guiaRapidez = rapidez;
        }

        public void Soltar() => guiada = false;

        void Awake()
        {
            Instancia = this;
            orbital = GetComponent<CinemachineOrbitalFollow>();
            cam = GetComponent<CinemachineCamera>();
            fovBase = cam != null ? cam.Lens.FieldOfView : 52f;
            radioBase = orbital.Radius;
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
            Lente();
            if (look == null)
                return;
            bool bloqueado = Cursor.lockState == CursorLockMode.Locked;
            if (!bloqueado && !guiada)
                return;

            Vector2 delta = bloqueado ? look.ReadValue<Vector2>() : Vector2.zero;
            // Ratón si el control activo es un puntero o si el ratón se ha movido este fotograma (activeControl puede venir
            // vacío o ser el mando): así la sensibilidad de Opciones siempre se aplica al ratón.
            bool fromPointer = (look.activeControl != null && look.activeControl.device is Pointer)
                               || (Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 0f);
            float scale = fromPointer ? mouseSensitivity * UI.GameSettings.MouseSensitivity : gamepadSensitivity * Time.deltaTime;

            if (guiada)
            {
                // El jugador puede mirar alrededor; al soltar el ratón la mirada vuelve despacio a donde se guía.
                desvioYaw = Mathf.Clamp(desvioYaw + delta.x * scale, -120f, 120f);
                desvioPitch = Mathf.Clamp(desvioPitch + delta.y * scale * (invertY ? 1f : -1f), -25f, 35f);
                if (delta.sqrMagnitude < 0.01f)
                {
                    desvioYaw = Mathf.MoveTowards(desvioYaw, 0f, Time.deltaTime * 12f);
                    desvioPitch = Mathf.MoveTowards(desvioPitch, 0f, Time.deltaTime * 8f);
                }
                float k = 1f - Mathf.Exp(-guiaRapidez * Time.deltaTime);
                float meta = guiaYaw + desvioYaw;
                orbital.HorizontalAxis.Value = Mathf.Repeat(Mathf.LerpAngle(orbital.HorizontalAxis.Value, meta, k) + 180f, 360f) - 180f;
                orbital.VerticalAxis.Value = Mathf.Clamp(Mathf.Lerp(orbital.VerticalAxis.Value, guiaPitch + desvioPitch, k), verticalLimits.x, verticalLimits.y);
                return;
            }

            float yaw = orbital.HorizontalAxis.Value + delta.x * scale;
            orbital.HorizontalAxis.Value = Mathf.Repeat(yaw + 180f, 360f) - 180f;

            float pitchSign = invertY ? 1f : -1f;
            float pitch = orbital.VerticalAxis.Value + delta.y * scale * pitchSign;
            orbital.VerticalAxis.Value = Mathf.Clamp(pitch, verticalLimits.x, verticalLimits.y);
        }

        void Lente()
        {
            if (cam == null)
                return;
            float k = 1f - Mathf.Exp(-2.2f * Time.deltaTime);
            LensSettings lens = cam.Lens;
            lens.FieldOfView = Mathf.Lerp(lens.FieldOfView, fovBase + (guiada ? guiaFov : 0f), k);
            cam.Lens = lens;
            orbital.Radius = Mathf.Lerp(orbital.Radius, radioBase + (guiada ? guiaRadio : 0f), k);
        }
    }
}
