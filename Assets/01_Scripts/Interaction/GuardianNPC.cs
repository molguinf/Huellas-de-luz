using HuellasDeLuz.World;
using UnityEngine;

namespace HuellasDeLuz.Interaction
{
    /// <summary>
    /// Guardián del primer nivel: presenta la situación, plantea el acertijo de las tres luces
    /// y reacciona cuando se resuelve. Los textos son provisionales hasta las fichas narrativas (D-08).
    /// </summary>
    public class GuardianNPC : Interactable
    {
        [SerializeField] string displayName = "Guardián del umbral";
        [SerializeField] LightOrderPuzzle puzzle = null;
        [SerializeField] string objectiveAfterIntro = "Descubre el orden de las tres luces";

        [Header("Diálogos (provisionales)")]
        [SerializeField, TextArea(2, 5)] string[] introLines =
        {
            "Has despertado, viajero. Lo que ves no es el final que temes: es solo uno de los niveles que separan los reinos.",
            "Cuando la oscuridad cubrió este lugar, tres luces perdieron su fuerza. Desde entonces, la niebla lo ha devorado todo… incluso el camino.",
            "Pero aún puede recuperar parte de su brillo. En esta isla duermen tres símbolos: la luna, la llama y la estrella.",
            "Escucha: la luna recuerda el silencio de la noche, la llama conserva el último calor y la estrella señala el camino.",
            "Despierta primero a quien gobierna la noche, después a quien conserva el calor y, por último, a quien puede guiarte.",
        };

        [SerializeField, TextArea(2, 5)] string[] reminderLines =
        {
            "Recuerda mis palabras: primero, quien gobierna la noche. Después, quien conserva el calor. Y al final, quien puede guiarte.",
        };

        [SerializeField, TextArea(2, 5)] string[] changeLines =
        {
            "¿Lo has visto? Aquí todo está en constante cambio. Nada es lo que parece.",
            "Cada vez que la luz regresa, el mundo se reacomoda. El camino que viste hace un momento ya no existe.",
            "No confíes en lo que recuerdas: confía en las huellas de luz. Ellas siempre te mostrarán dónde saltar.",
        };

        [SerializeField, TextArea(2, 5)] string[] solvedLines =
        {
            "Te lo advertí: aquí nada permanece igual. Ni siquiera el camino.",
            "Cruza el puente y sigue las huellas de luz hasta el gran cristal… y corre cuando el salto lo pida.",
        };

        [Header("Presencia")]
        [SerializeField] Transform figure = null;
        [SerializeField] Transform orbit = null;
        [SerializeField] Light staffLight = null;
        [SerializeField] float lookDistance = 7f;

        Transform player;
        Vector3 figureBasePosition;
        float staffBaseIntensity;
        bool focused;
        bool introDone;

        public override string Prompt => "Hablar con el guardián";

        public override void Interact(PlayerInteractor interactor)
        {
            GameHUD hud = interactor.Hud;
            if (hud == null)
                return;

            bool solved = puzzle != null && puzzle.IsSolved;
            string[] lines = solved ? solvedLines : introDone ? reminderLines : introLines;
            hud.ShowDialogue(displayName, lines, () =>
            {
                if (introDone)
                    return;
                introDone = true;
                if (puzzle == null || !puzzle.IsSolved)
                    hud.SetObjective(objectiveAfterIntro);
            });
        }

        /// <summary>El guardián habla por iniciativa propia después de que el camino cambia.</summary>
        public void SpeakAboutChange(GameHUD hud, System.Action onFinished)
        {
            introDone = true;
            if (hud != null)
                hud.ShowDialogue(displayName, changeLines, onFinished);
            else
                onFinished?.Invoke();
        }

        public override void SetFocused(bool value) => focused = value;

        void Start()
        {
            GameObject playerObject = GameObject.FindWithTag("Player");
            if (playerObject != null)
                player = playerObject.transform;
            if (figure != null)
                figureBasePosition = figure.localPosition;
            if (staffLight != null)
                staffBaseIntensity = staffLight.intensity;
        }

        void Update()
        {
            float t = Time.time;
            float dt = Time.deltaTime;

            // Flota levemente y los fragmentos giran a su alrededor.
            if (figure != null)
                figure.localPosition = figureBasePosition + Vector3.up * (Mathf.Sin(t * 1.1f) * 0.07f);
            if (orbit != null)
                orbit.Rotate(0f, 25f * dt, 0f, Space.Self);
            if (staffLight != null)
                staffLight.intensity = staffBaseIntensity * (focused ? 1.6f : 1f) * (0.9f + 0.2f * Mathf.PerlinNoise(t * 2.5f, 0f));

            // Se gira lentamente hacia el protagonista cuando está cerca.
            if (player != null)
            {
                Vector3 toPlayer = player.position - transform.position;
                toPlayer.y = 0f;
                if (toPlayer.sqrMagnitude > 0.01f && toPlayer.sqrMagnitude < lookDistance * lookDistance)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toPlayer), dt * 2.5f);
            }
        }
    }
}
