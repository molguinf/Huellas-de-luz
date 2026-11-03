using HuellasDeLuz.Audio;
using UnityEngine;

namespace HuellasDeLuz.Player
{
    /// <summary>
    /// Animación por código del protagonista: balanceo de brazos y piernas según la velocidad, pose de salto,
    /// respiración y pasos. El modelo tiene una pieza por extremidad con el pivote en la articulación.
    /// </summary>
    public class ProceduralLimbs : MonoBehaviour
    {
        [SerializeField] PlayerController controller = null;
        [SerializeField] Transform torso = null, head = null, cape = null;
        [SerializeField] Transform armLeft = null, armRight = null, legLeft = null, legRight = null;
        [SerializeField] float strideLength = 1.55f;
        [SerializeField] float legSwing = 38f;
        [SerializeField] float armSwing = 30f;

        float phase;
        float blend;
        float lastStep;
        Quaternion torso0, head0, cape0, armL0, armR0, legL0, legR0;

        void Awake()
        {
            torso0 = torso.localRotation;
            head0 = head.localRotation;
            cape0 = cape != null ? cape.localRotation : Quaternion.identity;
            armL0 = armLeft.localRotation;
            armR0 = armRight.localRotation;
            legL0 = legLeft.localRotation;
            legR0 = legRight.localRotation;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            float speed = controller.HorizontalSpeed;
            bool grounded = controller.IsGrounded;
            float run = Mathf.Clamp01(speed / controller.RunSpeed);

            blend = Mathf.MoveTowards(blend, grounded ? Mathf.Clamp01(speed / 1.5f) : 0f, dt * 6f);
            phase += speed / strideLength * Mathf.PI * dt;

            float s = Mathf.Sin(phase);
            float legs = s * legSwing * (0.65f + run * 0.5f) * blend;
            float arms = s * armSwing * (0.6f + run * 0.6f) * blend;
            float air = grounded ? 0f : 1f;
            float vy = Mathf.Clamp(controller.VerticalVelocity / 8f, -1f, 1f);

            legLeft.localRotation = legL0 * Quaternion.Euler(legs + air * (vy > 0 ? -38f : -14f), 0f, 0f);
            legRight.localRotation = legR0 * Quaternion.Euler(-legs + air * (vy > 0 ? 18f : 10f), 0f, 0f);
            armLeft.localRotation = armL0 * Quaternion.Euler(-arms + air * -24f, 0f, -air * 26f);
            armRight.localRotation = armR0 * Quaternion.Euler(arms + air * -24f, 0f, air * 26f);

            float breath = Mathf.Sin(Time.time * 1.6f) * 0.8f;
            torso.localRotation = torso0 * Quaternion.Euler(run * -7f * blend + breath, Mathf.Sin(phase) * 5f * blend, 0f);
            head.localRotation = head0 * Quaternion.Euler(run * 4f * blend, 0f, 0f);
            if (cape != null)
                cape.localRotation = cape0 * Quaternion.Euler(-run * 26f - air * vy * 18f + Mathf.Sin(Time.time * 2.4f) * 2f, 0f, 0f);

            // Un paso cada vez que el balanceo cambia de lado.
            if (grounded && speed > 1f && Mathf.Abs(s) > 0.92f && Time.time - lastStep > 0.22f)
            {
                lastStep = Time.time;
                AudioDirector.Sfx(Random.value < 0.5f ? "paso_a" : "paso_b", 0.35f + run * 0.25f);
            }
        }
    }
}
