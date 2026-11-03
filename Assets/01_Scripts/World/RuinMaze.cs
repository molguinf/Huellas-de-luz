using System.Collections;
using HuellasDeLuz.Procedural;
using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.World
{
    /// <summary>
    /// Muros del Archivo que cambian de configuración cada vez que se ayuda a un alma. La configuración sale de
    /// semilla + estado, por lo que al cargar se reconstruye la misma. Cada celda sigue siendo alcanzable.
    /// </summary>
    public class RuinMaze : MonoBehaviour
    {
        [SerializeField] int columns = 6;
        [SerializeField] int rows = 4;
        [Tooltip("Muros verticales en el mismo orden que MazeLayout.Vertical.")]
        [SerializeField] Transform[] verticalWalls = null;
        [SerializeField] Transform[] horizontalWalls = null;
        [Tooltip("Banderas que hacen avanzar la configuración.")]
        [SerializeField] string[] stageFlags = null;
        [SerializeField] float openness = 0.3f;
        [SerializeField] float sinkDepth = 5f;
        [SerializeField] float moveTime = 2.6f;

        Vector3[] verticalUp, horizontalUp;
        Transform player;
        int stage = -1;

        public int Stage => stage;
        public MazeLayout Current { get; private set; }

        public static int SeedFor(int worldSeed, int stage) => worldSeed * 9176 + stage * 613 + 11;

        void Awake()
        {
            verticalUp = Record(verticalWalls);
            horizontalUp = Record(horizontalWalls);
        }

        static Vector3[] Record(Transform[] walls)
        {
            var positions = new Vector3[walls.Length];
            for (int i = 0; i < walls.Length; i++)
                positions[i] = walls[i].position;
            return positions;
        }

        void Start()
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null)
                player = p.transform;
            Apply(CurrentStage(), false);
            GameState.FlagSet += OnFlag;
        }

        void OnDestroy() => GameState.FlagSet -= OnFlag;

        int CurrentStage() => GameState.Count(stageFlags);

        void OnFlag(string flag)
        {
            if (System.Array.IndexOf(stageFlags, flag) >= 0)
                Apply(CurrentStage(), true);
        }

        void Apply(int newStage, bool animate)
        {
            if (newStage == stage)
                return;
            stage = newStage;
            Current = MazeLayoutGenerator.Generate(columns, rows, SeedFor(GameState.WorldSeed, stage), openness);
            if (animate)
                Audio.AudioDirector.Sfx("muros");
            for (int i = 0; i < verticalWalls.Length; i++)
                Set(verticalWalls[i], verticalUp[i], Current.Vertical[i], animate, i * 0.03f);
            for (int i = 0; i < horizontalWalls.Length; i++)
                Set(horizontalWalls[i], horizontalUp[i], Current.Horizontal[i], animate, 0.2f + i * 0.03f);
        }

        void Set(Transform wall, Vector3 up, bool raised, bool animate, float delay)
        {
            Vector3 target = raised ? up : up + Vector3.down * sinkDepth;
            if (!animate)
            {
                wall.position = target;
                SetColliders(wall, raised);
            }
            else if (Vector3.Distance(wall.position, target) > 0.01f)
            {
                StartCoroutine(Move(wall, target, raised, delay));
            }
        }

        IEnumerator Move(Transform wall, Vector3 target, bool raised, float delay)
        {
            yield return new WaitForSeconds(delay);

            // Un muro nunca sube a través del protagonista: espera a que se aparte.
            while (raised && player != null && Vector3.Distance(Flat(player.position), Flat(target)) < 3.2f)
                yield return new WaitForSeconds(0.25f);

            if (raised)
                SetColliders(wall, true);
            Vector3 from = wall.position;
            for (float t = 0f; t < moveTime; t += Time.deltaTime)
            {
                wall.position = Vector3.Lerp(from, target, Mathf.SmoothStep(0f, 1f, t / moveTime));
                yield return null;
            }
            wall.position = target;
            if (!raised)
                SetColliders(wall, false);
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        static void SetColliders(Transform wall, bool enabled)
        {
            foreach (Collider c in wall.GetComponentsInChildren<Collider>(true))
                c.enabled = enabled;
        }
    }
}
