using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HuellasDeLuz.Player
{
    /// <summary>
    /// Controlador en tercera persona del protagonista: caminar, correr, saltar y control en el aire,
    /// con movimiento relativo a la cámara. Basado en CharacterController.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Entrada (Assets/InputSystem_Actions)")]
        [SerializeField] InputActionAsset actions = null;
        [SerializeField] string moveAction = "Player/Move";
        [SerializeField] string jumpAction = "Player/Jump";
        [SerializeField] string sprintAction = "Player/Sprint";

        [Header("Referencias")]
        [Tooltip("Cámara usada como referencia de dirección. Si está vacío se usa Camera.main.")]
        [SerializeField] Transform cameraTransform = null;
        [Tooltip("Objetivo que sigue la cámara de Cinemachine; se notifica al teletransportar.")]
        [SerializeField] Transform cameraTarget = null;

        [Header("Movimiento")]
        [SerializeField] float walkSpeed = 4f;
        [SerializeField] float runSpeed = 7f;
        [SerializeField] float acceleration = 30f;
        [SerializeField] float deceleration = 40f;
        [SerializeField, Range(0f, 1f)] float airControl = 0.5f;
        [SerializeField] float turnSpeed = 720f;

        [Header("Salto y gravedad")]
        [SerializeField] float jumpHeight = 1.4f;
        [SerializeField] float gravity = 20f;
        [SerializeField] float fallGravityMultiplier = 1.6f;
        [SerializeField] float maxFallSpeed = 30f;
        [Tooltip("Margen para saltar justo después de dejar un borde.")]
        [SerializeField] float coyoteTime = 0.12f;
        [Tooltip("Margen para registrar un salto pulsado justo antes de tocar el suelo.")]
        [SerializeField] float jumpBufferTime = 0.12f;

        [Header("Suelo")]
        [SerializeField] LayerMask groundLayers = ~0;
        [SerializeField] float groundCheckDistance = 0.15f;
        [SerializeField] float groundedStickVelocity = 2f;

        [Tooltip("Velocidad con la que resbala por pendientes que no se pueden pisar.")]
        [SerializeField] float slideSpeed = 9f;

        CharacterController controller;
        InputAction move, jump, sprint;
        Vector3 steepNormal;
        float steepTime = float.NegativeInfinity;
        Vector3 horizontalVelocity;
        float verticalVelocity;
        float lastGroundedTime = float.NegativeInfinity;
        float lastJumpPressedTime = float.NegativeInfinity;

        public bool IsGrounded { get; private set; }

        /// <summary>Está resbalando por una pendiente que no se puede pisar.</summary>
        public bool Resbalando => Time.time - steepTime < 0.1f;

        /// <summary>Componente vertical de la normal del último suelo pisado: 1 es llano.</summary>
        public float SueloNormalY { get; private set; } = 1f;

        /// <summary>Si es falso se ignoran Move, Jump y Sprint (por ejemplo durante un diálogo); la gravedad sigue actuando.</summary>
        public bool InputEnabled { get; set; } = true;

        /// <summary>Otro sistema la lleva (sentada en un banco, deslizándose por una ladera): no hay física propia.</summary>
        public bool Guiada { get; private set; }

        /// <summary>Lo que pide el jugador con el stick o WASD, aunque la entrada esté cedida.</summary>
        public Vector2 Movimiento => move == null ? Vector2.zero : Vector2.ClampMagnitude(AutomationActive ? AutomationMove : move.ReadValue<Vector2>(), 1f);

        /// <summary>Se pulsó saltar en este fotograma.</summary>
        public bool SaltoPulsado => jump != null && jump.WasPressedThisFrame();

        // Métricas de movimiento (solo lectura) para validar saltos de la generación procedural.
        public float WalkSpeed => walkSpeed;
        public float RunSpeed => runSpeed;
        public float JumpHeight => jumpHeight;
        public float Gravity => gravity;
        public float FallGravityMultiplier => fallGravityMultiplier;

        /// <summary>Velocidad horizontal actual (para animación y pasos).</summary>
        public float HorizontalSpeed => horizontalVelocity.magnitude;
        public float VerticalVelocity => verticalVelocity;

        // Entrada simulada para las pruebas automáticas del recorrido; no se usa durante el juego normal.
        public bool AutomationActive { get; set; }
        public Vector2 AutomationMove { get; set; }
        public bool AutomationSprint { get; set; }

        /// <summary>Solicita un salto desde las pruebas automáticas.</summary>
        public void AutomationJump() => lastJumpPressedTime = Time.time;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (actions != null)
            {
                move = actions.FindAction(moveAction, true);
                jump = actions.FindAction(jumpAction, true);
                sprint = actions.FindAction(sprintAction, true);
            }
            else
            {
                Debug.LogError("PlayerController: falta asignar el Input Actions Asset.", this);
            }
        }

        void OnEnable()
        {
            move?.Enable();
            jump?.Enable();
            sprint?.Enable();
        }

        void OnDisable()
        {
            move?.Disable();
            jump?.Disable();
            sprint?.Disable();
        }

        void Update()
        {
            if (move == null || Guiada)
                return;

            float dt = Time.deltaTime;

            IsGrounded = verticalVelocity <= 0.01f && CheckGrounded();
            if (IsGrounded)
            {
                lastGroundedTime = Time.time;
                if (verticalVelocity < 0f)
                    verticalVelocity = -groundedStickVelocity;
            }

            if (InputEnabled && jump.WasPressedThisFrame())
                lastJumpPressedTime = Time.time;

            bool jumpBuffered = Time.time - lastJumpPressedTime <= jumpBufferTime;
            bool canJump = Time.time - lastGroundedTime <= coyoteTime;
            if (jumpBuffered && canJump)
            {
                verticalVelocity = Mathf.Sqrt(2f * jumpHeight * gravity);
                lastJumpPressedTime = float.NegativeInfinity;
                lastGroundedTime = float.NegativeInfinity;
                IsGrounded = false;
            }

            // Movimiento horizontal relativo a la cámara.
            Vector2 input = InputEnabled ? Vector2.ClampMagnitude(AutomationActive ? AutomationMove : move.ReadValue<Vector2>(), 1f) : Vector2.zero;
            Vector3 direction = AutomationActive ? new Vector3(input.x, 0f, input.y) : CameraRelative(input);
            float speed = InputEnabled && (AutomationActive ? AutomationSprint : sprint.IsPressed()) ? runSpeed : walkSpeed;
            Vector3 targetVelocity = direction * speed;

            float rate = direction.sqrMagnitude > 0.0001f ? acceleration : deceleration;
            if (!IsGrounded)
                rate *= airControl;
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, rate * dt);

            if (direction.sqrMagnitude > 0.0001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * dt);
            }

            // Gravedad, más fuerte en la caída para un salto menos flotante.
            float g = verticalVelocity < 0f ? gravity * fallGravityMultiplier : gravity;
            verticalVelocity = Mathf.Max(verticalVelocity - g * dt, -maxFallSpeed);

            Vector3 slide = Time.time - steepTime < 0.1f ? Vector3.ProjectOnPlane(Vector3.down, steepNormal).normalized * slideSpeed : Vector3.zero;
            Vector3 motion = (horizontalVelocity + slide + Vector3.up * verticalVelocity) * dt;
            CollisionFlags flags = controller.Move(motion);

            // Actualiza el aterrizaje con el resultado de este movimiento, sin esperar
            // al siguiente fotograma ni conservar la velocidad acumulada de caida.
            if ((flags & CollisionFlags.Below) != 0 && verticalVelocity <= 0f)
            {
                IsGrounded = true;
                lastGroundedTime = Time.time;
                verticalVelocity = -groundedStickVelocity;
            }

            if ((flags & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
                verticalVelocity = 0f;
            // Ayuda en escaleras: si choca de frente andando y delante hay un peldaño que se puede pisar, lo sube.
            if ((flags & CollisionFlags.Sides) != 0 && IsGrounded && direction.sqrMagnitude > 0.01f)
                SubirPeldano(direction.normalized);
            // Un choque solo puede frenar, nunca acelerar: si algo aparece o se mueve encima de ella (una reja, una barca,
            // un objeto al interactuar), el empuje para sacarla de dentro no se convierte en velocidad y no sale volando.
            if ((flags & CollisionFlags.Sides) != 0)
                horizontalVelocity = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(controller.velocity, Vector3.up), horizontalVelocity.magnitude);
            if (horizontalVelocity.sqrMagnitude > runSpeed * runSpeed * 2.25f)
                horizontalVelocity = horizontalVelocity.normalized * runSpeed * 1.5f;
        }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.point.y < transform.position.y + 0.4f)
                SueloNormalY = hit.normal.y;
            float angle = Vector3.Angle(hit.normal, Vector3.up);
            if (angle <= controller.slopeLimit + 3f || angle >= 86f)
                return;
            steepNormal = hit.normal;
            steepTime = Time.time;
        }

        const float PeldanoMaximo = 0.55f;

        /// <summary>
        /// Sube un peldaño de hasta 0,55 m cuando el CharacterController se queda enganchado en su borde (huellas cortas,
        /// cantos que no coinciden con la colisión): busca suelo llano justo delante y por encima, y la coloca encima.
        /// </summary>
        void SubirPeldano(Vector3 dir)
        {
            Vector3 pies = transform.position + controller.center + Vector3.down * (controller.height * 0.5f);
            float r = controller.radius;
            Vector3 alto = pies + Vector3.up * (PeldanoMaximo + r + 0.05f);
            // Nada delante a la altura del peldaño más alto (no es una pared).
            if (Physics.SphereCast(alto, r * 0.9f, dir, out _, r + 0.35f, groundLayers, QueryTriggerInteraction.Ignore))
                return;
            Vector3 delante = alto + dir * (r + 0.3f);
            if (!Physics.SphereCast(delante, r * 0.8f, Vector3.down, out RaycastHit suelo, PeldanoMaximo + r + 0.1f, groundLayers, QueryTriggerInteraction.Ignore))
                return;
            float subida = suelo.point.y - pies.y;
            if (subida < 0.05f || subida > PeldanoMaximo || suelo.normal.y < 0.75f)
                return;
            controller.Move(Vector3.up * (subida + 0.02f));
            controller.Move(dir * 0.12f);
        }

        Vector3 CameraRelative(Vector2 input)
        {
            if (input.sqrMagnitude < 0.0001f)
                return Vector3.zero;

            Transform cam = cameraTransform != null ? cameraTransform : (Camera.main != null ? Camera.main.transform : null);
            if (cam == null)
                return new Vector3(input.x, 0f, input.y);

            Vector3 forward = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized;
            return forward * input.y + right * input.x;
        }

        bool CheckGrounded()
        {
            if (controller.isGrounded)
                return true;

            float radius = controller.radius * 0.9f;
            Vector3 bottomSphere = transform.position + controller.center
                                   + Vector3.down * (controller.height * 0.5f - controller.radius);
            Vector3 origin = bottomSphere + Vector3.up * 0.05f;
            float distance = controller.radius - radius + controller.skinWidth + groundCheckDistance + 0.05f;

            if (Physics.SphereCast(origin, radius, Vector3.down, out RaycastHit hit, distance,
                    groundLayers, QueryTriggerInteraction.Ignore))
            {
                return Vector3.Angle(hit.normal, Vector3.up) <= controller.slopeLimit;
            }
            return false;
        }

        /// <summary>Mueve al protagonista con lo que tiene debajo (una barca que sube con la marea).</summary>
        public void Empujar(Vector3 delta)
        {
            if (controller.enabled)
                controller.Move(delta);
        }

        /// <summary>Cede o recupera el control: mientras está guiada, quien la guía mueve el transform directamente.</summary>
        public void Guiar(bool guiada)
        {
            Guiada = guiada;
            controller.enabled = !guiada;
            InputEnabled = !guiada;
            horizontalVelocity = Vector3.zero;
            verticalVelocity = 0f;
            if (!guiada)
                lastGroundedTime = Time.time;
        }

        /// <summary>Velocidad con la que la lleva quien la guía, para que la animación y la cámara la vean moverse.</summary>
        public void VelocidadGuiada(Vector3 v) => horizontalVelocity = Vector3.ProjectOnPlane(v, Vector3.up);

        /// <summary>Coloca al protagonista en una posición segura sin que la cámara barra el escenario.</summary>
        /// <summary>Último momento en que se la colocó a mano (viaje, regreso, carga): no es una caída.</summary>
        public float UltimoTeleport { get; private set; } = float.NegativeInfinity;

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            UltimoTeleport = Time.time;
            Vector3 delta = position - transform.position;

            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            controller.enabled = true;

            horizontalVelocity = Vector3.zero;
            verticalVelocity = 0f;
            lastGroundedTime = float.NegativeInfinity;
            lastJumpPressedTime = float.NegativeInfinity;

            CinemachineCore.OnTargetObjectWarped(transform, delta);
            if (cameraTarget != null)
                CinemachineCore.OnTargetObjectWarped(cameraTarget, delta);
        }
    }
}
