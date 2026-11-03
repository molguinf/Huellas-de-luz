using System.Collections;
using UnityEngine;

namespace HuellasDeLuz.World
{
    /// <summary>
    /// Puente destruido que se reconstruye al restaurar el mundo. Al iniciar la escena, la plataforma
    /// siguiente queda hundida y sin colisión, y las losas flotan dispersas como escombros. Reconstruct()
    /// eleva la plataforma y coloca las losas en su sitio, activando sus colisiones al terminar.
    /// </summary>
    public class BridgeReconstruction : MonoBehaviour
    {
        [Header("Plataforma que vuelve a su sitio")]
        [SerializeField] Transform platform = null;
        [SerializeField] float platformSinkDepth = 7f;
        [SerializeField] float platformRiseTime = 2.6f;

        [Header("Losas del puente")]
        [SerializeField] Transform[] slabs = null;
        [SerializeField] float slabDelay = 0.9f;
        [SerializeField] float slabInterval = 0.22f;
        [SerializeField] float slabTravelTime = 1.1f;
        [SerializeField] Color slabGlow = new Color(1f, 0.74f, 0.42f);
        [SerializeField] float slabGlowIntensity = 1.6f;

        [Header("Se muestran al terminar")]
        [SerializeField] GameObject[] revealOnComplete = null;

        Vector3 platformFinalPosition;
        Collider[] platformColliders;
        Vector3[] slabFinalPositions, slabDebrisPositions;
        Quaternion[] slabFinalRotations, slabDebrisRotations;
        Collider[] slabColliders;
        Material[] slabMaterials;
        bool reconstructing;

        public bool IsComplete { get; private set; }

        void Awake()
        {
            if (platform != null)
            {
                platformFinalPosition = platform.position;
                platformColliders = platform.GetComponentsInChildren<Collider>();
                SetEnabled(platformColliders, false);
                platform.position = platformFinalPosition + Vector3.down * platformSinkDepth;
            }

            int count = slabs != null ? slabs.Length : 0;
            slabFinalPositions = new Vector3[count];
            slabFinalRotations = new Quaternion[count];
            slabDebrisPositions = new Vector3[count];
            slabDebrisRotations = new Quaternion[count];
            slabColliders = new Collider[count];
            slabMaterials = new Material[count];

            for (int i = 0; i < count; i++)
            {
                Transform slab = slabs[i];
                slabFinalPositions[i] = slab.position;
                slabFinalRotations[i] = slab.rotation;
                slabDebrisPositions[i] = slab.position + new Vector3(Mathf.Sin(i * 2.3f) * 1.4f, -2.2f - (i % 3) * 1.1f, Mathf.Cos(i * 1.7f) * 0.8f);
                slabDebrisRotations[i] = slab.rotation * Quaternion.Euler((i * 37) % 60 - 30f, (i * 53) % 90, (i * 29) % 50 - 25f);
                slab.SetPositionAndRotation(slabDebrisPositions[i], slabDebrisRotations[i]);

                slabColliders[i] = slab.GetComponent<Collider>();
                if (slabColliders[i] != null)
                    slabColliders[i].enabled = false;

                var renderer = slab.GetComponent<Renderer>();
                if (renderer != null)
                {
                    slabMaterials[i] = renderer.material;
                    slabMaterials[i].SetColor("_EmissionColor", Color.black);
                }
            }

            if (revealOnComplete != null)
                foreach (GameObject go in revealOnComplete)
                    if (go != null)
                        go.SetActive(false);
        }

        void Update()
        {
            if (reconstructing || IsComplete || slabs == null)
                return;

            // Los escombros flotan lentamente mientras el puente está roto.
            for (int i = 0; i < slabs.Length; i++)
                slabs[i].position = slabDebrisPositions[i] + Vector3.up * (Mathf.Sin(Time.time * 0.8f + i) * 0.15f);
        }

        public void Reconstruct()
        {
            if (reconstructing || IsComplete)
                return;
            reconstructing = true;
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            if (platform != null)
                StartCoroutine(RisePlatform());

            int count = slabs != null ? slabs.Length : 0;
            for (int i = 0; i < count; i++)
                StartCoroutine(MoveSlab(i, slabDelay + i * slabInterval));

            float total = Mathf.Max(platformRiseTime, slabDelay + count * slabInterval + slabTravelTime) + 0.1f;
            yield return new WaitForSeconds(total);

            if (revealOnComplete != null)
                foreach (GameObject go in revealOnComplete)
                    if (go != null)
                        go.SetActive(true);

            reconstructing = false;
            IsComplete = true;
        }

        IEnumerator RisePlatform()
        {
            Vector3 from = platform.position;
            for (float t = 0f; t < platformRiseTime; t += Time.deltaTime)
            {
                float k = 1f - Mathf.Pow(1f - t / platformRiseTime, 3f);
                platform.position = Vector3.LerpUnclamped(from, platformFinalPosition, k);
                yield return null;
            }
            platform.position = platformFinalPosition;
            SetEnabled(platformColliders, true);
        }

        IEnumerator MoveSlab(int index, float delay)
        {
            yield return new WaitForSeconds(delay);

            Transform slab = slabs[index];
            Vector3 fromPosition = slab.position;
            Quaternion fromRotation = slab.rotation;
            for (float t = 0f; t < slabTravelTime; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / slabTravelTime);
                Vector3 position = Vector3.Lerp(fromPosition, slabFinalPositions[index], k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.6f);
                slab.SetPositionAndRotation(position, Quaternion.Slerp(fromRotation, slabFinalRotations[index], k));
                if (slabMaterials[index] != null)
                    slabMaterials[index].SetColor("_EmissionColor", slabGlow * (slabGlowIntensity * k));
                yield return null;
            }
            slab.SetPositionAndRotation(slabFinalPositions[index], slabFinalRotations[index]);
            if (slabColliders[index] != null)
                slabColliders[index].enabled = true;
        }

        static void SetEnabled(Collider[] colliders, bool enabled)
        {
            if (colliders == null)
                return;
            foreach (Collider c in colliders)
                c.enabled = enabled;
        }
    }
}
