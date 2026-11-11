using System.Collections;
using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.World
{
    /// <summary>Puente de losas: empiezan dispersas bajo el hueco y vuelan a su sitio. Con colisión solo al llegar.</summary>
    public class FlagBridge : FlagReaction
    {
        [SerializeField] Transform[] slabs = null;
        [SerializeField] float interval = 0.14f;
        [SerializeField] float travel = 1.2f;
        [Tooltip("Espera antes de la primera losa: da tiempo a que llegue la cámara que muestra el tramo.")]
        [SerializeField] float startDelay = 0f;
        [SerializeField] Material particleMaterial = null;

        Vector3[] finalPositions, debrisPositions;
        Quaternion[] finalRotations, debrisRotations;
        Collider[][] colliders;
        int placed;

        /// <summary>Todas las losas están en su sitio y tienen colisión.</summary>
        public bool Complete => slabs != null && placed >= slabs.Length;
        public Vector3 LastSlab => finalPositions[finalPositions.Length - 1];

        protected override void ApplyInitial()
        {
            int n = slabs != null ? slabs.Length : 0;
            finalPositions = new Vector3[n];
            debrisPositions = new Vector3[n];
            finalRotations = new Quaternion[n];
            debrisRotations = new Quaternion[n];
            colliders = new Collider[n][];
            for (int i = 0; i < n; i++)
            {
                Transform s = slabs[i];
                finalPositions[i] = s.position;
                finalRotations[i] = s.rotation;
                debrisPositions[i] = s.position + new Vector3(Mathf.Sin(i * 2.3f) * 2.2f, -5f - (i % 4) * 1.6f, Mathf.Cos(i * 1.7f) * 1.2f);
                debrisRotations[i] = s.rotation * Quaternion.Euler((i * 37) % 70 - 35f, (i * 53) % 120, (i * 29) % 60 - 30f);
                s.SetPositionAndRotation(debrisPositions[i], debrisRotations[i]);
                colliders[i] = s.GetComponentsInChildren<Collider>(true);
                SetColliders(i, false);
            }
        }

        void Update()
        {
            if (Triggered || slabs == null)
                return;
            for (int i = 0; i < slabs.Length; i++)
                slabs[i].position = debrisPositions[i] + Vector3.up * (Mathf.Sin(Time.time * 0.7f + i) * 0.2f);
        }

        protected override void ApplyFinal()
        {
            for (int i = 0; i < slabs.Length; i++)
            {
                slabs[i].SetPositionAndRotation(finalPositions[i], finalRotations[i]);
                SetColliders(i, true);
            }
            placed = slabs.Length;
        }

        protected override void Play() => StartCoroutine(Rebuild());

        IEnumerator Rebuild()
        {
            yield return new WaitForSeconds(startDelay);
            Audio.AudioDirector.Sfx("muros");
            for (int i = 0; i < slabs.Length; i++)
                StartCoroutine(Move(i, i * interval));
        }

        public float PlayDuration => startDelay + (slabs != null ? slabs.Length : 0) * interval + travel;

        IEnumerator Move(int i, float wait)
        {
            yield return new WaitForSeconds(wait);
            Transform s = slabs[i];
            Vector3 from = s.position;
            Quaternion fromRotation = s.rotation;
            for (float t = 0f; t < travel; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / travel);
                s.SetPositionAndRotation(Vector3.Lerp(from, finalPositions[i], k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 1.1f),
                    Quaternion.Slerp(fromRotation, finalRotations[i], k));
                yield return null;
            }
            s.SetPositionAndRotation(finalPositions[i], finalRotations[i]);
            SetColliders(i, true);
            placed++;
            LightBurst.Spawn(s.position, new Color(1f, 0.8f, 0.5f), particleMaterial, burstCount: 10, speed: 1.2f, size: 0.18f, lifetime: 0.8f);
        }

        void SetColliders(int i, bool enabled)
        {
            foreach (Collider c in colliders[i])
                c.enabled = enabled;
        }
    }
}
