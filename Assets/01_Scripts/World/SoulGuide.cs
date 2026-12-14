using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.World
{
    /// <summary>
    /// Alma que guía: avanza de punto en punto cuando el protagonista se acerca y lo espera en cada uno.
    /// Se activa con una bandera y al cargar aparece en el último punto si el recorrido ya terminó.
    /// </summary>
    public class SoulGuide : MonoBehaviour
    {
        [SerializeField] string startFlag = "";
        [SerializeField] string finishedFlag = "";
        [SerializeField] Vector3[] waypoints = null;
        [SerializeField] float wakeDistance = 7f;
        [SerializeField] float speed = 5f;
        [SerializeField] float hopHeight = 0.9f;
        [SerializeField] SoulMotion motion = null;

        /// <summary>Velocidad de marcha (m/s); se puede ajustar por mundo.</summary>
        public float Speed { get => speed; set => speed = value; }
        /// <summary>Distancia a la que el alma echa a andar hacia el siguiente punto.</summary>
        public float WakeDistance { get => wakeDistance; set => wakeDistance = value; }
        public string StartFlag => startFlag;

        Transform player;
        int index;
        float legProgress;
        Vector3 legStart;
        bool moving;

        void Start()
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null)
                player = p.transform;
            if (GameState.Has(finishedFlag))
            {
                index = waypoints.Length - 1;
                transform.position = waypoints[index];
            }
        }

        int ClosestWaypoint(Vector3 position)
        {
            int best = 0;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < waypoints.Length; i++)
            {
                float d = Vector3.Distance(position, waypoints[i]);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = i;
                }
            }
            return best;
        }

        void Update()
        {
            if (waypoints == null || !GameState.Has(startFlag) || index >= waypoints.Length - 1 && !moving)
                return;

            if (!moving)
            {
                // También avanza si el protagonista se le adelanta: el alma nunca debe quedarse atrás.
                bool near = player != null && Vector3.Distance(player.position, transform.position) < wakeDistance;
                if (near || (player != null && ClosestWaypoint(player.position) > index))
                {
                    moving = true;
                    legProgress = 0f;
                    legStart = transform.position;
                    index++;
                }
                return;
            }

            Vector3 target = waypoints[index];
            float length = Mathf.Max(Vector3.Distance(legStart, target), 0.1f);
            legProgress = Mathf.Min(1f, legProgress + speed / length * Time.deltaTime);
            Vector3 position = Vector3.Lerp(legStart, target, legProgress);
            position.y += Mathf.Sin(legProgress * Mathf.PI) * hopHeight;
            Vector3 direction = target - legStart;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), Time.deltaTime * 8f);
            transform.position = position;

            if (motion != null)
                motion.MoveSpeed = speed;
            if (legProgress >= 1f)
            {
                moving = false;
                if (motion != null)
                    motion.MoveSpeed = 0f;
                Audio.AudioDirector.Sfx("voz", 0.5f);
            }
        }
    }
}
