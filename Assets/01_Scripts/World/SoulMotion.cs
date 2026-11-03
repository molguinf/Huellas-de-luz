using UnityEngine;

namespace HuellasDeLuz.World
{
    /// <summary>
    /// Presencia de las almas: flotan, respiran, mueven la cabeza, las patas o las alas, y miran al protagonista
    /// cuando se acerca. Busca las piezas por nombre (Cabeza, Cola, Pata*, Ala*).
    /// </summary>
    public class SoulMotion : MonoBehaviour
    {
        [SerializeField] Transform model = null;
        [SerializeField] float bob = 0.05f;
        [SerializeField] float lookDistance = 8f;
        [SerializeField] bool facePlayer = true;
        [SerializeField] float wingFlap = 0f;

        Transform player, head, tail;
        Transform[] legs, wings;
        Quaternion[] legs0, wings0;
        Quaternion head0, tail0;
        Vector3 model0;
        float seed;

        /// <summary>Velocidad de desplazamiento actual, para que SoulGuide anime las patas.</summary>
        public float MoveSpeed { get; set; }

        void Awake()
        {
            if (model == null)
                model = transform;
            model0 = model.localPosition;
            seed = transform.position.x * 0.37f;
            head = Find("Cabeza");
            tail = Find("Cola");
            head0 = head != null ? head.localRotation : Quaternion.identity;
            tail0 = tail != null ? tail.localRotation : Quaternion.identity;

            var legList = new System.Collections.Generic.List<Transform>();
            var wingList = new System.Collections.Generic.List<Transform>();
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("Pata"))
                    legList.Add(t);
                else if (t.name.StartsWith("Ala"))
                    wingList.Add(t);
            }
            legs = legList.ToArray();
            wings = wingList.ToArray();
            legs0 = Array(legs);
            wings0 = Array(wings);
        }

        static Quaternion[] Array(Transform[] items)
        {
            var result = new Quaternion[items.Length];
            for (int i = 0; i < items.Length; i++)
                result[i] = items[i].localRotation;
            return result;
        }

        Transform Find(string name)
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
                if (t.name == name)
                    return t;
            return null;
        }

        void Start()
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null)
                player = p.transform;
        }

        void Update()
        {
            float time = Time.time + seed;
            model.localPosition = model0 + Vector3.up * (Mathf.Sin(time * 1.3f) * bob);

            if (head != null)
                head.localRotation = head0 * Quaternion.Euler(Mathf.Sin(time * 0.7f) * 5f, Mathf.Sin(time * 0.43f) * 14f, 0f);
            if (tail != null)
                tail.localRotation = tail0 * Quaternion.Euler(0f, Mathf.Sin(time * 1.9f) * 24f, 0f);

            float walk = Mathf.Clamp01(MoveSpeed / 3f);
            for (int i = 0; i < legs.Length; i++)
            {
                float sign = (i % 2 == 0 ? 1f : -1f) * (i < 2 ? 1f : -1f);
                legs[i].localRotation = legs0[i] * Quaternion.Euler(Mathf.Sin(time * 11f) * 32f * walk * sign, 0f, 0f);
            }
            for (int i = 0; i < wings.Length; i++)
            {
                float sign = wings[i].name.EndsWith("I") ? 1f : -1f;
                float rest = wingFlap > 0f ? Mathf.Sin(time * wingFlap) * 42f : Mathf.Sin(time * 0.9f) * 3f - 56f;
                wings[i].localRotation = wings0[i] * Quaternion.Euler(0f, 0f, sign * rest);
            }

            if (facePlayer && player != null && MoveSpeed < 0.1f)
            {
                Vector3 to = player.position - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.2f && to.sqrMagnitude < lookDistance * lookDistance)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * 2.2f);
            }
        }

        public void SetWingFlap(float value) => wingFlap = value;
    }
}
