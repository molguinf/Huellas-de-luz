using UnityEngine;

namespace HuellasDeLuz.World
{
    /// <summary>
    /// Presencia del Guardián: flota apenas, el anillo de piedras gira despacio y la luz de su jaula late.
    /// Se orienta hacia el protagonista con lentitud, como algo muy pesado.
    /// </summary>
    public class GuardianPresence : MonoBehaviour
    {
        [SerializeField] Transform body = null;
        [SerializeField] Transform ring = null;
        [SerializeField] Transform cage = null;
        [SerializeField] Transform core = null;
        [SerializeField] Light lantern = null;
        [SerializeField] float lookDistance = 14f;

        Transform player;
        Vector3 body0;
        float intensity0;

        void Start()
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null)
                player = p.transform;
            if (body != null)
                body0 = body.localPosition;
            if (lantern != null)
                intensity0 = lantern.intensity;
        }

        void Update()
        {
            float t = Time.time;
            if (body != null)
                body.localPosition = body0 + Vector3.up * (0.18f + Mathf.Sin(t * 0.8f) * 0.1f);
            if (ring != null)
                ring.Rotate(0f, 12f * Time.deltaTime, 0f, Space.Self);
            if (cage != null)
                cage.Rotate(0f, -7f * Time.deltaTime, 0f, Space.Self);
            float pulse = 0.82f + 0.18f * Mathf.Sin(t * 1.7f) + 0.1f * Mathf.PerlinNoise(t * 2.1f, 0f);
            if (lantern != null)
                lantern.intensity = intensity0 * pulse;
            if (core != null)
                core.localScale = Vector3.one * (0.9f + 0.16f * pulse);

            if (player == null)
                return;
            Vector3 to = player.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.5f && to.sqrMagnitude < lookDistance * lookDistance)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * 0.9f);
        }
    }
}
