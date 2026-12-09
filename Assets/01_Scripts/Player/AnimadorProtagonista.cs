using HuellasDeLuz.Audio;
using UnityEngine;

namespace HuellasDeLuz.Player
{
    /// <summary>
    /// Pasa el movimiento real del PlayerController al Animator de la protagonista: velocidad, suelo y salto.
    /// El Animator (AC_Protagonista) no mueve al personaje: las animaciones están en el sitio y el controlador
    /// es quien desplaza, gira y hace saltar. Aquí también suenan los pasos, al ritmo de los pies.
    /// </summary>
    public class AnimadorProtagonista : MonoBehaviour
    {
        public static readonly int Velocidad = Animator.StringToHash("Velocidad");
        public static readonly int EnAire = Animator.StringToHash("EnAire");
        public static readonly int VelocidadVertical = Animator.StringToHash("VelocidadVertical");
        static readonly int Locomocion = Animator.StringToHash("Locomocion");

        [SerializeField] PlayerController control = null;
        [SerializeField] Animator animator = null;
        [Tooltip("Tiempo sin suelo antes de pasar a la pose de vuelo (evita parpadeos en escalones y cuestas).")]
        [SerializeField] float margenAire = 0.12f;
        [Tooltip("Suavizado del parámetro de velocidad, en segundos.")]
        [SerializeField] float suavizado = 0.08f;
        [Tooltip("Momentos del ciclo (0-1) en que apoya cada pie, medidos en los clips Caminar y Correr.")]
        [SerializeField] Vector2 pasosCaminar = new Vector2(0.01f, 0.51f);
        [SerializeField] Vector2 pasosCorrer = new Vector2(0.01f, 0.51f);

        float sinSuelo;
        float cicloAnterior;

        public Animator Animator => animator;

        /// <summary>Está en la pose de vuelo (para las pruebas).</summary>
        public bool Volando => animator != null && animator.GetBool(EnAire);

        void Reset()
        {
            control = GetComponent<PlayerController>();
            animator = GetComponentInChildren<Animator>();
        }

        void Awake()
        {
            if (control == null)
                control = GetComponent<PlayerController>();
            if (animator == null)
                animator = GetComponentInChildren<Animator>();
            if (animator != null)
                animator.applyRootMotion = false;
        }

        void Update()
        {
            if (animator == null || control == null)
                return;
            float dt = Time.deltaTime;

            // Guiada (sentada o deslizándose): el controlador no tiene física propia; nunca está «en el aire».
            bool suelo = control.Guiada || control.IsGrounded;
            sinSuelo = suelo ? 0f : sinSuelo + dt;
            bool saltando = !suelo && control.VerticalVelocity > 1f;
            bool aire = !control.Guiada && (saltando || sinSuelo > margenAire);

            animator.SetFloat(Velocidad, control.HorizontalSpeed, suavizado, dt);
            animator.SetFloat(VelocidadVertical, control.VerticalVelocity);
            animator.SetBool(EnAire, aire);

            Pasos(suelo && !control.Guiada);
        }

        /// <summary>Un paso cada vez que el ciclo de andar o correr pasa por el apoyo de un pie.</summary>
        void Pasos(bool enSuelo)
        {
            AnimatorStateInfo estado = animator.GetCurrentAnimatorStateInfo(0);
            float v = control.HorizontalSpeed;
            if (estado.shortNameHash != Locomocion || animator.IsInTransition(0) || !enSuelo || v < 1f)
            {
                cicloAnterior = -1f;
                return;
            }
            float ciclo = Mathf.Repeat(estado.normalizedTime, 1f);
            float carrera = Mathf.Clamp01((v - control.WalkSpeed) / Mathf.Max(control.RunSpeed - control.WalkSpeed, 0.01f));
            Vector2 apoyos = carrera > 0.5f ? pasosCorrer : pasosCaminar;
            if (cicloAnterior >= 0f && (Cruza(cicloAnterior, ciclo, apoyos.x) || Cruza(cicloAnterior, ciclo, apoyos.y)))
                AudioDirector.Sfx(Random.value < 0.5f ? "paso_a" : "paso_b", 0.3f + carrera * 0.2f);
            cicloAnterior = ciclo;
        }

        static bool Cruza(float antes, float ahora, float marca) =>
            antes <= ahora ? antes < marca && ahora >= marca : antes < marca || ahora >= marca;
    }
}
