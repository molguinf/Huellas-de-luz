using HuellasDeLuz.Player;
using UnityEngine;

namespace HuellasDeLuz.World
{
    /// <summary>
    /// Efectos que acompañan al protagonista: motas de luz en el aire y pisadas luminosas que se apagan.
    /// Los sistemas de partículas se crean aquí porque simulan en el mundo, no como hijos del personaje.
    /// </summary>
    public class SpiritTrail : MonoBehaviour
    {
        [SerializeField] Material particleMaterial = null;
        [SerializeField] PlayerController controller = null;
        [SerializeField] Color moteColor = new Color(0.7f, 0.85f, 1f);
        [SerializeField] Color stepColor = new Color(0.55f, 0.85f, 1f);

        ParticleSystem motes, steps;
        ParticleSystem.EmissionModule stepEmission;

        void Start()
        {
            motes = LightBurst.Spawn(transform.position, moteColor, particleMaterial, burstCount: 0, speed: 0.25f, size: 0.13f,
                lifetime: 11f, loop: true, rate: 34f, boxSize: new Vector3(56f, 20f, 56f));
            motes.transform.SetParent(transform, true);
            motes.Play();

            steps = LightBurst.Spawn(transform.position, stepColor, particleMaterial, burstCount: 0, speed: 0f, size: 0.62f,
                lifetime: 5f, loop: true, rate: 0f, radius: 0.12f);
            steps.transform.SetParent(transform, true);
            ParticleSystem.MainModule main = steps.main;
            main.gravityModifier = 0f;
            steps.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            stepEmission = steps.emission;
            stepEmission.rateOverDistance = 1.5f;
            steps.Play();
        }

        void Update()
        {
            if (steps != null && controller != null)
                stepEmission.enabled = controller.IsGrounded;
        }
    }
}
