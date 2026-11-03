using System.Collections;
using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.World
{
    /// <summary>Onda de restauración: el color vuelve desde un punto mediante las esferas globales del shader.</summary>
    public class RestorationWave : FlagReaction
    {
        [SerializeField] Transform center = null;
        [SerializeField] float radius = 60f;
        [SerializeField] float duration = 7f;
        [SerializeField] Material particleMaterial = null;

        int sphere = -1;

        protected override void ApplyFinal()
        {
            RestorationField.SetSphere(ref sphere, Center, radius);
        }

        Vector3 Center => center != null ? center.position : transform.position;

        protected override void Play() => StartCoroutine(Run());

        IEnumerator Run()
        {
            Audio.AudioDirector.Sfx("restauracion");
            LightBurst.Spawn(Center + Vector3.up, new Color(1f, 0.85f, 0.55f), particleMaterial, burstCount: 120, speed: 8f, size: 0.5f, lifetime: 2.4f, radius: 1f);
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = 1f - Mathf.Pow(1f - t / duration, 2f);
                RestorationField.SetSphere(ref sphere, Center, radius * k);
                yield return null;
            }
            ApplyFinal();
        }
    }
}
