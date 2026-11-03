using UnityEngine;

namespace HuellasDeLuz.World
{
    /// <summary>
    /// Crea por código un sistema de partículas de luz: estallido puntual o motas continuas.
    /// Evita depender de prefabs de efectos en el prototipo.
    /// </summary>
    public static class LightBurst
    {
        public static ParticleSystem Spawn(Vector3 position, Color color, Material material,
            int burstCount = 40, float speed = 2f, float size = 0.25f, float lifetime = 1.5f,
            bool loop = false, float rate = 0f, float radius = 0.3f, Vector3? boxSize = null)
        {
            if (material == null)
                return null;

            var go = new GameObject(loop ? "Motas_de_Luz" : "Estallido_de_Luz");
            go.transform.position = position;
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.loop = loop;
            main.duration = loop ? 5f : 1f;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.6f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.startColor = color;
            main.gravityModifier = -0.05f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 600;

            var emission = system.emission;
            emission.rateOverTime = rate;
            if (burstCount > 0)
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)burstCount) });

            var shape = system.shape;
            if (boxSize.HasValue)
            {
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = boxSize.Value;
            }
            else
            {
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = radius;
            }

            var colorOverLifetime = system.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;

            system.Play();
            if (!loop)
                Object.Destroy(go, main.duration + lifetime + 0.5f);
            return system;
        }
    }
}
